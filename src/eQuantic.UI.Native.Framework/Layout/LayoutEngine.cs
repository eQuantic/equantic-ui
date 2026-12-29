using System.Collections.ObjectModel;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// WHO is stretching an auto-sized child — because CSS gives the two origins different reach:
/// a FLEX stretch (align-items: stretch) stretches any item, buttons included; a BLOCK stretch
/// (a div's child div is full-width) stops at inline-block boundaries — a button, a link, an
/// input hug inside a block container.
/// </summary>
public enum StretchKind
{
    None,
    Flex,
    Block,
}

/// <summary>Everything a layout pass needs besides the tree: theme (type styles), text metrics, Dynamic Type factor.</summary>
public sealed class LayoutContext
{
    /// <summary>
    /// The WINDOW this pass is laying out into, in dp. Set by <see cref="LayoutEngine.Layout"/>
    /// from the viewport it is handed, because a window-relative cap
    /// (<see cref="SizeKind.WindowMinus"/>) cannot be resolved from the available space: an
    /// overlay deep in a tree is offered whatever its parent has left, which is not the window.
    /// </summary>
    public float WindowWidth { get; internal set; }

    /// <inheritdoc cref="WindowWidth"/>
    internal float WindowHeight { get; set; }

    /// <summary>The room this pass lays out into: the window, except for a tree apart (<see cref="Apart"/>), whose room is
    /// its own while its window is the page's. A floating <see cref="Pinned"/> spans it, as the web's fixed element spans
    /// the box in flight, which its transform makes the box a fixed element is placed against.</summary>
    internal float RoomWidth { get; set; }

    /// <inheritdoc cref="RoomWidth"/>
    internal float RoomHeight { get; set; }

    private bool _apart;

    /// <summary>The node pool the OWNING host lends for this pass — null (tests, one-shot
    /// layouts) allocates fresh. The ownership story lives on <see cref="LayoutNodePool"/>.</summary>
    public LayoutNodePool? Pool { get; init; }

    /// <summary>Which states a box is drawn in (#2569), for a box whose state changes its size: the realizer's, one per
    /// layer, the one the paint reads. Null (a test, a tool) measures every box at rest.</summary>
    public ControlStates? States { get; set; }

    // The single factory every laid-out node passes through.
    /// <summary>
    /// The measurement pass for this context, made once and kept.
    /// <para>
    /// A frame is not ONE <see cref="LayoutEngine.Layout"/> call: the realizer lays the page out and
    /// then each Overlay against the viewport, sharing this context. Building the visitor at the call
    /// site therefore allocated one per LAYER, which the dense-scene harness could not see because it
    /// has no overlays — and the pooled budget it guards is 0.1 KB under its ceiling, so a handful of
    /// layers would have crossed it with every test still green. Found in review.
    /// </para>
    /// <para>
    /// Holding it here rather than passing one in keeps <see cref="LayoutEngine.Layout"/>'s signature,
    /// and the visitor reads nothing but this context, so a context outliving a frame reuses it.
    /// </para>
    /// <para>
    /// WHAT THAT COSTS IN PRODUCTION, measured rather than claimed: `PhotonRealizer.Realize` builds a
    /// NEW context per frame, so this is one object per frame — not one per layer, which it was, and
    /// not one for the life of the host, which an earlier version of this sentence said. The static
    /// switch it replaced allocated none. Comparing the pooled steady state on this branch against
    /// `main`, byte for byte rather than at the harness's KB resolution: 75,714 against 75,682, so
    /// THIRTY-TWO BYTES a frame — one object, 0.04% of a 74 KB budget.
    /// </para>
    /// <para>
    /// Removing even that means the realizer reusing its context across frames, which is its
    /// decision and not the engine's: the context carries per-frame state and is built with
    /// `init` properties that vary per frame. Worth doing if the budget ever needs the 32 bytes —
    /// it has 0.1 KB of headroom, so this is a third of what is left.
    /// </para>
    /// </summary>
    internal MeasureVisitor MeasurePass => _measurePass ??= new MeasureVisitor(this);

    private MeasureVisitor? _measurePass;

