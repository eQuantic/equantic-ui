using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// One node of a frame as the hit test sees it (#1562, #2923), in paint order: what the web's
/// <c>elementsFromPoint</c> is to the browser's controller. A <see cref="Listener"/> entry hears, a
/// <see cref="Detector"/> entry offers the pointer to its recognizers (#1563), and both are hit by the same rule; a
/// <see cref="Solid"/> one draws or answers and so is hit (<see cref="ListenerHits"/>), and keeps the pointer from what it
/// is drawn over.
/// </summary>
/// <param name="Bounds">The node's box on screen, whole: a listener's positions are measured from it.</param>
/// <param name="Visible">The part of it the clips leave, which a pointer lands on.</param>
/// <param name="End">The index past the node's subtree in the frame's entries: what lies between is inside it.</param>
/// <param name="Solid">Whether the node painted something of its own or registered input.</param>
/// <param name="Listener">The listener this entry is, or null.</param>
/// <param name="Detector">The gesture detector this entry is, or null.</param>
/// <param name="Element">Its position, by which a pointer followed from its down finds it in a later frame.</param>
/// <param name="Around">The index of the entry the node stands in, or -1 for a layer's root: the entry open around it in the
/// walk, and for fixed chrome, painted at the end of its layer, the one it is written in.</param>
/// <param name="Scrim">Whether it is what an open anchored panel puts under itself to hear a press outside it
/// (<see cref="PointerTargets.Scrim"/>), which keeps nothing from an item that is carried.</param>
internal readonly record struct PointerTarget(
    Rect Bounds, Rect Visible, int End, bool Solid, Listener? Listener, RawGestureDetector? Detector, Element? Element, int Around,
    bool Scrim)
{
    /// <summary>How the entry is hit when it hears the pointer, a listener or a detector: null for any other node.</summary>
    public HitTestBehavior? Behavior => Listener?.Behavior ?? Detector?.Behavior;
}
