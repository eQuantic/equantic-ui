namespace eQuantic.UI.Primitives;

/// <summary>
/// How large a <see cref="RadialOpacityGradient"/>'s or a <see cref="RadialGradient"/>'s ellipse is (#1938, #2528):
/// a fraction of the box on each axis, dp on each axis, or one of the four sizes CSS Images 3 names, measured from
/// the ellipse's centre, as an ellipse or as a circle. The default is <see cref="FarthestCorner"/>, CSS's.
/// <para>
/// A value with a kind, two numbers and the factories that set them, as <see cref="TileLength"/> is: a
/// closed set of cases with no data of their own would be an enum, and two of them carry a pair.
/// </para>
/// </summary>
[ZeroConstructs("vocabulary.ts: a bare `new RadialExtent()` is the farthest corner, kind and both radii at their defaults.")]
public readonly record struct RadialExtent
{
    private RadialExtent(RadialExtentKind kind, float x, float y)
    {
        Kind = kind;
        X = x;
        Y = y;
    }

    /// <summary>Which size this is.</summary>
    public RadialExtentKind Kind { get; }

    /// <summary>The horizontal radius, as a fraction of the box's width for <see cref="RadialExtentKind.Fraction"/>
    /// and in dp for <see cref="RadialExtentKind.Dp"/>. Zero for the named sizes.</summary>
    public float X { get; }

    /// <summary>The vertical radius, as a fraction of the box's height for <see cref="RadialExtentKind.Fraction"/>
    /// and in dp for <see cref="RadialExtentKind.Dp"/>. Zero for the named sizes.</summary>
    public float Y { get; }

    /// <summary>The ellipse that reaches the side closest to the centre on each axis.</summary>
    public static RadialExtent ClosestSide => new(RadialExtentKind.ClosestSide, 0, 0);

    /// <summary>The ellipse that reaches the side farthest from the centre on each axis.</summary>
    public static RadialExtent FarthestSide => new(RadialExtentKind.FarthestSide, 0, 0);

    /// <summary>The ellipse that reaches the closest corner, in the proportions of <see cref="ClosestSide"/>.</summary>
    public static RadialExtent ClosestCorner => new(RadialExtentKind.ClosestCorner, 0, 0);

    /// <summary>The ellipse that reaches the farthest corner, in the proportions of <see cref="FarthestSide"/>:
    /// what <c>default</c> is.</summary>
    public static RadialExtent FarthestCorner => new(RadialExtentKind.FarthestCorner, 0, 0);

    /// <summary>The circle that reaches the closest side: CSS's <c>circle closest-side</c>.</summary>
    public static RadialExtent ClosestSideCircle => new(RadialExtentKind.ClosestSideCircle, 0, 0);

    /// <summary>The circle that reaches the farthest side: CSS's <c>circle farthest-side</c>.</summary>
    public static RadialExtent FarthestSideCircle => new(RadialExtentKind.FarthestSideCircle, 0, 0);

    /// <summary>The circle that reaches the closest corner: CSS's <c>circle closest-corner</c>.</summary>
    public static RadialExtent ClosestCornerCircle => new(RadialExtentKind.ClosestCornerCircle, 0, 0);

    /// <summary>The circle that reaches the farthest corner: CSS's <c>circle farthest-corner</c>.</summary>
    public static RadialExtent FarthestCornerCircle => new(RadialExtentKind.FarthestCornerCircle, 0, 0);

    /// <summary>
    /// The two radii in dp of the ellipse centred at <paramref name="center"/>, given as fractions of a box of
    /// <paramref name="box"/>, as CSS Images 3 sizes it; a circle answers its radius twice. A radius is zero where
    /// the centre sits on a side that <see cref="RadialExtentKind.ClosestSide"/> reaches: CSS's degenerate ellipse,
    /// where the gradient is the last stop's everywhere off the centre line. The distances to the sides are
    /// distances, so a centre outside the box reaches the side nearest it as far away as it is, as Chrome draws it
    /// (measured): a negative radius was a radius of nothing to Photon, which drew the last stop everywhere.
    /// </summary>
    [ServerOnly]
    public Size RadiiOn(Point center, Size box)
    {
        var x = center.X * box.Width;
        var y = center.Y * box.Height;
        var (left, right) = (MathF.Abs(x), MathF.Abs(box.Width - x));
        var (top, bottom) = (MathF.Abs(y), MathF.Abs(box.Height - y));
        var closest = new Size(MathF.Min(left, right), MathF.Min(top, bottom));
        var farthest = new Size(MathF.Max(left, right), MathF.Max(top, bottom));
        return Kind switch
        {
            RadialExtentKind.Fraction => new Size(X * box.Width, Y * box.Height),
            RadialExtentKind.Dp => new Size(X, Y),
            RadialExtentKind.ClosestSide => closest,
            RadialExtentKind.FarthestSide => farthest,
            RadialExtentKind.ClosestCorner => new Size(closest.Width * MathF.Sqrt(2), closest.Height * MathF.Sqrt(2)),
            RadialExtentKind.ClosestSideCircle => Circle(MathF.Min(closest.Width, closest.Height)),
            RadialExtentKind.FarthestSideCircle => Circle(MathF.Max(farthest.Width, farthest.Height)),
            RadialExtentKind.ClosestCornerCircle => Circle(MathF.Sqrt(closest.Width * closest.Width + closest.Height * closest.Height)),
            RadialExtentKind.FarthestCornerCircle => Circle(MathF.Sqrt(farthest.Width * farthest.Width + farthest.Height * farthest.Height)),
            _ => new Size(farthest.Width * MathF.Sqrt(2), farthest.Height * MathF.Sqrt(2)),
        };

        static Size Circle(float radius) => new(radius, radius);
    }

    /// <summary>Radii that are fractions of the box's width and height: <c>Fraction(0.7f, 0.7f)</c> reaches 70% of
    /// each side from the centre.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A fraction that is not a finite number above 0 and at most
    /// <see cref="OpacityGradient.MaxMagnitude"/>.</exception>
    public static RadialExtent Fraction(float x, float y) =>
        new(RadialExtentKind.Fraction, Positive(x, nameof(x)), Positive(y, nameof(y)));

    /// <summary>Radii in dp on each axis.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A radius that is not a finite number above 0 and at most
    /// <see cref="OpacityGradient.MaxMagnitude"/>.</exception>
    public static RadialExtent Dp(float x, float y) =>
        new(RadialExtentKind.Dp, Positive(x, nameof(x)), Positive(y, nameof(y)));

    private static float Positive(float radius, string parameter) => radius > 0 && OpacityGradient.Holds(radius)
        ? radius
        : throw new ArgumentOutOfRangeException(parameter, radius,
            "An ellipse's radius is a finite number above 0 and at most a million: a radius of nothing has no ellipse to fade along.");
}
