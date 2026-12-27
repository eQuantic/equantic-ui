using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The focus ring of the control whose subtree is being drawn, which is that control's alone and goes around all of it
/// (#2830): a row is rung whole, and not around its first picture, nor around a button it holds. The box that fills the
/// control gives the ring its corners, and the ring is drawn where that box is, moved by the box's own transform. Drawn
/// outside, it is drawn before what the box holds, so a badge at the box's corner is over it. With no room there it is drawn
/// at the end of the subtree, over what the control holds (#2807).
/// </summary>
/// <param name="around">The control, as it was laid out. A <see cref="Pressable"/> is as large as its child, which is what
/// the web draws the ring on.</param>
/// <param name="room">The clips around the control, or null for a pictured focus, whose ring is always outside: the browser
/// draws a picture before anything measures what is around it.</param>
internal sealed class PendingRing(Rect around, ClipRoom? room)
{
    /// <summary>The control, as it was laid out, until the box that fills it says how large a state draws it (#2569).</summary>
    public Rect Around { get; set; } = around;

    /// <summary>The clips around the control the ring is asked about.</summary>
    public ClipRoom? Room { get; } = room;

    /// <summary>Whether a box that fills the control has said where the ring goes.</summary>
    public bool Placed { get; set; }

    /// <summary>Where the ring goes inside the control, or null when it was drawn outside.</summary>
    public (Rect Bounds, CornerRadii Radii)? Inside { get; set; }

    /// <summary>What draws the box the ring inside goes in, the transforms around it composed, or null where none is.</summary>
    public Matrix2D? Under { get; set; }
}
