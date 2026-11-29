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
/// <see cref="Paint.Linear"/> and <see cref="Paint.Radial"/> carry it, <see cref="DrawCommand.Shape"/>'s rect is the
/// node's, <see cref="DrawCommand.StrokeWidth"/> is the layer's alpha, and <see cref="DrawCommand.TextureId"/>
/// names the stop texture: <c>N × 2</c> floats, row 0 the resolved offsets and row 1 the opacities
/// (<see cref="TextureFormat.R32Float"/>).
/// </para>
/// <para>
/// Every length is in the command's LOCAL space, and the mask is evaluated per device pixel at the pixel centre's
/// local point, so it follows the node's transform and is crisp at any scale. The stops are read texel by texel,
/// never filtered: a hard stop is as hard as the browsers draw it.
/// </para>
/// </summary>
/// <param name="Local">The node's rect in local space: the composite is nothing outside it, its edge antialiased.</param>
/// <param name="Kind">Which gradient: <see cref="PaintKind.LinearGradient"/> or <see cref="PaintKind.RadialGradient"/>.</param>
/// <param name="Start">A linear mask's start, where offset 0 stands; a radial's centre.</param>
/// <param name="End">A linear mask's end, where offset 1 stands; a radial's two radii.</param>
/// <param name="Alpha">The layer's own alpha, which multiplies the mask: 1 for a mask alone.</param>
public readonly record struct LayerOpacityMask(Rect Local, PaintKind Kind, Point Start, Point End, float Alpha)
{
    /// <summary>The stop texture's row of offsets.</summary>
    internal const int OffsetRow = 0;

    /// <summary>The stop texture's row of opacities.</summary>
    internal const int OpacityRow = 1;

    /// <summary>
    /// The position along the gradient's ray at a LOCAL point, UNCLAMPED: a stop may sit past 1 or before 0, so
    /// <see cref="Paint"/>'s own parameter, which clamps to 0..1, cannot serve. A linear mask projects the point on
    /// its axis; a radial takes the normalized elliptical distance from its centre. A radius of nothing on an axis
    /// is CSS's degenerate ellipse: the position is +∞ everywhere but on that axis's centre line.
    /// </summary>
    public float ParameterAt(Point local)
    {
        if (Kind == PaintKind.RadialGradient)
        {
            var dx = Axis(local.X - Start.X, End.X, out var farX);
            var dy = Axis(local.Y - Start.Y, End.Y, out var farY);
            return farX || farY ? float.PositiveInfinity : MathF.Sqrt(dx * dx + dy * dy);
        }
        var axis = End - Start;
        var lengthSquared = axis.Dot(axis);
        return lengthSquared <= 0 ? 0f : (local - Start).Dot(axis) / lengthSquared;
    }

    /// <summary>One axis of a radial's distance: the offset over the radius, or, for a radius of nothing, 0 on the
    /// centre line and "infinitely far" off it.</summary>
    private static float Axis(float offset, float radius, out bool far)
    {
        far = false;
        if (radius > 0) return offset / radius;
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
    /// The opacity at a position <paramref name="t"/> along the ray, over a stop texture's floats: what
    /// <see cref="OpacityGradient.OpacityAt"/> computes over the resolved stops, read from the texture the shader
    /// reads, so the two cannot disagree. Piecewise linear between the stops, the first stop's opacity before it
    /// and the last stop's after it; at a hard step the later stop's holds from the step on; a position that is
    /// not a number is past the end.
    /// </summary>
    public static float OpacityAt(TextureData stops, float t)
    {
        var count = stops.Width;
        if (float.IsNaN(t)) return stops.FloatAt(count - 1, OpacityRow);
        // The last stop at or before t: the later of a pair sharing an offset, which is the hard step.
        var at = -1;
        for (var i = 0; i < count && stops.FloatAt(i, OffsetRow) <= t; i++) at = i;
        if (at < 0) return stops.FloatAt(0, OpacityRow);
        if (at == count - 1) return stops.FloatAt(count - 1, OpacityRow);
        var fromOffset = stops.FloatAt(at, OffsetRow);
        var toOffset = stops.FloatAt(at + 1, OffsetRow);
        var from = stops.FloatAt(at, OpacityRow);
        var to = stops.FloatAt(at + 1, OpacityRow);
        return from + (to - from) * ((t - fromOffset) / (toOffset - fromOffset));
    }

    /// <summary>
    /// The stop texture of <paramref name="stops"/>: <c>N × 2</c> floats, the offsets in row 0 and the opacities in
    /// row 1. Pass <see cref="OpacityGradient.Resolved"/>, the one list every target draws.
    /// </summary>
    public static TextureData TextureOf(IReadOnlyList<OpacityStop> stops)
    {
        var values = new float[stops.Count * 2];
        for (var i = 0; i < stops.Count; i++)
        {
            values[OffsetRow * stops.Count + i] = stops[i].Offset;
            values[OpacityRow * stops.Count + i] = stops[i].Opacity;
        }
        return TextureData.Floats(stops.Count, 2, values);
    }
}
