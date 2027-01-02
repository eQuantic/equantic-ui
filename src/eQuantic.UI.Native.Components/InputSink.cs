using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Where a frame's POINTER-REACHABLE regions are collected, and the clip they are collected under.
/// <para>
/// The clip is the point. A ScrollView (or a clipping Box) confines its subtree's PIXELS to a
/// viewport; the regions a finger is routed to have to obey the same rectangle, or a control that
/// scrolled out of sight keeps taking taps meant for whatever is drawn there now. That is not a
/// subtle failure: with a toolbar above a list, the toolbar stops responding the moment the list
/// scrolls, and the tap lands on a button nobody can see.
/// </para>
/// <para>
/// Carrying the clip HERE rather than beside the lists is what makes it structural — a region can
/// only be added through this sink, and this sink cannot add one it would not show. <see cref="Under(Rect)"/>
/// returns the sink for a nested clip; the lists are shared (<see cref="FrameRegions"/>), only the
/// rectangle narrows. A VALUE for that reason: narrowing happens at every clipping Box and every
/// composite control, so the scoping has to be free.
/// </para>
/// </summary>
internal readonly struct InputSink(FrameRegions regions, Rect? clip = null, bool suppressFocusStops = false,
    Matrix2D? transform = null, int focus = 0)
{
    /// <summary>The visible rectangle, or null at the top level where nothing is clipped.</summary>
    public Rect? Clip { get; } = clip;

    /// <summary>Where the subtree's layout is drawn: the transforms of the boxes around it, composed,
    /// or null where none is.</summary>
    public Matrix2D? Transform { get; } = transform;

    /// <summary>Where, in the frame's table of chains, the <see cref="Focus"/> and <see cref="FocusScope"/> nodes the
    /// subtree stands under are, outermost first (#1897): what every stop registered through this sink records. One
    /// list shared by every stop under the same nodes, kept once in <see cref="FrameRegions"/>; zero where none is, as
    /// at the top level. An index and not the list, so a stop and a queued layer carry no more than they did: the
    /// frame's allocation is pinned byte by byte (<c>PerfHarnessTests</c>).</summary>
    public int FocusChain { get; } = focus;

    /// <summary>How many hit regions the frame holds so far: where the next one will stand.</summary>
    public int HitCount => regions.Hits.Count;

    /// <summary>How many regions of each kind the frame holds so far: where the next of each will stand.</summary>
    public RegionMark Mark => new(regions.Cursors.Count, regions.Texts.Count, regions.Links.Count, regions.Codes.Count,
        regions.Sheets.Count, regions.Hovers.Count, regions.Scrolls.Count, regions.Drags.Count, regions.Canvases.Count,
        regions.Tables.Count, regions.ContextsOrEmpty.Count, regions.DropsOrEmpty.Count, regions.Pointer.Entries.Count,
        regions.SortsOrEmpty.Count);

    /// <summary>Where the next region a press may land on is drawn among all of them, whatever its kind: the lists are
    /// kept by kind, and which of two under one point is in front is in none of them (#2747).</summary>
    private int NextOrder => regions.Hits.Count + regions.Texts.Count + regions.Links.Count + regions.Codes.Count + regions.Sheets.Count;

    /// <summary>
    /// Where the regions that follow the DOCUMENT rather than the paint stand so far: the focus stops, which Tab walks
    /// in order, the shortcuts, of which the last declared answers a chord, and the live regions, said in their order
    /// when they change together. Painting a subtree later than its place (a pinned header, over the rows after it)
    /// must not move it in any of them.
    /// </summary>
    public DocumentPlace PlaceInDocument =>
        new(regions.Stops.Count, regions.Shortcuts.Count, regions.LivesOrEmpty.Count, regions.OffersOrEmpty.Count);

    /// <summary>Moves the focus stops, shortcuts and live regions registered since <paramref name="since"/> back to
    /// <paramref name="place"/>, where the subtree that registered them stands in the document, and answers how many
    /// of each moved.</summary>
    public DocumentPlace ReturnToDocument(DocumentPlace place, DocumentPlace since) =>
        regions.ReturnToDocument(place, since);

    /// <summary>Keeps where the surface being drawn stands in the document, for what it offers and explains, which the
    /// overlay pass draws: the place is kept true as what is painted later than it returns to places before it.</summary>
    public OfferPlace KeepOfferPlace()
    {
        var kept = new OfferPlace { Document = PlaceInDocument };
        regions.Offers.Add(kept);
        return kept;
    }

    /// <summary>Returns what was registered since <paramref name="since"/> to the place <paramref name="kept"/> holds, right
    /// after the surface that kept it.</summary>
    public void ReturnTo(OfferPlace kept, DocumentPlace since) =>
        ReturnToDocument(kept.Document with { Offers = regions.Offers.IndexOf(kept) + 1 }, since);

    /// <summary>A place among the focus stops, the shortcuts, the live regions and the surfaces that wait for the overlay
    /// pass to draw what they offer, or a count of each.</summary>
    public readonly record struct DocumentPlace(int Stops, int Shortcuts, int Lives, int Offers)
    {
        public static DocumentPlace operator +(DocumentPlace a, DocumentPlace b) =>
            new(a.Stops + b.Stops, a.Shortcuts + b.Shortcuts, a.Lives + b.Lives, a.Offers + b.Offers);

        public static DocumentPlace operator -(DocumentPlace a, DocumentPlace b) =>
            new(a.Stops - b.Stops, a.Shortcuts - b.Shortcuts, a.Lives - b.Lives, a.Offers - b.Offers);

        /// <summary>What of this count, put back at <paramref name="place"/>, stands before the <paramref name="index"/>th
        /// surface that waits, at <paramref name="surface"/>: each list alone, and by the surfaces' own order where the two
        /// stand at one place of it.</summary>
        public DocumentPlace After(DocumentPlace place, DocumentPlace surface, int index)
        {
            var later = index >= place.Offers;
            return new(Before(place.Stops, surface.Stops, later) ? Stops : 0,
                Before(place.Shortcuts, surface.Shortcuts, later) ? Shortcuts : 0,
                Before(place.Lives, surface.Lives, later) ? Lives : 0,
                later ? Offers : 0);
        }

        private static bool Before(int place, int surface, bool later) => surface > place || (surface == place && later);
    }

    /// <summary>Records a panel the overlay pass drew (<see cref="PanelLayer"/>), given by the box it was laid out in: it
    /// is kept where it is drawn, with what takes a point back into its own space where a transform draws it.</summary>
    public void Add(PanelLayer panel) => regions.Panels.Add(panel with
    {
        Bounds = Place(panel.Bounds),
        Inverse = Transform?.Invert(),
        Local = panel.Bounds,
    });

    /// <summary>The same sink, narrowed to a nested clip. Clips INTERSECT: a scroll view inside a
    /// scroll view shows only what both agree on, and so does its input.</summary>
    public InputSink Under(Rect rect)
    {
        var placed = Place(rect);
        return new(regions, Clip is { } outer ? Intersect(outer, placed) : placed, suppressFocusStops, Transform, FocusChain);
    }

    /// <summary>
    /// The same sink, for a subtree drawn under <paramref name="matrix"/>: a box's transform, applied
    /// inside the ones around it. A region registers where it is DRAWN, as CSS hit-tests a transformed
    /// element and Flutter's <c>Transform</c> does: laid out at its rect and drawn 20 lower, a box took
    /// the presses and the hover over the strip it had left and none over itself (#513).
    /// </summary>
    public InputSink Under(Matrix2D matrix) =>
        new(regions, Clip, suppressFocusStops, Transform is { } outer ? matrix * outer : matrix, FocusChain);

    /// <summary>The same sink with no clip, for what is drawn over the page from where the subtree stands: what a surface
    /// offers and explains takes its presses past every edge that clips the surface (#1024).</summary>
    public InputSink Unclipped() => new(regions, null, suppressFocusStops, Transform, FocusChain);

    /// <summary>The same sink at the window, with no clip and no transform: fixed chrome takes its presses where it
    /// is drawn, past the edges of the scrollers it is written in, whose containing block is the window (#2161). It stands
    /// under the focus nodes it is written under, as its stops keep their place in the document.</summary>
    public InputSink AtTheWindow() => new(regions, null, suppressFocusStops, null, FocusChain);

    /// <summary>
    /// The same sink, with Tab stops suppressed — a control that is ONE stop for what it holds
    /// descends with this, so the controls inside it stay pointer-only.
    /// </summary>
    public InputSink WithoutFocusStops() => new(regions, Clip, suppressFocusStops: true, Transform, FocusChain);

    /// <summary>
    /// The same sink, for a subtree that stands under <paramref name="attachment"/>'s node as well (#1897): a
    /// <see cref="Focus"/> or a <see cref="FocusScope"/>. The chain it makes is one list, shared by every stop the
    /// subtree registers, which is why a steady frame allocates one per node and none per stop.
    /// </summary>
    public InputSink UnderFocus(FocusAttachment attachment)
    {
        var outer = regions.ChainAt(FocusChain);
        var chain = new List<FocusAttachment>((outer?.Count ?? 0) + 1);
        if (outer is not null) chain.AddRange(outer);
        chain.Add(attachment);
        return new(regions, Clip, suppressFocusStops, Transform, regions.Keep(chain));
    }

    /// <summary>The nodes <see cref="FocusChain"/> names, outermost first, or null for none.</summary>
    public IReadOnlyList<FocusAttachment>? FocusNodes => regions.ChainAt(FocusChain);

    /// <summary>The same sink, for a subtree that stands under exactly the nodes of <paramref name="chain"/>, which is a
    /// list of its own: a layer's, which its position keeps (<see cref="FocusNodeState.LayerWithin"/>).</summary>
    public InputSink WithFocusNodes(IReadOnlyList<FocusAttachment> chain) =>
        new(regions, Clip, suppressFocusStops, Transform, regions.Keep(chain));

    /// <summary>The same sink, for a layer queued where <paramref name="chain"/> stood: a layer lays out against the
    /// viewport and paints above the page, and stands in the focus tree where its node did (#1897).</summary>
    public InputSink WithFocus(int chain) => new(regions, Clip, suppressFocusStops, Transform, chain);

    /// <summary>The frame's pointer targets (#1562, #2923).</summary>
    public PointerTargets Targets => regions.Pointer;

    /// <summary>Where <paramref name="rect"/>, laid out in this subtree, is drawn on screen, whole, and the part
    /// of it the clips leave (empty when they leave nothing).</summary>
    public (Rect Bounds, Rect Visible) Locate(Rect rect)
    {
        var placed = Place(rect);
        var visible = !Visible(placed) ? placed with { Width = 0, Height = 0 }
            : Clip is { } clip ? Intersect(clip, placed) : placed;
        return (placed, visible);
    }

    /// <summary>The box around <paramref name="rect"/>, on screen, in the space this subtree is laid out in, or null where
    /// a transform collapses the subtree and no point of the screen has a place in it.</summary>
    public Rect? ToLayout(Rect rect) =>
        Transform is not { } m ? rect : m.Invert() is { } back ? back.TransformBounds(rect) : null;

    /// <summary>The box <paramref name="rect"/>, laid out in this subtree, is drawn in on screen: the
    /// box around its four corners under the transform, which is the rect itself where none is. A
    /// transform that collapses the subtree onto a line or a point draws nothing, since the renderer
    /// skips a shape it cannot invert, so the box keeps its corner and loses its area: squashed flat and
    /// turned, a 40dp square stood in a 28dp box no pixel of it was drawn in, and took the presses
    /// there.</summary>
    private Rect Place(Rect rect)
    {
        if (Transform is not { } m) return rect;
        var box = m.TransformBounds(rect);
        return m.Invert() is null ? box with { Width = 0, Height = 0 } : box;
    }

    /// <summary>
    /// Records what turns a point on screen back into the space of the region about to be the
    /// <paramref name="index"/>th of <paramref name="list"/>, when a transform drew it: the box it is
    /// drawn in is exact for a translation and a scale, and a tilted region is tested against its
    /// own shape through this.
    /// </summary>
    private void Note(object list, int index, Rect local, Rect localDrawn)
    {
        if (Transform is not { } m || m.Invert() is not { } inverse) return;
        regions.Transformed.Add(new TransformedRegion(list, index, inverse, local, localDrawn));
    }

    /// <summary>The node drawn next enters the frame's pointer targets where it is drawn, its box
    /// <paramref name="local"/> in the space this subtree is laid out in, and what turns a point on screen back into that
    /// space is recorded with it, as each region records its own.</summary>
    public void EnterTarget(Rect local, VisualNode source, Element? element, int commands)
    {
        var (bounds, visible) = Locate(local);
        Note(Targets.Entries, Targets.Entries.Count, local, local);
        Targets.Enter(bounds, visible, source, element, commands);
    }

    /// <summary>The innermost node open answers through this sink, which a transform of its own content moved: its target
    /// goes where its region goes (<see cref="PointerTargets.Move"/>).</summary>
    public void MoveTarget(Rect local)
    {
        var (bounds, visible) = Locate(local);
        Note(Targets.Entries, Targets.Innermost, local, local);
        Targets.Move(bounds, visible);
    }

    /// <summary>
    /// A stop that belongs to no region of its own: a COMPOSITE's (an Adjustable, a Navigable — one
    /// Tab stop with a keyboard of its own) or a LINK's. Every other stop is registered by the
    /// region that implies it, one for one; these two are where the counts differ — a link is
    /// reached per RECTANGLE by the pointer (both lines of a wrapped one) and once by the keyboard,
    /// and a composite replaces the stops inside it rather than adding to them.
    /// <para>
    /// SUPPRESSED like every other, and a composite's is no exception — which it used to be, on the
    /// reasoning that a replacement cannot be suppressed. That is true of a composite's OWN
    /// suppression and of nothing else: it registers here through the sink it was handed and only
    /// then descends with <see cref="WithoutFocusStops"/>, so the bypass never bought the case it
    /// was written for. What it bought was the defect this PR removed twice already, once more:
    /// an Adjustable inside a Pressable announced <c>Button@r/0</c> and stopped at <c>r/0</c> AND
    /// <c>r/0/0</c> — a Tab stop no reader names, because the Pressable consumed the subtree in
    /// the semantics walk.
    /// </para>
    /// </summary>
    public void Add(FocusStop stop)
    {
        if (suppressFocusStops) return;
        Note(regions.Stops, regions.Stops.Count, stop.Bounds, stop.Bounds);
        regions.Stops.Add(stop with { Bounds = Place(stop.Bounds), FocusChain = FocusChain });
    }

    public void Add(HitRegion region)
    {
        regions.Pointer.Answers();
        // A control with nothing to DO is not somewhere Tab should ever land — disabled, or a
        // handler-less pressable that only exists as another control's visual — and neither is one
        // that may not take the keyboard (Pressable.CanRequestFocus). A pressable that lent itself to
        // the control it holds is that control, and does what the control does (#2494): one with no
        // press of its own, around a button that has one, is the button's stop, and so is one that may
        // not take the keyboard itself (#2646); one around a control that may not is none. Scrolled out
        // of sight is NOT the same thing: see FocusStop.
        var placed = region with { Bounds = Place(region.Bounds), Drawn = Place(region.Drawn) };
        if (!suppressFocusStops && !region.Node.Disabled && region.IsStop
            && (region.Node.OnPressed is not null || region.Lent is { Runs: true }))
            AddStop(new FocusStop(region.Id, region.Element, region.Node, null, placed.Bounds), region.Bounds);
        if (!Visible(placed.Bounds)) return;
        Note(regions.Hits, regions.Hits.Count, region.Bounds, region.Drawn);
        regions.Hits.Add(Clipped(placed) with { Order = NextOrder });
    }

    public void Add(HoverRegion region)
    {
        var placed = region with { Bounds = Place(region.Bounds) };
        if (!Visible(placed.Bounds)) return;
        Note(regions.Hovers, regions.Hovers.Count, region.Bounds, region.Bounds);
        regions.Hovers.Add(placed);
    }

    public void Add(CursorRegion region)
    {
        var placed = region with { Bounds = Place(region.Bounds) };
        if (!Visible(placed.Bounds)) return;
        Note(regions.Cursors, regions.Cursors.Count, region.Bounds, region.Bounds);
        regions.Cursors.Add(placed);
    }

    public void Add(CanvasRegion region)
    {
        regions.Pointer.Answers();
        var placed = region with { Bounds = Place(region.Bounds) };
        if (!Visible(placed.Bounds)) return;
        Note(regions.Canvases, regions.Canvases.Count, region.Bounds, region.Bounds);
        regions.Canvases.Add(placed);
    }

    public void Add(ScrollRegion region)
    {
        regions.Pointer.Answers();
        var placed = region with { Bounds = Place(region.Bounds) };
        var visible = Visible(placed.Bounds);
        if (!visible && region.MaxOffset <= 0) return;
        var scrolls = visible ? regions.Scrolls : regions.ScrollsOffScreen;
        Note(scrolls, scrolls.Count, region.Bounds, region.Bounds);
        scrolls.Add(placed);
    }

    /// <summary>A node a component may ask to have brought into view (#676), registered wherever it is: the ones no part
    /// of is on screen are the ones worth asking for.</summary>
    public void Add(KeyedNode node)
    {
        Note(regions.Keyed, regions.Keyed.Count, node.Bounds, node.Bounds);
        regions.Keyed.Add(node with { Bounds = Place(node.Bounds) });
    }

    /// <summary>
    /// What a person may ask the menu of, registered WHEREVER it is: the keyboard finds it by the focus inside it,
    /// and only the part on screen takes a pointer's request.
    /// </summary>
    public void Add(ContextRegion region)
    {
        var placed = Place(region.Bounds);
        Note(regions.Contexts, regions.Contexts.Count, region.Bounds, region.Bounds);
        regions.Contexts.Add(region with
        {
            Bounds = placed,
            Visible = !Visible(placed) ? placed with { Width = 0, Height = 0 }
                : Clip is { } clip ? Intersect(clip, placed) : placed,
        });
    }

    /// <summary>Where files may be dropped (#1216), registered wherever it is: only the part on screen takes a drop.</summary>
    public void Add(DropRegion region)
    {
        var placed = Place(region.Bounds);
        Note(regions.Drops, regions.Drops.Count, region.Bounds, region.Bounds);
        regions.Drops.Add(region with
        {
            Bounds = placed,
            Visible = !Visible(placed) ? placed with { Width = 0, Height = 0 }
                : Clip is { } clip ? Intersect(clip, placed) : placed,
        });
    }

    /// <summary>
    /// A sortable list or item, registered WHEREVER it is (see <see cref="SortRegion"/>): placing an item
    /// counts the ones scrolled out of sight, and only the part on screen takes a press.
    /// </summary>
    public void Add(SortRegion region)
    {
        var placed = Place(region.Bounds);
        Note(regions.Sorts, regions.Sorts.Count, region.Bounds, region.Bounds);
        regions.Sorts.Add(region with
        {
            Bounds = placed,
            Visible = !Visible(placed) ? placed with { Width = 0, Height = 0 }
                : Clip is { } clip ? Intersect(clip, placed) : placed,
        });
    }

    public void Add(DragRegion region)
    {
        regions.Pointer.Answers();
        var placed = region with { Bounds = Place(region.Bounds) };
        if (!Visible(placed.Bounds)) return;
        Note(regions.Drags, regions.Drags.Count, region.Bounds, region.Bounds);
        regions.Drags.Add(placed);
    }

    /// <summary>
    /// A link is registered WHEREVER it is, clipped to what shows — the one region that is not
    /// dropped when it scrolls out of sight.
    /// <para>
    /// Following a link is not a pointer act. The keyboard and a reader's activate both find it by
    /// ID (<c>PhotonHost.Activate</c>), and a focus stop deliberately survives being scrolled
    /// away — so a region dropped off-screen made activate return TRUE and navigate nowhere:
    /// 20 stops, 5 regions, and the reader's activate on the twentieth silently did nothing.
    /// </para>
    /// <para>
    /// The RECTANGLE still obeys the clip, which is what keeps the pointer honest: a link entirely
    /// outside intersects to zero area, and <c>Rect.Contains</c> is false for every point of a rect
    /// whose left edge is its right one. That is the same trade <see cref="Clipped(HitRegion)"/>
    /// makes for a half-scrolled row, taken one step further because the identity has to outlive
    /// the visibility.
    /// </para>
    /// </summary>
    public void Add(LinkRegion region)
    {
        regions.Pointer.Answers();
        Note(regions.Links, regions.Links.Count, region.Bounds, region.Bounds);
        regions.Links.Add(Clipped(region with { Bounds = Place(region.Bounds) }) with { Order = NextOrder });
    }

    public void Add(TextRegion region)
    {
        regions.Pointer.Answers();
        var placed = region with { Bounds = Place(region.Bounds) };
        if (!region.Entry.Disabled)
            AddTextStop(new FocusStop(region.Element.Id, region.Element, null, region.Entry, placed.Bounds), region.Bounds);
        if (!Visible(placed.Bounds)) return;
        Note(regions.Texts, regions.Texts.Count, region.Bounds, region.Bounds);
        regions.Texts.Add(Clipped(placed) with { Order = NextOrder });
    }

    public void Add(CodeRegion region)
    {
        regions.Pointer.Answers();
        var placed = region with { Bounds = Place(region.Bounds) };
        AddTextStop(new FocusStop(region.Element.Id, region.Element, null, null, placed.Bounds, null, region.Surface), region.Bounds);
        if (!Visible(placed.Bounds)) return;
        Note(regions.Codes, regions.Codes.Count, region.Bounds, region.Bounds);
        regions.Codes.Add(Clipped(placed) with { Order = NextOrder });
    }

    /// <summary>How many stops this frame holds so far: where the stops of what is emitted next begin.</summary>
    public int StopCount => regions.Stops.Count;

    /// <summary>How many controls nobody can use now the frame has drawn so far, which take no input and are no stop.</summary>
    public int DisabledCount => regions.DisabledControls;

    /// <summary>Counts a control nobody can use now, which registers nothing else.</summary>
    public void AddDisabled() => regions.DisabledControls++;

    /// <summary>What hears that the keyboard came to a code surface or a sheet, or left it. Null where no host is.</summary>
    public Action<Action?>? SurfaceChanged => regions.SurfaceChanged;

    /// <summary>Whether a stop registered from <paramref name="from"/> on stands under <paramref name="scope"/>.</summary>
    public bool HoldsStop(Element scope, int from)
    {
        for (var i = from; i < regions.Stops.Count; i++)
            for (var at = regions.Stops[i].Element; at is not null; at = at.Parent)
                if (ReferenceEquals(at, scope)) return true;
        return false;
    }

    /// <summary>
    /// Orders the stops registered from <paramref name="from"/> on by <paramref name="key"/>, stably,
    /// each carrying its transform note with it: a table paints its bands in one order and is read in
    /// another, its cells' row by row and, inside a cell, in the cell's own order. A surface that waits for the overlay pass
    /// goes with the stop it stands right after, its own.
    /// </summary>
    public void OrderStopsFrom(int from, Func<FocusStop, (int Row, int Column)> key)
    {
        var stops = regions.Stops;
        var count = stops.Count - from;
        if (count < 2) return;
        var order = Enumerable.Range(from, count).OrderBy(i => key(stops[i])).ToArray();
        var moved = new FocusStop[count];
        var placedAt = new int[count];
        for (var k = 0; k < count; k++)
        {
            moved[k] = stops[order[k]];
            placedAt[order[k] - from] = from + k;
        }
        for (var k = 0; k < count; k++) stops[from + k] = moved[k];
        foreach (var offer in regions.OffersOrEmpty)
            if (offer.Document.Stops > from)
                offer.Document = offer.Document with { Stops = placedAt[offer.Document.Stops - 1 - from] + 1 };
        regions.RenumberStops(index => index < from ? index : placedAt[index - from]);
    }

    /// <summary>A stop a region implies, already placed, noted with the box it was laid out in: a
    /// reveal carries that box into its scroll view's space by its own corners, and the box around
    /// them on screen, taken back under a turn, grew enough to scroll the wrong way.</summary>
    private void AddStop(FocusStop stop, Rect local)
    {
        Note(regions.Stops, regions.Stops.Count, local, local);
        regions.Stops.Add(stop with { FocusChain = FocusChain });
    }

    /// <summary>A stop that takes text, which a composite around it does not make one stop with itself: suppressed as a stop,
    /// it is kept apart (<see cref="ApartStop"/>), since the keyboard still goes to it by a press and by a request.</summary>
    private void AddTextStop(FocusStop stop, Rect local)
    {
        if (!suppressFocusStops)
        {
            AddStop(stop, local);
            return;
        }
        Note(regions.Apart, regions.Apart.Count, local, local);
        regions.Apart.Add(new ApartStop(stop with { FocusChain = FocusChain },
            regions.Stops.Count > 0 ? regions.Stops[^1].Id : 0));
    }

    /// <summary>A chord is not a place — being on screen is the whole subscription (spec S8), and a
    /// clip has nothing to say about it.</summary>
    public void Add(ShortcutBinding binding) => regions.Shortcuts.Add(binding);

    /// <summary>
    /// A live region is registered WHEREVER it is, like a link and for the same reason: being seen
    /// is not the test. A status line scrolled below the fold still changed, and a reader that only
    /// hears about what happens to be on screen is a reader that misses the upload finishing.
    /// Announcing is not a pointer act, so the clip has nothing to say about it.
    /// </summary>
    public void Add(LiveRegionMark mark) => regions.Lives.Add(mark);

    public void Add(SheetRegion region)
    {
        regions.Pointer.Answers();
        // The stop carries the SURFACE, like a text entry and a code surface carry theirs. It used
        // to carry nothing but a path, and every reader then had to work out what it was by
        // ELIMINATION — which is how a Navigable stop, added later and also carrying neither, fell
        // through a branch meant for editing surfaces and put a calendar into text mode.
        var placed = region with { Bounds = Place(region.Bounds) };
        AddTextStop(new FocusStop(region.Element.Id, region.Element, null, null, placed.Bounds, Sheet: region.Surface), region.Bounds);
        if (!Visible(placed.Bounds)) return;
        Note(regions.Sheets, regions.Sheets.Count, region.Bounds, region.Bounds);
        regions.Sheets.Add(Clipped(placed) with { Order = NextOrder });
    }

    /// <summary>A table viewport's window: the wheel, a finger's pan and a scrollbar press go to the
    /// scroll it carries. It is a stop of the Tab order itself, before its cells' (a scroller a keyboard
    /// cannot reach scrolls for nobody who only has a keyboard), and the keys it takes go to its scroll.</summary>
    public void Add(TableRegion region)
    {
        regions.Pointer.Answers();
        var placed = region with { Bounds = Place(region.Bounds) };
        if (!suppressFocusStops && region.Viewport.CanRequestFocus)
            AddStop(new FocusStop(region.Element.Id, region.Element, null, null, placed.Bounds, Table: region.Viewport),
                region.Bounds);
        Note(regions.Tables, regions.Tables.Count, region.Bounds, region.Bounds);
        regions.Tables.Add(Clip is { } clip ? placed with { Visible = Intersect(clip, placed.Bounds) } : placed);
    }

    /// <summary>Whether any of the region survives the clip. A region entirely outside it is drawn
    /// nowhere, so it is touched nowhere.</summary>
    private bool Visible(Rect bounds) =>
        Clip is not { } clip
        || (bounds.Right > clip.Left && bounds.Left < clip.Right
            && bounds.Bottom > clip.Top && bounds.Top < clip.Bottom);

    /// <summary>A region straddling the clip edge keeps only the part on screen — the half-scrolled
    /// row takes a tap on the half you can see, and none on the half you cannot.</summary>
    private HitRegion Clipped(HitRegion region) =>
        Clip is { } clip
            ? region with { Bounds = Intersect(clip, region.Bounds), Drawn = Intersect(clip, region.Drawn) }
            : region;

    /// <summary>
    /// A code surface keeps its whole bounds, which place its caret and turn a point into a position,
    /// and carries the part of them on screen, which is all a press can land on: unclipped, a long
    /// file's surface took the presses aimed at whatever stands below the editor that shows it.
    /// </summary>
    private CodeRegion Clipped(CodeRegion region) =>
        Clip is { } clip ? region with { Visible = Intersect(clip, region.Bounds) } : region;

    /// <summary>
    /// A field and a sheet keep their whole bounds, which place the caret and the cells, and carry
    /// the part on screen, which is all a press can land on: as a code surface did until #297, one
    /// that ran past its scroll view took the presses aimed at whatever stands outside it (#635).
    /// </summary>
    private TextRegion Clipped(TextRegion region) =>
        Clip is { } clip ? region with { Visible = Intersect(clip, region.Bounds) } : region;

    /// <inheritdoc cref="Clipped(TextRegion)"/>
    private SheetRegion Clipped(SheetRegion region) =>
        Clip is { } clip ? region with { Visible = Intersect(clip, region.Bounds) } : region;

    /// <inheritdoc cref="Clipped(HitRegion)"/>
    private LinkRegion Clipped(LinkRegion region) =>
        Clip is { } clip ? region with { Bounds = Intersect(clip, region.Bounds) } : region;

    private static Rect Intersect(Rect a, Rect b)
    {
        var left = Math.Max(a.Left, b.Left);
        var top = Math.Max(a.Top, b.Top);
        return new Rect(left, top,
            Math.Max(0, Math.Min(a.Right, b.Right) - left),
            Math.Max(0, Math.Min(a.Bottom, b.Bottom) - top));
    }
}