    /// <summary>
    /// How many measurement passes were built AGAINST THIS CONTEXT — one, for as long as the host
    /// keeps it, however many layers a frame lays out.
    /// <para>
    /// It exists because nothing else can see the difference. Reading <see cref="MeasurePass"/> is a
    /// tautology (the property caches whatever it makes, whether or not `Layout` used it), and the
    /// allocation harness cannot resolve one small object inside a frame — the eight-layer scene
    /// allocates 78.1 KB either way. Counting per CONTEXT rather than globally keeps it honest under
    /// xUnit's parallel classes, which is where a static tally would have gone flaky.
    /// </para>
    /// </summary>
    internal int PassesBuilt { get; private set; }

    internal void CountPass() => PassesBuilt++;

    internal LayoutNode Node(VisualNode source) => Pool?.Rent(source) ?? new(source);

    internal LayoutNode Node(VisualNode source, Rect bounds)
    {
        var node = Node(source);
        node.Bounds = bounds;
        return node;
    }

    /// <param name="theme">The theme of the frame.</param>
    /// <param name="measurer">The text measurer the layout measures with.</param>
    /// <param name="typeScale">The person's text size as the platform states it; null is <see cref="Primitives.TypeScale.None"/>.</param>
    /// <param name="density">How tight the target wants its controls.</param>
    /// <param name="reducedMotion">Whether the person asked for less motion. Taken HERE, beside the type
    /// scale, because the frame's <see cref="Components"/> context is made here: a value an initializer
    /// set would arrive after the context the components read it from (#499).</param>
    /// <param name="appMode">The mode the frame draws in, which a component that shows it reads (#2613). The layout
    /// itself is free of it.</param>
    public LayoutContext(IAppTheme theme, ITextMeasurer measurer, TypeScale? typeScale = null,
        Density density = Density.Comfortable, bool reducedMotion = false, ThemeMode appMode = ThemeMode.Light)
    {
        Theme = theme;
        Measurer = measurer;
        var scale = typeScale ?? Primitives.TypeScale.None;
        TypeScale = scale;
        Density = density;
        ReducedMotion = reducedMotion;
        // The measurer the layout already holds, handed to components as a SEAM — a code editor
        // maps a click to a column with it, and nothing else in the tree pays for it.
        Components = new ComponentContext(theme, scale, density,
            (text, style) => measurer.Measure(text, style, scale, float.PositiveInfinity, 1).Width,
            reducedMotion: reducedMotion, appMode: appMode);
    }

    /// <summary>
    /// This context for a tree laid out apart from the page's, in a room of its own: what a Hero's builder answers
    /// (#1561). It resolves the same tokens and measures the same text, and holds none of the clocks that remember, so
    /// nothing of the tree leaves an exit or a transition behind it, and none of the page's nodes. Its window is still the
    /// page's, whatever room it is laid out in.
    /// </summary>
    public LayoutContext Apart() => new(Theme, Measurer, TypeScale, Density, ReducedMotion, Components.AppMode)
    {
        TimeMs = TimeMs,
        Log = Log,
        WindowWidth = WindowWidth,
        WindowHeight = WindowHeight,
        _apart = true,
    };

    /// <summary>Takes the room a pass lays out into, which is the window for every tree but one apart.</summary>
    internal void Enter(float width, float height)
    {
        RoomWidth = width;
        RoomHeight = height;
        if (_apart) return;
        WindowWidth = width;
        WindowHeight = height;
    }

    /// <summary>How tight this target's controls are (see <see cref="Primitives.Density"/>).</summary>
    public Density Density { get; }

    public IAppTheme Theme { get; }

    /// <summary>The arm an AdaptiveNode is on this window — the one place layout decides it, read
    /// by the node's own measurement and by the containers that lay the arm out in the node's place
    /// (<see cref="LaidOutChildren"/>): the one the node answers for the window's width at its own
    /// thresholds, as the web's gates show it and the element tree holds it (#735, #1465). A size class
    /// read the spec's thresholds, and a node that switches elsewhere showed another arm here.</summary>
    internal VisualNode ArmOf(AdaptiveNode adaptive) => adaptive.ResolveWidth(WindowWidth);

    /// <summary>The slot of the arm <see cref="ArmOf"/> answers: the element tree holds the one arm it
    /// resolves at the arm's own index (0 compact, 1 medium, 2 expanded), as the web's arms stand (#1783).</summary>
    internal int ArmSlotOf(AdaptiveNode adaptive) => adaptive.ResolveIndex(WindowWidth);

