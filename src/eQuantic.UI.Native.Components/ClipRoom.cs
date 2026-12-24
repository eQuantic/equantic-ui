using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// A clip around what is being drawn, and the ones around it: what says whether a control's focus ring, drawn outside it,
/// would be seen (#2807). The browser's twin is <c>focus-ring.ts</c>, which reads the same from the page's own boxes.
/// </summary>
/// <param name="Bounds">What the clip shows, on screen.</param>
/// <param name="Radii">Its corners.</param>
/// <param name="ScrollsAcross">Its content moves sideways under it, so its sides are no edge of the content.</param>
/// <param name="ScrollsDown">Its content moves up and down under it, so its top and its bottom are none either.</param>
/// <param name="Around">The clip around this one, or null at the window.</param>
internal sealed record ClipRoom(Rect Bounds, CornerRadii Radii, bool ScrollsAcross, bool ScrollsDown, ClipRoom? Around)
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
    /// </summary>
    /// <param name="nearest">The clip around the control.</param>
    /// <param name="drawn">The control on screen, where the clips are.</param>
    /// <param name="control">The control as it was laid out, which is where its ring is drawn.</param>
    /// <param name="radii">The control's corners.</param>
    public static (Rect Bounds, CornerRadii Radii)? InsideFor(ClipRoom? nearest, Rect drawn, Rect control, CornerRadii radii)
    {
        if (nearest is null || drawn.IsEmpty) return null;
        var (left, top, right, bottom) = (float.MaxValue, float.MaxValue, float.MaxValue, float.MaxValue);
        for (var clip = nearest; clip is not null; clip = clip.Around)
        {
            if (!clip.ScrollsAcross)
            {
                left = MathF.Min(left, drawn.Left - clip.Bounds.Left);
                right = MathF.Min(right, clip.Bounds.Right - drawn.Right);
            }
            if (!clip.ScrollsDown)
            {
                top = MathF.Min(top, drawn.Top - clip.Bounds.Top);
                bottom = MathF.Min(bottom, clip.Bounds.Bottom - drawn.Bottom);
            }
        }
        const float needed = RingReach - Tolerance;
        if (!(left < needed && right < needed) && !(top < needed && bottom < needed)) return null;

        var (cutLeft, cutTop) = (MathF.Max(0, -left), MathF.Max(0, -top));
        var (cutRight, cutBottom) = (MathF.Max(0, -right), MathF.Max(0, -bottom));
        var shown = new Rect(drawn.Left + cutLeft, drawn.Top + cutTop,
            MathF.Max(0, drawn.Width - cutLeft - cutRight), MathF.Max(0, drawn.Height - cutTop - cutBottom));
        for (var clip = nearest; clip is not null; clip = clip.Around)
        {
            var (l, t) = (shown.Left - clip.Bounds.Left, shown.Top - clip.Bounds.Top);
            var (r, b) = (clip.Bounds.Right - shown.Right, clip.Bounds.Bottom - shown.Bottom);
            radii = new CornerRadii(
                Rounder(radii.TopLeft, clip.Radii.TopLeft, l, t), Rounder(radii.TopRight, clip.Radii.TopRight, r, t),
                Rounder(radii.BottomRight, clip.Radii.BottomRight, r, b), Rounder(radii.BottomLeft, clip.Radii.BottomLeft, l, b));
        }

        // Back from the screen to where the control was laid out.
        var (across, down) = (control.Width / drawn.Width, control.Height / drawn.Height);
        return (new Rect(control.Left + cutLeft * across, control.Top + cutTop * down, shown.Width * across,
            shown.Height * down), radii);
    }

    /// <summary>The control's corner, or the clip's where that is rounder: a corner a clip of radius R rounds stands
    /// <paramref name="across"/> and <paramref name="down"/> from the clip's, and follows it at that distance.</summary>
    private static float Rounder(float corner, float clipped, float across, float down) =>
        MathF.Max(corner, clipped - MathF.Max(across, down));
}
