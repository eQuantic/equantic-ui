namespace eQuantic.UI.Primitives;

/// <summary>
/// How far a view scrolls to bring a node into view, written ONCE for every realizer (#676). The browser runs its
/// transpiled twin and Photon runs this, so a node lands in the same place on both. What a realizer does on its own is
/// only what it alone can: read the boxes, take what is pinned out of the room, and move the view.
/// </summary>
[TwinIsTranspiled]
public static class ScrollReveal
{
    /// <summary>
    /// The distance the view scrolls on one axis, toward the content's end when positive, for a node that stands from
    /// <paramref name="start"/> to <paramref name="end"/> in a room from <paramref name="roomStart"/> to
    /// <paramref name="roomEnd"/>, all four in one space and in reading order. The view holds it to what its content can
    /// scroll.
    /// </summary>
    public static float Distance(float start, float end, float roomStart, float roomEnd, ScrollAlignment alignment)
    {
        var toStart = start - roomStart;
        var toEnd = end - roomEnd;
        return alignment switch
        {
            ScrollAlignment.Start => toStart,
            ScrollAlignment.Center => (toStart + toEnd) / 2,
            ScrollAlignment.End => toEnd,
            _ => Least(toStart, toEnd),
        };
    }

    /// <summary>
    /// The least move that shows the node: none for one that is whole in the room or that fills it, and otherwise the
    /// nearer of the two that bring an edge to an edge. For a node smaller than the room that is the edge it is cut at,
    /// and for a larger one the edge past which the room stands empty.
    /// </summary>
    private static float Least(float toStart, float toEnd)
    {
        if (toStart < 0 && toEnd < 0) return MathF.Max(toStart, toEnd);
        if (toStart > 0 && toEnd > 0) return MathF.Min(toStart, toEnd);
        return 0;
    }
}