    /// <summary>
    /// The margins the SYSTEM owns — notch, status bar, home indicator. The HOST reports them; a
    /// desktop window has no cutouts, so the default of zero is the correct answer there, and the
    /// same tree insets properly the moment a phone shell fills them in.
    /// </summary>
    public EdgeInsets SafeAreaInsets { get; init; }

    /// <summary>
    /// The room the system's WINDOW CONTROLS take out of the app's top strip under a unified desktop
    /// chrome — Start on a Mac (the traffic lights), End on Windows (the caption buttons), Top the
    /// strip's height. Zero wherever the window has a bar of its own. Consumed only by a
    /// <see cref="SafeArea"/> that asks for <see cref="SafeEdges.WindowControls"/>: the toolbar that
    /// lives in the strip, and nothing below it.
    /// </summary>
    public EdgeInsets WindowControlsInsets { get; init; }

    /// <summary>Spec B14: the host's value-transition animator (null = values snap).</summary>
    public TransitionClock? Transitions { get; init; }

    /// <summary>Spec §06: the host's enter-motion clock behind <see cref="Presence"/> (null = subtrees
    /// appear settled — SSR-like single-shot renders and layout-only tests need no entrance).</summary>
    public PresenceClock? Presences { get; init; }

    /// <summary>Gestures v2: the host's drag clock behind <see cref="DragDismiss"/> and
    /// <see cref="Draggable"/> (null = at rest).</summary>
    public DragClock? Drags { get; init; }

    /// <summary>The frame clock the transitions resolve against (same clock as loop motion).</summary>
    public double TimeMs { get; init; }

    /// <summary>Reduce Motion: transitions snap statically (spec §06 parity with loop motion), and a
    /// component reads it as <see cref="ComponentContext.ReducedMotion"/>.</summary>
    public bool ReducedMotion { get; }

    /// <summary>
    /// Where layout says what it decided for the developer, when it decided something they did not
    /// write: a table that fills an axis with no bound takes the visible extent of the scroller around
    /// it, and says so here. The host hands its own (<c>PhotonHost.Log</c>); null keeps it quiet.
    /// </summary>
    public Action<string>? Log { get; init; }
    public ITextMeasurer Measurer { get; }
    public TypeScale TypeScale { get; }

    /// <summary>The mode-free context handed to <see cref="UiComponent.Build"/> during expansion.</summary>
    public ComponentContext Components { get; }
}

/// <summary>A laid-out node: source, ABSOLUTE bounds (after the layout pass), children, text metrics.</summary>
public sealed class LayoutNode
{
    public LayoutNode(VisualNode source)
    {
        Source = source;
        _view = _children.AsReadOnly();
    }

    public VisualNode Source { get; private set; }

    // What one kind of node alone keeps from the measure to the paint: a rich paragraph's pieces, or the look a box handed
    // down. No node is both, and a host that recycles no frame allocates every node of each, so a field for each kind would
    // be eight bytes in every node of the tree (SteadyMotion_AllocationsPerFrame_StayUnderTheCeiling).
    private object? _kept;

    /// <summary>The look a box whose states change the type handed down when it was measured (#3010), which the paint hands
    /// down too, a type that is gliding included. Null where no state of the box's changes it.</summary>
    internal ContentStyle? Handed
    {
        get => _kept as ContentStyle;
        set => _kept = value;
    }

    public Rect Bounds { get; internal set; }

    /// <summary>
    /// The node that placed this one, or null at the root. The composite read the other way.
    ///
    /// <para>
    /// This is the RENDER tree, which is the tree Flutter makes bidirectional too — its
    /// <c>RenderObject</c> carries a <c>parent</c> while its <c>Widget</c> carries none, and the
    /// asymmetry is the point: Flutter's `Widget` is rebuilt constantly and a back-reference on it means
    /// nothing, while the laid-out tree is walked top-down and the parent is literally in hand.
    /// <see cref="VisualNode"/> has no Parent for exactly that reason and should not grow one.
    /// </para>
    ///
    /// <para>
    /// Flutter's other half, <c>parentData</c>, has no equivalent here and needs none: it exists to
    /// carry what a parent assigned — an offset, a flex factor — and this engine resolves all of
    /// that into <see cref="Bounds"/> during the same pass. A second slot would hold a copy.
    /// </para>
    /// </summary>
    public LayoutNode? Parent { get; private set; }

