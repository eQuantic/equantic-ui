using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine;

/// <summary>
/// The mask a <see cref="DrawCommandKind.BeginLayer"/> carries (#1938): the NORMATIVE math of an
/// <see cref="OpacityMask"/> layer, which the Reference backend calls and <c>opacity_mask_composite</c> in
/// <c>Sdf.slang</c> transliterates, as that file does for <see cref="Tiling"/>.
/// <para>
/// A masked layer is the group layer with its mask in the slots a plain layer leaves free, so every walker that
/// pairs a begin with its end works on it unchanged: <see cref="DrawCommand.Paint"/>'s kind says which gradient
/// (a plain layer keeps <see cref="PaintKind.Solid"/>) and its two points carry the geometry as
/// <see cref="Paint.GradientStart"/> and <see cref="Paint.GradientEnd"/> carry it, <see cref="DrawCommand.Shape"/>'s rect is the
/// node's, <see cref="DrawCommand.StrokeWidth"/> is the layer's alpha, and <see cref="DrawCommand.TextureId"/>
/// names the stop texture, laid out as <see cref="MaskStops"/> says: rows of floats, the resolved offsets in the
/// first half of the rows and the opacities in the second (<see cref="TextureFormat.R32Float"/>).
/// </para>
/// <para>
/// Every length is in the command's LOCAL space, and the mask is evaluated per device pixel at the pixel centre's
/// local point, so it follows the node's transform and is crisp at any scale. The stops are read texel by texel,
/// never filtered: a hard stop is as hard as the browsers draw it. The stop at a position is found by a binary
/// search over the offsets, which never decrease, so a pixel costs O(log N) reads however many stops there are.
/// </para>
/// </summary>
/// <param name="Local">The node's rect in local space: the composite is nothing outside it, its edge antialiased.</param>
/// <param name="Kind">Which gradient: <see cref="PaintKind.LinearGradient"/> or <see cref="PaintKind.RadialGradient"/>.</param>
/// <param name="Start">A linear mask's start, where offset 0 stands; a radial's centre.</param>
/// <param name="End">A linear mask's end, where offset 1 stands; a radial's two radii.</param>
/// <param name="Alpha">The layer's own alpha, which multiplies the mask: 1 for a mask alone.</param>
public readonly record struct LayerOpacityMask(Rect Local, PaintKind Kind, Point Start, Point End, float Alpha)
{
    /// <summary>
    /// What a position "infinitely far" along the ray is, here and in the shader: past every stop, since the vocabulary
    /// bounds an offset by <see cref="OpacityGradient.MaxMagnitude"/>, and finite, since a GPU's fast math may drop an
    /// infinity. Every position is clamped to it either way, so the C# and the shader answer the same position, and
    /// the squares of a radial's distance never overflow.
    /// </summary>
    internal const float Beyond = 1e18f;

    /// <summary>
    /// Whether the targets draw this mask at all under <paramref name="transform"/>: the node's rect has a positive,
    /// finite size, the geometry, the alpha and the transform are finite numbers, and the transform can be inverted.
    /// Anything else composites nothing, on the Reference backend and on the GPU alike
    /// (<see cref="DrawUniforms.TryBuildOpacityMask"/>), so no number that is not one ever reaches the shader, whose
    /// guards against one a GPU's fast math is free to fold away. With every input finite, <see cref="ParameterAt"/>
    /// and the shader's transliteration produce no NaN of their own.
    /// </summary>
    public bool Draws(in Matrix2D transform) =>
        Local.Width > 0 && Local.Height > 0
        && float.IsFinite(Local.X) && float.IsFinite(Local.Y) && float.IsFinite(Local.Width) && float.IsFinite(Local.Height)
        && float.IsFinite(Start.X) && float.IsFinite(Start.Y) && float.IsFinite(End.X) && float.IsFinite(End.Y)
        && float.IsFinite(Alpha)
        && float.IsFinite(transform.M11) && float.IsFinite(transform.M12) && float.IsFinite(transform.M21)
        && float.IsFinite(transform.M22) && float.IsFinite(transform.M31) && float.IsFinite(transform.M32)
        && transform.Invert() is not null;

    /// <summary>
    /// The position along the gradient's ray at a LOCAL point, not clamped to 0..1: a stop may sit past 1 or before
    /// 0, so <see cref="Paint"/>'s own parameter, which clamps to 0..1, cannot serve. A linear mask projects the point
    /// on its axis; a radial takes the normalized elliptical distance from its centre. A radius of nothing on an axis
    /// is CSS's degenerate ellipse: the position is "infinitely far", <see cref="Beyond"/>, everywhere but on that
    /// axis's centre line, and any position is held within ±<see cref="Beyond"/>.
    /// </summary>
    public float ParameterAt(Point local)
    {
        if (Kind == PaintKind.RadialGradient)
        {
            var dx = Axis(local.X - Start.X, End.X, out var farX);
            var dy = Axis(local.Y - Start.Y, End.Y, out var farY);
            return farX || farY ? Beyond : MathF.Min(MathF.Sqrt(dx * dx + dy * dy), Beyond);
        }
        var axis = End - Start;
        var lengthSquared = axis.Dot(axis);
        return lengthSquared <= 0 ? 0f : Math.Clamp((local - Start).Dot(axis) / lengthSquared, -Beyond, Beyond);
    }

    /// <summary>One axis of a radial's distance: the offset over the radius, clamped to <see cref="Beyond"/> so its
    /// square stays finite, or, for a radius of nothing, 0 on the centre line and "infinitely far" off it.</summary>
    private static float Axis(float offset, float radius, out bool far)
    {
        far = false;
        if (radius > 0) return Math.Clamp(offset / radius, -Beyond, Beyond);
        far = offset != 0;
        return 0f;
    }

    /// <summary>
    /// The opacity the mask keeps at a LOCAL point: the stops' opacity at <see cref="ParameterAt"/>, over
    /// <paramref name="stops"/>, times how much of the device pixel <see cref="Local"/> covers there, so the mask
    /// cuts what overflows the node. The edge is antialiased as a fill's is, its local distance scaled to device
    /// pixels by <paramref name="deviceScale"/> (<see cref="Matrix2D.AverageScale"/>): on a rect the builder put on
    /// whole device pixels every pixel centre is wholly in or out, and under a turn the cut is smooth rather than
    /// a staircase.
    /// </summary>
    public float OpacityAt(TextureData stops, Point local, float deviceScale)
    {
        var edge = Sdf.Coverage(Sdf.RoundedRect(local - Local.Center, new Size(Local.Width / 2, Local.Height / 2),
            default) * deviceScale);
        return edge <= 0 ? 0f : edge * OpacityAt(stops, ParameterAt(local));
    }

    /// <summary>
    /// The opacity at a position <paramref name="t"/> along the ray, over a stop texture's floats laid out as
    /// <see cref="MaskStops"/> lays them: what <see cref="OpacityGradient.OpacityAt"/> computes over the resolved
    /// stops, read from the texture the shader reads, so the two cannot disagree. Piecewise linear between the
    /// stops, the first stop's opacity before it and the last stop's after it; at a hard step the later stop's holds
    /// from the step on; a position that is not a number is past the end. The stop is found by a binary search for
    /// the first offset past <paramref name="t"/>, which <c>maskOpacity</c> in <c>Sdf.slang</c> transliterates.
    /// </summary>
    public static float OpacityAt(TextureData stops, float t)
    {
        var width = stops.Width;
        var rows = stops.Height / 2;
        var count = width * rows;
        if (float.IsNaN(t)) return Opacity(stops, count - 1, width, rows);
        // The first stop whose offset is past t: the one before it is the last at or before t, the later of a pair
        // sharing an offset, which is the hard step.
        var low = 0;
        var high = count;
        while (low < high)
        {
            var middle = (low + high) >>> 1;
            if (Offset(stops, middle, width) <= t) low = middle + 1;
            else high = middle;
        }
        var at = low - 1;
        if (at < 0) return Opacity(stops, 0, width, rows);
        if (at == count - 1) return Opacity(stops, count - 1, width, rows);
        var fromOffset = Offset(stops, at, width);
        var toOffset = Offset(stops, at + 1, width);
        var from = Opacity(stops, at, width, rows);
        var to = Opacity(stops, at + 1, width, rows);
        return from + (to - from) * Math.Clamp((t - fromOffset) / (toOffset - fromOffset), 0f, 1f);
    }

    /// <summary>Stop <paramref name="index"/>'s offset, in the first half of the rows.</summary>
    private static float Offset(TextureData stops, int index, int width) => stops.FloatAt(index % width, index / width);

    /// <summary>Stop <paramref name="index"/>'s opacity, in the second half of the rows.</summary>
    private static float Opacity(TextureData stops, int index, int width, int rows) =>
        stops.FloatAt(index % width, rows + index / width);
}
