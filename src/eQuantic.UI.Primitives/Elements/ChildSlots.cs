namespace eQuantic.UI.Primitives;

/// <summary>
/// What each word of the vocabulary holds as children, slot by slot: the one place the element
/// engine learns a node's shape.
/// <para>
/// One switch over <see cref="VisualNode.NodeKind"/>, the wire discriminator the browser dispatches by
/// too. The engine runs on both sides (docs/ELEMENT-TREE-PLAN.md 3.9), and the visitor this replaces,
/// one <c>Visit</c> overload per kind, could not cross: a JavaScript class has one member per name
/// (EQ1007). A string switch is a hash jump in .NET and a <c>switch</c> in JavaScript, where a switch
/// over the types would test them one by one for every node every build reads.
/// </para>
/// <para>
/// What the visitor gave, that a kind added to the vocabulary cannot be forgotten here, is held by a
/// test that EXECUTES: it mounts one instance of every concrete node through an owner, and the default
/// throws naming the kind, so a forgotten one fails it by name rather than answering "no children".
/// </para>
/// <para>
/// The slots are the ones the layout measures (a wrapper's child at 0, a code surface's options at 1, a
/// list's members by index), which is what lets the layout read the position of a child from the slot
/// it measures. The window's width is the frame's, because an <see cref="AdaptiveNode"/> holds ONE child
/// here, the arm that width resolves at the node's own thresholds, exactly as Photon lays it out: the
/// other arms are never built. An owner that holds every arm (<see cref="BuildOwner.HoldsEveryArm"/>),
/// as the web's does, gives each arm a slot of its own instead.
/// </para>
/// </summary>
[TwinIsTranspiled]
internal static class ChildSlots
{
    internal static NodeSlots Of(VisualNode node, float windowWidth, bool everyArm) => node.NodeKind switch
    {
        // A component builds its one child; its element never asks this.
        "component" => NodeSlots.None,
        // Every arm at a slot of its own where the realizer draws them all (BuildOwner.HoldsEveryArm),
        // and where it draws one, the one the window's width resolves, at the node's own thresholds, at
        // the SAME slot it holds beside the others (#1783).
        "adaptive" => everyArm ? EveryArm((AdaptiveNode)node) : OneArm((AdaptiveNode)node, windowWidth),
        "adjustable" => NodeSlots.One(((Adjustable)node).Child),
        // The child is what the builder answers for the value the node has at a frame, which only the realizer
        // knows (#1559): the slot is built when the realizer shows it, as a layout builder's is.
        "animatedBuilder" => NodeSlots.WithDeferred(NodeSlots.One(null), 0),
        // The panel is not a child of the anchor: the realizer shows it in a layer of its own, made when
        // the anchored node is painted and only while it is open, so that slot is built when it is shown.
        "anchored" => NodeSlots.WithDeferred(NodeSlots.Two(((Anchored)node).Anchor, null), 1),
        "box" => NodeSlots.One(((Box)node).Child),
        "cameraPreview" => NodeSlots.None,
        "canvas" => NodeSlots.None,
        "codeSurface" => OfferingSlots(((CodeSurface)node).Child, ((CodeSurface)node).Options, ((CodeSurface)node).Notes),
        "column" => NodeSlots.Listed(((Column)node).Children),
        "dragDismiss" => NodeSlots.One(((DragDismiss)node).Child),
        "draggable" => NodeSlots.One(((Draggable)node).Child),
        "drawing" => NodeSlots.None,
        "dropTarget" => NodeSlots.One(((DropTarget)node).Child),
        "contextTarget" => NodeSlots.One(((ContextTarget)node).Child),
        "listener" => NodeSlots.One(((Listener)node).Child),
        "rawGestureDetector" => NodeSlots.One(((RawGestureDetector)node).Child),
        "focus" => NodeSlots.One(((Focus)node).Child),
        "focusScope" => NodeSlots.One(((FocusScope)node).Child),
        "sortable" => NodeSlots.One(((Sortable)node).Child),
        "sortableItem" => NodeSlots.One(((SortableItem)node).Child),
        "dropZone" => NodeSlots.One(((DropZone)node).Child),
        "dragItem" => NodeSlots.One(((DragItem)node).Child),
        "flexible" => NodeSlots.One(((Flexible)node).Child),
        "grid" => NodeSlots.Listed(((Grid)node).Children),
        "group" => NodeSlots.One(((Group)node).Child),
        "control" => NodeSlots.One(((Control)node).Child),
        "mergeSemantics" => NodeSlots.One(((MergeSemantics)node).Child),
        "excludeSemantics" => NodeSlots.One(((ExcludeSemantics)node).Child),
        "labelPart" => NodeSlots.One(((LabelPart)node).Child),
        "borderCutout" => NodeSlots.One(((BorderCutout)node).Child),
        "descriptionPart" => NodeSlots.One(((DescriptionPart)node).Child),
        "semantics" => NodeSlots.One(((Semantics)node).Child),
        "hero" => NodeSlots.One(((Hero)node).Child),
        "hoverable" => NodeSlots.One(((Hoverable)node).Child),
        "icon" => NodeSlots.None,
        "image" => NodeSlots.None,
        "inFlow" => NodeSlots.One(((InFlow)node).Child),
        // A value for a subtree holds its one child through an element of its own; that never asks this.
        "inherited" => NodeSlots.None,
        "inView" => NodeSlots.One(((InView)node).Child),
        // The child is what the builder answers for the room the node has, which only the realizer knows,
        // in its layout pass or right after it: the slot is built when the realizer shows it.
        "layoutBuilder" => NodeSlots.WithDeferred(NodeSlots.One(null), 0),
        // The children are built in the build phase, as a stack's are: only their places wait for the layout.
        "customMultiChildLayout" => NodeSlots.Listed(((CustomMultiChildLayout)node).Children),
        "customSingleChildLayout" => NodeSlots.One(((CustomSingleChildLayout)node).LaidOutChild),
        "layoutId" => NodeSlots.One(((LayoutId)node).Child),
        "link" => NodeSlots.One(((Link)node).Child),
        "loopMotion" => NodeSlots.One(((LoopMotion)node).Child),
        "measured" => NodeSlots.One(((Measured)node).Child),
        "opacityMask" => NodeSlots.One(((OpacityMask)node).Child),
        "navigable" => NodeSlots.Listed(((Navigable)node).Rows),
        // An overlay takes no place in the flow; its child is laid out in the realizer's overlay pass,
        // and not at all while it is closed with motion, so it is built when its layer is shown.
        "overlay" => NodeSlots.WithDeferred(NodeSlots.One(null), 0),
        "pinned" => NodeSlots.One(((Pinned)node).Child),
        "liveRegion" => NodeSlots.One(((LiveRegion)node).Child),
        "positioned" => NodeSlots.One(((Positioned)node).Child),
        "presence" => NodeSlots.One(((Presence)node).Child),
        "progress" => NodeSlots.One(((Progress)node).Child),
        "pressable" => NodeSlots.One(((Pressable)node).Child),
        "row" => NodeSlots.Listed(((Row)node).Children),
        "safeArea" => NodeSlots.One(((SafeArea)node).Child),
        "scrollView" => NodeSlots.One(((ScrollView)node).Child),
        "sheetSurface" => OfferingSlots(((SheetSurface)node).Child, ((SheetSurface)node).Options, ((SheetSurface)node).Notes),
        "shortcut" => NodeSlots.One(((Shortcut)node).Child),
        "simulated" => NodeSlots.One(((Simulated)node).Child),
        "spacer" => NodeSlots.None,
        "heroPicture" => NodeSlots.None,
        "spinner" => NodeSlots.None,
        "stack" => NodeSlots.Listed(((Stack)node).Children),
        "tableViewCell" => NodeSlots.One(((TableViewCell)node).Child),
        "tableViewport" => NodeSlots.Listed(((TableViewport)node).Cells),
        "text" => NodeSlots.None,
        "textEntry" => NodeSlots.None,
        "vector" => NodeSlots.None,
        "webFrame" => NodeSlots.None,
        _ => throw new InvalidOperationException(
            $"The element engine knows no child slots for a '{node.NodeKind}' node: ChildSlots needs an arm for its kind."),
    };

