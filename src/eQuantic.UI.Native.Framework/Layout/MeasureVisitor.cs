using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// What BOX each word of the vocabulary asks for — the layout engine's dispatch, moved off a switch
/// with a default arm and onto the visitor the compiler checks.
///
/// <para>
/// The default arm was not harmless. Thirty-seven of the forty doors THEN were named — a record of
/// that measurement, not a running count; `Column` and `Row`
/// arrived through `FlexNode`, and <see cref="Navigable"/> and <see cref="WebFrame"/> arrived
/// nowhere — they fell to <c>_ =&gt; ctx.Node(node)</c> and measured as a ZERO-SIZE box with no arm
/// saying so. Their reasons were not lost, but they lived in a coverage pin's exemption array,
/// where nothing tied them to the code that answered. They have doors now, and the doors keep the
/// distinction the array could not hold: one of the two cannot cross, and the other has simply not
/// been written.
/// </para>
///
/// <para>
/// The forty-one doors are a flat list here and the measurements live in the family files beside
/// them,
/// which is the shape <c>WebLoweringVisitor</c> settled on in S4: the list IS the exhaustive
/// surface, and a reader checking whether a node is handled reads it in one screen.
/// </para>
///
/// <para>
/// Built once per <see cref="LayoutContext"/> and held there
/// (<see cref="LayoutContext.MeasurePass"/>), which is what lets the context be a field: it is
/// fixed for the pass, so only the constraints and the position travel down, and they travel as a
/// struct. It was built per <see cref="LayoutEngine.Layout"/> CALL for one commit, which is one per
/// Overlay layer — invisible to a 74 KB per-frame budget with 0.1 KB of headroom and no overlay in
/// any harness scene. `PerfHarnessTests` counts the passes a context builds now, rather than hoping
/// to see them in bytes.
/// </para>
/// </summary>
internal sealed partial class MeasureVisitor : IVisualNodeVisitor<MeasureState, LayoutNode>
{
    /// <summary>The theme, the text metrics and the node pool this pass runs against — fixed for it.</summary>
    private readonly LayoutContext _ctx;

    /// <summary>
    /// The look the boxes above the node being measured state (<see cref="BoxStyle.Content"/>, #1577):
    /// what a <see cref="Text"/> or an <see cref="Icon"/> that names none of its own is measured in.
    /// <para>
    /// A FIELD rather than a member of <see cref="MeasureState"/>, as <c>WebLoweringVisitor</c> scopes
    /// its <c>_inControl</c>: it changes only where a box states a look, which is rare, while the state
    /// is built once per node of every frame and is pinned to allocate nothing. It is set around a
    /// box's child measurement (<see cref="MeasureBox"/>) and restored after it, on a throw too, so
    /// every re-measure the flex pass makes inside the box's measurement reads the box's look, and a
    /// root measured on its own (an overlay layer) starts from the look where its layer stands
    /// (<see cref="MeasureRoot"/>).
    /// </para>
    /// </summary>
    private ContentStyle? _content;

    /// <summary>
    /// The theme whose faces are in effect where the node being measured stands (#2300), and whose spacing scale
    /// (<see cref="Spacing"/>): the nearest <see cref="Theme"/> above it, and the host's at the root. A text, a run or a field that names no face
    /// is measured in this theme's, while its ROLE is cut by the host's (<see cref="LayoutContext.Theme"/>).
    /// A field beside <see cref="_content"/>, for the same reasons: it changes only where a <see cref="Theme"/>
    /// stands, it is set around that node's child and restored after it, and a root measured on its own
    /// starts from the theme where it stands (<see cref="MeasureRoot"/>).
    /// </summary>
    private IAppTheme _faces;

    /// <summary>
    /// The spacing scale in effect where the node being measured stands (#2448): the scale of the theme whose faces are
    /// in effect, the host's at the root and the nearest <see cref="Theme"/>'s under one, put back after it. Read from
    /// that theme rather than held beside it, so the two cannot disagree about which section a node stands in, and by
    /// every walk of this visitor, the intrinsic ones included, since they are its methods.
    /// </summary>
    internal SpaceScale Spacing => _faces.Spacing;