    /// <summary>
    /// The children, placed. Read-only by design — see <see cref="Adopt"/>.
    ///
    /// <para>
    /// A WRAPPER rather than the backing list typed as <c>IReadOnlyList</c>, because that interface
    /// only hides the mutators from the compiler: <c>(List&lt;LayoutNode&gt;)node.Children</c> would
    /// succeed and <c>Add</c> would attach a child whose <see cref="Parent"/> nobody set — a tree
    /// that lies about itself, silently. Through this, that cast fails and an <c>IList</c> cast
    /// throws on <c>Add</c>, which is the failure this repo prefers to a quiet wrong answer.
    /// </para>
    ///
    /// <para>
    /// It costs one object per node EVER CREATED, not per frame: a pooled node is reused, so the
    /// wrapper outlives every recycle and the steady-state cost is zero. Measured on the allocation
    /// harness rather than argued — the pooled path had 278 bytes of headroom under its ceiling
    /// when this was written, which is too little to assume anything with.
    /// </para>
    /// </summary>
    public IReadOnlyList<LayoutNode> Children => _view;

    /// <summary>
    /// Moves this laid-out node and everything under it by <paramref name="dx"/> and <paramref name="dy"/>, in the
    /// absolute bounds a finished layout holds: the realizer's place to bring an anchored panel back inside the
    /// viewport once its width is known (#1933), where the layout of its layer put it past an edge.
    /// </summary>
    public void Offset(float dx, float dy)
    {
        if (dx == 0 && dy == 0) return;
        Bounds = Bounds with { X = Bounds.X + dx, Y = Bounds.Y + dy };
        foreach (var child in _children) child.Offset(dx, dy);
    }

    /// <summary>
    /// Shows what this laid-out node holds through <paramref name="viewport"/>, scrolled by <paramref name="offset"/> of
    /// <paramref name="range"/>: the node takes the viewport's bounds, and everything under it moves up by the offset. The
    /// realizer's place to cut an anchored panel to the room it has in the window (#2696), which it knows only once the
    /// panel is laid out. Laid out again as a scroll view, the panel would lose the height it decided for itself, and what
    /// it holds would lose its place in the element tree, and its state with it.
    /// </summary>
    public void ShowThrough(Rect viewport, float range, float offset)
    {
        Bounds = viewport;
        ScrollRange = range;
        foreach (var child in _children) child.Offset(0, -offset);
    }

    /// <summary>
    /// Iterate the node ITSELF — <c>foreach (var child in node)</c> — on any path that runs per
    /// frame. It hands back the list's own struct enumerator, so nothing is allocated.
    ///
    /// <para>
    /// Both doors exist because they answer different needs and the first attempt tried to make one
    /// do both. Typed only as <c>IReadOnlyList</c>, every <c>foreach</c> in the layout and emit
    /// passes boxed an enumerator and the frame allocated 18% more — the perf harness caught it.
    /// Typed only as a <c>ReadOnlySpan</c> the allocation went away and so did LINQ, assertions and
    /// any use inside an iterator, because a ref struct cannot cross a <c>yield</c>: a public tree
    /// consumers cannot query is not a public tree.
    /// </para>
    /// </summary>
    public List<LayoutNode>.Enumerator GetEnumerator() => _children.GetEnumerator();

    private readonly List<LayoutNode> _children = new();
    private readonly ReadOnlyCollection<LayoutNode> _view;

    /// <summary>
    /// Attaches a child AND links it back. One door, because the link is an invariant and an
    /// invariant maintained by remembering is one that breaks at the fourteenth call site — the
    /// defect this repo has already paid for in a semantics switch nobody rechecked.
    /// </summary>
    internal void Adopt(LayoutNode child)
    {
        child.Parent = this;
        _children.Add(child);
    }

    /// <summary>The same for a placed batch — reordering a row's children, most often.</summary>
    internal void AdoptAll(IEnumerable<LayoutNode> children)
    {
        foreach (var child in children) Adopt(child);
    }

    /// <summary>Forgets the node that placed this one — the other end of
    /// <see cref="ReleaseChildren"/>, for a node being let go by a parent that is itself going.</summary>
    internal void Orphan() => Parent = null;

    /// <summary>Detaches every child, clearing the back-links with them: a node left pointing at a
    /// parent that no longer holds it is the stale half of a two-way link.</summary>
    internal void ReleaseChildren()
    {
        foreach (var child in _children) child.Parent = null;
        _children.Clear();
    }
    public TextMeasurement? Text { get; internal set; }

