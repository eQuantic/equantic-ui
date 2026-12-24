using eQuantic.UI.Primitives;
namespace eQuantic.UI.Native.Engine;

public enum PaintKind : byte
{
    Solid = 0,
    LinearGradient = 1,

    /// <summary>Two-stop ELLIPTICAL radial — the spotlight/glow fill. Reuses the linear gradient's
    /// slots (center in <see cref="Paint.GradientStart"/>, radii in <see cref="Paint.GradientEnd"/>),
    /// so it cost the display list and the uniform block nothing.</summary>
    RadialGradient = 2,
}

/// <summary>
/// How a shape is filled. A struct, so display lists stay arena-friendly: a solid and a gradient of two stops at its
/// ends are held in it, and a gradient of any other stops holds its <see cref="Stops"/>, made once and kept (#2528).
/// Gradient colors interpolate in sRGB space (the CSS/Skia default look), straight or premultiplied
/// as <see cref="Interpolation"/> says, then convert to linear for blending — the shader does the same.
/// </summary>
public readonly record struct Paint
{
    public PaintKind Kind { get; init; }

    /// <summary>Solid fill color (also gradient START color for <see cref="PaintKind.LinearGradient"/>).</summary>
    public Color Color { get; init; }

    /// <summary>Gradient end color.</summary>
    public Color EndColor { get; init; }

    /// <summary>Gradient axis, in the shape's LOCAL coordinate space. For
    /// <see cref="PaintKind.RadialGradient"/> these carry the CENTER and the (x, y) RADII instead —
    /// the same four floats, reinterpreted, so no new storage exists on either side of the seam.</summary>
    public Point GradientStart { get; init; }
    public Point GradientEnd { get; init; }

    /// <summary>How the two stops mix (#1956). A solid paint has no stops to mix.</summary>
    public GradientInterpolation Interpolation { get; init; }

    /// <summary>The stops of a gradient that is not two stops at its ends, read from their texture; null for every
    /// other paint. <see cref="Color"/> and <see cref="EndColor"/> are then the first and the last of them.</summary>
    public ColorStops? Stops { get; init; }

    /// <summary>A linear gradient through <paramref name="stops"/> from <paramref name="start"/> (offset 0) to
    /// <paramref name="end"/> (offset 1), in LOCAL space.</summary>
    public static Paint Linear(Point start, Point end, ColorStops stops, GradientInterpolation interpolation) =>
        Linear(start, end, stops[0].Color, stops[stops.Count - 1].Color, interpolation) with { Stops = stops };

    /// <summary>An elliptical radial gradient through <paramref name="stops"/>, offset 0 at <paramref name="center"/>
    /// and 1 on the ellipse, in LOCAL space.</summary>
    public static Paint Radial(Point center, float radiusX, float radiusY, ColorStops stops,
        GradientInterpolation interpolation) =>
        Radial(center, radiusX, radiusY, stops[0].Color, stops[stops.Count - 1].Color, interpolation) with { Stops = stops };

    public static Paint Solid(Color color) => new() { Kind = PaintKind.Solid, Color = color };

    /// <summary>A two-stop linear gradient from <paramref name="start"/> to <paramref name="end"/>, in LOCAL
    /// space, its stops mixed as <paramref name="interpolation"/> says: the caller names the target's rule.</summary>
    public static Paint Linear(Point start, Point end, Color from, Color to, GradientInterpolation interpolation) => new()
    {
        Kind = PaintKind.LinearGradient,
        GradientStart = start,
        GradientEnd = end,
        Color = from,
        EndColor = to,
        Interpolation = interpolation,
    };

    /// <summary>
    /// A two-stop ELLIPTICAL radial (the spotlight fill): <paramref name="center"/> and per-axis
    /// <paramref name="radiusX"/>/<paramref name="radiusY"/> in LOCAL space. <paramref name="from"/>
    /// fills the center and <paramref name="to"/> is reached at the ellipse boundary — beyond it the
    /// paint stays at <paramref name="to"/> (CSS's behavior past the last stop). The stops mix as
    /// <paramref name="interpolation"/> says.
    /// </summary>
    public static Paint Radial(Point center, float radiusX, float radiusY, Color from, Color to,
        GradientInterpolation interpolation) => new()
    {
        Kind = PaintKind.RadialGradient,
        GradientStart = center,
        GradientEnd = new Point(radiusX, radiusY),
        Color = from,
        EndColor = to,
        Interpolation = interpolation,
    };

    /// <summary>
    /// The paint's sRGB color at a LOCAL-space point. Solid paints ignore the point; a linear
    /// gradient projects it onto the axis; a radial takes the normalized ELLIPTICAL distance from
    /// the center. Both clamp to [0,1] and mix in sRGB as <see cref="Interpolation"/> says — matching
    /// the shader exactly.
    /// </summary>
    public Color ColorAt(Point local)
    {
        if (Kind == PaintKind.Solid) return Color;
        var (from, to, t) = SpanAt(local);
        var alpha = Lerp(from.A, to.A, t);
        if (Interpolation == GradientInterpolation.Straight)
            return new Color(Lerp(from.R, to.R, t), Lerp(from.G, to.G, t), Lerp(from.B, to.B, t), alpha);

        // Premultiplied: each colour weighs by its own alpha, and the mix is divided by the mixed alpha,
        // in float, so a sliver of alpha keeps its colour exactly as the shader's does.
        var a0 = from.A / 255f;
        var a1 = to.A / 255f;
        var mixed = a0 + (a1 - a0) * t;
        if (mixed <= 0) return new Color(0, 0, 0, alpha);
        return new Color(
            Unpremultiply(from.R * a0, to.R * a1, t, mixed),
            Unpremultiply(from.G * a0, to.G * a1, t, mixed),
            Unpremultiply(from.B * a0, to.B * a1, t, mixed),
            alpha);
    }

    /// <summary>The two colours at a LOCAL point and how far it is from one to the other: the paint's own two stops, or
    /// the span of <see cref="Stops"/> the point falls in.</summary>
    private (Color From, Color To, float T) SpanAt(Point local) =>
        Stops is { } stops
            ? stops.SpanAt(GradientPositionAt(local))
            : (Color, EndColor, Math.Clamp(GradientPositionAt(local), 0f, 1f));

    private static byte Unpremultiply(float from, float to, float t, float alpha) =>
        (byte)Math.Clamp(MathF.Round((from + (to - from) * t) / alpha), 0f, 255f);

    /// <summary>
    /// The paint's alpha at a LOCAL point as an UNQUANTIZED 0–1 factor. <see cref="ColorAt"/> rounds
    /// every channel to a byte — fine for the color ramp, but at the TAIL of an alpha ramp that
    /// rounding is the whole signal: an interpolated alpha of 0.4/255 becomes 0 on the CPU while the
    /// shader (which works in float) keeps the sliver. Over high contrast that showed up as a 5/255
    /// divergence in the radial golden. Rasterizers therefore take the color from
    /// <see cref="ColorAt"/> and the alpha from HERE, so the CPU keeps the shader's precision.
    /// </summary>
    public float AlphaFactorAt(Point local)
    {
        if (Kind == PaintKind.Solid) return Color.A / 255f;
        var (from, to, t) = SpanAt(local);
        return (from.A + (to.A - from.A) * t) / 255f;
    }

    /// <summary>The gradient parameter at a LOCAL point, not held to 0..1 — the axis projection for a linear
    /// paint, the normalized elliptical distance for a radial. Solid paints return 0.</summary>
    private float GradientPositionAt(Point local)
    {
        if (Kind == PaintKind.RadialGradient)
        {
            var dx = GradientEnd.X <= 0 ? 0f : (local.X - GradientStart.X) / GradientEnd.X;
            var dy = GradientEnd.Y <= 0 ? 0f : (local.Y - GradientStart.Y) / GradientEnd.Y;
            return MathF.Sqrt(dx * dx + dy * dy);
        }
        if (Kind == PaintKind.LinearGradient)
        {
            var axis = GradientEnd - GradientStart;
            var lenSq = axis.Dot(axis);
            return lenSq <= 0 ? 0f : (local - GradientStart).Dot(axis) / lenSq;
        }
        return 0f;
    }

    private static byte Lerp(byte a, byte b, float t) => (byte)MathF.Round(a + (b - a) * t);
}