    /// <summary>The dp a distance is where the node being measured stands: a literal is itself, a step is the rung of the
    /// scale in effect (<see cref="Spacing"/>). The measure records what it resolves, so the paint and the host read
    /// resolved geometry and never a <see cref="Space"/>.</summary>
    internal float Resolve(Space space) => Spacing.Resolve(space, new LayoutMetrics { WindowWidth = _ctx.WindowWidth });

    /// <summary>The insets in dp where the node being measured stands, each side as <see cref="Resolve(Space)"/> answers it.</summary>
    internal ResolvedInsets Resolve(EdgeInsets insets) =>
        insets.Resolve(Spacing, new LayoutMetrics { WindowWidth = _ctx.WindowWidth });

    /// <summary>A node that states a <paramref name="distance"/> read after its measure, with the dp it is here recorded
    /// on it (<see cref="LayoutNode.Distance"/>).</summary>
    private LayoutNode Apart(LayoutNode measured, Space distance)
    {
        measured.Distance = Resolve(distance);
        return measured;
    }

    internal MeasureVisitor(LayoutContext context)
    {
        _ctx = context;
        _faces = context.Theme;
        // Tallied on the context so a test can say "one pass, nine layers" — see PassesBuilt.
        context.CountPass();
    }

    /// <summary>
    /// Measures, then stamps the node with WHERE it is: the element the build phase made for it,
    /// which is where what the node keeps between frames lives and how the host finds the node again
    /// in the next frame, whose Build makes fresh nodes (#976).
    /// <para>
    /// It still takes the context it will not use, so that every recursive call inside the family
    /// files reads exactly as it did on the switch. The parameter is the seam's, not the funnel's:
    /// a measurement asks for what it reads, and this one hands the visitor's own field back to it.
    /// </para>
    /// </summary>
    internal LayoutNode Measure(VisualNode node, LayoutConstraints constraints, LayoutContext ctx, Element? at)
    {
        // The engine's one invariant: a node is measured against the element that holds it. A slot
        // the layout reads that the build filled differently would measure a stale subtree, and the
        // frame would be merely wrong, so it is refused where it happens, naming both.
        if (at is not null && !ReferenceEquals(at.Configuration, node))
            throw new InvalidOperationException(
                $"A {node.GetType().Name}{Under(at)} was measured against the element of a "
                + $"{at.Configuration.GetType().Name}: the layout read a slot the build did not fill with it.");

        var measured = node.Accept(this, new MeasureState(constraints, at));
        measured.Element ??= at;
        return measured;
    }

    /// <summary>
    /// Measures a ROOT — the page, or an overlay layer laid out against the viewport — under
    /// <paramref name="around"/>, the look in effect where that root stands in the vocabulary tree:
    /// <c>null</c> for the page, and for a layer the look of the boxes above the <see cref="Overlay"/>
    /// or <see cref="Anchored"/> node that queued it, so a panel shown in a layer of its own is drawn
    /// in the look it would have had in place, as the web lowers it in place (#1577).
    /// </summary>
    internal LayoutNode MeasureRoot(VisualNode root, LayoutConstraints constraints, Element? at, ContentStyle? around)
    {
        var outer = _content;
        var outerFaces = _faces;
        _content = around;
        // The faces where the root stands, read from the element tree as Theme.of(context) is (#2300): a layer
        // shown in a section is measured in the section's faces, where the web lowers it in place, inside the
        // section's scope. The page's root stands under no Theme.
        _faces = at?.ThemeAbove() ?? _ctx.Theme;
        try
        {
            return Measure(root, constraints, _ctx, at);
        }
        finally
        {
            _content = outer;
            _faces = outerFaces;
        }
    }