    /// <summary>
    /// The pieces of a RICH paragraph (<see cref="Primitives.Text.Spans"/>), placed: one per run per
    /// line, in reading order, positioned relative to this node's own box. Null for a plain
    /// paragraph, which is one piece by definition and needs no list to say so.
    /// </summary>
    public IReadOnlyList<TextFragment>? TextRuns
    {
        get => _kept as IReadOnlyList<TextFragment>;
        internal set => _kept = value;
    }

    /// <summary>Entrance progress (0..1) stamped at MEASURE time when <see cref="Source"/> is a
    /// <see cref="Presence"/>, which the emit pass reads. 1 = settled (no presence clock in the
    /// context, or the entrance finished).</summary>
    public float Presence { get; internal set; } = 1f;

    /// <summary>The drag offset (dp along its axis) of a <see cref="DragDismiss"/> or a
    /// <see cref="Draggable"/>, resolved at measure time against the host's drag clock — the emit
    /// pass paints the translate.</summary>
    public float DragOffset { get; internal set; }

    /// <summary>How far a <see cref="ScrollView"/>'s content scrolls, from the measure that made this
    /// node: zero when it fits. The paint walk registers the view's region with it, so the region
    /// carries the range of the measure the tree KEEPS, which is this node's: a scroller measured
    /// again (a wrapping line that resolved, a Flexible's ceiling) is a second node. An anchored panel cut to the room
    /// the window has for it carries one too (<see cref="ShowThrough"/>).</summary>
    public float ScrollRange { get; internal set; }

    /// <summary>Where a <see cref="ScrollView"/> stands in this node, within <see cref="ScrollRange"/> and counted from the
    /// reading start: what its content was placed by, and what the paint walk writes back on the view's position, which a
    /// measure never does, since the frame may keep another one.</summary>
    public float ScrollOffset { get; internal set; }

    /// <summary>
    /// What a <see cref="Box"/>, a flex line or a <see cref="Grid"/> keeps between its edge and what it lays out, its border
    /// left out, in dp on the spacing scale in effect where the node stood when it was measured (#2448): the nearest
    /// <see cref="Theme"/>'s, whose node the paint walk is past. Zero for every other node. What draws after the measure
    /// reads this and never the node's own <see cref="EdgeInsets"/>, whose sides may be steps.
    /// </summary>
    public ResolvedInsets Padding { get; internal set; }

    /// <summary>
    /// The one distance a node states for what comes after its measure, in dp on the scale in effect where it stood:
    /// a <see cref="Pinned"/>'s <see cref="Pinned.Offset"/>, an <see cref="Anchored"/>'s <see cref="Anchored.Gap"/> and a
    /// <see cref="Sortable"/>'s <see cref="Sortable.Indent"/>. Zero for every other node. Read as <see cref="Padding"/> is.
    /// </summary>
    public float Distance
    {
        get => _few?.Distance ?? 0f;
        internal set { if (_few is not null || value != 0f) Few.Distance = value; }
    }

    /// <summary>
    /// How far the <see cref="Pinned"/> header this node is has collapsed, <c>clamp((Offset - top) / CollapseExtent, 0, 1)</c>
    /// with <c>top</c> where the pin drew it, or null for a node that is no header, a header that collapses nothing and a
    /// floating one. Stamped after the scroll view's measure, which is where a header's place is decided; the emit pass hands
    /// it to the boxes in the header, whose <see cref="BoxStyle.Collapsed"/> look blends in by it (#1558).
    /// </summary>
    public float? CollapseFraction
    {
        get => _few?.CollapseFraction;
        internal set { if (_few is not null || value is not null) Few.CollapseFraction = value; }
    }

    /// <summary>
    /// The position this node was laid out for, or null for a node the layout makes itself (the item
    /// a flex line wraps around a <see cref="Flexible"/>'s child). What the node keeps between frames
    /// lives there (<see cref="NodeStates"/>), and it is how the host finds the node again (#976): a
    /// gesture outlives the frame it began in, the next Build makes fresh nodes, and a target
    /// remembered by REFERENCE to the node is gone by the time the finger lifts, while its position
    /// is the same object for as long as it holds the node. The realizer reads it too where a node's
    /// children are shown in a layer of their own: an overlay's, an anchored panel's.
    /// </summary>
    public Element? Element { get; internal set; }

