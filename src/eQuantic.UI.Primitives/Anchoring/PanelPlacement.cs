namespace eQuantic.UI.Primitives;

/// <summary>
/// Where an <see cref="Anchored"/> panel stands in the window, written ONCE for every realizer (#1933, #2696): which
/// side of its anchor it opens on, how tall it may be there, and how far it comes back from the window's start and end
/// edges. The browser's controller runs its transpiled twin and Photon's realizer runs this, so the two targets cannot
/// place a panel differently. What a realizer does on its own is only what it alone can: read the boxes, move the panel
/// and scroll what it holds.
/// </summary>
[TwinIsTranspiled]
public static class PanelPlacement
{
    /// <summary>The distance a panel keeps from the window's edges.</summary>
    private const float Inset = Anchored.ViewportInset;

    /// <summary>
    /// Where a panel <paramref name="extent"/> wide starts, along the line, in a window <paramref name="window"/> wide,
    /// when its placement would start it at <paramref name="start"/>: one past the end edge comes back to end at the
    /// inset, and one past the start edge, or wider than the room between the two insets, starts at the start edge's.
    /// </summary>
    public static float Across(float start, float extent, float window)
    {
        var x = start + extent > window - Inset ? window - Inset - extent : start;
        return x < Inset ? Inset : x;
    }

    /// <summary>
    /// The edges a panel at a point of its anchor (<see cref="Anchored.At"/>) stands under and over,
    /// <paramref name="at"/> down an anchor <paramref name="height"/> tall: the point itself, both of them, when it is
    /// inside the anchor, so a menu opens under the pointer or over it. A point at the anchor's bottom edge or below it
    /// hangs the panel under the whole anchor, a list under the field it is typed in, whose other side is over the
    /// anchor's top: over the point, it would cover the field.
    /// </summary>
    public static (float Top, float Bottom) Edges(float height, float at) => at >= height ? (0, at) : (at, at);

    /// <summary>
    /// Where a panel <paramref name="extent"/> tall stands down a window <paramref name="window"/> tall, and how much of
    /// that height it takes: past what it takes, what it holds scrolls.
    /// <para>
    /// It opens on the side its placement names when it fits there, <paramref name="above"/> the anchor's
    /// <paramref name="top"/> or under its <paramref name="bottom"/>, <paramref name="gap"/> away, and on the other
    /// side when it fits only there. Where it fits on neither it takes the side with more room, the one it named when
    /// they are equal, and that side's room is its height, so the anchor, a field being typed in, stays in sight. An
    /// anchor that takes more of the window than that side leaves would press the panel into a strip: the panel then
    /// stands over the anchor, against the window's edge on the side it named, with the whole window between the insets
    /// to stand in.
    /// </para>
    /// <para>
    /// A side is measured to the window's edge beyond it alone, so a panel whose anchor scrolls out of the window goes
    /// out with it.
    /// </para>
    /// </summary>
    public static (float Top, float Height) Down(float top, float bottom, bool above, float gap, float extent, float window)
    {
        var over = top - gap - Inset;
        var under = window - Inset - bottom - gap;
        var named = above ? over : under;
        var other = above ? under : over;
        var stays = extent <= named || (extent > other && named >= other);
        var goesOver = stays ? above : !above;
        var room = goesOver ? over : under;
        var height = extent;
        if (extent > room)
        {
            var seen = MathF.Min(bottom, window) - MathF.Max(top, 0);
            if (room < seen)
            {
                var whole = MathF.Max(0, MathF.Min(extent, window - 2 * Inset));
                return (above ? Inset : window - Inset - whole, whole);
            }
            height = room;
        }
        return (goesOver ? top - gap - height : bottom + gap, height);
    }
}