    /// <summary>
    /// Where a position sits, for a message: the node its parent holds, which a reader finds in the
    /// tree they wrote, where a path was a string of slot numbers.
    /// </summary>
    private static string Under(Element? at) =>
        at?.Parent is { } parent ? $" under a {parent.Configuration.GetType().Name}" : "";

    // ---- the forty-one doors ---------------------------------------------------------------------

    // Only the nodes that can HAVE an auto size worth stretching take the flags; for the rest
    // (text, images, fixed primitives) the parent's decision changes nothing.
    public LayoutNode Visit(Box node, MeasureState s) => MeasureBox(node, node.Style, node.Child, s.Constraints, _ctx, s.At);

    // Row and Column are ONE algorithm and two doors, the way S4 gave them two lowerings over one
    // LowerFlex: the switch bound them together as `FlexNode flex`, and a reader looking for where a
    // Row is measured should find a Row.
    public LayoutNode Visit(Row node, MeasureState s) => MeasureFlex(node, s.Constraints, _ctx, s.At);

    public LayoutNode Visit(Column node, MeasureState s) => MeasureFlex(node, s.Constraints, _ctx, s.At);

    public LayoutNode Visit(Stack node, MeasureState s) => MeasureStack(node, s.Constraints, _ctx, s.At);

    public LayoutNode Visit(Grid node, MeasureState s) => MeasureGrid(node, s.Constraints, _ctx, s.At);

    // Spec S6: an AdaptiveNode IS its resolved variant on native — the other variants never measure,
    // never paint (the web keeps them, CSS-gated). A line and a grid lay out the arm in its place
    // (LaidOutChildren); every other parent measures the node through this door, a Stack included,
    // which asks the arm whether it is a Positioned (BuiltAt).
    public LayoutNode Visit(AdaptiveNode node, MeasureState s) =>
        Measure(_ctx.ArmOf(node), s.Constraints, _ctx, s.At?.ChildAt(_ctx.ArmSlotOf(node)));

    // Spec S7: a Pinned is measured in flow, like the wrapper it is; where it is DRAWN is decided after
    // the scroll view's measure (PinSticky), once the offset is known. A floating one is fixed chrome, out
    // of the flow (MeasureFloating). One in flow is as tall as its content whatever holds it, the web's
    // `height: fit-content`: it travels inside its parent, and one as tall as its parent has nowhere to go (#2590).
    public LayoutNode Visit(Pinned node, MeasureState s)
    {
        // A header's scrolled look states no size of its own, the base under it being no box, so one in it is refused.
        if (node.ScrolledStyle is { } diff) StyleDiff.RequireStatedSize(new BoxStyle { Scrolled = diff });
        var states = _ctx.States;
        var outer = states?.InScrolledHeader ?? false;
        if (states is not null) states.InScrolledHeader = states.SurfaceScrolled;
        var measured = Apart(node.Float
            ? MeasureFloating(node, _ctx, s.At)
            : MeasureWrapper(node, node.Child,
                s.Constraints with { Height = s.Constraints.Height.Released().DecidedByContent(true) }, _ctx, s.At), node.Offset);
        if (states is not null) states.InScrolledHeader = outer;
        return measured;
    }

    /// <summary>
    /// A floating <see cref="Pinned"/>, the web's <c>position: fixed; left: 0; right: 0</c>: its child is laid out
    /// against the WINDOW, whatever room its parent has, stretched across it as a block is between a left and a right
    /// of zero, and as tall as it comes out. The node itself is EMPTY in its parent's flow, so a line gives it no room
    /// and no gap and a box that hugs it keeps none for it (#2161); <see cref="LayoutEngine"/> puts it at the window's
    /// start, its <see cref="Pinned.Offset"/> down, once every ancestor is placed, so no scroll moves it.
    /// </summary>
    private LayoutNode MeasureFloating(Pinned node, LayoutContext ctx, Element? at)
    {
        var result = ctx.Node(node);
        var window = LayoutConstraints.Of(ctx.RoomWidth, ctx.RoomHeight)
            .Stretched(StretchKind.Block, StretchKind.None)
            .DecidedByContent(false, true);
        result.Adopt(Measure(node.Child, window, ctx, at?.ChildAt(0)));
        result.Bounds = default;
        return result;
    }

