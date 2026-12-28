namespace eQuantic.UI.Primitives;

/// <summary>
/// What two or more fingers did to the content under them since their gesture began (#1663), as a <see cref="Scalable"/>
/// and a <see cref="ScaleGestureRecognizer"/> tell it, in the box they are over. It carries the content with the fingers
/// exactly: a point that was at <c>p</c> as the gesture began is at
/// <c>Focal + Scale * Turned(p - (Focal - Pan))</c> now.
/// </summary>
/// <param name="Focal">Where the point of the content that was between the fingers at the start is now, or the one that was
/// under the cursor on a trackpad. The gesture scales and turns the content about it.</param>
/// <param name="Pan">How far that point went since the start, in dp, right and down positive.</param>
/// <param name="Scale">How many times larger the gesture made the content: 1 at the start, more as the fingers part, less
/// as they close.</param>
/// <param name="Rotation">How far the gesture turned it, in radians clockwise, as a <c>Canvas</c>'s angles are.</param>
[TwinIsTranspiled]
public readonly record struct ScaleReading(Point Focal, Point Pan, float Scale, float Rotation)
{
    /// <summary>
    /// The transform of a box this gesture is carrying: what puts under the fingers what was under them as it began.
    /// <paramref name="transform"/> is the box's as the gesture began, and <paramref name="box"/> where the box lies in the
    /// <see cref="Scalable"/> without a transform, from its top left. A <see cref="BoxStyle.Transform"/> takes the answer. An
    /// app that keeps the content within some size answers with a reading whose <see cref="Scale"/> it held there.
    /// </summary>
    public Transform2D ApplyTo(Transform2D transform, Rect box)
    {
        var before = transform.Resolved(box.Width, box.Height);
        var (middleX, middleY) = (box.X + box.Width / 2, box.Y + box.Height / 2);
        var across = middleX + before.TranslateX - (Focal.X - Pan.X);
        var down = middleY + before.TranslateY - (Focal.Y - Pan.Y);
        var (cos, sin) = (MathF.Cos(Rotation) * Scale, MathF.Sin(Rotation) * Scale);
        return new Transform2D(
            Focal.X + across * cos - down * sin - middleX,
            Focal.Y + across * sin + down * cos - middleY,
            before.RotationDegrees + Rotation * (180 / MathF.PI),
            before.ScaleX * Scale,
            before.ScaleY * Scale);
    }

    /// <summary>
    /// The reading after one step more: what was at <paramref name="from"/> went to <paramref name="to"/>, made
    /// <paramref name="scale"/> times larger and turned by <paramref name="turn"/> radians about it.
    /// </summary>
    internal ScaleReading Next(Point from, Point to, float scale, float turn)
    {
        var (across, down) = (Focal.X - from.X, Focal.Y - from.Y);
        var (cos, sin) = (MathF.Cos(turn) * scale, MathF.Sin(turn) * scale);
        var focal = new Point(to.X + across * cos - down * sin, to.Y + across * sin + down * cos);
        return new ScaleReading(focal, new Point(Pan.X + focal.X - Focal.X, Pan.Y + focal.Y - Focal.Y),
            Scale * scale, Rotation + turn);
    }
}
