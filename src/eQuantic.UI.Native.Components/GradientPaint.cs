using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The engine's paint of a <see cref="Gradient"/> laid in a rectangle (#2528), for a box's fill and for a tinted run of
/// text alike. The stops are the gradient's <see cref="Gradient.Sampled"/>, resolved in the frame's mode and contrast
/// and mixed premultiplied, as a CSS gradient's are (#1956). Two stops at the ends are held in the paint; any other list
/// is read from its stop table, kept by <see cref="ColorStopCache"/>.
/// <para>
/// A colour paints as itself. A pattern has no paint, being tiles and rules a box draws, and a layered brush paints
/// layer by layer: neither is a gradient, and both refuse here.
/// </para>
/// </summary>
internal sealed class GradientPaint : IBrushVisitor<GradientPlacing, Paint>
{
    public static readonly GradientPaint Shared = new();

    /// <summary>The radius of a degenerate ellipse, which CSS draws as very small: every point off its centre is past
    /// the end.</summary>
    private const float DegenerateRadius = 1e-4f;

    private GradientPaint() { }

    public Paint Visit(SolidBrush brush, GradientPlacing at) => Paint.Solid(brush.Color.Resolve(at.Mode, at.Contrast));

    public Paint Visit(LinearGradient gradient, GradientPlacing at)
    {
        // A line between two points, placed as CSS places a box's gradient line: a corner's runs through the other two
        // corners at its middle, not corner to corner (#1955).
        var (from, to) = gradient.Line.Across(at.Placing.Size);
        var start = new Point(at.Placing.X + from.X, at.Placing.Y + from.Y);
        var end = new Point(at.Placing.X + to.X, at.Placing.Y + to.Y);
        var stops = gradient.Sampled(at.Mode, at.Contrast);
        if (stops.Count == 1) return Paint.Solid(stops[0].Color.Resolve(at.Mode, at.Contrast));
        return EndsOnly(stops)
            ? Paint.Linear(start, end, stops[0].Color.Resolve(at.Mode, at.Contrast),
                stops[1].Color.Resolve(at.Mode, at.Contrast), GradientInterpolation.Premultiplied)
            : Paint.Linear(start, end, ColorStopCache.Shared.For(gradient, at.Mode, at.Contrast),
                GradientInterpolation.Premultiplied);
    }

    public Paint Visit(RadialGradient gradient, GradientPlacing at)
    {
        var center = new Point(at.Placing.X + at.Placing.Width * gradient.Center.X,
            at.Placing.Y + at.Placing.Height * gradient.Center.Y);
        var radii = gradient.Extent.RadiiOn(gradient.Center, at.Placing.Size);
        var radiusX = MathF.Max(radii.Width, DegenerateRadius);
        var radiusY = MathF.Max(radii.Height, DegenerateRadius);
        var stops = gradient.Sampled(at.Mode, at.Contrast);
        if (stops.Count == 1) return Paint.Solid(stops[0].Color.Resolve(at.Mode, at.Contrast));
        return EndsOnly(stops)
            ? Paint.Radial(center, radiusX, radiusY, stops[0].Color.Resolve(at.Mode, at.Contrast),
                stops[1].Color.Resolve(at.Mode, at.Contrast), GradientInterpolation.Premultiplied)
            : Paint.Radial(center, radiusX, radiusY, ColorStopCache.Shared.For(gradient, at.Mode, at.Contrast),
                GradientInterpolation.Premultiplied);
    }

    public Paint Visit(GridPattern pattern, GradientPlacing at) => throw NoPaint(pattern);

    public Paint Visit(DrawingPattern pattern, GradientPlacing at) => throw NoPaint(pattern);

    public Paint Visit(ImagePattern pattern, GradientPlacing at) => throw NoPaint(pattern);

    public Paint Visit(LayeredBrush brush, GradientPlacing at) => throw NoPaint(brush);

    /// <summary>Two stops at the start and the end, which the paint holds itself: the path every gradient of two colours
    /// takes, with no texture.</summary>
    private static bool EndsOnly(IReadOnlyList<GradientStop> stops) =>
        stops.Count == 2 && stops[0].Offset == 0 && stops[1].Offset == 1;

    private static InvalidOperationException NoPaint(Brush brush) =>
        new($"A {brush.BrushKind} brush is not one paint: a box draws it, tile by tile or layer by layer.");
}
