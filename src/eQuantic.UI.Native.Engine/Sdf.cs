using System.Runtime.CompilerServices;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine;

/// <summary>
/// The NORMATIVE signed-distance-field math of the Photon engine (plan D2). Every rasterizer — the
/// CPU reference backend and the Slang fragment shaders — implements exactly these formulas, so the
/// golden-image harness can compare their output pixel-for-pixel. Change here = change the shaders =
/// regenerate goldens; treat this file as a spec.
///
/// Conventions: distances are in the shape's LOCAL space; negative = inside, positive = outside,
/// zero = the exact edge. Y grows down.
/// </summary>
public static class Sdf
{
    /// <summary>
    /// Signed distance from point <paramref name="p"/> (relative to the rrect CENTER) to a rounded
    /// rectangle of half-size <paramref name="halfSize"/> with per-corner radii — radii MUST be
    /// normalized (<see cref="RRect.Normalized"/>). The classic per-corner formula: select the active
    /// corner radius by quadrant, then
    /// <c>q = |p| − (halfSize − r);  d = min(max(q.x, q.y), 0) + length(max(q, 0)) − r</c>.
    /// Radius 0 degenerates to a sharp rect corner; radius = halfSize degenerates to a circle/pill.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float RoundedRect(Point p, Size halfSize, CornerRadii radii)
    {
        // Quadrant → corner (y grows down): (-,-)=TL  (+,-)=TR  (+,+)=BR  (-,+)=BL.
        var r = p.X >= 0
            ? (p.Y >= 0 ? radii.BottomRight : radii.TopRight)
            : (p.Y >= 0 ? radii.BottomLeft : radii.TopLeft);

        var qx = MathF.Abs(p.X) - (halfSize.Width - r);
        var qy = MathF.Abs(p.Y) - (halfSize.Height - r);

        var outsideX = MathF.Max(qx, 0);
        var outsideY = MathF.Max(qy, 0);
        var outside = MathF.Sqrt(outsideX * outsideX + outsideY * outsideY);
        var inside = MathF.Min(MathF.Max(qx, qy), 0);
        return outside + inside - r;
    }

    /// <summary>
    /// Signed distance to the CENTERED stroke of a shape: the band of width <paramref name="strokeWidth"/>
    /// straddling the fill edge — <c>|d| − strokeWidth / 2</c>. (CSS-style INNER borders are produced at
    /// the component layer by insetting the shape by half the width first; the engine primitive stays pure.)
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Stroke(float distance, float strokeWidth) =>
        MathF.Abs(distance) - strokeWidth / 2;

    /// <summary>How many rows of the blurred shape a shadow's pixel sums (#2482): eight hold it within 0.02 of the
    /// Gaussian where four leave 0.06, at a large radius under a small blur. NORMATIVE.</summary>
    public const int ShadowRows = 8;

    /// <summary>The least standard deviation a blurred shadow takes, in DEVICE pixels: the pixel's own box, 1/√12, so a
    /// blur below a pixel stays anti-aliased. NORMATIVE.</summary>
    public const float PixelSigma = 0.28867513f;

