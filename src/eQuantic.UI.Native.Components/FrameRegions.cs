using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The lists one frame collects its input into, in ONE object: what an <see cref="InputSink"/>
/// writes through, and what <see cref="RealizeResult"/> reads back when the walk is done.
/// <para>
/// They are grouped so the SINK can be a value. Everything a sink knows beyond these lists is two
/// facts about a place in the walk — the clip, and whether Tab stops are being collected — and a
/// walk narrows one or the other at every clipping Box and every composite control. While the sink
/// was a class, each narrowing was an object, on every frame, and
/// <c>SteadyMotion_WithRecycledFrames_AllocatesFarLess</c> charges those by the byte. Holding the
/// lists once makes the frame allocate this instead, and the narrowings cost nothing.
/// </para>
/// </summary>
internal sealed class FrameRegions
{
    /// <summary>
    /// The lists, each as long as <paramref name="sizedLike"/>'s, the frame before this one. A steady
    /// frame registers what the last one did, and a list grown from empty by doubling allocates near
    /// three times what it ends up holding: the hit regions alone were four arrays a frame, of which
    /// three were thrown away, and sized once they make room for what a region carries (its drawn
    /// box, #630) at less than they cost before.
    /// </summary>
    public FrameRegions(RealizeResult? sizedLike = null)
    {
        Hits = new List<HitRegion>(sizedLike?.HitRegions.Count ?? 0);
        Hovers = new List<HoverRegion>(sizedLike?.HoverRegions.Count ?? 0);
        Scrolls = new List<ScrollRegion>(sizedLike?.ScrollRegions.Count ?? 0);
        Drags = new List<DragRegion>(sizedLike?.DragRegions.Count ?? 0);
        Links = new List<LinkRegion>(sizedLike?.LinkRegions.Count ?? 0);
        Shortcuts = new List<ShortcutBinding>(sizedLike?.Shortcuts.Count ?? 0);
        Texts = new List<TextRegion>(sizedLike?.TextRegions.Count ?? 0);
        Stops = new List<FocusStop>(sizedLike?.FocusStops.Count ?? 0);
        Codes = new List<CodeRegion>(sizedLike?.CodeRegions.Count ?? 0);
        Sheets = new List<SheetRegion>(sizedLike?.SheetRegions.Count ?? 0);
        Tables = new List<TableRegion>(sizedLike?.TableRegions.Count ?? 0);
        Cursors = new List<CursorRegion>(sizedLike?.CursorRegions.Count ?? 0);
        Canvases = new List<CanvasRegion>(sizedLike?.CanvasRegions.Count ?? 0);
        _chainsLike = sizedLike?.FocusChains.Count ?? 0;
    }

    /// <summary>
    /// These lists, emptied, for the frame two after the one that filled them (#2008). A host that recycles its
    /// frames hands the frame before last's regions back: the last frame is still the one input reads, and the
    /// one before it is gone. A frame then fills lists it already holds instead of allocating thirteen arrays
    /// sized like the last frame's, so what a frame costs no longer grows with what a region carries: the
    /// pressed frame's allocation rose by 1,344 bytes when a hit region gained its id and shape (#1211), on a
    /// dashboard that draws no shape at all.
    /// </summary>
    public FrameRegions Reuse()
    {
        Hits.Clear();
        Hovers.Clear();
        Scrolls.Clear();
        Drags.Clear();
        Links.Clear();
        Shortcuts.Clear();
        Texts.Clear();
        Stops.Clear();
        Codes.Clear();
        Sheets.Clear();
        Tables.Clear();
        Cursors.Clear();
        Canvases.Clear();
        _lives?.Clear();
        _offers?.Clear();
        _contexts?.Clear();
        _drops?.Clear();
        _apart?.Clear();
        DisabledControls = 0;
        _disabledFields?.Clear();
        _pointer?.Clear();
        _pointerStarted = false;
        _sorts?.Clear();
        _scrollsOffScreen?.Clear();
        _keyed?.Clear();
        _transformed?.Clear();
        // The chains too (#1897): kept, they grew by every chain of every recycled frame, a table that doubled as it went
        // and that no frame ever let go of; a layer's chain was charged to every frame with that layer open.
        _chains?.Clear();
        _panels?.Clear();
        return this;
    }