    /// <summary>The size a state gives this box (#2569), or null where no state changes it: the layout measured the node at
    /// its resting size, which is what took its place among the others, and its rectangle becomes this one about the
    /// resting rectangle's centre once every ancestor is placed.</summary>
    internal Size? Drawn
    {
        get => _few?.Drawn;
        set { if (_few is not null || value is not null) Few.Drawn = value; }
    }

    /// <summary>The rectangle layout gave this node, which is what it takes among the others: its <see cref="Bounds"/>, but
    /// for a box a state resizes, whose bounds are the ones it is drawn in.</summary>
    internal Rect Resting => _few?.Resting ?? Bounds;

    /// <summary>Draws the box in a rectangle of <paramref name="size"/> about the centre of the one layout gave it.</summary>
    internal void DrawAt(Size size)
    {
        var resting = Bounds;
        Few.Resting = resting;
        Bounds = new Rect(resting.X + (resting.Width - size.Width) / 2, resting.Y + (resting.Height - size.Height) / 2,
            size.Width, size.Height);
    }

    /// <summary>Back to factory state for the POOL: every field a layout pass stamps, cleared —
    /// the child list is kept (emptied), which is the allocation the pool exists to save.</summary>
    internal void Reset(VisualNode source)
    {
        Source = source;
        Bounds = default;
        Parent = null;
        ReleaseChildren();
        Text = null;
        Presence = 1f;
        DragOffset = 0f;
        ScrollRange = 0f;
        Padding = default;
        ScrollOffset = 0f;
        _kept = null;
        Element = null;
        _few?.Clear();
    }

    private OfAFew Few => _few ??= new OfAFew();

    private OfAFew? _few;

    /// <summary>
    /// What a handful of the nodes of a tree carry, a pinned header, an anchored panel, a sortable list, a box a state
    /// resizes, held apart so every other node pays one reference for all of it. A frame whose tree somebody keeps makes
    /// every node again, so a member of <see cref="LayoutNode"/> is paid once for each node of each frame
    /// (<c>PerfHarnessTests</c>): the size and the rectangle of a resized box alone were 32 bytes of it. A node goes back to the
    /// pool with its own, emptied.
    /// </summary>
    private sealed class OfAFew
    {
        public float Distance;
        public float? CollapseFraction;
        public Size? Drawn;
        public Rect? Resting;

        public void Clear() => (Distance, CollapseFraction, Drawn, Resting) = (0f, null, null, null);
    }
}

/// <summary>
/// Recycler for <see cref="LayoutNode"/>s — the frame's dominant allocation. Ownership is the
/// whole design (a double-buffer once rewrote trees under 155 retained results): nodes come back
/// ONLY through <see cref="RecycleTree"/>, and the only caller is a host that OWNS the frame it
/// is discarding — opt-in via <c>PhotonHost.RecycleFrames</c>, default off, so anything that
/// retains a <c>RealizeResult</c> (tests, tools) keeps a tree nobody rewrites.
/// </summary>
public sealed class LayoutNodePool
{
    private readonly Stack<LayoutNode> _free = new();

    /// <summary>How many nodes are parked — the reuse assertion's window into the pool.</summary>
    public int FreeCount => _free.Count;

    internal LayoutNode Rent(VisualNode source)
    {
        if (_free.Count == 0) return new LayoutNode(source);
        var node = _free.Pop();
        node.Reset(source);
        return node;
    }

    /// <summary>
    /// Returns a whole laid-out tree. The caller asserts nobody else holds it.
    /// <para>
    /// The BACK-LINKS are cut here rather than left to the next <see cref="Rent"/>. A node waiting
    /// in the pool still pointing at the parent that let it go is a tree that lies about itself —
    /// and, worse, holds that parent alive through the pool for as long as the node is free. Whoever
    /// takes a two-way link apart owns both ends of it.
    /// </para>
    /// </summary>
    public void RecycleTree(LayoutNode root)
    {
        for (var i = root.Children.Count - 1; i >= 0; i--) RecycleTree(root.Children[i]);
        root.ReleaseChildren();
        root.Orphan();
        _free.Push(root);
    }
}