    /// <summary>
    /// The coverage of a shadow (#2482): the rounded rectangle of half-size <paramref name="halfSize"/> blurred by a
    /// Gaussian whose standard deviation is half of <paramref name="blur"/>, at the point <paramref name="p"/> relative to
    /// its center. Everything is LOCAL but <paramref name="deviceScale"/>, which maps it to pixels. NORMATIVE:
    /// <list type="bullet">
    /// <item>along a row the Gaussian of a span is two error functions of its ends (<see cref="Erf"/>), and the rows of
    /// the shape within three standard deviations of the point are summed, <see cref="ShadowRows"/> of them, each
    /// weighing the Gaussian's mass between its edges and read at its middle;</item>
    /// <item>a rectangle of no radius is the product of the two closed forms, exact;</item>
    /// <item>no blur is the hard shape's own <see cref="Coverage"/>;</item>
    /// <item>a shape of no width or height casts nothing.</item>
    /// </list>
    /// </summary>
    public static float ShadowCoverage(Point p, Size halfSize, CornerRadii radii, float blur, float deviceScale)
    {
        if (halfSize.Width <= 0 || halfSize.Height <= 0) return 0;
        if (blur <= 0) return Coverage(RoundedRect(p, halfSize, radii) * deviceScale);

        var sigma = MathF.Max(blur * deviceScale / 2, PixelSigma) / deviceScale;
        var k = 1f / (sigma * 1.41421356f);
        var halfWidth = halfSize.Width;
        var halfHeight = halfSize.Height;
        if (radii.TopLeft <= 0 && radii.TopRight <= 0 && radii.BottomRight <= 0 && radii.BottomLeft <= 0)
        {
            return 0.25f * (Erf((halfWidth - p.X) * k) - Erf((-halfWidth - p.X) * k))
                         * (Erf((halfHeight - p.Y) * k) - Erf((-halfHeight - p.Y) * k));
        }

        var top = MathF.Max(-halfHeight, p.Y - 3 * sigma);
        var bottom = MathF.Min(halfHeight, p.Y + 3 * sigma);
        if (bottom <= top) return 0;

        var step = (bottom - top) / ShadowRows;
        var sum = 0f;
        var previous = Erf((top - p.Y) * k);
        for (var i = 0; i < ShadowRows; i++)
        {
            var next = Erf((top + step * (i + 1) - p.Y) * k);
            var y = top + step * (i + 0.5f);
            var left = -halfWidth + MathF.Max(
                CornerInset(radii.TopLeft, radii.TopLeft - halfHeight - y),
                CornerInset(radii.BottomLeft, y - (halfHeight - radii.BottomLeft)));
            var right = halfWidth - MathF.Max(
                CornerInset(radii.TopRight, radii.TopRight - halfHeight - y),
                CornerInset(radii.BottomRight, y - (halfHeight - radii.BottomRight)));
            sum += (next - previous) * (Erf((right - p.X) * k) - Erf((left - p.X) * k));
            previous = next;
        }
        return 0.25f * sum;
    }

    /// <summary>How far a corner's arc of <paramref name="radius"/> pulls a row's end in, <paramref name="depth"/> past the
    /// arc's centre toward the straight edge.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float CornerInset(float radius, float depth)
    {
        if (radius <= 0 || depth <= 0) return 0;
        var d = MathF.Min(depth, radius);
        return radius - MathF.Sqrt(MathF.Max(0, radius * radius - d * d));
    }

    /// <summary>The error function, approximated (Abramowitz and Stegun 7.1.27, within 5·10⁻⁴). NORMATIVE: the shader
    /// computes the same.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Erf(float x)
    {
        var a = MathF.Abs(x);
        var d = 1f + a * (0.278393f + a * (0.230389f + a * (0.000972f + a * 0.078108f)));
        d *= d;
        d *= d;
        var r = 1f - 1f / d;
        return x < 0 ? -r : r;
    }

    /// <summary>
    /// The shape a shadow of <paramref name="box"/> blurs (#2482): the box offset by <paramref name="offset"/>, its straight
    /// edges moved by <paramref name="spread"/>, outward for an outer shadow and inward for an <paramref name="inner"/> one,
    /// and its corners by the same amount. A corner tighter than a spread that grows it takes the spread times
    /// <c>1 + (r − 1)³</c>, <c>r</c> being its radius over the spread, so a square corner stays square (CSS Backgrounds 3,
    /// §6.1.1). A side shrunk past nothing is nothing. NORMATIVE.
    /// </summary>
    public static RRect ShadowShape(in RRect box, Point offset, float spread, bool inner)
    {
        var grow = inner ? -spread : spread;
        var width = MathF.Max(0, box.Rect.Width + 2 * grow);
        var height = MathF.Max(0, box.Rect.Height + 2 * grow);
        var center = box.Rect.Center;
        var rect = new Rect(center.X + offset.X - width / 2, center.Y + offset.Y - height / 2, width, height);
        var radii = new CornerRadii(
            SpreadRadius(box.Radii.TopLeft, grow), SpreadRadius(box.Radii.TopRight, grow),
            SpreadRadius(box.Radii.BottomRight, grow), SpreadRadius(box.Radii.BottomLeft, grow));
        return new RRect(rect, radii).Normalized();
    }

    private static float SpreadRadius(float radius, float grow)
    {
        if (grow <= 0) return MathF.Max(0, radius + grow);
        if (radius >= grow) return radius + grow;
        var u = radius / grow - 1;
        return radius + grow * (1 + u * u * u);
    }

