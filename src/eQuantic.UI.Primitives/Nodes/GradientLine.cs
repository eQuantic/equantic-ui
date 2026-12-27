namespace eQuantic.UI.Primitives;

/// <summary>
/// The line a <see cref="LinearGradient"/> runs along, and so where its offsets 0 and 1 stand: toward a side or
/// a corner of the box (<see cref="GradientDirection"/>, which converts to one, and the default is
/// <see cref="GradientDirection.ToRight"/>), at an angle (<see cref="Angle"/>), or between two points of the box
/// (<see cref="Between"/>), Flutter's <c>begin</c> and <c>end</c>.
/// <para>
/// A value with a kind, its numbers and the factories that set them, as <see cref="RadialExtent"/> is.
/// </para>
/// </summary>
[ZeroConstructs("vocabulary.ts: a bare `new GradientLine()` is the direction kind toward right, the angle 0 and both points at the origin.")]
public readonly record struct GradientLine
{
    private GradientLine(GradientLineKind kind, GradientDirection direction, float degrees, Point start, Point end)
    {
        Kind = kind;
        Direction = direction;
        Degrees = degrees;
        Start = start;
        End = end;
    }

    /// <summary>Which of the three forms this is.</summary>
    public GradientLineKind Kind { get; }

    /// <summary>The side or corner, for <see cref="GradientLineKind.Direction"/>.</summary>
    public GradientDirection Direction { get; }

    /// <summary>The angle in degrees clockwise from "toward the top", for <see cref="GradientLineKind.Angle"/>.</summary>
    public float Degrees { get; }

    /// <summary>Where offset 0 stands, as fractions of the box, for <see cref="GradientLineKind.Between"/>.</summary>
    public Point Start { get; }

    /// <summary>Where offset 1 stands, as fractions of the box, for <see cref="GradientLineKind.Between"/>.</summary>
    public Point End { get; }

    /// <summary>
    /// A line at <paramref name="degrees"/> clockwise from "toward the top", so 0 runs bottom to top and 90 left
    /// to right, through the box's centre and long enough that its ends touch the box's corners: CSS's
    /// <c>linear-gradient(30deg, …)</c>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">An angle that is not a finite number, or past a million.</exception>
    public static GradientLine Angle(float degrees) => OpacityGradient.Holds(degrees)
        ? new(GradientLineKind.Angle, default, degrees, default, default)
        : throw new ArgumentOutOfRangeException(nameof(degrees), degrees,
            "A gradient's angle is a finite number of degrees, clockwise from toward the top, at most a million either way.");

    /// <summary>
    /// A line from <paramref name="start"/> to <paramref name="end"/>, both as fractions of the box, so (0, 0)
    /// to (1, 1) runs from the top-left corner to the bottom-right one. A colour is the same along each line
    /// perpendicular to it, measured on the box as it is drawn.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A point that is not finite, or one point given twice.</exception>
    public static GradientLine Between(Point start, Point end)
    {
        if (!Holds(start))
            throw new ArgumentOutOfRangeException(nameof(start), start, BetweenPoint);
        if (!Holds(end))
            throw new ArgumentOutOfRangeException(nameof(end), end, BetweenPoint);
        if (start == end)
            throw new ArgumentOutOfRangeException(nameof(end), end,
                "A gradient's line needs two different points: between one point and itself there is no direction to change along.");
        return new(GradientLineKind.Between, default, 0, start, end);
    }

    /// <summary>A side or a corner as a line.</summary>
    public static implicit operator GradientLine(GradientDirection direction) =>
        new(GradientLineKind.Direction, direction, 0, default, default);

    /// <summary>
    /// The two ends of the line on a box of <paramref name="box"/>, in the box's own coordinates, placed as the
    /// web's CSS places them: where the offsets 0 and 1 stand.
    /// <para>
    /// A side runs edge to edge. A corner does not run corner to corner: CSS's corner keywords (CSS Images,
    /// "magic corners") turn the line until it is perpendicular to the diagonal through the OTHER two corners, so
    /// the gradient's middle passes through those two corners, and its ends are where the lines through the named
    /// corners meet it. On a square box the two rules agree. On a 400 by 240 box they do not: corner to corner
    /// put the top-right corner 73.5% of the way along, where Chromium 156 draws it at 50%.
    /// </para>
    /// </summary>
    [ServerOnly]
    public (Point Start, Point End) Across(Size box) => Kind switch
    {
        GradientLineKind.Angle => AtAngle(Degrees, box),
        GradientLineKind.Between => (new Point(Start.X * box.Width, Start.Y * box.Height),
            new Point(End.X * box.Width, End.Y * box.Height)),
        _ => Toward(Direction, box),
    };

    private const string BetweenPoint =
        "A gradient's point is a finite fraction of the box on each axis, at most a million either way.";

    private static bool Holds(Point point) => OpacityGradient.Holds(point.X) && OpacityGradient.Holds(point.Y);

    /// <summary>Through the centre along (sin θ, −cos θ), with the length |W·sin θ| + |H·cos θ| that makes its ends
    /// touch the corners.</summary>
    private static (Point Start, Point End) AtAngle(float degrees, Size box)
    {
        var (sin, cos) = MathF.SinCos(degrees * MathF.PI / 180);
        var length = MathF.Abs(box.Width * sin) + MathF.Abs(box.Height * cos);
        var half = new Point(sin * length / 2, -cos * length / 2);
        var centre = new Point(box.Width / 2, box.Height / 2);
        return (new Point(centre.X - half.X, centre.Y - half.Y), new Point(centre.X + half.X, centre.Y + half.Y));
    }

    private static (Point Start, Point End) Toward(GradientDirection direction, Size box)
    {
        var (w, h) = (box.Width, box.Height);
        return direction switch
        {
            GradientDirection.ToRight => (new Point(0, 0), new Point(w, 0)),
            GradientDirection.ToBottom => (new Point(0, 0), new Point(0, h)),
            GradientDirection.ToLeft => (new Point(w, 0), new Point(0, 0)),
            GradientDirection.ToTop => (new Point(0, h), new Point(0, 0)),
            GradientDirection.ToBottomRight => Corner(box, towardRight: true, towardBottom: true),
            GradientDirection.ToBottomLeft => Corner(box, towardRight: false, towardBottom: true),
            GradientDirection.ToTopRight => Corner(box, towardRight: true, towardBottom: false),
            _ => Corner(box, towardRight: false, towardBottom: false),
        };
    }

    /// <summary>
    /// Toward one corner. The line runs through the centre, along (h, w) toward the bottom right, the
    /// perpendicular of the diagonal from the bottom-left corner to the top-right one, and half of it is the
    /// half-diagonal's projection on it: w·h / √(w² + h²). The other corners are the same line mirrored.
    /// </summary>
    private static (Point Start, Point End) Corner(Size box, bool towardRight, bool towardBottom)
    {
        var (w, h) = (box.Width, box.Height);
        var center = new Point(w / 2, h / 2);
        var squared = w * w + h * h;
        // A box with no area has no diagonal: the line is a point, and the gradient its first stop.
        if (squared <= 0) return (center, center);

        // (h, w) scaled by w·h / (w² + h²): the half-line from the centre to the end.
        var dx = w * h * h / squared;
        var dy = w * w * h / squared;
        if (!towardRight) dx = -dx;
        if (!towardBottom) dy = -dy;
        return (new Point(center.X - dx, center.Y - dy), new Point(center.X + dx, center.Y + dy));
    }
}
