using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What a screen reader says about each word of the vocabulary — the first of the six dispatches to
/// leave its switch and answer to the compiler instead.
///
/// <para>
/// The walk this replaces was a <c>switch</c> over <c>LayoutNode.Source</c> with no default arm, so a
/// node added to the vocabulary joined the silent fall-through and announced nothing. That is not a
/// hypothesis: <c>Image</c>, <c>Canvas</c>, <c>Vector</c>, <c>Drawing</c> and <c>CameraPreview</c> all
/// carried a <c>Label</c> the web had honoured for months and Photon read for none of them, and each
/// was found by hand. Here the same omission does not compile.
/// </para>
///
/// <para>
/// THE RESULT IS "KEEP WALKING". A node that announces CONSUMES its subtree — a control's inner text
/// IS its name, exactly as the web's <c>&lt;button&gt;text&lt;/button&gt;</c> reads as one element —
/// and everything else hands the question down to its children. The recursion stays in
/// <see cref="SemanticsTree"/>, which owns the frame; the visitor owns only what each word means.
/// </para>
///
/// <para>
/// A DECLINE IS A CONSTANT NAMED FOR ITS REASON. The exemption list of <c>VocabularyCoverageTests</c>
/// carried those reasons in a comment beside a string; they are here now, where the compiler sees the
/// node and a reviewer sees why. FOURTEEN nodes announce, twenty-seven decline, and the
/// twenty-seven are not one kind of silence: pure layout, a wrapper, ornament, an escape hatch that
/// cannot cross, the expansion seam, and two that are a real gap wearing an exemption.
/// <para>
/// "Announce" means CAN announce, which is why it is not the same as the arms whose body says
/// <c>Announce</c>: seven do so unconditionally, and seven more only when there is something to say
/// — the six <c>Graphic</c> arms when the graphic is labelled, and <see cref="Text"/> when it has
/// content. Counting only the unconditional seven is the mistake this paragraph was once rewritten
/// to make.
/// </para>
/// </para>
/// </summary>
internal sealed partial class SemanticsVisitor(List<SemanticNode> nodes,
    IReadOnlyDictionary<Element, LayoutNode>? panels = null, NamedByParts? named = null)
    : IVisualNodeVisitor<LayoutNode, bool>
{
    /// <summary>The words the frame's <see cref="LabelPart"/>s and <see cref="DescriptionPart"/>s name and describe each
    /// nameable by (#1916). Null for the walk over a live region's content alone (<see cref="SemanticsTree.CollectChildren"/>),
    /// which compares what the region says from one frame to the next and has no frame to settle.</summary>
    private readonly NamedByParts? _named = named;

    /// <summary>The name of <paramref name="nameable"/>: what its label parts say, over <paramref name="own"/>, and
    /// <paramref name="own"/> when they say nothing, the browser's order for <c>aria-labelledby</c> and
    /// <c>aria-label</c>.</summary>
    private string? NameOf(LayoutNode nameable, string? own)
    {
        if (_named?.LabelOf(nameable) is not { } said) return own;
        _namedByAPart[IdOf(nameable)] = nameable;
        return said;
    }

    /// <summary>The stops this walk announced under the name a part gave them, by the id each is announced with: a merge
    /// around them reads the part's words where they stand (<see cref="Visit(MergeSemantics, LayoutNode)"/>).</summary>
    private readonly Dictionary<int, LayoutNode> _namedByAPart = [];

    /// <summary>What <paramref name="stop"/>, which this walk announced inside a merge, adds to the merged name in its
    /// place: its name, unless a part gave it. Then the words are read where the part stands, so a control says only
    /// those of a part it holds, which are read nowhere else.</summary>
    private string? SaysInItsPlace(SemanticNode stop) =>
        !_namedByAPart.TryGetValue(stop.Id, out var nameable) ? stop.Label
        : IsControl(stop.Role) ? _named!.LabelOf(nameable, nameable, inside: true)
        : null;

    /// <summary>What the parts that stand outside <paramref name="merge"/> name <paramref name="stop"/> by, which nothing
    /// inside the merge says.</summary>
    private string? NamedFromOutside(LayoutNode merge, SemanticNode stop) =>
        _namedByAPart.TryGetValue(stop.Id, out var nameable) ? _named!.LabelOf(nameable, merge, inside: false) : null;


    /// <summary>What the description parts that reach <paramref name="nameable"/> say, after <paramref name="own"/>,
    /// the nameable's own description, as the web lists the parts after the ids the element already lists. Null when
    /// neither says anything, as <see cref="SemanticNode.Description"/> promises.</summary>
    private string? DescriptionOf(LayoutNode nameable, string? own = null) =>
        _named?.DescriptionOf(nameable) is { } parts ? own is { Length: > 0 } ? $"{own} {parts}" : parts
        : own is { Length: > 0 } ? own : null;
    /// <summary>The frame's semantic nodes, in reading order — fixed for the pass, so it lives here
    /// rather than travelling down with each visit.</summary>
    private readonly List<SemanticNode> _nodes = nodes;

    /// <summary>The look the boxes above the node being read state (<see cref="BoxStyle.Content"/>,
    /// #1577), the one the layout measured it in and the paint drew it in: set around a box's children
    /// (<c>Visit(Box)</c>) and around an overlay layer's root (<see cref="WalkUnder"/>).</summary>
    private ContentStyle? _content;

    /// <summary>The sortable list whose children are being read (#1596): set around a list's children
    /// (<c>Visit(Sortable)</c>), so an item reads its own list's words, and an item of a list nested in it reads the
    /// nested one's.</summary>
    private Sortable? _list;

    /// <summary>The drop zone whose children are being read, set around a zone's children (<c>Visit(DropZone)</c>), so
    /// a block reads the nearest zone's words, as the web's controller finds them.</summary>
    private DropZone? _zone;

    /// <summary>How to sort the sortable item being read, which every keyboard stop inside it is described with: its
    /// list's instructions, set around an enabled item's children (<c>Visit(SortableItem)</c>), and null elsewhere.</summary>
    private string? _sortInstructions;

    /// <summary>How to carry the zone's block being read, as <see cref="_sortInstructions"/> for a sortable item: set
    /// around an enabled block of an enabled zone (<c>Visit(DragItem)</c>). The two are apart because the web's two
    /// controllers describe a control apart, so a block inside a sortable item takes both, and each kind of item
    /// decides only its own.</summary>
    private string? _zoneInstructions;

    /// <summary>A keyboard stop as it is read here: described by the instructions of the items it stands in, when there
    /// are any (#1596), after the words that describe it already, as the web appends them to the focused control's
    /// <c>aria-describedby</c>. A field takes none, there as here, because Space types into it.</summary>
    private SemanticNode Stop(SemanticNode node)
    {
        var said = _sortInstructions is null ? _zoneInstructions
            : _zoneInstructions is null ? _sortInstructions : $"{_sortInstructions} {_zoneInstructions}";
        return said is null ? node
            : node with { Description = node.Description is { Length: > 0 } own ? $"{own} {said}" : said };
    }

    /// <summary>Walks an item's children with <paramref name="instructions"/> in <paramref name="channel"/>, its kind's,
    /// and consumes the item: the nearest item of a kind decides, so an item nested in another one says its own.</summary>
    private bool DescribedBy(ref string? channel, string? instructions, LayoutNode item)
    {
        var around = channel;
        channel = instructions is { Length: > 0 } ? instructions : null;
        try
        {
            foreach (var child in item) SemanticsTree.Walk(child, this);
        }
        finally
        {
            channel = around;
        }
        return Consumed;
    }

    /// <summary>A visitor over a subtree read on its own, a merge's or a table cell's, into <paramref name="into"/>, that
    /// stands where this one stands: the list, the zone and the instructions around it carry on, so a control a merge
    /// or a cell reads is described as it would be here (#1596).</summary>
    private SemanticsVisitor Within(List<SemanticNode> into, IReadOnlyDictionary<Element, LayoutNode>? panels = null,
        NamedByParts? named = null) =>
        new(into, panels, named)
        {
            _list = _list,
            _zone = _zone,
            _sortInstructions = _sortInstructions,
            _zoneInstructions = _zoneInstructions,
        };

    /// <summary>Walks a root laid out on its own, an overlay layer's, under <paramref name="around"/>,
    /// the look where the layer was queued.</summary>
    internal void WalkUnder(LayoutNode root, ContentStyle? around)
    {
        var outer = _content;
        _content = around;
        try
        {
            SemanticsTree.Walk(root, this);
        }
        finally
        {
            _content = outer;
        }
    }

    /// <summary>The layer each anchored node's panel was laid out in, by the anchored node's position: read
    /// in place, right after the anchor (#1868). Empty for a walk over one subtree.</summary>
    private readonly IReadOnlyDictionary<Element, LayoutNode> _panels =
        panels ?? new Dictionary<Element, LayoutNode>();

    /// <summary>The layers this walk read in place, which the frame's walk does not read again after the
    /// page.</summary>
    private readonly HashSet<LayoutNode> _readInPlace = [];

    /// <summary>Whether this walk read <paramref name="layer"/> in place, after its anchor.</summary>
    internal bool ReadInPlace(LayoutNode layer) => _readInPlace.Contains(layer);

    /// <summary>The id a bridge names a node by: its position's. Every node the build made has one,
    /// and a node a reader can land on that has none is the engine gone wrong, refused here as the
    /// paint walk refuses it, rather than named 0 beside another such node.</summary>
    private static int IdOf(LayoutNode node) => node.Element?.Id
        ?? throw new InvalidOperationException(
            $"A {node.Source.GetType().Name} was read out with no position to name it by.");

    // ---- the two answers ---------------------------------------------------------------------

    /// <summary>Keep walking: this node said nothing of its own, and its children speak for
    /// themselves.</summary>
    private const bool Descend = true;

    /// <summary>Stop here: this node announced, and everything under it is part of what it says.
    /// The same rule the focus route applies (<c>InputSink.WithoutFocusStops</c>), so a walk and a
    /// Tab reach the same stops — which is what <c>SemanticsMatchFocusStops</c> holds.</summary>
    private const bool Consumed = false;

    // ---- the reasons a node declines ----------------------------------------------------------

    /// <summary>Pure layout: a Row is not an object to a screen reader. The engine resolved it into
    /// geometry, and geometry announces nothing — the children inside it do.</summary>
    private const bool PureLayout = Descend;

    /// <summary>Pure behaviour: a Shortcut, a Hoverable, a DropTarget or a Simulated wraps a child
    /// without being anything itself. What a screen reader lands on is what is inside.</summary>
    private const bool Wraps = Descend;

    /// <summary>Decorative BY AGREEMENT, and this is where that agreement is written down. The web
    /// marks a spinner and a looping animation <c>aria-hidden</c>, on the reasoning that a busy
    /// indicator is ornament and the surrounding copy announces the wait; Photon reached the same
    /// answer by having no case at all. Until this line, nothing recorded that the two were supposed
    /// to agree.</summary>
    private const bool Decorative = Descend;

    /// <summary>The DOM escape hatch, which cannot cross to a GPU surface at all — the same reason
    /// the layout engine exempts it. Nothing here is a judgement about accessibility; there is no
    /// node on this target to announce.</summary>
    private const bool EscapeHatch = Descend;

    /// <summary>The expansion seam. A component is not a thing on screen; it BUILT the things on
    /// screen, and the layout pass keeps it in the tree as the parent of what it built
    /// (<c>MeasureComponent</c>). Walking through it is how the built tree is reached.</summary>
    private const bool Seam = Descend;

    // ---- the seam ------------------------------------------------------------------------------

    /// <inheritdoc cref="Seam"/>
    public bool Visit(UiComponent node, LayoutNode laidOut) => Seam;

    /// <summary>A value for a subtree says nothing to assistive technology: what it holds does.</summary>
    public bool Visit(InheritedComponent node, LayoutNode laidOut) => Wraps;

    // ---- announcing ----------------------------------------------------------------------------

    /// <summary>Add one stop and consume the subtree.</summary>
    private bool Announce(SemanticNode node)
    {
        _nodes.Add(node);
        return Consumed;
    }

    /// <summary>
    /// Add one stop and KEEP WALKING — the container form, and the only one that does both.
    /// <para>
    /// A reader stops on the group, says its name, and then goes on into what it holds. That is the
    /// whole difference from <see cref="Announce"/>, and the reason it could not be expressed until
    /// <see cref="SemanticRole.Group"/> existed: every role before it is a leaf whose inner text IS
    /// its name, so consuming is right for them and would have hidden every row of a navigable grid.
    /// The containers that came after it — a tab bar, a radio group, a dialog — announce through
    /// here as well, each with its own role.
    /// </para>
    /// </summary>
    private bool AnnounceGroup(SemanticNode node)
    {
        _nodes.Add(node);
        return Descend;
    }

    /// <summary>
    /// A modal layer's own stop, announced at its OVERLAY ROOT rather than at the
    /// <see cref="Overlay"/> node in the page flow — see that arm for why, and what the first
    /// version of this cost.
    /// <para>
    /// Gated on modal AND open exactly as the web realizer gates its <c>role="dialog"</c>: a toast
    /// layer is not a dialog and a closed one is not one right now, so the two targets agree on
    /// when this is a stop at all. And it says DIALOG, or ALERT DIALOG for the layer that
    /// interrupts, the two words the web gives the same layer (<c>LowerOverlay</c>): until #501 it
    /// said group, so every bridge announced a dialog as a plain group with a name.
    /// </para>
    /// <para>
    /// A layer the realizer builds for an anchored panel reaches here too, and is a dialog only when
    /// its PANEL is one (<c>EmitAnchored</c> says which): the web has no layer there at all, and a
    /// menu's, a listbox's and a tooltip's are no dialog to anyone.
    /// </para>
    /// <para>
    /// Its NAME is what the <see cref="LabelPart"/>s that reach the layer say, joined in reading order, over its
    /// <see cref="Overlay.Label"/>, and the label when the parts say nothing: the web names the same layer by the parts'
    /// ids in <c>aria-labelledby</c>, which the browser takes over <c>aria-label</c> only when it gathers some text. Its
    /// <see cref="DescriptionPart"/>s describe it, as <c>aria-describedby</c> does (#1916).
    /// </para>
    /// </summary>
    internal void AnnounceOverlay(Overlay overlay, LayoutNode root)
    {
        if (overlay is not { Modal: true, Open: true }) return;
        AnnounceGroup(new(overlay.Alert ? SemanticRole.AlertDialog : SemanticRole.Dialog,
            IdOf(root), root.Bounds, NameOf(root, overlay.Label) ?? "", null, false,
            Description: DescriptionOf(root)));
    }
}
