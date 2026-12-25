using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// A clip around what is being drawn, and the ones around it: what says whether a control's focus ring, drawn outside it,
/// would be seen (#2807). The browser's twin is <c>focus-ring.ts</c>, which reads the same from the page's own boxes.
/// </summary>
/// <param name="Bounds">What the clip shows, as it was laid out.</param>
/// <param name="Radii">Its corners.</param>
/// <param name="ScrollsAcross">Its content moves sideways under it, so its sides are no edge of the content.</param>
/// <param name="ScrollsDown">Its content moves up and down under it, so its top and its bottom are none either.</param>
/// <param name="Under">What draws the clip, the transforms around it composed, or null where none is.</param>
/// <param name="Around">The clip around this one, or null at the window.</param>
internal sealed record ClipRoom(Rect Bounds, CornerRadii Radii, bool ScrollsAcross, bool ScrollsDown, Matrix2D? Under,
    ClipRoom? Around)
{
    /// <summary>How far outside a control its ring reaches: 2dp of Surface, then 2dp of FocusRing (spec §01).</summary>
    private const float RingReach = 4;

    /// <summary>Layout rounds, so a side short by less than half a unit has the room.</summary>
    private const float Tolerance = 0.5f;

    /// <summary>
    /// Where the ring of a control at <paramref name="control"/> goes when it has no room outside, or null when it has:
    /// inside, on what the clips leave of the control, with the rounder of the control's corner and the clip's at each.
    /// <para>
    /// It has no room when a clip cuts it on two opposite sides, the control filling the clip from one to the other. Cut at
    /// one side, or at two that meet in a corner, the ring still goes around the control on the rest, and a ring inside a
    /// text would be drawn over its first letter.
    /// </para>
    /// <para>
    /// A clip and a control in it can stand under different transforms, and the ring is drawn under the control's, so the
    /// clips are read as the control sees them. One turned against it is the box around it there.
    /// </para>
    /// </summary>
    /// <param name="nearest">The clip around the control.</param>
    /// <param name="control">The control as it was laid out, which is where its ring is drawn.</param>
    /// <param name="under">What draws the control, the transforms around it composed, or null where none is.</param>
    /// <param name="radii">The control's corners.</param>
    public static (Rect Bounds, CornerRadii Radii)? InsideFor(ClipRoom? nearest, Rect control, Matrix2D? under, CornerRadii radii)
    {
        if (nearest is null || control.IsEmpty) return null;
        Matrix2D? back = null;
        if (under is { } drawn)
        {
            back = drawn.Invert();
            // Squashed flat, the control draws nothing, and neither does its ring.
            if (back is null) return null;
        }
        var (left, top, right, bottom) = (float.MaxValue, float.MaxValue, float.MaxValue, float.MaxValue);
        // What the content scrolls under is no edge of the content, and neither is what stands around the scroller, which the
        // content passes in the same move: a list that fills its card or the window flips no ring while it moves.
        var (movesAcross, movesDown) = (false, false);
        for (var clip = nearest; clip is not null; clip = clip.Around)
        {
            var (shows, _) = clip.SeenFrom(back);
            movesAcross |= clip.ScrollsAcross;
            movesDown |= clip.ScrollsDown;
            if (!movesAcross)
            {
                left = MathF.Min(left, control.Left - shows.Left);
                right = MathF.Min(right, shows.Right - control.Right);
            }
            if (!movesDown)
            {
                top = MathF.Min(top, control.Top - shows.Top);
                bottom = MathF.Min(bottom, shows.Bottom - control.Bottom);
            }
        }
        const float needed = RingReach - Tolerance;
        if (!(left < needed && right < needed) && !(top < needed && bottom < needed)) return null;

        var (cutLeft, cutTop) = (MathF.Max(0, -left), MathF.Max(0, -top));
        var shown = new Rect(control.Left + cutLeft, control.Top + cutTop,
            MathF.Max(0, control.Width - cutLeft - MathF.Max(0, -right)),
            MathF.Max(0, control.Height - cutTop - MathF.Max(0, -bottom)));
        for (var clip = nearest; clip is not null; clip = clip.Around)
        {
            var (shows, corners) = clip.SeenFrom(back);
            var (l, t) = (shown.Left - shows.Left, shown.Top - shows.Top);
            var (r, b) = (shows.Right - shown.Right, shows.Bottom - shown.Bottom);
            radii = new CornerRadii(
                Rounder(radii.TopLeft, corners.TopLeft, l, t), Rounder(radii.TopRight, corners.TopRight, r, t),
                Rounder(radii.BottomRight, corners.BottomRight, r, b), Rounder(radii.BottomLeft, corners.BottomLeft, l, b));
        }
        return (shown, radii);
    }

    /// <summary>The clip as what <paramref name="back"/> leads back to sees it, its corners as they are drawn: a radius of
    /// half the short side or more is a pill's, and no longer than that.</summary>
    private (Rect Bounds, CornerRadii Radii) SeenFrom(Matrix2D? back)
    {
        var radii = new RRect(Bounds, Radii).Normalized().Radii;
        if (Under is null && back is null) return (Bounds, radii);
        var seen = (Under ?? Matrix2D.Identity) * (back ?? Matrix2D.Identity);
        var scale = seen.AverageScale();
        return (seen.TransformBounds(Bounds), new CornerRadii(radii.TopLeft * scale, radii.TopRight * scale,
            radii.BottomRight * scale, radii.BottomLeft * scale));
    }

    /// <summary>The control's corner, or the clip's where that is rounder: a corner a clip of radius R rounds stands
    /// <paramref name="across"/> and <paramref name="down"/> from the clip's, and follows it at that distance.</summary>
    private static float Rounder(float corner, float clipped, float across, float down) =>
        MathF.Max(corner, clipped - MathF.Max(across, down));
}