    /// <summary>Moves the entries of <paramref name="list"/> from <paramref name="from"/> to its end so they stand at
    /// <paramref name="to"/>, in their order, and answers how many moved: a subtree emitted later than its place
    /// returning what it registered there (<see cref="InputSink.ReturnToDocument"/>).</summary>
    internal static int MoveTail<T>(List<T> list, int from, int to)
    {
        var count = list.Count - from;
        if (count <= 0 || from == to) return Math.Max(count, 0);
        var tail = list.GetRange(from, count);
        list.RemoveRange(from, count);
        list.InsertRange(to, tail);
        return count;
    }

    /// <summary>
    /// Moves what was registered in the document's order since <paramref name="since"/> back to
    /// <paramref name="place"/>, and answers how much of each moved (<see cref="InputSink.ReturnToDocument"/>). The surfaces
    /// that wait for the overlay pass are kept in that order too, each with its place: one registered among what moves goes
    /// back with it, and one that stands after <paramref name="place"/> moves by what was put before it. After it is asked of
    /// each list alone: a table orders its stops as its cells are read and leaves the shortcuts and the live regions as they
    /// were painted, so a surface can stand after a place in one and before it in another.
    /// </summary>
    internal InputSink.DocumentPlace ReturnToDocument(InputSink.DocumentPlace place, InputSink.DocumentPlace since)
    {
        var offers = OffersOrEmpty;
        var stops = MoveTail(Stops, since.Stops, place.Stops);
        if (stops > 0 && since.Stops != place.Stops && _transformed is { Count: > 0 })
            MoveStopNotes(since.Stops, place.Stops, stops);
        var moved = new InputSink.DocumentPlace(stops,
            MoveTail(Shortcuts, since.Shortcuts, place.Shortcuts),
            LivesOrEmpty.Count > since.Lives ? MoveTail(Lives, since.Lives, place.Lives) : 0,
            Math.Max(0, offers.Count - since.Offers));
        if (offers.Count == 0) return moved;
        for (var i = 0; i < offers.Count; i++)
            offers[i].Document += i >= since.Offers ? place - since : moved.After(place, offers[i].Document, i);
        MoveTail(Offers, since.Offers, place.Offers);
        return moved;
    }

    /// <summary>The stops from <paramref name="from"/> on went back to <paramref name="to"/>, <paramref name="count"/> of
    /// them, and the notes that say where a transform drew one go with it.</summary>
    private void MoveStopNotes(int from, int to, int count) =>
        RenumberStops(index => index >= from ? index - from + to : index >= to ? index + count : index);

    /// <summary>Points every note of a stop a transform drew at where <paramref name="placedAt"/> says the stop stands
    /// now.</summary>
    internal void RenumberStops(Func<int, int> placedAt)
    {
        if (_transformed is not { } notes) return;
        for (var i = 0; i < notes.Count; i++)
            if (ReferenceEquals(notes[i].Regions, Stops))
                notes[i] = notes[i] with { Index = placedAt(notes[i].Index) };
    }

    public List<HitRegion> Hits { get; }
    public List<HoverRegion> Hovers { get; }
    public List<ScrollRegion> Scrolls { get; }
    public List<DragRegion> Drags { get; }
    public List<LinkRegion> Links { get; }
    public List<ShortcutBinding> Shortcuts { get; }
    public List<TextRegion> Texts { get; }
    public List<FocusStop> Stops { get; }
    public List<CodeRegion> Codes { get; }
    public List<SheetRegion> Sheets { get; }
    public List<TableRegion> Tables { get; }
    public List<CursorRegion> Cursors { get; }
    public List<CanvasRegion> Canvases { get; }

    /// <summary>
    /// The live regions this frame holds — LAZY, alone among the thirteen, and measured rather than
    /// assumed. Created eagerly beside the others it cost two bytes a frame, and
    /// <c>SteadyMotion_WithRecycledFrames_AllocatesFarLess</c> refused the frame at 75,778 against
    /// its 75,776 ceiling. That ceiling may only ever come down, and an accessibility feature that
    /// almost no frame uses is the last thing that should raise it: a page with no live region now
    /// allocates nothing for one, which is what <see cref="LivesOrEmpty"/> reads back.
    /// </summary>
    public List<LiveRegionMark> Lives => _lives ??= [];

    /// <summary>What the frame reads back, without creating the list to find out it is empty.</summary>
    public IReadOnlyList<LiveRegionMark> LivesOrEmpty =>
        (IReadOnlyList<LiveRegionMark>?)_lives ?? Array.Empty<LiveRegionMark>();

    private List<LiveRegionMark>? _lives;

