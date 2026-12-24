using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The focus ring of the control whose subtree is being drawn, which is that control's alone (#2830). A
/// <see cref="Pressable"/>'s is around the first box under it, with its corners, and at the end of its subtree around what
/// it holds when that has no box. Anything else that takes the focus, a slider, a row of tabs, a table, is rung around
/// itself, with the corners of a box that fills it: its first box is a part of it, the first tab or a cell. A ring with no
/// room outside the control is drawn at the end of the subtree too, over what the control holds (#2807).
/// </summary>
/// <param name="around">The control's own bounds when the ring is around itself, or null for a pressable.</param>
/// <param name="room">The clips around the control, or null for a pictured focus, whose ring is always outside: the browser
/// draws a picture before anything measures what is around it.</param>
internal sealed class PendingRing(Rect? around, ClipRoom? room)
{
    /// <summary>Whether a box at <paramref name="bounds"/>, drawn under the control, is the one the ring goes around.</summary>
    public bool GoesAround(Rect bounds) => !Placed && (around is not { } own || own == bounds);

    /// <summary>The clips around the control the ring is asked about.</summary>
    public ClipRoom? Room { get; } = room;

    /// <summary>Whether something of the control has said where the ring goes.</summary>
    public bool Placed { get; set; }

    /// <summary>Where the ring goes inside the control, or null when it was drawn outside.</summary>
    public (Rect Bounds, CornerRadii Radii)? Inside { get; set; }
}