    // The system's own margins. A desktop window has no cutouts, so the host reports zero and the
    // node measures as its child plus whatever padding the caller asked for on top — the SAME tree
    // an iPhone insets, with the numbers coming from the host rather than the app.
    public LayoutNode Visit(SafeArea node, MeasureState s) => MeasureSafeArea(node, s.Constraints, _ctx, s.At);

    // Wave 3: the anchor owns layout; the panel realizes in the realizer's overlay pass.
    public LayoutNode Visit(Anchored node, MeasureState s) =>
        Apart(MeasureWrapper(node, node.Anchor, s.Constraints, _ctx, s.At), node.Gap);

    public LayoutNode Visit(ScrollView node, MeasureState s) => MeasureScrollView(node, s.Constraints, _ctx, s.At);

    // A continuous gesture is layout-transparent: the offset is a PAINT translate, exactly like the
    // sheet's. Re-laying out under a finger would fight the scroll it usually lives in.
    public LayoutNode Visit(Draggable node, MeasureState s) => MeasureDraggable(node, s.Constraints, _ctx, s.At);

    // A Positioned outside a Stack has no anchor frame — degrade to a transparent wrapper.
    public LayoutNode Visit(Positioned node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    public LayoutNode Visit(Text node, MeasureState s) => MeasureText(node, s.Constraints, _ctx);

    public LayoutNode Visit(TextEntry node, MeasureState s) => MeasureTextEntry(node, s.Constraints.MaxWidth, _ctx, s.At);

    // An image's box follows from its two sizes and its aspect (#682), never from the decoded picture: layout
    // asks no loader. A size given resolves as a canvas's does, and the rest is derived, a fill with nothing to
    // fill as an axis left out; with neither, the source's own size.
    public LayoutNode Visit(Image node, MeasureState s)
    {
        var width = ResolveSelf(node.Width, s.Constraints.MaxWidth, float.NaN, _ctx.WindowWidth, s.Constraints.Width.Indeterminate);
        var height = ResolveSelf(node.Height, s.Constraints.MaxHeight, float.NaN, _ctx.WindowHeight, s.Constraints.Height.Indeterminate);
        var box = (float.IsNaN(width), float.IsNaN(height)) switch
        {
            (false, false) => (width, height),
            (false, true) => (width, node.HeightAt(width)),
            (true, false) => (node.WidthAt(height), height),
            _ => (node.Source.Width, node.HeightAt(node.Source.Width)),
        };
        return _ctx.Node(node, new Rect(0, 0, box.Item1, box.Item2));
    }

    public LayoutNode Visit(CameraPreview node, MeasureState s) =>
        _ctx.Node(node, new Rect(0, 0, node.Width, node.Height));

    // Icons are a fixed square em-box and ignore Dynamic Type (spec A10).
    // An icon that names no size takes the one the boxes above it state (#1577).
    public LayoutNode Visit(Icon node, MeasureState s)
    {
        var side = node.SizeUnder(_content);
        return _ctx.Node(node, new Rect(0, 0, side, side));
    }

    // A vector is the same em-box at the size the author asked for — square unless they gave it an
    // aspect, which is what a diagram's connector or a banner rule needs.
    public LayoutNode Visit(Vector node, MeasureState s) =>
        _ctx.Node(node, new Rect(0, 0, node.Size, node.Height));

    // Artwork takes the width it asks for — dp, or the room it is offered the way a canvas takes
    // it — and its height comes from the drawing's own aspect unless the author decided one. A fill
    // on an axis the parent sizes from its content has nothing to fill, as a canvas has not.
    public LayoutNode Visit(Drawing node, MeasureState s)
    {
        var width = node.Width.Kind == SizeKind.Fixed
            ? node.Width.Value
            : ResolveSelf(node.Width, s.Constraints.MaxWidth, 0, _ctx.WindowWidth, s.Constraints.Width.Indeterminate);
        return _ctx.Node(node, new Rect(0, 0, width, node.HeightAt(width)));
    }

    // The Spinner shares the icon em-box contract (spec B15).
    public LayoutNode Visit(Spinner node, MeasureState s) => _ctx.Node(node, new Rect(0, 0, node.Size, node.Size));

    // A canvas takes the box its SizeValue asks for — Fill by default, because a visualization wants
    // the room it is offered. It has no content to hug: what it draws is arithmetic over whatever
    // box it ends up with, which is the whole point of it.
    public LayoutNode Visit(Canvas node, MeasureState s) => _ctx.Node(node, new Rect(0, 0,
        ResolveSelf(node.Width, s.Constraints.MaxWidth, 0, _ctx.WindowWidth, s.Constraints.Width.Indeterminate),
        ResolveSelf(node.Height, s.Constraints.MaxHeight, 0, _ctx.WindowHeight, s.Constraints.Height.Indeterminate)));

    // The INLINE-BLOCK barrier (CSS twin): a button, a link and an input are not block-level — a
    // BLOCK container does not stretch them (they hug), while a FLEX stretch reaches through
    // (align-items: stretch stretches any item, buttons included).
    public LayoutNode Visit(Pressable node, MeasureState s)
    {
        if (_ctx.States is not { } states) return MeasureWrapper(node, node.Child, s.Constraints.Inline(), _ctx, s.At);
        // The control's states reach the boxes under it here as they do in the paint, for one that changes size (#2569).
        var before = states.Enter(s.At, node);
        var measured = MeasureWrapper(node, node.Child, s.Constraints.Inline(), _ctx, s.At);
        states.Leave(before);
        return measured;
    }

    // Transparent to layout: the surface adds a caret and a selection, never a box. What it OFFERS at
    // its caret (Options) stands at its origin, in the surface's coordinates, at the size it asks for,
    // and takes no room: a list drawn under a line must not lengthen the code it is drawn over.
    //
    // Its NOTES (what it explains, a hover card) are laid the same way after the options, each at its
    // start and top: a card over a line must not lengthen the code either.
    public LayoutNode Visit(CodeSurface node, MeasureState s) =>
        Offering(MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At), node.Options, node.OptionsOrigin,
            node.Notes, s);

