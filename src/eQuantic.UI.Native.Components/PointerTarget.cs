using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// One node of a frame as the listeners' hit test sees it (#1562), in paint order: what the web's
/// <c>elementsFromPoint</c> is to the browser's controller. A <see cref="Listener"/> entry hears, a
/// <see cref="Detector"/> entry offers the pointer to its recognizers (#1563), and both are hit by the same rule; a
/// <see cref="Solid"/> one draws or answers and so is hit (<see cref="ListenerHits"/>). A <see cref="Holder"/>, which takes
/// what is carried to it (a drop zone, a sortable list, a target for files), is found by that rule too (#2834), so what
/// takes a drop is what a press there would reach.
/// </summary>
/// <param name="Bounds">The node's box on screen, whole: a listener's positions are measured from it.</param>
/// <param name="Visible">The part of it the clips leave, which a pointer lands on.</param>
/// <param name="End">The index past the node's subtree in the frame's entries: what lies between is inside it.</param>
/// <param name="Solid">Whether the node painted something of its own or registered input.</param>
/// <param name="Hears">The listener, the gesture detector or the holder this entry is, or null for any other node.</param>
/// <param name="Element">Its position, by which a pointer followed from its down finds it in a later frame.</param>
/// <param name="Scrim">Whether it is what an open anchored panel puts under itself to hear a press outside it, which is no
/// part of a carry: the item was picked up already (<see cref="PointerTargets.Scrim"/>).</param>
/// <param name="WrittenAt">The entry that keeps its place in the tree, where the node is painted elsewhere
/// (<see cref="PointerTargets.KeepPlace"/>), or null.</param>
internal readonly record struct PointerTarget(
    Rect Bounds, Rect Visible, int End, bool Solid, VisualNode? Hears, Element? Element, bool Scrim = false,
    int? WrittenAt = null)
{
    /// <summary>The listener this entry is, or null.</summary>
    public Listener? Listener => Hears as Listener;

    /// <summary>The gesture detector this entry is, or null.</summary>
    public RawGestureDetector? Detector => Hears as RawGestureDetector;

    /// <summary>Whether this entry takes what is carried to it.</summary>
    public bool Holder => Hears is DropZone or Sortable or DropTarget;

    /// <summary>
    /// How the entry is hit when it hears the pointer: null for a node that hears nothing. A holder is translucent, as
    /// Flutter's <c>DragTarget</c> is: it is reached wherever nothing stands over it, painted or not, and what is behind
    /// it is hidden only by what it holds. So it changes nothing of what a listener or a detector hears.
    /// </summary>
    public HitTestBehavior? Behavior =>
        Listener?.Behavior ?? Detector?.Behavior ?? (Holder ? HitTestBehavior.Translucent : null);

    /// <summary>Whether <paramref name="node"/> hears the pointer or takes what is carried.</summary>
    public static bool IsFor(VisualNode node) => node is Primitives.Listener or RawGestureDetector or DropZone or Sortable or DropTarget;

    /// <summary>Whether a frame's targets start at <paramref name="node"/>: at what an entry is for, and at a control, which a
    /// press finds in the same nodes (#2602).</summary>
    public static bool Starts(VisualNode node) => IsFor(node) || node is Control;
}
