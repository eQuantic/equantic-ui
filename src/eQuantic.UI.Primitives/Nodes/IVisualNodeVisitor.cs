namespace eQuantic.UI.Primitives;

/// <summary>
/// One method per node, so a pass over the vocabulary is TOLD when the vocabulary grows.
///
/// <para>
/// Six dispatches walk these nodes — layout, three realizers, semantics, and the runtime's own
/// lowering — and every one of them was a switch with a default arm. A node added to the vocabulary
/// joined that arm silently in all six, which is how a spreadsheet rendered as an empty
/// <c>&lt;span&gt;</c> to every crawler for a month: nothing asked the web realizer whether it had
/// heard of <c>SheetSurface</c>. The coverage pin that found it read the switches with a regex,
/// which was a net stretched under a hole rather than the hole closed.
/// </para>
///
/// <para>
/// ALL SIX HAVE CROSSED: the semantics walk (<c>SemanticsVisitor</c>), both email alternatives over
/// one shared refusal set (<c>EmailWalk</c>), the web realizer (<c>WebLoweringVisitor</c>), the
/// layout engine (<c>MeasureVisitor</c>), the Photon realizer (<c>EmitVisitor</c>) and the runtime's
/// lowering — that last one differently, through a generated <c>NodeKind</c> union and an
/// <c>assertNever</c>, since the browser has no interface to implement.
/// </para>
///
/// <para>
/// This was a running tally, which is the shape that rots: it was written at four and was still
/// saying four two slices later, in the doc of the very interface the crossings implement. It says
/// all six now and has stopped counting down, which is the only way that shape stops being wrong.
/// The regex pin that stood in for this interface is GONE with the last crossing — a compiler asks
/// the question at every door. The detail is in <c>docs/VOCABULARY-DISPATCH-PLAN.md</c>.
/// </para>
///
/// <para>
/// This is the hole closed, and it is Flutter's answer transposed: there, a node IS its own
/// behaviour (<c>performLayout</c>, <c>paint</c>), so the compiler asks the question at the
/// declaration. We cannot put six realizers' worth of behaviour on the node — a realizer lives in
/// another assembly and must not be referenced from the vocabulary — so the question moves to the
/// visitor instead. Adding a node adds a method here, and every implementation stops compiling
/// until it has an answer.
/// </para>
///
/// <para>
/// <typeparamref name="TState"/> travels DOWN and <typeparamref name="TResult"/> comes back up,
/// which is what lets one interface serve passes that are shaped very differently: a realizer
/// carries a style context down and hands a lowered tree up, a semantics walk carries a path down
/// and appends to a list. A pass that wants neither says <see cref="Nothing"/>.
/// </para>
///
/// <para>
/// <see cref="UiComponent"/> is here as ONE method, not as its subclasses: an app's components are
/// unbounded and the vocabulary is not, so a visitor answers "a component" once and asks it to
/// build. That is also why this interface can be exhaustive at all.
/// </para>
/// </summary>
[NotAService]
public interface IVisualNodeVisitor<in TState, out TResult>
{
    /// <summary>An app's own component — the one node kind this interface cannot enumerate, and the
    /// reason it stays closed everywhere else.</summary>
    TResult Visit(UiComponent node, TState state);

    /// <summary>A value for a subtree, an app's own as much as the SDK's: ONE method, as for a
    /// component, and every pass draws its child as if it were not there.</summary>
    TResult Visit(InheritedComponent node, TState state);

    TResult Visit(AdaptiveNode node, TState state);

    TResult Visit(Adjustable node, TState state);

    TResult Visit(Anchored node, TState state);

    TResult Visit(Box node, TState state);

    TResult Visit(CameraPreview node, TState state);

    TResult Visit(Canvas node, TState state);

    TResult Visit(CodeSurface node, TState state);

    TResult Visit(Column node, TState state);

    TResult Visit(DragDismiss node, TState state);

    TResult Visit(Draggable node, TState state);

    TResult Visit(Drawing node, TState state);

    TResult Visit(DropTarget node, TState state);
    TResult Visit(Sortable node, TState state);
    TResult Visit(SortableItem node, TState state);
    TResult Visit(DropZone node, TState state);
    TResult Visit(DragItem node, TState state);

    TResult Visit(ContextTarget node, TState state);

    TResult Visit(Listener node, TState state);