/// <summary>
/// The Photon flex layout engine (spec A2 — "own C# flex implementation"): single main axis, token
/// gaps that never collapse, <c>Flexible(n)</c> children sharing LEFTOVER space by weight, and the
/// truncation contract — TEXT children shrink to ellipsis before any sibling is pushed out; fixed
/// children never shrink. Size resolution per node: explicit &gt; Fill &gt; Hug (spec A1). The web
/// realizer does NOT use this engine (the browser lays out CSS flex); parity between the two is the
/// job of the cross-target layout harness (docs/SHARED-COMPONENTS-PLAN.md).
/// </summary>
public static class LayoutEngine
{
    /// <param name="root">The tree to lay out.</param>
    /// <param name="viewportWidth">The available width in dp — the window, or the layer's box.</param>
    /// <param name="viewportHeight">The available height in dp.</param>
    /// <param name="context">The pass's shared state: theme, text service, the host's motion clocks.</param>
    /// <param name="rootStretch">
    /// What the caller has already decided about the ROOT's own size. The base layer is the page's
    /// body — an auto-sized root stretches to the window in WIDTH the way a CSS block does — while
    /// an overlay layer keeps shrink-to-fit on both axes, which is what lets a dropdown hug its
    /// options over a page that fills the viewport. It is a PARAMETER because a root has no parent
    /// to have told it: it used to be a one-shot field set on the context by the realizer and read
    /// on the way past, which is the last of the mutable layout state this engine carried.
    /// </param>
    /// <param name="rootElement">
    /// The position a build phase made for <paramref name="root"/>: the layout measures what its
    /// elements built and builds nothing. A HOST's realizer hands it from the tree its owner keeps.
    /// Null (a test, a tool, a layout done once) builds the tree here first, with an owner that
    /// calls no lifecycle hook, so there is one measurement whoever asks.
    /// </param>
    /// <param name="around">
    /// The look in effect where <paramref name="root"/> stands in the vocabulary tree
    /// (<see cref="BoxStyle.Content"/>, #1577): null for the page, which no box encloses, and for an
    /// overlay layer the look of the boxes above the node that queued it, so a panel shown in a layer
    /// of its own measures in the look it would have had in place.
    /// </param>
    /// <param name="rootStretchHeight">What <paramref name="rootStretch"/> says of the width, said of the height: a page
    /// hugs its content there, and what a Hero's builder answers fills its room on both axes (#1561).</param>
    public static LayoutNode Layout(VisualNode root, float viewportWidth, float viewportHeight, LayoutContext context,
        StretchKind rootStretch = StretchKind.None, Element? rootElement = null, ContentStyle? around = null,
        StretchKind rootStretchHeight = StretchKind.None)
    {
        context.Enter(viewportWidth, viewportHeight);
        rootElement ??= new ComponentBoundary().StructuralOwner().Build(root, context.Components, context.WindowWidth, rebuildAll: true);
        // ONE visitor per CONTEXT, which is what lets the context be a field on it and only the
        // constraints and the position travel down. A frame runs several Layout calls (the page plus
        // each Overlay subtree) and they share this context, so they share its visitor.
        var node = context.MeasurePass.MeasureRoot(
            root,
            LayoutConstraints.Of(viewportWidth, viewportHeight).Stretched(rootStretch, rootStretchHeight),
            rootElement,
            around);
        Absolutize(node, 0, 0, viewportWidth);
        return node;
    }

    // ---- measurement (bounds are PARENT-RELATIVE until Absolutize) ------------------------------

    /// <summary>
    /// Every node to the window's coordinates, from the parent-relative bounds the measure gave it. A floating
    /// <see cref="Pinned"/> is placed against the WINDOW instead, as the web's <c>position: fixed</c> is against the
    /// viewport: at its offset from the top, across the window's width, as tall as its child, whatever its ancestors'
    /// places and their scroll (#2161). Its measure left it empty in its parent's flow, so nothing was laid out around
    /// the room it takes here.
    /// </summary>
    private static void Absolutize(LayoutNode node, float originX, float originY, float windowWidth)
    {
        node.Bounds = node.Source is Pinned { Float: true } && node.Children.Count == 1
            ? new Rect(0, node.Distance, windowWidth, node.Children[0].Bounds.Height)
            : node.Bounds with { X = node.Bounds.X + originX, Y = node.Bounds.Y + originY };
        // A state's size (#2569): the rectangle of that size about the centre of the one layout gave the box, which its
        // parent and its siblings were measured around. Its content was measured in it, and stands from its corner.
        if (node.Drawn is { } drawn) node.DrawAt(drawn);
        foreach (var child in node)
            Absolutize(child, node.Bounds.X, node.Bounds.Y, windowWidth);
    }
}
