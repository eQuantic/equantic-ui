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
    /// The coverage of one command of a border (#712) at the point <paramref name="p"/>, relative to the centre of its outer
    /// shape of half-size <paramref name="halfSize"/> and normalized radii <paramref name="radii"/>; everything is LOCAL but
    /// <paramref name="deviceScale"/>. NORMATIVE:
    /// <list type="bullet">
    /// <item>the BAND is the outer shape less the one inside it (<see cref="InnerBorder"/>), its coverage the outer's less
    /// the inner's, so a side of no width covers nothing;</item>
    /// <item>two SIDES meet on the straight line from the outer shape's corner to the inner shape's corner, a pixel on it
    /// shared between them by coverage; each side of the command takes its share, and its line's coverage along it
    /// (<see cref="SideLine"/>), or the closed line's (<see cref="ClosedLine"/>) where four sides alike run around a
    /// rounded box;</item>
    /// <item>where a later command paints part of the pixel over this one with alpha <c>a</c>, this one's coverage is
    /// divided by <c>1 - band * a * share</c>, so the two composite to exactly their mix.</item>
    /// </list>
    /// </summary>
    public static float Border(Point p, Size halfSize, CornerRadii radii, in BorderStroke stroke, float deviceScale)
    {
        var outer = Coverage(RoundedRect(p, halfSize, radii) * deviceScale);
        if (outer <= 0) return 0;
        var widths = stroke.Widths;
        var band = outer - Coverage(InnerBorder(p, halfSize, radii, widths) * deviceScale);
        if (band <= 0) return 0;

        var left = p.X < 0;
        var top = p.Y < 0;
        var u = halfSize.Width - MathF.Abs(p.X);
        var v = halfSize.Height - MathF.Abs(p.Y);
        var wx = left ? widths.Start : widths.End;
        var wy = top ? widths.Top : widths.Bottom;
        // The share of the horizontal side: 1 above the join line, 0 below it, its own coverage on it.
        var horizontal = wy <= 0 ? 0f : wx <= 0 ? 1f
            : Math.Clamp(0.5f + (u * wy - v * wx) / MathF.Sqrt(wx * wx + wy * wy) * deviceScale, 0f, 1f);
        var vertical = 1f - horizontal;

        var horizontalSide = top ? BorderSides.Top : BorderSides.Bottom;
        var verticalSide = left ? BorderSides.Start : BorderSides.End;
        var mine = 0f;
        var closed = stroke.Line != BorderLine.Solid && stroke.Painted == BorderSides.All
            && widths.Start == widths.Top && widths.End == widths.Top && widths.Bottom == widths.Top
            && (radii.TopLeft > 0 || radii.TopRight > 0 || radii.BottomRight > 0 || radii.BottomLeft > 0);
        if (closed)
        {
            mine = ClosedLine(p, halfSize, radii, widths.Top, stroke.Line, deviceScale);
        }
        else
        {
            if (horizontal > 0 && (stroke.Painted & horizontalSide) != 0)
                mine += horizontal * (stroke.Line == BorderLine.Solid ? 1f
                    : SideLine(p, halfSize, radii, widths, horizontal: true, stroke.Line, deviceScale));
            if (vertical > 0 && (stroke.Painted & verticalSide) != 0)
                mine += vertical * (stroke.Line == BorderLine.Solid ? 1f
                    : SideLine(p, halfSize, radii, widths, horizontal: false, stroke.Line, deviceScale));
        }
        if (mine <= 0) return 0;

        var over = horizontal * (top ? stroke.PaintedOver.Top : stroke.PaintedOver.Bottom)
            + vertical * (left ? stroke.PaintedOver.Start : stroke.PaintedOver.End);
        var covered = Math.Clamp(band * mine / MathF.Max(1f - band * over, 0.0001f), 0f, 1f);
        // The gap a cut side leaves (#3011), in the half of the box that side is in, its ends anti-aliased.
        if (stroke.Cut is { } cut && (cut.Sides & horizontalSide) != 0)
        {
            var x = p.X + halfSize.Width;
            covered *= 1f - Math.Clamp(0.5f + (x - cut.From) * deviceScale, 0f, 1f)
                * Math.Clamp(0.5f + (cut.To - x) * deviceScale, 0f, 1f);
        }
        return covered;
    }

    /// <summary>
    /// The signed distance to the shape inside a border: the outer rectangle inset by each side's width, each corner's two
    /// radii the outer one less the width beside it on that axis, floored at zero, a corner with either at zero square. A
    /// corner of two radii is an ellipse's arc, its distance the first-order one, the implicit function over the length of
    /// its gradient, exact for a circle. NORMATIVE.
    /// </summary>
    private static float InnerBorder(Point p, Size halfSize, CornerRadii radii, EdgeInsets widths)
    {
        var halfWidth = halfSize.Width - (widths.Start + widths.End) / 2;
        var halfHeight = halfSize.Height - (widths.Top + widths.Bottom) / 2;
        if (halfWidth <= 0 || halfHeight <= 0) return float.MaxValue;

        var x = p.X - (widths.Start - widths.End) / 2;
        var y = p.Y - (widths.Top - widths.Bottom) / 2;
        var left = x < 0;
        var top = y < 0;
        var r = left ? (top ? radii.TopLeft : radii.BottomLeft) : (top ? radii.TopRight : radii.BottomRight);
        var rx = MathF.Max(0, r - (left ? widths.Start : widths.End));
        var ry = MathF.Max(0, r - (top ? widths.Top : widths.Bottom));
        var qx = MathF.Abs(x) - (halfWidth - rx);
        var qy = MathF.Abs(y) - (halfHeight - ry);
        if (rx > 0 && ry > 0 && qx > 0 && qy > 0)
        {
            var k0 = MathF.Sqrt(qx / rx * (qx / rx) + qy / ry * (qy / ry));
            var k1 = MathF.Sqrt(qx / (rx * rx) * (qx / (rx * rx)) + qy / (ry * ry) * (qy / (ry * ry)));
            return k0 * (k0 - 1) / k1;
        }

        var mx = MathF.Abs(x) - halfWidth;
        var my = MathF.Abs(y) - halfHeight;
        var ox = MathF.Max(mx, 0);
        var oy = MathF.Max(my, 0);
        return MathF.Sqrt(ox * ox + oy * oy) + MathF.Min(MathF.Max(mx, my), 0);
    }

    /// <summary>
    /// The coverage of a dashed or dotted side's line at <paramref name="p"/>: the side's own pattern along the middle of its
    /// width, from one corner's join to the next, ending on whole dashes. A square corner's side runs the whole outer
    /// length; a rounded one's runs around its arc, a circle whose radius is the outer one less a quarter of the two widths
    /// that meet there, up to where the join line crosses it. NORMATIVE.
    /// </summary>
    private static float SideLine(Point p, Size halfSize, CornerRadii radii, EdgeInsets widths, bool horizontal,
        BorderLine line, float deviceScale)
    {
        var left = p.X < 0;
        var top = p.Y < 0;
        var u = halfSize.Width - MathF.Abs(p.X);
        var v = halfSize.Height - MathF.Abs(p.Y);
        var width = horizontal ? (top ? widths.Top : widths.Bottom) : (left ? widths.Start : widths.End);
        var beside = horizontal ? (left ? widths.Start : widths.End) : (top ? widths.Top : widths.Bottom);
        var other = horizontal ? (left ? widths.End : widths.Start) : (top ? widths.Bottom : widths.Top);
        var here = left ? (top ? radii.TopLeft : radii.BottomLeft) : (top ? radii.TopRight : radii.BottomRight);
        var there = horizontal
            ? (left ? (top ? radii.TopRight : radii.BottomRight) : (top ? radii.TopLeft : radii.BottomLeft))
            : (top ? (left ? radii.BottomLeft : radii.BottomRight) : (left ? radii.TopLeft : radii.TopRight));
        var span = horizontal ? 2 * halfSize.Width : 2 * halfSize.Height;
        var along = horizontal ? u : v;
        var across = horizontal ? v : u;

        var near = CornerArc(here, width, beside);
        var far = CornerArc(there, width, other);
        var length = near.Length + MathF.Max(0, span - here - there) + far.Length;

        float s;
        float t;
        if (here > 0 && along < here)
        {
            var phi = Math.Clamp(MathF.Atan2(MathF.Max(here - along, 0), here - across), 0f, near.Angle);
            s = near.Radius * (near.Angle - phi);
            t = MathF.Sqrt((here - along) * (here - along) + (here - across) * (here - across)) - near.Radius;
        }
        else
        {
            s = near.Length + (along - here);
            t = across - width / 2;
        }
        // Measured from the near end of the quadrant's corner; the far half of a side measures it from the other end.
        if (horizontal ? !left : !top) s = length - s;
        return Pattern(Math.Clamp(s, 0f, length), t, length, width, line, closed: false, deviceScale);
    }

    /// <summary>A rounded corner's part of one side's line: the radius of the circle its centre line runs on, the angle from
    /// the straight part's normal to the join, and the arc's length.</summary>
    private static (float Radius, float Angle, float Length) CornerArc(float radius, float width, float beside)
    {
        if (radius <= 0) return (0, 0, 0);
        var middle = MathF.Max(0, radius - (width + beside) / 4);
        // The join runs from the corner to (beside, width) along and across this side: where it crosses the circle.
        var a = beside * beside + width * width;
        var b = -2 * radius * (beside + width);
        var c = 2 * radius * radius - middle * middle;
        var disc = b * b - 4 * a * c;
        float angle;
        if (a <= 0 || disc < 0)
        {
            angle = beside < width ? MathF.PI / 2 : 0;
        }
        else
        {
            var at = (-b - MathF.Sqrt(disc)) / (2 * a);
            angle = Math.Clamp(MathF.Atan2(radius - at * beside, radius - at * width), 0f, MathF.PI / 2);
        }
        return (middle, angle, middle * angle);
    }

    /// <summary>
    /// The coverage of the one closed line a border of four sides alike draws dashed or dotted around a rounded box, at
    /// <paramref name="p"/>: along the middle of its width, each corner's radius the outer one less half the width, starting
    /// at the end of the top left corner's arc and running clockwise, with as many dashes as gaps. NORMATIVE.
    /// </summary>
    private static float ClosedLine(Point p, Size halfSize, CornerRadii radii, float width, BorderLine line,
        float deviceScale)
    {
        var halfWidth = halfSize.Width - width / 2;
        var halfHeight = halfSize.Height - width / 2;
        var tl = MathF.Max(0, radii.TopLeft - width / 2);
        var tr = MathF.Max(0, radii.TopRight - width / 2);
        var br = MathF.Max(0, radii.BottomRight - width / 2);
        var bl = MathF.Max(0, radii.BottomLeft - width / 2);
        const float quarter = MathF.PI / 2;
        var topSide = MathF.Max(0, 2 * halfWidth - tl - tr);
        var rightSide = MathF.Max(0, 2 * halfHeight - tr - br);
        var bottomSide = MathF.Max(0, 2 * halfWidth - br - bl);
        var leftSide = MathF.Max(0, 2 * halfHeight - bl - tl);
        var rightStart = topSide + quarter * tr;
        var bottomStart = rightStart + rightSide + quarter * br;
        var leftStart = bottomStart + bottomSide + quarter * bl;
        var length = leftStart + leftSide + quarter * tl;

        var left = p.X < 0;
        var top = p.Y < 0;
        var r = left ? (top ? tl : bl) : (top ? tr : br);
        var qx = MathF.Abs(p.X) - (halfWidth - r);
        var qy = MathF.Abs(p.Y) - (halfHeight - r);

        float s;
        float t;
        if (r > 0 && qx > 0 && qy > 0)
        {
            var phi = MathF.Atan2(qx, qy);
            t = MathF.Sqrt(qx * qx + qy * qy) - r;
            s = (left, top) switch
            {
                (true, true) => length - r * phi,
                (false, true) => topSide + r * phi,
                (false, false) => rightStart + rightSide + r * (quarter - phi),
                _ => bottomStart + bottomSide + r * phi,
            };
        }
        else if (MathF.Abs(p.Y) - halfHeight >= MathF.Abs(p.X) - halfWidth)
        {
            t = MathF.Abs(p.Y) - halfHeight;
            s = top
                ? Math.Clamp(p.X + halfWidth - tl, 0f, topSide)
                : bottomStart + Math.Clamp(halfWidth - br - p.X, 0f, bottomSide);
        }
        else
        {
            t = MathF.Abs(p.X) - halfWidth;
            s = left
                ? leftStart + Math.Clamp(halfHeight - bl - p.Y, 0f, leftSide)
                : rightStart + Math.Clamp(p.Y + halfHeight - tr, 0f, rightSide);
        }
        return Pattern(s, t, length, width, line, closed: true, deviceScale);
    }

    /// <summary>
    /// The coverage of a dashed or dotted line at <paramref name="s"/> along its <paramref name="length"/> and
    /// <paramref name="t"/> across it, as Blink draws one (<c>StyledStrokeData</c>): a dash of three widths and a gap of two
    /// below 3 wide, of two and one from 3; a dot one width across, a gap one width, square up to 3 wide and round above.
    /// Those widths are device pixels. The gaps give, to the count whose gap is nearest: an open line begins and ends on a
    /// whole dash, is whole when no longer than two dashes and takes two scaled to fit when no longer than two and a gap; a
    /// closed one has as many gaps as dashes. An open line of square dots is the exception: its gaps never give, so its
    /// dots stay one width apart on the pixel grid and it takes what its length leaves at its ends
    /// (<see cref="ThinDots"/>). NORMATIVE.
    /// </summary>
    private static float Pattern(float s, float t, float length, float width, BorderLine line, bool closed, float deviceScale)
    {
        var dotted = line == BorderLine.Dotted;
        // The thresholds are the width's in device pixels, the pixels Blink paints and picks them in.
        var pixels = width * deviceScale;
        var dash = dotted ? width : pixels < 3 ? 3 * width : 2 * width;
        var gap = dotted ? width : pixels < 3 ? 2 * width : width;
        if (!(dash + gap > 0)) return 1;
        // Up to 3 device pixels wide a dot is square, and one off the pixel grid reads grey.
        var square = dotted && pixels <= 3;

        if (closed)
        {
            var fewest = MathF.Floor(length / (dash + gap));
            if (fewest < 1) return 1;
            gap = NearestGap((length - fewest * dash) / fewest, (length - (fewest + 1) * dash) / (fewest + 1), gap);
        }
        else if (length <= 2 * dash)
        {
            return 1;
        }
        else if (length <= 2 * dash + gap)
        {
            var squeeze = length / (2 * dash + gap);
            dash *= squeeze;
            gap *= squeeze;
        }
        else if (!square)
        {
            var fewest = MathF.Floor((length + gap) / (dash + gap));
            gap = NearestGap((length - fewest * dash) / (fewest - 1), (length - (fewest + 1) * dash) / fewest, gap);
        }

        var period = dash + gap;
        float distance;
        if (square && !closed && length > 3 * width)
        {
            distance = ThinDots(s, length, width, deviceScale);
        }
        else if (dotted && !square)
        {
            // A closed line's dots are centred from its start, as Blink strokes dashes of no length with round caps; an
            // open one's from half a dot in, so it begins on a whole dot.
            var first = closed ? 0 : dash / 2;
            var nearest = MathF.Floor((s - first) / period + 0.5f);
            if (!closed) nearest = Math.Clamp(nearest, 0f, MathF.Floor((length - dash) / period + 0.5f));
            var along = s - (nearest * period + first);
            distance = MathF.Sqrt(along * along + t * t) - width / 2;
        }
        else if (!closed && s <= dash)
        {
            distance = s - dash;
        }
        else if (!closed && s >= length - dash)
        {
            distance = length - dash - s;
        }
        else
        {
            var phase = s - MathF.Floor(s / period) * period;
            distance = phase <= dash ? -MathF.Min(phase, dash - phase) : MathF.Min(phase - dash, period - phase);
        }
        return Coverage(distance * deviceScale);
    }

    /// <summary>
    /// The signed distance along an open side of square dots to the nearest one, as Chromium 145 was measured to lay them:
    /// a whole dot at each end, the ones between a period of two widths apart, and what the length leaves taken in device
    /// pixels, up to one at the start's gap and two shared between both ends' gaps; where it would take three, both end
    /// dots are a pixel longer. NORMATIVE.
    /// </summary>
    private static float ThinDots(float s, float length, float width, float deviceScale)
    {
        var period = 2 * width;
        var left = length - width - MathF.Floor((length - width) / period) * period;
        // A remainder of half a period or more is room taken back from the gaps, save 3 wide at its exact half.
        var spare = (left < width || (left == width && width * deviceScale >= 3) ? left : left - period) * deviceScale;
        var shift = MathF.Abs(spare) <= 1 ? MathF.Truncate(spare) : MathF.Floor(spare / 2);
        var end = width + (spare >= 3 ? 1 : 0) / deviceScale;

        var distance = MathF.Min(s - end, length - end - s);
        var first = period + shift / deviceScale;
        var last = MathF.Ceiling((length - period - first) / period) - 1;
        if (last >= 0)
        {
            var nearest = Math.Clamp(MathF.Floor((s - first - width / 2) / period + 0.5f), 0f, last);
            var dot = first + nearest * period;
            distance = MathF.Min(distance, MathF.Max(dot - s, s - dot - width));
        }
        return distance;
    }

    /// <summary>Of the two gaps a whole number of dashes leaves, the one nearest the nominal gap, the fewer dashes' where
    /// the other leaves none.</summary>
    private static float NearestGap(float fewer, float more, float nominal) =>
        more <= 0 || MathF.Abs(fewer - nominal) < MathF.Abs(more - nominal) ? fewer : more;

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