    /// <summary>The surfaces that offer or explain something, in the document's order, each with the place what it shows
    /// returns to once the overlay pass drew it (#1024). LAZY like the live regions: a frame with none allocates nothing for
    /// it.</summary>
    public List<OfferPlace> Offers => _offers ??= [];

    /// <summary>What the walk reads back, without creating the list to find out it is empty.</summary>
    public IReadOnlyList<OfferPlace> OffersOrEmpty =>
        (IReadOnlyList<OfferPlace>?)_offers ?? Array.Empty<OfferPlace>();

    private List<OfferPlace>? _offers;

    /// <summary>
    /// What a person may ask the menu of (#1531), in tree order, an outer target before what it holds. LAZY like
    /// the live regions, and for the same ceiling: a frame with no target allocates nothing for it.
    /// </summary>
    public List<ContextRegion> Contexts => _contexts ??= [];

    /// <summary>What the frame reads back, without creating the list to find out it is empty.</summary>
    public IReadOnlyList<ContextRegion> ContextsOrEmpty =>
        (IReadOnlyList<ContextRegion>?)_contexts ?? Array.Empty<ContextRegion>();

    private List<ContextRegion>? _contexts;

    /// <summary>Where files may be dropped (#1216), in tree order, an outer target before what it holds. LAZY like the
    /// context regions: a frame with no target allocates nothing for it.</summary>
    public List<DropRegion> Drops => _drops ??= [];

    /// <summary>What the frame reads back, without creating the list to find out it is empty.</summary>
    public IReadOnlyList<DropRegion> DropsOrEmpty =>
        (IReadOnlyList<DropRegion>?)_drops ?? Array.Empty<DropRegion>();

    private List<DropRegion>? _drops;

    /// <summary>
    /// What takes text inside a composite, which is one Tab stop for all it holds (#1900): no stop of the frame, and a
    /// place the keyboard goes to by a press, by a request or as it appears. LAZY like the context regions: a frame with
    /// none allocates nothing for it.
    /// </summary>
    public List<ApartStop> Apart => _apart ??= [];

    /// <summary>What the frame reads back, without creating the list to find out it is empty.</summary>
    public IReadOnlyList<ApartStop> ApartOrEmpty =>
        (IReadOnlyList<ApartStop>?)_apart ?? Array.Empty<ApartStop>();

    private List<ApartStop>? _apart;

    /// <summary>How many controls nobody can use now the frame has drawn so far: a <see cref="Focus"/> whose child drew one
    /// holds a control, and is no stop in its place (#1900).</summary>
    public int DisabledControls { get; set; }

    /// <summary>The ids of the fields the frame draws that take no input now: no stop, and still on the screen, which is what
    /// the platform's autofill asks before it takes a form for gone (#1762). LAZY like the context regions.</summary>
    public List<int> DisabledFields => _disabledFields ??= [];

    /// <summary>What the frame reads back, without creating the list to find out it is empty.</summary>
    public IReadOnlyList<int> DisabledFieldsOrEmpty => (IReadOnlyList<int>?)_disabledFields ?? Array.Empty<int>();

    private List<int>? _disabledFields;

    /// <summary>What hears that the keyboard came to a code surface or a sheet of the frame, or left it, handed the
    /// surface's <c>OnChanged</c>: the host, which asks for the frame that shows it. Null where no host is. Kept once a
    /// frame, for all of its layers.</summary>
    public Action<Action?>? SurfaceChanged { get; set; }

    /// <summary>
    /// The nodes the listeners' hit test reads (#1562), and a press looks for its control in (#2602), from the first
    /// listener or control the walk meets. LAZY like the context regions, and more: a frame with neither never starts
    /// it.
    /// </summary>
    public PointerTargets? Pointer => _pointerStarted ? _pointer : null;

    /// <summary>Starts collecting the frame's pointer targets, at its first listener or control.</summary>
    public PointerTargets StartPointer()
    {
        _pointerStarted = true;
        return _pointer ??= new PointerTargets();
    }

    /// <summary>The collector, kept across a reuse; and whether THIS frame has met its first listener or control. A
    /// reused collector is no started one: the walk records from there, never from a frame's root (#2008).</summary>
    private PointerTargets? _pointer;
    private bool _pointerStarted;

    /// <summary>What the frame reads back, without creating the collector to find out it is empty.</summary>
    public IReadOnlyList<PointerTarget> PointerOrEmpty =>
        Pointer?.Entries ?? Array.Empty<PointerTarget>();