    // A sheet's surface offers and explains over its grid as a code surface does over its code (#989): the same
    // layout, its list and its notes taking no room.
    public LayoutNode Visit(SheetSurface node, MeasureState s) =>
        Offering(MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At), node.Options, node.OptionsOrigin,
            node.Notes, s);

    /// <summary>What a surface offers (<paramref name="options"/>, at <paramref name="origin"/>) and the notes it
    /// explains with, laid after its child, each at the size it asks for and where it stands in the surface's
    /// coordinates: the options its second child, the notes the children after them.</summary>
    private LayoutNode Offering(LayoutNode result, VisualNode? options, Point origin, IReadOnlyList<Positioned> notes,
        MeasureState s)
    {
        var slot = 1;
        if (options is not null)
        {
            var offered = Measure(options, LayoutConstraints.Unbounded, _ctx, s.At?.ChildAt(slot++));
            offered.Bounds = offered.Bounds with { X = origin.X, Y = origin.Y };
            result.Adopt(offered);
        }
        foreach (var note in notes)
        {
            var noted = Measure(note, LayoutConstraints.Unbounded, _ctx, s.At?.ChildAt(slot++));
            noted.Bounds = noted.Bounds with { X = Resolve(note.Start ?? 0), Y = Resolve(note.Top ?? 0) };
            result.Adopt(noted);
        }
        return result;
    }

    // Pointer presence is layout-transparent (S5 programmable hover — the child owns visuals).
    public LayoutNode Visit(Hoverable node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    // A drop area is layout-transparent too: the child owns every visual.
    // A sortable list and its items mark their child and add no box (#1535): the web lowers no element
    // of their own, so Photon lays them out as their children.
    public LayoutNode Visit(Sortable node, MeasureState s) =>
        Apart(MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At), node.Indent);

    public LayoutNode Visit(SortableItem node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    // An area items are carried over, and an item of one, add no box (#2117), as a sortable's do.
    public LayoutNode Visit(DropZone node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    public LayoutNode Visit(DragItem node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    public LayoutNode Visit(DropTarget node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    // What a person asks the menu of is layout-transparent as well (#1531): the child owns every visual.
    public LayoutNode Visit(ContextTarget node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    // A listener only hears the pointer over its child (#1562): the child's box is its box.
    public LayoutNode Visit(Listener node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    // A detector only recognizes the pointer over its child (#1563): the child's box is its box.
    public LayoutNode Visit(RawGestureDetector node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    // The focus of a subtree owns no box (#1897): the child's box is its box.
    public LayoutNode Visit(Focus node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    public LayoutNode Visit(FocusScope node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    // A simulated state changes only what is DRAWN, so it takes no space of its own.
    public LayoutNode Visit(Simulated node, MeasureState s)
    {
        if (_ctx.States is not { } states) return MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);
        var before = states.Picture(node.State);
        var measured = MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);
        states.Leave(before);
        return measured;
    }

    // One control of several nodes takes no space of its own, and lends what it holds its states while it is measured
    // (#2602), since a state can size a box.
    public LayoutNode Visit(Control node, MeasureState s)
    {
        if (_ctx.States is not { } states) return MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);
        var before = states.Enter(s.At, node);
        var measured = MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);
        states.Leave(before);
        return measured;
    }

    // A mask changes only what is DRAWN, so it takes no space of its own (#1938).
    public LayoutNode Visit(OpacityMask node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    // A Hero is its child where it stands: a flight is drawn above the page and moves no layout (#1561).
    public LayoutNode Visit(Hero node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    // Its picture fills the box a builder gives it, as a filling canvas does.
    public LayoutNode Visit(HeroPicture node, MeasureState s) => _ctx.Node(node, new Rect(0, 0,
        ResolveSelf(SizeValue.Fill, s.Constraints.MaxWidth, 0, _ctx.WindowWidth, s.Constraints.Width.Indeterminate),
        ResolveSelf(SizeValue.Fill, s.Constraints.MaxHeight, 0, _ctx.WindowHeight, s.Constraints.Height.Indeterminate)));

    // Reports presence; it neither takes space nor draws.
    public LayoutNode Visit(InView node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    // Reports its child's size (#2067), from the frame that is drawn and not from here: a node can be measured more
    // than once in a frame, and only the last measure is the size it has.
    public LayoutNode Visit(Measured node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    // The intent has to be armed while the child BUILDS — by layout time the tree already has the
    // scrim in it, and there is nothing left to decide.
    public LayoutNode Visit(InFlow node, MeasureState s) => MeasureInFlow(node, s.Constraints, _ctx, s.At);

    // Spec S8: a Shortcut is layout-transparent — the binding rides the realizer's walk.
    public LayoutNode Visit(Shortcut node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    public LayoutNode Visit(Adjustable node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints.Inline(), _ctx, s.At);

    // The fifth wrapper that emits a host of its own, so it releases block stretch for the reason
    // the other four do (BlockStretch_DoesNotCrossAWrapperThatEmitsItsOwnHost): `LowerLiveRegion`
    // gives the host `fit-content` when the child does not ask to fill, and the box a reader
    // outlines has to be the box Photon lays out.
    public LayoutNode Visit(LiveRegion node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints.Inline(), _ctx, s.At);

    // The sixth wrapper that emits a host of its own, inlined for the LiveRegion's reason: `LowerGroup`
    // gives the host `fit-content` when the child does not ask to fill, and the box a reader outlines
    // has to be the box Photon lays out.
    public LayoutNode Visit(Group node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints.Inline(), _ctx, s.At);

    // The two semantics wrappers emit a host of their own on the web for the Group's reason: it takes
    // `fit-content` when the child does not ask to fill, and Photon lays out the box the web sizes.
    public LayoutNode Visit(MergeSemantics node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints.Inline(), _ctx, s.At);

    public LayoutNode Visit(ExcludeSemantics node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints.Inline(), _ctx, s.At);

    // The parts that name and describe a nameable are the web's semantics hosts too (`LowerPart`), so Photon lays them
    // out as the web sizes those hosts.
    public LayoutNode Visit(LabelPart node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints.Inline(), _ctx, s.At);

    public LayoutNode Visit(DescriptionPart node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints.Inline(), _ctx, s.At);

    // A part named by its author is the web's semantics host as well (`LowerSemantics`, #1935), laid out the same way.
    public LayoutNode Visit(Semantics node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints.Inline(), _ctx, s.At);

    // INLINED like the three wrappers above it, and the reason this comment once said otherwise is
    // worth keeping: "a progress bar reports across whatever it is given" sounds right and is not
    // what the other target does. `LowerProgress` gives the host `fit-content` when the child does
    // not ask to fill, so a hugging child leaves a hugging box on the web — and the box is the
    // announcement, because it is what a reader outlines. Passing the constraints through let
    // StretchKind.Block cross: measured, a hugging Row inside a 600-wide Box came back 600 under
    // Progress and 40 under Adjustable, Pressable and Link. A fixed-width Box child hides it
    // completely, which is why the first probe of this found nothing.
    public LayoutNode Visit(Progress node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints.Inline(), _ctx, s.At);

    // A Link is layout-transparent (semantics + interaction only — the child owns visuals).
    public LayoutNode Visit(Link node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints.Inline(), _ctx, s.At);

    public LayoutNode Visit(Flexible node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    // Loop motion is layout-transparent: the offset, the scale and the opacity are resolved at REALIZE time (spec §06,
    // frames that only move never re-lay-out), and the child takes the stretch its parent gives, as it would alone (#713).
    public LayoutNode Visit(LoopMotion node, MeasureState s) =>
        MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);

    // Enter motion is layout-transparent too (opacity layer + paint-only translate) — but the
    // progress is resolved HERE, against the presence's position, and stamped on the node.
    public LayoutNode Visit(Presence node, MeasureState s) => MeasurePresence(node, s.Constraints, _ctx, s.At);

    // Drag-to-dismiss follows the same pattern: transparent for layout, offset stamped on the node.
    public LayoutNode Visit(DragDismiss node, MeasureState s) => MeasureDragDismiss(node, s.Constraints, _ctx, s.At);

    // An Overlay is ZERO in the page flow — the realizer lays its child out against the VIEWPORT in
    // the overlay pass, with the element the Overlay's position holds for its layer.
    public LayoutNode Visit(Overlay node, MeasureState s) => _ctx.Node(node);

    public LayoutNode Visit(Spacer node, MeasureState s) => _ctx.Node(node); // zero outside a flex container (layout-only)

    /// <summary>
    /// The two-dimensional composite behind a calendar, laid out — see <see cref="MeasureNavigable"/>
    /// for how and why that shape.
    /// <para>
    /// It was WEB-ONLY, and the sentence that said so stood here: "Photon measures it as nothing, so
    /// its rows never lay out at all". It was the weaker of the two exemptions the old coverage pin
    /// held — a <see cref="WebFrame"/> CANNOT cross, while this one simply had not been written, and
    /// nothing about a calendar is web-shaped. It is written now (#248).
    /// </para>
    /// </summary>
    public LayoutNode Visit(Navigable node, MeasureState s) => MeasureNavigable(node, s.Constraints, _ctx, s.At);

    /// <summary>
    /// CANNOT CROSS, which is the stronger of the two and settled rather than pending. A WebFrame is
    /// the DOM escape hatch — an embedded document with a sandbox — and there is no browser behind a
    /// Photon surface to put one in. <c>SemanticsVisitor</c> says the same in one word
    /// (<c>EscapeHatch</c>) and the email walk says it by refusing the node outright.
    /// <para>
    /// Zero is the right box for something that cannot be drawn, so the behaviour is unchanged and
    /// the reason moves from an exemption array to the arm it describes.
    /// </para>
    /// </summary>
    public LayoutNode Visit(WebFrame node, MeasureState s) => _ctx.Node(node);

    /// <summary>
    /// The seam — an app's own component, the one node kind the interface cannot enumerate. It
    /// expands INLINE: Build produces its subtree (pure, mode-free), which is measured in place, so
    /// the component wraps it in the layout tree and draws nothing itself.
    /// </summary>
    public LayoutNode Visit(UiComponent node, MeasureState s) => MeasureComponent(node, s.Constraints, _ctx, s.At);

    /// <summary>A value for a subtree measures as the wrapper it is. A <see cref="Theme"/> sets the faces its
    /// subtree is measured in, and puts the ones around it back after it (#2300).</summary>
    public LayoutNode Visit(InheritedComponent node, MeasureState s)
    {
        if (node is not Theme theme) return MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);
        var outer = _faces;
        _faces = theme.Value;
        try
        {
            return MeasureWrapper(node, node.Child, s.Constraints, _ctx, s.At);
        }
        finally
        {
            _faces = outer;
        }
    }

    // ---- what every wrapper does ----------------------------------------------------------------

    /// <summary>
    /// The rows lay out as a COLUMN of themselves, which is exactly what the other target does: a
    /// <c>Navigable</c> lowers to a block <c>div[role=grid]</c> whose <c>role="row"</c> wrappers are
    /// <c>display: contents</c>, so the caller's own row node becomes a direct child of the grid box
    /// and the grid stacks them. No gap, no padding and no cross alignment of its own — the rows are
    /// measured against the constraints the grid was given, so every layout and styling decision
    /// stays the caller's, which is what <see cref="Navigable.Rows"/> promises in words.
    /// <para>
    /// Before this the arm was <c>_ctx.Node(node)</c>: the node measured, none of its rows did, and a
    /// calendar was a grid with no days in it — nothing laid out, nothing painted, and the group
    /// #187 gave it announced over an empty subtree (#248).
    /// </para>
    /// </summary>
    private LayoutNode MeasureNavigable(Navigable node, LayoutConstraints constraints, LayoutContext ctx, Element? at)
    {
        var result = ctx.Node(node);
        var y = 0f;
        var widest = 0f;
        for (var index = 0; index < node.Rows.Count; index++)
        {
            // KEYED, like every other multi-child arm: the build matched a row that says Key to the
            // element its key held, so a grid whose rows are rebuilt or reordered keeps each row's
            // element, where its state lives and by which focus and hover find it.
            var row = Measure(node.Rows[index], constraints, ctx,
                at?.ChildAt(index));
            row.Bounds = row.Bounds with { X = 0, Y = y };
            result.Adopt(row);
            y += row.Bounds.Height;
            widest = MathF.Max(widest, row.Bounds.Width);
        }
        result.Bounds = new Rect(0, 0, widest, y);
        return result;
    }

    private LayoutNode MeasureWrapper(VisualNode node, VisualNode child, LayoutConstraints constraints, LayoutContext ctx, Element? at)
    {
        var result = ctx.Node(node);
        // Layout-transparent means transparent to STRETCH too: whatever the parent would stretch,
        // it stretches through the wrapper — a Pressable around a tab cell (or the component node
        // around a page) must not eat the size the parent granted.
        var inner = Measure(child, constraints, ctx, at?.ChildAt(0));
        result.Adopt(inner);
        result.Bounds = new Rect(0, 0, inner.Bounds.Width, inner.Bounds.Height);
        return result;
    }
}