    /// <summary>
    /// How much of a pixel's OUTER shadow is left to draw under its box (#2482), where the box covers
    /// <paramref name="inside"/> of the pixel and then paints over it at the alpha <paramref name="covered"/>. The box is
    /// composited over the shadow by that coverage, so the shadow keeps what the box leaves,
    /// <c>(1 − inside) / (1 − inside × covered)</c>: the part of the pixel outside the box is shadow whole, and the page
    /// does not show through between an opaque box and its shadow. With nothing painted over it that is
    /// <c>1 − inside</c>, and a pixel wholly inside the box draws none, whatever its box paints. NORMATIVE.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float OuterCut(float inside, float covered) =>
        inside >= 1 ? 0 : (1 - inside) / (1 - inside * covered);

    /// <summary>
    /// Anti-aliased coverage (0..1) from a DEVICE-space signed distance: full at ≤ −½px, zero at ≥ +½px,
    /// linear ramp across the pixel — the shader computes the same with <c>fwidth</c>-scaled distance.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float Coverage(float deviceDistance) =>
        Math.Clamp(0.5f - deviceDistance, 0f, 1f);

    /// <summary>
    /// Signed distance to an ANNULAR SECTOR (ring slice) centered at the origin — the W1 primitive
    /// (docs/DESKTOP-PLAN.md): sunburst arcs, ring gauges, donut charts. EXACT, derived from the
    /// folded geometry rather than an intersection bound, so the rounded variant stays a true SDF:
    /// <para>
    /// Angles are RADIANS, 0 along +X, increasing toward +Y — y grows down, so angles run CLOCKWISE
    /// on screen. The sector spans <paramref name="startAngle"/>→<paramref name="endAngle"/>
    /// (sweep ≤ 2π; a full ring is sweep 2π with rounding 0 — rounding at 2π rounds the seam).
    /// <paramref name="rounding"/> rounds all four corners by insetting every boundary and
    /// subtracting: the radii move in by ρ, the straight edges move in PERPENDICULARLY by ρ (an
    /// euclidean inset, not an angular one — an angular shift would round thin inner corners more
    /// than outer ones), and the final distance is the inset shape's minus ρ.
    /// </para>
    /// <para>
    /// The fold: rotate by −mid so the sector is symmetric about +X, mirror to the upper half. With
    /// w = the perpendicular distance to the edge line (inside-positive), a point angularly inside
    /// the inset wedge (w ≥ ρ) sees only radial boundaries and that line — <c>max(rIn−r, r−rOut,
    /// ρ−w)</c> is the exact signed distance; a point beyond it sees the inset edge SEGMENT, whose
    /// endpoints sit where the inset line meets the inset arcs (<c>s = √(r² − ρ²)</c>).
    /// </para>
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float AnnularSector(Point p, float innerRadius, float outerRadius,
        float startAngle, float endAngle, float rounding)
    {
        var rIn = innerRadius + rounding;
        var rOut = outerRadius - rounding;
        var mid = (startAngle + endAngle) / 2;
        var half = (endAngle - startAngle) / 2;

        var cosMid = MathF.Cos(mid);
        var sinMid = MathF.Sin(mid);
        var qx = cosMid * p.X + sinMid * p.Y;
        var qy = MathF.Abs(-sinMid * p.X + cosMid * p.Y);
        var r = MathF.Sqrt(qx * qx + qy * qy);

        var sinHalf = MathF.Sin(half);
        var cosHalf = MathF.Cos(half);
        var w = qx * sinHalf - qy * cosHalf;

        float d;
        if (w >= rounding)
        {
            d = MathF.Max(MathF.Max(rIn - r, r - rOut), rounding - w);
        }
        else
        {
            var s = Math.Clamp(qx * cosHalf + qy * sinHalf,
                MathF.Sqrt(MathF.Max(rIn * rIn - rounding * rounding, 0f)),
                MathF.Sqrt(MathF.Max(rOut * rOut - rounding * rounding, 0f)));
            var ex = s * cosHalf + rounding * sinHalf;
            var ey = s * sinHalf - rounding * cosHalf;
            var dx = qx - ex;
            var dy = qy - ey;
            d = MathF.Sqrt(dx * dx + dy * dy);
        }
        return d - rounding;
    }
}
