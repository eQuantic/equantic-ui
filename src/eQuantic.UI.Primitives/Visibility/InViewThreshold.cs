namespace eQuantic.UI.Primitives;

/// <summary>
/// What an <see cref="InView.Threshold"/> asks of its child, written ONCE for every realizer (#3351): the part of the
/// child that has to be on screen, which is less than the threshold for a child larger than the surface it scrolls in.
/// The browser's observer runs its transpiled twin and Photon's realizer runs this, so the two targets cannot report a
/// child at different moments. What a realizer does on its own is only what it alone can: read the boxes.
/// </summary>
[TwinIsTranspiled]
public static class InViewThreshold
{
    /// <summary>What a surface is taken to be short of itself, in pixels: a length laid out on a fraction of one is
    /// rounded on its way here, and a child that fills the surface has to reach a threshold of 1.</summary>
    private const float Rounding = 1;

    /// <summary>
    /// The part of its own area a child <paramref name="width"/> by <paramref name="height"/> has to show, on a surface
    /// <paramref name="across"/> by <paramref name="down"/>: the <paramref name="threshold"/> itself where the child fits,
    /// and otherwise that part of the most the surface can show of it.
    /// <para>
    /// It is asked of each axis and not of the surface's area, since a column narrower than the window never covers half
    /// of it however tall it is. A surface of no size asks nothing less: it shows nothing.
    /// </para>
    /// </summary>
    public static float Needed(float threshold, float width, float height, float across, float down) =>
        threshold * MostOf(width, across) * MostOf(height, down);

    /// <summary>The most of a length that shows in a room, as a part of it.</summary>
    private static float MostOf(float length, float room) =>
        room > Rounding && room < length ? (room - Rounding) / length : 1;
}