    /// <summary>
    /// The sortable lists and their items (#1537), in tree order, a list before what it holds. LAZY like
    /// the live regions, and for the same ceiling: a frame with nothing to sort allocates nothing for it.
    /// </summary>
    public List<SortRegion> Sorts => _sorts ??= [];

    /// <summary>What the frame reads back, without creating the list to find out it is empty.</summary>
    public IReadOnlyList<SortRegion> SortsOrEmpty =>
        (IReadOnlyList<SortRegion>?)_sorts ?? Array.Empty<SortRegion>();

    private List<SortRegion>? _sorts;

    /// <summary>
    /// The scroll views with somewhere to move that the clips leave nothing of: no pointer reaches one, and a stop inside
    /// one is still walked to, which scrolls it and then what holds it (#2400). LAZY like the live regions: a frame with
    /// every scroll view on screen allocates nothing for it.
    /// </summary>
    public List<ScrollRegion> ScrollsOffScreen => _scrollsOffScreen ??= [];

    /// <summary>What the frame reads back, without creating the list to find out it is empty.</summary>
    public IReadOnlyList<ScrollRegion> ScrollsOffScreenOrEmpty =>
        (IReadOnlyList<ScrollRegion>?)_scrollsOffScreen ?? Array.Empty<ScrollRegion>();

    private List<ScrollRegion>? _scrollsOffScreen;

    /// <summary>The nodes that carry a <see cref="GlobalKey"/> (#676). LAZY like the live regions, and for the same
    /// ceiling: a frame whose components keep no key allocates nothing for it.</summary>
    public List<KeyedNode> Keyed => _keyed ??= [];

    /// <summary>What the frame reads back, without creating the list to find out it is empty.</summary>
    public IReadOnlyList<KeyedNode> KeyedOrEmpty => (IReadOnlyList<KeyedNode>?)_keyed ?? Array.Empty<KeyedNode>();

    private List<KeyedNode>? _keyed;

    /// <summary>
    /// The regions registered under a transform, each with what turns a point back into its own
    /// space (#513). LAZY like the live regions, and for the same ceiling: a frame where nothing
    /// interactive is transformed, which is nearly every frame, allocates nothing for it.
    /// </summary>
    public List<TransformedRegion> Transformed => _transformed ??= [];

    /// <summary>What the frame reads back, without creating the list to find out it is empty.</summary>
    public IReadOnlyList<TransformedRegion> TransformedOrEmpty =>
        (IReadOnlyList<TransformedRegion>?)_transformed ?? Array.Empty<TransformedRegion>();

    private List<TransformedRegion>? _transformed;

    /// <summary>
    /// The chains of focus nodes the frame's stops stand under (#1897), each kept once and shared by every stop
    /// under the same nodes: the stops and the queued layers name theirs by its place here, from one, and zero is no
    /// chain. LAZY like the panels, and for the same ceiling: a frame with no <c>Focus</c> allocates nothing for it.
    /// </summary>
    public int Keep(IReadOnlyList<FocusAttachment> chain)
    {
        (_chains ??= new List<IReadOnlyList<FocusAttachment>>(_chainsLike)).Add(chain);
        return _chains.Count;
    }

    /// <summary>The chain at <paramref name="at"/>, or null for zero.</summary>
    public IReadOnlyList<FocusAttachment>? ChainAt(int at) => at == 0 ? null : _chains![at - 1];

    /// <summary>What the frame reads back, without creating the table to find out it is empty.</summary>
    public IReadOnlyList<IReadOnlyList<FocusAttachment>> ChainsOrEmpty =>
        (IReadOnlyList<IReadOnlyList<FocusAttachment>>?)_chains ?? Array.Empty<IReadOnlyList<FocusAttachment>>();

    private List<IReadOnlyList<FocusAttachment>>? _chains;

    /// <summary>How many chains the frame before this one kept, which this frame's table is sized to.</summary>
    private readonly int _chainsLike;

    /// <summary>
    /// The panels the overlay pass drew in the frame, as the hit regions see them. LAZY like the transformed regions:
    /// most frames show none.
    /// </summary>
    public List<PanelLayer> Panels => _panels ??= [];

    /// <summary>What the frame reads back, without creating the list to find out it is empty.</summary>
    public IReadOnlyList<PanelLayer> PanelsOrEmpty =>
        (IReadOnlyList<PanelLayer>?)_panels ?? Array.Empty<PanelLayer>();

    private List<PanelLayer>? _panels;
}