    // Each arm at its own slot whether or not the node declares the ones before it, so an arm keeps its
    // slot, and its position, when a build declares another.
    private static NodeSlots EveryArm(AdaptiveNode node) => NodeSlots.Three(node.Compact, node.Medium, node.Expanded);

    // The arm the width shows, at its own slot, and the other two empty: a position in it is named as the
    // web's every-arm tree names it, so the server's data reaches it, and the browser switching from every
    // arm to one after hydration keeps the instances of the arm it shows.
    private static NodeSlots OneArm(AdaptiveNode node, float windowWidth)
    {
        var shown = node.ResolveIndex(windowWidth);
        return NodeSlots.Three(shown == 0 ? node.Compact : null, shown == 1 ? node.Medium : null,
            shown == 2 ? node.Expanded : null);
    }

    // A surface's child (the code, a sheet's grid), what it offers at its caret when it offers anything, then each note
    // it explains with: the order the layout measures them in. A code surface's and a sheet's alike (#989).
    private static NodeSlots OfferingSlots(VisualNode child, VisualNode? options, IReadOnlyList<VisualNode> notes) =>
        notes.Count == 0
            ? NodeSlots.Two(child, options)
            : options is { } offered
                ? NodeSlots.Listed([child, offered, .. notes])
                : NodeSlots.Listed([child, .. notes]);
}
