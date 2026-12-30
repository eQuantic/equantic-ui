using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// A <see cref="TableViewport"/>'s window, where the host routes the wheel, a finger's pan and a
/// scrollbar press to the scroll model the viewport carries. <paramref name="Visible"/> is the part of
/// <paramref name="Bounds"/> on screen, which is all a press can land on: null where nothing clips it, and empty where
/// nothing of it shows, since a component can ask for a node in one of its cells there (#676).
/// </summary>
public readonly record struct TableRegion(Rect Bounds, TableViewport Viewport, Element Element, Rect? Visible = null)
{
    /// <summary>Where the grid stood when the frame drew it.</summary>
    internal TableOffset Drawn { get; init; }

    /// <summary>How much of the window the pinned columns and rows hold still, across and down.</summary>
    internal Size Pinned { get; init; }
}
