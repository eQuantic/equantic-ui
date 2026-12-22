using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// A <see cref="DropTarget"/>, where the frame drew it (#1216): what the host answers files carried over the window
/// and dropped on it by. <see cref="Visible"/> is the part of the box the clips leave, which a drop lands on.
/// </summary>
/// <param name="Bounds">The box on screen, whole.</param>
/// <param name="Visible">The part of it on screen.</param>
/// <param name="Element">Its position, which tells the same target apart from one frame to the next.</param>
/// <param name="Node">The target.</param>
internal readonly record struct DropRegion(Rect Bounds, Rect Visible, Element Element, DropTarget Node);
