namespace eQuantic.UI.Primitives;

/// <summary>
/// What two fingers on a trackpad did since their gesture began (#1662), at one <see cref="PointerEvent"/>: Flutter's
/// <c>PointerPanZoomUpdateEvent</c>. A viewer moves its content by <see cref="PanDelta"/>, or keeps what it was at the start
/// and applies the whole gesture to it.
/// </summary>
/// <param name="Pan">How far the gesture carried the content since its start, in dp, right and down positive: at the speed
/// and in the direction the person chose for scrolling. The opposite of <see cref="PointerEvent.ScrollDelta"/>, which points
/// at the content's end.</param>
/// <param name="PanDelta">How far it carried it since the gesture's previous event.</param>
/// <param name="Scale">How many times larger the gesture made the content since its start: 1 at first, more as the fingers
/// part, less as they close.</param>
/// <param name="Rotation">How far the gesture turned it since its start, in radians clockwise, as a <c>Canvas</c>'s angles
/// are. Only Safari tells it among the browsers.</param>
[TwinIsTranspiled]
public readonly record struct PanZoomReading(Point Pan, Point PanDelta, float Scale, float Rotation)
{
    /// <summary>What every other event reads, and a gesture at its start: nothing moved, turned or scaled.</summary>
    public static PanZoomReading None => new(Point.Zero, Point.Zero, 1f, 0f);

    /// <summary>
    /// The reading after one step more: carried by (<paramref name="across"/>, <paramref name="down"/>) dp, made
    /// <paramref name="scale"/> times larger and turned by <paramref name="rotation"/> radians. For the realizers, which hear a
    /// platform tell steps: an app reads the result.
    /// </summary>
    public PanZoomReading Next(float across, float down, float scale, float rotation) =>
        new(new Point(Pan.X + across, Pan.Y + down), new Point(across, down), Scale * scale, Rotation + rotation);
}