    TResult Visit(RawGestureDetector node, TState state);

    TResult Visit(Focus node, TState state);

    TResult Visit(FocusScope node, TState state);

    TResult Visit(Flexible node, TState state);

    TResult Visit(Grid node, TState state);

    /// <summary>A child that flies between two places (#1561): it lays out and draws as its child, and the realizer keeps
    /// its box for the flight a commit may start from it or to it.</summary>
    TResult Visit(Hero node, TState state);

    /// <summary>What a Hero in flight looked like (#1561): a leaf that fills its box and covers it with the drawing.</summary>
    TResult Visit(HeroPicture node, TState state);

    TResult Visit(Hoverable node, TState state);

    TResult Visit(Icon node, TState state);

    TResult Visit(Image node, TState state);

    TResult Visit(InFlow node, TState state);

    TResult Visit(InView node, TState state);

    /// <summary>A child whose laid-out size is reported (#2067): the realizer shows the child where it stands and
    /// tells the node its size once it is laid out and again whenever it changes.</summary>
    TResult Visit(Measured node, TState state);

    /// <summary>A child built for the room the node has: the realizer runs the builder, in its layout
    /// pass or right after it, and shows what it answers in the node's one slot.</summary>
    TResult Visit(LayoutBuilder node, TState state);

    /// <summary>A child built from a value that moves (#1559): the realizer keeps the node's run, hands the builder
    /// the value at each frame and shows what it answers in the node's one slot.</summary>
    TResult Visit(AnimatedBuilder node, TState state);

    /// <summary>Children laid out by the app's delegate: the realizer runs it, in its layout pass or right after
    /// it, and places each child where the delegate says.</summary>
    TResult Visit(CustomMultiChildLayout node, TState state);

    /// <summary>One child sized and placed by the app's delegate, laid out as a custom layout of one.</summary>
    TResult Visit(CustomSingleChildLayout node, TState state);

    /// <summary>A child known to a custom layout's delegate by an id; it lays out as its child.</summary>
    TResult Visit(LayoutId node, TState state);

    TResult Visit(Link node, TState state);

    TResult Visit(LoopMotion node, TState state);

    TResult Visit(Navigable node, TState state);

    TResult Visit(Overlay node, TState state);

    TResult Visit(Pinned node, TState state);

    TResult Visit(LiveRegion node, TState state);

    TResult Visit(Group node, TState state);

    /// <summary>One control of several nodes (#2602): the boxes inside it follow its states. It draws nothing and
    /// adds no geometry.</summary>
    TResult Visit(Control node, TState state);

    TResult Visit(MergeSemantics node, TState state);

    /// <summary>A subtree that fades along a gradient of opacities (#1938): composited as one group, multiplied at
    /// every point by its mask. Layout-transparent, and it changes no hit test.</summary>
    TResult Visit(OpacityMask node, TState state);

    TResult Visit(ExcludeSemantics node, TState state);

    TResult Visit(LabelPart node, TState state);

    TResult Visit(DescriptionPart node, TState state);

    /// <summary>The child a border makes way for (#3011). Layout-transparent, and it changes no hit test.</summary>
    TResult Visit(BorderCutout node, TState state);

    /// <summary>A part named by its author (#1935): one stop, a picture named by its label, and nothing it holds
    /// heard besides. Layout-transparent, and it changes no hit test.</summary>
    TResult Visit(Semantics node, TState state);

    TResult Visit(Positioned node, TState state);

    TResult Visit(Presence node, TState state);

    TResult Visit(Progress node, TState state);

    TResult Visit(Pressable node, TState state);

    TResult Visit(Row node, TState state);

    TResult Visit(SafeArea node, TState state);

    TResult Visit(ScrollView node, TState state);

    TResult Visit(SheetSurface node, TState state);

    TResult Visit(Shortcut node, TState state);

    TResult Visit(Simulated node, TState state);

    TResult Visit(Spacer node, TState state);

    TResult Visit(Spinner node, TState state);

    TResult Visit(Stack node, TState state);

    TResult Visit(TableViewCell node, TState state);

    TResult Visit(TableViewport node, TState state);

    TResult Visit(Text node, TState state);

    TResult Visit(TextEntry node, TState state);

    TResult Visit(Vector node, TState state);

    TResult Visit(WebFrame node, TState state);
}
