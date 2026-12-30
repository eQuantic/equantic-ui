// The NORMATIVE Photon shader source (plan D3): ONE Slang file, compiled OFFLINE per backend —
// MSL for Metal, SPIR-V for Vulkan (scripts/generate-shaders.sh; generated outputs are committed
// and never hand-edited). This is a transliteration of eQuantic.UI.Native.Engine/Sdf.cs — the
// engine's normative math — plus Paint.ColorAt (sRGB-space gradient lerp), ColorSpace
// (IEC 61966-2-1 sRGB→linear) and the baked device-space rrect clip. Change Sdf.cs → change this
// file → regenerate → the golden/parity suites judge.

struct DrawUniforms
{
    float4 inv0;      // inverse transform: m11, m21, m31, deviceScale
    float4 inv1;      // inverse transform: m12, m22, m32, strokeWidth
    float4 rect;      // center.x, center.y, halfSize.w, halfSize.h
    float4 radii;     // tl, tr, br, bl (normalized)
    float4 colorA;    // sRGB 0..1 straight alpha (solid / gradient start)
    float4 colorB;    // sRGB 0..1 straight alpha (gradient end)
    float4 gradient;  // start.x, start.y, end.x, end.y (LOCAL space)
    float4 flags;     // x: 0 fill | 1 stroke | 2 outer shadow | 3 annular | 4 inner shadow | 5 border · y: 0 solid | 1 linear | 2 radial | 3 linear table | 4 radial table · z: 1 = clipped · w: 1 = premultiplied stops
    float4 clipRect;  // DEVICE-space clip: center.x, center.y, halfSize.w, halfSize.h
    float4 clipRadii; // tl, tr, br, bl
};

[[vk::binding(0)]] ConstantBuffer<DrawUniforms> u;

// W4b: the A8 coverage raster a Texture command samples (glyph blocks; images later). Bound only
// by the textured pipeline; the SDF fragment never references it.
[[vk::binding(1)]] Texture2D<float> coverageTexture;

// W4 images: straight-alpha color texture (sRGB view — samples arrive linear). A layer or a blur level bound here
// is a render target, whose UNORM texels arrive encoded and premultiplied, as stored.
[[vk::binding(2)]] Texture2D<float4> colorTexture;

// D6b: the engine's FIRST sampler — declared after the textures so its binding lands at 3 on the
// SPIR-V side (declaration order assigns bindings). Only the FILTERED paths use it (the blur
// chain here; scaled images later): glyph/icon/image rasters keep texel-exact Load, where nearest
// is correct rather than a compromise. The backend binds nearest or linear per draw.
[[vk::binding(3)]] SamplerState textureSampler;

// ColorSpace.LinearToEncoded — the exact IEC 61966-2-1 piecewise curve. Every target stores ENCODED values and the
// hardware blends them as the browser does (#1953), so a value the shader holds in linear light (an image's sample,
// which its sRGB view decodes) is encoded before it is written.
float linearToSrgb(float c)
{
    c = clamp(c, 0.0, 1.0);
    return c <= 0.0031308 ? c * 12.92 : 1.055 * pow(c, 1.0 / 2.4) - 0.055;
}

float3 linearToSrgb3(float3 c)
{
    return float3(linearToSrgb(c.r), linearToSrgb(c.g), linearToSrgb(c.b));
}

// ColorSpace.EncodedToLinear — the exact IEC 61966-2-1 piecewise curve.
float srgbToLinear(float c)
{
    c = clamp(c, 0.0, 1.0);
    return c <= 0.04045 ? c / 12.92 : pow((c + 0.055) / 1.055, 2.4);
}

// GlyphCoverage.Correct (the normative C#): a glyph's edge keeps the weight it had when the engine blended in linear
// light (#1953). Skia's mask gamma (SkTMaskGamma_build_correcting_lut) with the contrast at zero: the background
// guessed as the perceptual inverse of the text's luminance, and the coverage that, blended over it in encoded
// values, lands where a linear blend lands. Left as it is within 1/256 of that background, Skia's guard. The
// luminance weighs the decoded channels by ITU-R BT.709.
float glyphCoverage(float coverage, float3 srgb)
{
    float src = linearToSrgb(
        srgbToLinear(srgb.r) * 0.2126 + srgbToLinear(srgb.g) * 0.7152 + srgbToLinear(srgb.b) * 0.0722);
    float dst = 1.0 - src;
    if (abs(src - dst) < 1.0 / 256.0) return coverage;
    float lin = srgbToLinear(src) * coverage + srgbToLinear(dst) * (1.0 - coverage);
    return clamp((linearToSrgb(lin) - dst) / (src - dst), 0.0, 1.0);
}

// Paint.ColorAt's mix of two stops, in sRGB space (#1956). Straight mixes each channel on its own,
// as an SVG paint server does; premultiplied weighs each colour by its alpha and divides by the
// mixed alpha, as a CSS gradient does, so a colour fading into transparent keeps its own colour.
float4 gradientColor(float4 from, float4 to, float t, float premultiplied)
{
    if (premultiplied < 0.5) return lerp(from, to, t);
    float4 mixed = lerp(float4(from.rgb * from.a, from.a), float4(to.rgb * to.a, to.a), t);
    return mixed.a > 0.0 ? float4(mixed.rgb / mixed.a, mixed.a) : float4(0.0, 0.0, 0.0, 0.0);
}

// ColorStops over the stop texture (#2528): five blocks of rows (offset, red, green, blue, alpha), read by Load texel by
// texel and NEVER filtered, in the colour slot, which coverage leaves free. colorA: the texels a row (x), the rows a
// block (y) and the cells (z).
float stopValue(int index, int block)
{
    int width = int(u.colorA.x);
    return colorTexture.Load(int3(index % width, block * int(u.colorA.y) + index / width, 0)).x;
}

float4 stopColor(int index)
{
    return float4(stopValue(index, 1), stopValue(index, 2), stopValue(index, 3), stopValue(index, 4));
}

// ColorStops.SpanAt then Paint.ColorAt's mix: the colour at a position along the gradient, the stop found by a binary
// search for the first offset past it, the first colour before the first stop and the last one past the last.
float4 tableColor(float t)
{
    int count = int(u.colorA.z);
    if (t != t) return stopColor(count - 1);
    int low = 0;
    int high = count;
    while (low < high)
    {
        int middle = (low + high) / 2;
        if (stopValue(middle, 0) <= t) low = middle + 1; else high = middle;
    }
    int at = low - 1;
    if (at < 0) return stopColor(0);
    if (at == count - 1) return stopColor(count - 1);
    float from = stopValue(at, 0);
    float to = stopValue(at + 1, 0);
    return gradientColor(stopColor(at), stopColor(at + 1), clamp((t - from) / (to - from), 0.0, 1.0), u.flags.w);
}

// Sdf.RoundedRect — quadrant radius select (y grows down), q = |p| − (half − r).
float sdRoundedRect(float2 p, float2 halfSize, float4 radii)
{
    float r = p.x >= 0.0
        ? (p.y >= 0.0 ? radii.z : radii.y)   // BR : TR
        : (p.y >= 0.0 ? radii.w : radii.x);  // BL : TL
    float2 q = abs(p) - (halfSize - r);
    float outside = length(max(q, 0.0));
    float inside = min(max(q.x, q.y), 0.0);
    return outside + inside - r;
}

// Sdf.Erf — Abramowitz and Stegun 7.1.27.
float erfApprox(float x)
{
    float a = abs(x);
    float d = 1.0 + a * (0.278393 + a * (0.230389 + a * (0.000972 + a * 0.078108)));
    d *= d;
    d *= d;
    float r = 1.0 - 1.0 / d;
    return x < 0.0 ? -r : r;
}

float cornerInset(float radius, float depth)
{
    if (radius <= 0.0 || depth <= 0.0) return 0.0;
    float d = min(depth, radius);
    return radius - sqrt(max(0.0, radius * radius - d * d));
}

// Sdf.ShadowCoverage (#2482): the rounded rectangle blurred by a Gaussian of σ = blur/2 — a rectangle's closed form, or
// eight rows summed, each a closed form along x. Radii are tl, tr, br, bl; everything local but deviceScale.
float shadowCoverage(float2 p, float2 halfSize, float4 radii, float blur, float deviceScale)
{
    if (halfSize.x <= 0.0 || halfSize.y <= 0.0) return 0.0;
    if (blur <= 0.0) return clamp(0.5 - sdRoundedRect(p, halfSize, radii) * deviceScale, 0.0, 1.0);

    float sigma = max(blur * deviceScale / 2.0, 0.28867513) / deviceScale;
    float k = 1.0 / (sigma * 1.41421356);
    if (radii.x <= 0.0 && radii.y <= 0.0 && radii.z <= 0.0 && radii.w <= 0.0)
    {
        return 0.25 * (erfApprox((halfSize.x - p.x) * k) - erfApprox((-halfSize.x - p.x) * k))
                    * (erfApprox((halfSize.y - p.y) * k) - erfApprox((-halfSize.y - p.y) * k));
    }

    float top = max(-halfSize.y, p.y - 3.0 * sigma);
    float bottom = min(halfSize.y, p.y + 3.0 * sigma);
    if (bottom <= top) return 0.0;

    float rowStep = (bottom - top) / 8.0;
    float sum = 0.0;
    float previous = erfApprox((top - p.y) * k);
    for (int i = 0; i < 8; i++)
    {
        float next = erfApprox((top + rowStep * (float(i) + 1.0) - p.y) * k);
        float y = top + rowStep * (float(i) + 0.5);
        float left = -halfSize.x + max(
            cornerInset(radii.x, radii.x - halfSize.y - y),
            cornerInset(radii.w, y - (halfSize.y - radii.w)));
        float right = halfSize.x - max(
            cornerInset(radii.y, radii.y - halfSize.y - y),
            cornerInset(radii.z, y - (halfSize.y - radii.z)));
        sum += (next - previous) * (erfApprox((right - p.x) * k) - erfApprox((left - p.x) * k));
        previous = next;
    }
    return 0.25 * sum;
}

// Sdf.AnnularSector — the W1 ring-slice primitive. EXACT transliteration of the normative C#:
// fold to the sector's symmetric half, then either the radial/edge-line max (angularly inside the
// inset wedge) or the distance to the inset edge segment; rounding is an euclidean inset + subtract.
// Radii slot reuse: [inner radius, start angle, end angle, rounding] (angles in radians, 0 = +X,
// increasing toward +Y — y grows down, clockwise on screen).
float sdAnnularSector(float2 p, float innerRadius, float outerRadius,
    float startAngle, float endAngle, float rounding)
{
    float rIn = innerRadius + rounding;
    float rOut = outerRadius - rounding;
    float mid = (startAngle + endAngle) / 2.0;
    float half = (endAngle - startAngle) / 2.0;

    float cosMid = cos(mid);
    float sinMid = sin(mid);
    float qx = cosMid * p.x + sinMid * p.y;
    float qy = abs(-sinMid * p.x + cosMid * p.y);
    float r = sqrt(qx * qx + qy * qy);

    float sinHalf = sin(half);
    float cosHalf = cos(half);
    float w = qx * sinHalf - qy * cosHalf;

    float d;
    if (w >= rounding)
    {
        d = max(max(rIn - r, r - rOut), rounding - w);
    }
    else
    {
        float s = clamp(qx * cosHalf + qy * sinHalf,
            sqrt(max(rIn * rIn - rounding * rounding, 0.0)),
            sqrt(max(rOut * rOut - rounding * rounding, 0.0)));
        float ex = s * cosHalf + rounding * sinHalf;
        float ey = s * sinHalf - rounding * cosHalf;
        float dx = qx - ex;
        float dy = qy - ey;
        d = sqrt(dx * dx + dy * dy);
    }
    return d - rounding;
}

// A border (#712), Sdf.Border and what it reads, transliterated. radii: tl, tr, br, bl; widths and over: left, top,
// right, bottom; a side's bit in `painted` is BorderSides': top 1, right 2, bottom 4, left 8.
float cornerRadius(float4 radii, bool left, bool top)
{
    return left ? (top ? radii.x : radii.w) : (top ? radii.y : radii.z);
}

float sdInnerBorder(float2 p, float2 halfSize, float4 radii, float4 widths)
{
    float2 inner = float2(halfSize.x - (widths.x + widths.z) / 2.0, halfSize.y - (widths.y + widths.w) / 2.0);
    if (inner.x <= 0.0 || inner.y <= 0.0) return 3.402823e38;

    float2 at = float2(p.x - (widths.x - widths.z) / 2.0, p.y - (widths.y - widths.w) / 2.0);
    bool left = at.x < 0.0;
    bool top = at.y < 0.0;
    float r = cornerRadius(radii, left, top);
    float rx = max(0.0, r - (left ? widths.x : widths.z));
    float ry = max(0.0, r - (top ? widths.y : widths.w));
    float qx = abs(at.x) - (inner.x - rx);
    float qy = abs(at.y) - (inner.y - ry);
    if (rx > 0.0 && ry > 0.0 && qx > 0.0 && qy > 0.0)
    {
        float k0 = sqrt(qx / rx * (qx / rx) + qy / ry * (qy / ry));
        float k1 = sqrt(qx / (rx * rx) * (qx / (rx * rx)) + qy / (ry * ry) * (qy / (ry * ry)));
        return k0 * (k0 - 1.0) / k1;
    }

    float mx = abs(at.x) - inner.x;
    float my = abs(at.y) - inner.y;
    float2 outside = float2(max(mx, 0.0), max(my, 0.0));
    return sqrt(outside.x * outside.x + outside.y * outside.y) + min(max(mx, my), 0.0);
}

float nearestGap(float fewer, float more, float nominal)
{
    return more <= 0.0 || abs(fewer - nominal) < abs(more - nominal) ? fewer : more;
}

// Sdf.ThinDots.
float thinDots(float s, float length_, float width, float scale)
{
    float period = 2.0 * width;
    float left = length_ - width - floor((length_ - width) / period) * period;
    float spare = (left < width || (left == width && width * scale >= 3.0) ? left : left - period) * scale;
    float shift = abs(spare) <= 1.0 ? trunc(spare) : floor(spare / 2.0);
    float end = width + (spare >= 3.0 ? 1.0 : 0.0) / scale;

    float distance = min(s - end, length_ - end - s);
    float first = period + shift / scale;
    float last = ceil((length_ - period - first) / period) - 1.0;
    if (last >= 0.0)
    {
        float nearest = clamp(floor((s - first - width / 2.0) / period + 0.5), 0.0, last);
        float dot_ = first + nearest * period;
        distance = min(distance, max(dot_ - s, s - dot_ - width));
    }
    return distance;
}

// Sdf.Pattern: line 1 dashed, 2 dotted.
float linePattern(float s, float t, float length_, float width, int lineKind, bool closed, float scale)
{
    bool dotted = lineKind == 2;
    float pixels = width * scale;
    float dash = dotted ? width : pixels < 3.0 ? 3.0 * width : 2.0 * width;
    float gap = dotted ? width : pixels < 3.0 ? 2.0 * width : width;
    if (!(dash + gap > 0.0)) return 1.0;
    bool square = dotted && pixels <= 3.0;

    if (closed)
    {
        float fewest = floor(length_ / (dash + gap));
        if (fewest < 1.0) return 1.0;
        gap = nearestGap((length_ - fewest * dash) / fewest, (length_ - (fewest + 1.0) * dash) / (fewest + 1.0), gap);
    }
    else if (length_ <= 2.0 * dash)
    {
        return 1.0;
    }
    else if (length_ <= 2.0 * dash + gap)
    {
        float squeeze = length_ / (2.0 * dash + gap);
        dash *= squeeze;
        gap *= squeeze;
    }
    else if (!square)
    {
        float fewest = floor((length_ + gap) / (dash + gap));
        gap = nearestGap((length_ - fewest * dash) / (fewest - 1.0), (length_ - (fewest + 1.0) * dash) / fewest, gap);
    }

    float period = dash + gap;
    float distance;
    if (square && !closed && length_ > 3.0 * width)
    {
        distance = thinDots(s, length_, width, scale);
    }
    else if (dotted && !square)
    {
        float first = closed ? 0.0 : dash / 2.0;
        float nearest = floor((s - first) / period + 0.5);
        if (!closed) nearest = clamp(nearest, 0.0, floor((length_ - dash) / period + 0.5));
        float along = s - (nearest * period + first);
        distance = sqrt(along * along + t * t) - width / 2.0;
    }
    else if (!closed && s <= dash)
    {
        distance = s - dash;
    }
    else if (!closed && s >= length_ - dash)
    {
        distance = length_ - dash - s;
    }
    else
    {
        float phase = s - floor(s / period) * period;
        distance = phase <= dash ? -min(phase, dash - phase) : min(phase - dash, period - phase);
    }
    return clamp(0.5 - distance * scale, 0.0, 1.0);
}

// Sdf.CornerArc: the centre line's radius, the angle to the join and the arc's length.
float3 cornerArc(float radius, float width, float beside)
{
    if (radius <= 0.0) return float3(0.0, 0.0, 0.0);
    float middle = max(0.0, radius - (width + beside) / 4.0);
    float a = beside * beside + width * width;
    float b = -2.0 * radius * (beside + width);
    float c = 2.0 * radius * radius - middle * middle;
    float disc = b * b - 4.0 * a * c;
    float angle;
    if (a <= 0.0 || disc < 0.0)
    {
        angle = beside < width ? 1.5707963 : 0.0;
    }
    else
    {
        float at = (-b - sqrt(disc)) / (2.0 * a);
        angle = clamp(atan2(radius - at * beside, radius - at * width), 0.0, 1.5707963);
    }
    return float3(middle, angle, middle * angle);
}

float sideLine(float2 p, float2 halfSize, float4 radii, float4 widths, bool horizontal, int lineKind, float scale)
{
    bool left = p.x < 0.0;
    bool top = p.y < 0.0;
    float u_ = halfSize.x - abs(p.x);
    float v = halfSize.y - abs(p.y);
    float width = horizontal ? (top ? widths.y : widths.w) : (left ? widths.x : widths.z);
    float beside = horizontal ? (left ? widths.x : widths.z) : (top ? widths.y : widths.w);
    float other = horizontal ? (left ? widths.z : widths.x) : (top ? widths.w : widths.y);
    float here = cornerRadius(radii, left, top);
    float there = horizontal ? cornerRadius(radii, !left, top) : cornerRadius(radii, left, !top);
    float span = horizontal ? 2.0 * halfSize.x : 2.0 * halfSize.y;
    float along = horizontal ? u_ : v;
    float across = horizontal ? v : u_;

    float3 near = cornerArc(here, width, beside);
    float3 far = cornerArc(there, width, other);
    float length_ = near.z + max(0.0, span - here - there) + far.z;

    float s;
    float t;
    if (here > 0.0 && along < here)
    {
        float phi = clamp(atan2(max(here - along, 0.0), here - across), 0.0, near.y);
        s = near.x * (near.y - phi);
        t = sqrt((here - along) * (here - along) + (here - across) * (here - across)) - near.x;
    }
    else
    {
        s = near.z + (along - here);
        t = across - width / 2.0;
    }
    if (horizontal ? !left : !top) s = length_ - s;
    return linePattern(clamp(s, 0.0, length_), t, length_, width, lineKind, false, scale);
}

float closedLine(float2 p, float2 halfSize, float4 radii, float width, int lineKind, float scale)
{
    float hw = halfSize.x - width / 2.0;
    float hh = halfSize.y - width / 2.0;
    float tl = max(0.0, radii.x - width / 2.0);
    float tr = max(0.0, radii.y - width / 2.0);
    float br = max(0.0, radii.z - width / 2.0);
    float bl = max(0.0, radii.w - width / 2.0);
    const float quarter = 1.5707963;
    float topSide = max(0.0, 2.0 * hw - tl - tr);
    float rightSide = max(0.0, 2.0 * hh - tr - br);
    float bottomSide = max(0.0, 2.0 * hw - br - bl);
    float leftSide = max(0.0, 2.0 * hh - bl - tl);
    float rightStart = topSide + quarter * tr;
    float bottomStart = rightStart + rightSide + quarter * br;
    float leftStart = bottomStart + bottomSide + quarter * bl;
    float length_ = leftStart + leftSide + quarter * tl;

    bool left = p.x < 0.0;
    bool top = p.y < 0.0;
    float r = left ? (top ? tl : bl) : (top ? tr : br);
    float qx = abs(p.x) - (hw - r);
    float qy = abs(p.y) - (hh - r);

    float s;
    float t;
    if (r > 0.0 && qx > 0.0 && qy > 0.0)
    {
        float phi = atan2(qx, qy);
        t = sqrt(qx * qx + qy * qy) - r;
        s = top ? (left ? length_ - r * phi : topSide + r * phi)
                : (left ? bottomStart + bottomSide + r * phi : rightStart + rightSide + r * (quarter - phi));
    }
    else if (abs(p.y) - hh >= abs(p.x) - hw)
    {
        t = abs(p.y) - hh;
        s = top ? clamp(p.x + hw - tl, 0.0, topSide) : bottomStart + clamp(hw - br - p.x, 0.0, bottomSide);
    }
    else
    {
        t = abs(p.x) - hw;
        s = left ? leftStart + clamp(hh - bl - p.y, 0.0, leftSide) : rightStart + clamp(p.y + hh - tr, 0.0, rightSide);
    }
    return linePattern(s, t, length_, width, lineKind, true, scale);
}

// Sdf.Border: one command's coverage of its border.
float borderCoverage(float2 p, float2 halfSize, float4 radii, float4 widths, float4 over, int code, float2 cut, float scale)
{
    float outer = clamp(0.5 - sdRoundedRect(p, halfSize, radii) * scale, 0.0, 1.0);
    if (outer <= 0.0) return 0.0;
    float band = outer - clamp(0.5 - sdInnerBorder(p, halfSize, radii, widths) * scale, 0.0, 1.0);
    if (band <= 0.0) return 0.0;

    int painted = code & 15;
    int lineKind = (code >> 4) & 3;
    bool left = p.x < 0.0;
    bool top = p.y < 0.0;
    float u_ = halfSize.x - abs(p.x);
    float v = halfSize.y - abs(p.y);
    float wx = left ? widths.x : widths.z;
    float wy = top ? widths.y : widths.w;
    float horizontal = wy <= 0.0 ? 0.0 : wx <= 0.0 ? 1.0
        : clamp(0.5 + (u_ * wy - v * wx) / sqrt(wx * wx + wy * wy) * scale, 0.0, 1.0);
    float vertical = 1.0 - horizontal;

    int horizontalSide = top ? 1 : 4;
    int verticalSide = left ? 8 : 2;
    float mine = 0.0;
    bool closed = lineKind != 0 && painted == 15
        && widths.x == widths.y && widths.z == widths.y && widths.w == widths.y
        && (radii.x > 0.0 || radii.y > 0.0 || radii.z > 0.0 || radii.w > 0.0);
    if (closed)
    {
        mine = closedLine(p, halfSize, radii, widths.y, lineKind, scale);
    }
    else
    {
        if (horizontal > 0.0 && (painted & horizontalSide) != 0)
            mine += horizontal * (lineKind == 0 ? 1.0 : sideLine(p, halfSize, radii, widths, true, lineKind, scale));
        if (vertical > 0.0 && (painted & verticalSide) != 0)
            mine += vertical * (lineKind == 0 ? 1.0 : sideLine(p, halfSize, radii, widths, false, lineKind, scale));
    }
    if (mine <= 0.0) return 0.0;

    float covered = horizontal * (top ? over.y : over.w) + vertical * (left ? over.x : over.z);
    float drawn = clamp(band * mine / max(1.0 - band * covered, 0.0001), 0.0, 1.0);
    // Sdf.Border: the gap a cut side leaves (#3011), bit 6 the top side and bit 7 the bottom one.
    if ((code & (top ? 64 : 128)) != 0)
    {
        float x = p.x + halfSize.x;
        drawn *= 1.0 - clamp(0.5 + (x - cut.x) * scale, 0.0, 1.0) * clamp(0.5 + (cut.y - x) * scale, 0.0, 1.0);
    }
    return drawn;
}

[shader("vertex")]
float4 fullscreen_vertex(uint vid: SV_VertexID) : SV_Position
{
    // Fullscreen triangle, no vertex buffer.
    float2 positions[3] = { float2(-1.0, -1.0), float2(3.0, -1.0), float2(-1.0, 3.0) };
    return float4(positions[vid], 0.0, 1.0);
}

[shader("fragment")]
float4 sdf_fragment(float4 position: SV_Position) : SV_Target
{
    // position.xy is the pixel CENTER in device space — the Reference's sampling point.
    float2 pixel = position.xy;
    float2 local = float2(
        pixel.x * u.inv0.x + pixel.y * u.inv0.y + u.inv0.z,
        pixel.x * u.inv1.x + pixel.y * u.inv1.y + u.inv1.z);

    // flags.x: 0 fill · 1 stroke · 2 outer shadow · 3 ANNULAR SECTOR (radii slots carry its params) · 4 inner shadow ·
    // 5 border (#712): rect and radii its outer shape, gradient its widths, colorB the alphas painted over it, inv1.w the
    // sides it paints and its line.
    float coverage;
    if (u.flags.x > 4.5)
    {
        coverage = borderCoverage(local - u.rect.xy, u.rect.zw, u.radii, u.gradient, u.colorB, int(u.inv1.w), u.flags.yw, u.inv0.w);
    }
    else if (u.flags.x > 1.5 && (u.flags.x < 2.5 || u.flags.x > 3.5))
    {
        // A shadow (#2482): rect and radii are its blurred shape, colorB and gradient the box it is cut against.
        float inside = clamp(0.5 - sdRoundedRect(local - u.colorB.xy, u.colorB.zw, u.gradient) * u.inv0.w, 0.0, 1.0);
        bool inner = u.flags.x > 3.5;
        // Sdf.OuterCut: an outer shadow keeps what its box, which covers flags.w of its edge, leaves of the pixel.
        float cut = inner ? inside : (inside >= 1.0 ? 0.0 : (1.0 - inside) / (1.0 - inside * u.flags.w));
        if (cut <= 0.0) discard;
        float shadow = shadowCoverage(local - u.rect.xy, u.rect.zw, u.radii, u.inv1.w, u.inv0.w);
        coverage = (inner ? 1.0 - shadow : shadow) * cut;
    }
    else
    {
        float d;
        if (u.flags.x > 2.5)
        {
            d = sdAnnularSector(local - u.rect.xy, u.radii.x, u.rect.z, u.radii.y, u.radii.z, u.radii.w);
        }
        else
        {
            d = sdRoundedRect(local - u.rect.xy, u.rect.zw, u.radii);
            if (u.flags.x > 0.5 && u.flags.x < 1.5)
                d = abs(d) - u.inv1.w / 2.0;  // Sdf.Stroke — centered band
        }
        coverage = clamp(0.5 - d * u.inv0.w, 0.0, 1.0);  // Sdf.Coverage, device-scaled
    }
    if (coverage <= 0.0) discard;

    // Baked clip: multiply by the clip rrect's coverage in DEVICE space (scale 1) — the exact
    // Reference math, so clip edges anti-alias identically on every rasterizer.
    if (u.flags.z > 0.5)
    {
        float cd = sdRoundedRect(pixel - u.clipRect.xy, u.clipRect.zw, u.clipRadii);
        coverage *= clamp(0.5 - cd, 0.0, 1.0);
        if (coverage <= 0.0) discard;
    }

    // Paint.ColorAt — gradients mix their stops in sRGB space, straight or premultiplied (flags.w).
    // A border is solid and keeps flags.y for its gap (#3011).
    float kind = u.flags.x > 4.5 ? 0.0 : u.flags.y;
    // flags.y: 0 solid · 1 linear (axis in `gradient`) · 2 RADIAL (center.xy + radii.zw, same slots) · 3 and 4 the
    // same two with their stops in a texture (tableColor), their position not held to 0..1.
    float4 srgb = u.colorA;
    if (kind > 3.5)
    {
        float dx = u.gradient.z <= 0.0 ? 0.0 : (local.x - u.gradient.x) / u.gradient.z;
        float dy = u.gradient.w <= 0.0 ? 0.0 : (local.y - u.gradient.y) / u.gradient.w;
        srgb = tableColor(sqrt(dx * dx + dy * dy));
    }
    else if (kind > 2.5)
    {
        float2 axis = u.gradient.zw - u.gradient.xy;
        float len2 = dot(axis, axis);
        srgb = tableColor(len2 <= 0.0 ? 0.0 : dot(local - u.gradient.xy, axis) / len2);
    }
    else if (kind > 1.5)
    {
        // Elliptical radial: normalizing by each radius maps the ellipse to a unit circle.
        float dx = u.gradient.z <= 0.0 ? 0.0 : (local.x - u.gradient.x) / u.gradient.z;
        float dy = u.gradient.w <= 0.0 ? 0.0 : (local.y - u.gradient.y) / u.gradient.w;
        float t = clamp(sqrt(dx * dx + dy * dy), 0.0, 1.0);
        srgb = gradientColor(u.colorA, u.colorB, t, u.flags.w);
    }
    else if (kind > 0.5)
    {
        float2 axis = u.gradient.zw - u.gradient.xy;
        float len2 = dot(axis, axis);
        float t = len2 <= 0.0 ? 0.0 : clamp(dot(local - u.gradient.xy, axis) / len2, 0.0, 1.0);
        srgb = gradientColor(u.colorA, u.colorB, t, u.flags.w);
    }

    // ColorSpace.ToPremultiplied(color, coverage): the encoded color, premultiplied by alpha·coverage. The UNORM
    // target stores it as it is, and the hardware blends encoded values, as the browser does (#1953).
    float a = srgb.a * coverage;
    return float4(srgb.rgb * a, a);
}

// W4b — DrawCommandKind.Texture: A8 coverage × tint, NEAREST via texel Load (rasters are
// device-scale, texels map 1:1 — no sampler, no filtering, exact parity with the Reference).
// Uniform reuse: rect packs the draw rect (center/half); gradient.xy carries the texture size.
[shader("fragment")]
float4 textured_fragment(float4 position: SV_Position) : SV_Target
{
    float2 pixel = position.xy;
    float2 local = float2(
        pixel.x * u.inv0.x + pixel.y * u.inv0.y + u.inv0.z,
        pixel.x * u.inv1.x + pixel.y * u.inv1.y + u.inv1.z);

    // UV inside the draw rect — outside is empty (the Reference's early-out).
    float2 rectMin = u.rect.xy - u.rect.zw;
    float2 uv = (local - rectMin) / (u.rect.zw * 2.0);
    if (uv.x < 0.0 || uv.x >= 1.0 || uv.y < 0.0 || uv.y >= 1.0) discard;

    int tx = min(int(u.gradient.x) - 1, int(uv.x * u.gradient.x));
    int ty = min(int(u.gradient.y) - 1, int(uv.y * u.gradient.y));
    float coverage = coverageTexture.Load(int3(tx, ty, 0));
    if (coverage <= 0.0) discard;

    // GRADIENT TINT (gradient text, and artwork's own runs): the geometry rides `radii` and the
    // second stop `colorB` — both slots the textured path never used, so this needed no uniform
    // re-layout. `flags.y` says WHICH run: 1 linear, 2 elliptical radial, the same two the SDF
    // path draws. The interpolation is the SAME sRGB-space mix Paint.ColorAt performs, so a run
    // over glyph coverage, a run over artwork and a run over an rrect fill cannot disagree.
    float4 srgb = u.colorA;
    if (u.flags.y > 3.5)
    {
        float dx = u.radii.z <= 0.0 ? 0.0 : (local.x - u.radii.x) / u.radii.z;
        float dy = u.radii.w <= 0.0 ? 0.0 : (local.y - u.radii.y) / u.radii.w;
        srgb = tableColor(sqrt(dx * dx + dy * dy));
    }
    else if (u.flags.y > 2.5)
    {
        float2 axis = u.radii.zw - u.radii.xy;
        float len2 = dot(axis, axis);
        srgb = tableColor(len2 <= 0.0 ? 0.0 : dot(local - u.radii.xy, axis) / len2);
    }
    else if (u.flags.y > 1.5)
    {
        // radii.xy = centre, radii.zw = the (x, y) radii — normalized elliptical distance.
        float dx = u.radii.z <= 0.0 ? 0.0 : (local.x - u.radii.x) / u.radii.z;
        float dy = u.radii.w <= 0.0 ? 0.0 : (local.y - u.radii.y) / u.radii.w;
        float t = clamp(sqrt(dx * dx + dy * dy), 0.0, 1.0);
        srgb = gradientColor(u.colorA, u.colorB, t, u.flags.w);
    }
    else if (u.flags.y > 0.5)
    {
        float2 axis = u.radii.zw - u.radii.xy;
        float len2 = dot(axis, axis);
        float t = len2 <= 0.0 ? 0.0 : clamp(dot(local - u.radii.xy, axis) / len2, 0.0, 1.0);
        srgb = gradientColor(u.colorA, u.colorB, t, u.flags.w);
    }

    // flags.x: text's glyphs keep their weight (GlyphCoverage), corrected for the colour they are drawn in, before
    // the clip, as the Reference does.
    if (u.flags.x > 0.5) coverage = glyphCoverage(coverage, srgb.rgb);

    if (u.flags.z > 0.5)
    {
        float cd = sdRoundedRect(pixel - u.clipRect.xy, u.clipRect.zw, u.clipRadii);
        coverage *= clamp(0.5 - cd, 0.0, 1.0);
        if (coverage <= 0.0) discard;
    }

    float a = srgb.a * coverage;
    return float4(srgb.rgb * a, a);  // encoded, premultiplied: ColorSpace.ToPremultiplied
}

// DUAL-KAWASE BLUR (plan W3/D6b) — the two halves of the pyramid, each one fullscreen draw over
// the DESTINATION with the source bound at binding 2 and the LINEAR sampler at binding 3. The tap
// pattern transliterates Blur.cs (the normative math): 5 taps averaged /8 going down, 8 taps /12
// coming up, offsets of half a destination texel carried in `gradient.xy` so the shader never
// divides. Samples arrive ENCODED and premultiplied, as the UNORM targets store them, and are
// filtered there, as the browser blurs (#1953), exactly like the CPU twin.
[shader("fragment")]
float4 blur_down(float4 position: SV_Position) : SV_Target
{
    float2 uv = position.xy / (u.rect.zw * 2.0);
    float2 half_ = u.gradient.xy;

    float4 sum = colorTexture.Sample(textureSampler, uv) * 4.0;
    sum += colorTexture.Sample(textureSampler, uv - half_);
    sum += colorTexture.Sample(textureSampler, uv + half_);
    sum += colorTexture.Sample(textureSampler, uv + float2(half_.x, -half_.y));
    sum += colorTexture.Sample(textureSampler, uv - float2(half_.x, -half_.y));
    return sum / 8.0;
}

[shader("fragment")]
float4 blur_up(float4 position: SV_Position) : SV_Target
{
    float2 uv = position.xy / (u.rect.zw * 2.0);
    float2 half_ = u.gradient.xy;

    float4 sum = colorTexture.Sample(textureSampler, uv + float2(-half_.x * 2.0, 0.0));
    sum += colorTexture.Sample(textureSampler, uv + float2(-half_.x, half_.y)) * 2.0;
    sum += colorTexture.Sample(textureSampler, uv + float2(0.0, half_.y * 2.0));
    sum += colorTexture.Sample(textureSampler, uv + float2(half_.x, half_.y)) * 2.0;
    sum += colorTexture.Sample(textureSampler, uv + float2(half_.x * 2.0, 0.0));
    sum += colorTexture.Sample(textureSampler, uv + float2(half_.x, -half_.y)) * 2.0;
    sum += colorTexture.Sample(textureSampler, uv + float2(0.0, -half_.y * 2.0));
    sum += colorTexture.Sample(textureSampler, uv + float2(-half_.x, -half_.y)) * 2.0;
    return sum / 12.0;
}

// GROUP-OPACITY LAYER COMPOSITE (spec S1): draws an offscreen layer over the surface below at the
// layer's alpha. The source is a RENDER TARGET, so its texels are already PREMULTIPLIED and
// encoded, as the UNORM target stores them — compositing at alpha is therefore a plain scale of the
// premultiplied value, NOT the straight-alpha math textured_rgba_fragment does. That difference is
// exactly why this needs its own entry point instead of reusing the image path.
// Uniform reuse: colorA.a carries the layer alpha; gradient.xy the texture size.
[shader("fragment")]
float4 layer_composite(float4 position: SV_Position) : SV_Target
{
    float2 pixel = position.xy;
    float2 local = float2(
        pixel.x * u.inv0.x + pixel.y * u.inv0.y + u.inv0.z,
        pixel.x * u.inv1.x + pixel.y * u.inv1.y + u.inv1.z);

    float2 rectMin = u.rect.xy - u.rect.zw;
    float2 uv = (local - rectMin) / (u.rect.zw * 2.0);
    if (uv.x < 0.0 || uv.x >= 1.0 || uv.y < 0.0 || uv.y >= 1.0) discard;

    int tx = min(int(u.gradient.x) - 1, int(uv.x * u.gradient.x));
    int ty = min(int(u.gradient.y) - 1, int(uv.y * u.gradient.y));
    float4 texel = colorTexture.Load(int3(tx, ty, 0));

    float alpha = u.colorA.a;
    if (u.flags.z > 0.5)
    {
        float cd = sdRoundedRect(pixel - u.clipRect.xy, u.clipRect.zw, u.clipRadii);
        alpha *= clamp(0.5 - cd, 0.0, 1.0);
    }
    if (alpha <= 0.0) discard;

    return texel * alpha;
}

// W4 images — DrawCommandKind.Texture with an Rgba8 texture: the texel IS the color, and a flat
// tint gives it its OPACITY alone (colorA.a, #1073), so a color emoji in a half-transparent ink is
// half-transparent; NEAREST via Load like the coverage path. The _sRGB texture view hands the
// sample back LINEAR; it is encoded, then premultiplied by its alpha (× clip coverage) for the src-over
// blend, which runs on encoded values (#1953).
[shader("fragment")]
float4 textured_rgba_fragment(float4 position: SV_Position) : SV_Target
{
    float2 pixel = position.xy;
    float2 local = float2(
        pixel.x * u.inv0.x + pixel.y * u.inv0.y + u.inv0.z,
        pixel.x * u.inv1.x + pixel.y * u.inv1.y + u.inv1.z);

    float2 rectMin = u.rect.xy - u.rect.zw;
    float2 uv = (local - rectMin) / (u.rect.zw * 2.0);
    if (uv.x < 0.0 || uv.x >= 1.0 || uv.y < 0.0 || uv.y >= 1.0) discard;

    int tx = min(int(u.gradient.x) - 1, int(uv.x * u.gradient.x));
    int ty = min(int(u.gradient.y) - 1, int(uv.y * u.gradient.y));
    float4 texel = colorTexture.Load(int3(tx, ty, 0));

    float coverage = u.flags.y > 0.5 ? 1.0 : u.colorA.a;
    if (u.flags.z > 0.5)
    {
        float cd = sdRoundedRect(pixel - u.clipRect.xy, u.clipRect.zw, u.clipRadii);
        coverage *= clamp(0.5 - cd, 0.0, 1.0);
    }

    float a = texel.a * coverage;
    if (a <= 0.0) discard;
    return float4(linearToSrgb3(texel.rgb) * a, a);
}

// Tiling.TryTexel, one axis: the cell is floor(offset / period), so it is negative left of and above
// the origin; an axis that does not repeat keeps cell 0 alone; the position inside the cell must be
// below the extent, which is the spaced gap, unless the tile fills its period (then a rounding onto
// its far edge is the seam, not a hole). Answers the texel position, or -1 where no tile is.
float tileTexel(float offset, float period, float extent, float repeats, float size)
{
    if (!(period > 0.0) || !(extent > 0.0) || size <= 0.0) return -1.0;
    float cell = floor(offset / period);
    float within = offset - cell * period;
    // Settled by the remainder, as the C# does: a reciprocal's hair either side of a whole cell moves the
    // cell, never the tile a point on its start belongs to.
    if (within < 0.0) { cell -= 1.0; within += period; }
    else if (within >= period) { cell += 1.0; within -= period; }
    if (repeats < 0.5 && cell != 0.0) return -1.0;
    if (within >= extent && extent < period) return -1.0;
    return min(within / extent, 1.0) * size;
}

// Tiling.Sample's index on one axis: wrapped where tiles touch, held at the edge where they do not.
// The remainder is only ever taken of an index that is not negative (#2175). `((index % size) + size) %
// size` asked OpSRem for the remainder of -1, which SPIR-V defines, and an NVIDIA GeForce GTX 1070
// (driver 560.94, Windows 11) drew the two pixel rows after every horizontal seam of a 4-by-3 tile wrong:
// the height of 3, never a vertical seam, the width of 4. `index % size` corrected when negative failed
// the same way there, and this form passes the Vulkan parity there.
int tileIndex(int index, int size, float wraps)
{
    if (wraps < 0.5) return clamp(index, 0, size - 1);
    return index < 0 ? size - 1 - ((-1 - index) % size) : index % size;
}

// One texel of the tile, PREMULTIPLIED: the _sRGB view hands it back linear and straight.
float4 tileTexelPremultiplied(int x, int y)
{
    float4 texel = colorTexture.Load(int3(x, y, 0));
    return float4(texel.rgb * texel.a, texel.a);
}

// #1937 — DrawCommandKind.TiledTexture: ONE Rgba8 tile repeated over the command's area, transliterating
// Tiling (the normative C#). The period and the phase are exact, never moved to a pixel; each pixel
// samples the fraction of the tile it falls in, filtered linearly between four texel Loads in
// premultiplied linear light (no sampler, so the Reference backend's weights are the GPU's), then encoded
// to blend as the web blends (#1953), wrapping where
// tiles touch. Slots textured_rgba_fragment leaves unused carry the tiling, so the block keeps its
// layout: radii.xy the origin, radii.zw the period, colorA.xy the extent, colorA.w the opacity,
// colorB.xy whether each axis repeats, colorB.zw whether it wraps, gradient.xy the texture's size.
[shader("fragment")]
float4 tiled_rgba_fragment(float4 position: SV_Position) : SV_Target
{
    float2 pixel = position.xy;
    float2 local = float2(
        pixel.x * u.inv0.x + pixel.y * u.inv0.y + u.inv0.z,
        pixel.x * u.inv1.x + pixel.y * u.inv1.y + u.inv1.z);

    // Outside the area there is no tile (the Reference's early-out).
    float2 rectMin = u.rect.xy - u.rect.zw;
    float2 inside = (local - rectMin) / (u.rect.zw * 2.0);
    if (inside.x < 0.0 || inside.x >= 1.0 || inside.y < 0.0 || inside.y >= 1.0) discard;

    float x = tileTexel(local.x - u.radii.x, u.radii.z, u.colorA.x, u.colorB.x, u.gradient.x);
    if (x < 0.0) discard;
    float y = tileTexel(local.y - u.radii.y, u.radii.w, u.colorA.y, u.colorB.y, u.gradient.y);
    if (y < 0.0) discard;

    int width = int(u.gradient.x);
    int height = int(u.gradient.y);
    float fx = x - 0.5;
    float fy = y - 0.5;
    float x0 = floor(fx);
    float y0 = floor(fy);
    float ax = fx - x0;
    float ay = fy - y0;
    int left = tileIndex(int(x0), width, u.colorB.z);
    int right = tileIndex(int(x0) + 1, width, u.colorB.z);
    int top = tileIndex(int(y0), height, u.colorB.w);
    int bottom = tileIndex(int(y0) + 1, height, u.colorB.w);
    float4 above = lerp(tileTexelPremultiplied(left, top), tileTexelPremultiplied(right, top), ax);
    float4 below = lerp(tileTexelPremultiplied(left, bottom), tileTexelPremultiplied(right, bottom), ax);
    float4 filtered = lerp(above, below, ay);

    float coverage = u.colorA.w;
    if (u.flags.z > 0.5)
    {
        float cd = sdRoundedRect(pixel - u.clipRect.xy, u.clipRect.zw, u.clipRadii);
        coverage *= clamp(0.5 - cd, 0.0, 1.0);
    }

    if (filtered.a <= 0.0) discard;
    // Tiling.Sample's PremultipliedColor.FromLinear: filtered in linear light, encoded to blend.
    float4 encoded = float4(linearToSrgb3(filtered.rgb / filtered.a) * filtered.a, filtered.a);
    float4 result = encoded * coverage;
    if (result.a <= 0.0) discard;
    return result;  // premultiplied, encoded; the UNORM target stores it as it is
}

// LayerOpacityMask.Beyond: a position "infinitely far" along the ray, past every stop (the vocabulary bounds an
// offset by a million) and finite, since fast-math may drop an infinity. Every position is held within it, so the
// squares of a radial's distance never overflow.
static const float maskBeyond = 1.0e18;

// LayerOpacityMask.ParameterAt, not clamped to 0..1: a stop may sit past 1 or before 0, so Paint's clamped
// parameter cannot serve. flags.y 1 linear (the axis in `gradient`), 2 radial (the centre and the two radii in the
// same four floats). A radius of nothing on an axis is CSS's degenerate ellipse: the position is maskBeyond
// everywhere off that axis's centre line.
float maskParameter(float2 local)
{
    if (u.flags.y > 1.5)
    {
        float2 offset = local - u.gradient.xy;
        float dx = 0.0;
        float dy = 0.0;
        bool beyond = false;
        if (u.gradient.z > 0.0) dx = clamp(offset.x / u.gradient.z, -maskBeyond, maskBeyond); else if (offset.x != 0.0) beyond = true;
        if (u.gradient.w > 0.0) dy = clamp(offset.y / u.gradient.w, -maskBeyond, maskBeyond); else if (offset.y != 0.0) beyond = true;
        return beyond ? maskBeyond : min(sqrt(dx * dx + dy * dy), maskBeyond);
    }
    float2 axis = u.gradient.zw - u.gradient.xy;
    float len2 = dot(axis, axis);
    return len2 <= 0.0 ? 0.0 : clamp(dot(local - u.gradient.xy, axis) / len2, -maskBeyond, maskBeyond);
}

// A stop's offset and opacity, read by Load from the stop texture MaskStops lays out: colorB.x stops a row, colorB.y
// rows of offsets, then as many rows of opacities.
float maskStopOffset(int index)
{
    int width = int(u.colorB.x);
    return coverageTexture.Load(int3(index % width, index / width, 0));
}

float maskStopOpacity(int index)
{
    int width = int(u.colorB.x);
    return coverageTexture.Load(int3(index % width, int(u.colorB.y) + index / width, 0));
}

// LayerOpacityMask.OpacityAt over the stop texture, read by Load texel by texel and NEVER filtered, flags.w stops.
// The stop is found by a binary search for the first offset past t, so a pixel reads O(log N) texels however many
// stops there are. Piecewise linear between the stops, the first stop's opacity before it and the last stop's after
// it, the later stop of a pair at one offset from the step on: a hard stop is as hard as the browsers draw it, which a
// filtered ramp would soften.
float maskOpacity(float t)
{
    int count = int(u.flags.w);
    if (t != t) return maskStopOpacity(count - 1);
    int low = 0;
    int high = count;
    while (low < high)
    {
        int middle = (low + high) / 2;
        if (maskStopOffset(middle) <= t) low = middle + 1; else high = middle;
    }
    int at = low - 1;
    if (at < 0) return maskStopOpacity(0);
    if (at == count - 1) return maskStopOpacity(count - 1);
    float fromOffset = maskStopOffset(at);
    float toOffset = maskStopOffset(at + 1);
    float opacityFrom = maskStopOpacity(at);
    float opacityTo = maskStopOpacity(at + 1);
    return opacityFrom + (opacityTo - opacityFrom) * saturate((t - fromOffset) / (toOffset - fromOffset));
}

// #1938 — a masked GROUP layer's composite: the layer a subtree drew into (the colour slot, premultiplied and
// encoded like layer_composite's, #1953) multiplied at every device pixel by the mask's opacity at the pixel's LOCAL
// point, so the mask follows the node's transform and is exact at any scale. Transliterates LayerOpacityMask
// (the normative C#). Uniform reuse, no new slot: inv0/inv1 the node's inverse transform (device → local) and
// inv0.w its scale, rect the node's local rect (the composite is nothing outside it, its edge antialiased),
// gradient the geometry, flags.y the kind, flags.w the stop count and colorB.xy the stop texture's layout,
// flags.z and clipRect/clipRadii the clip, colorA.a the layer's alpha. The layer is the surface's size, so it is read by DEVICE pixel.
[shader("fragment")]
float4 opacity_mask_composite(float4 position: SV_Position) : SV_Target
{
    float2 pixel = position.xy;
    float2 local = float2(
        pixel.x * u.inv0.x + pixel.y * u.inv0.y + u.inv0.z,
        pixel.x * u.inv1.x + pixel.y * u.inv1.y + u.inv1.z);

    // The node's rect cuts what overflows it, its edge antialiased as a fill's is: the local distance scaled to
    // device pixels by inv0.w, so a rect on whole device pixels leaves every centre wholly in or out.
    float edge = clamp(0.5 - sdRoundedRect(local - u.rect.xy, u.rect.zw, float4(0.0, 0.0, 0.0, 0.0)) * u.inv0.w, 0.0, 1.0);
    if (edge <= 0.0) discard;

    float4 texel = colorTexture.Load(int3(int2(pixel), 0));
    if (texel.a <= 0.0) discard;

    float alpha = u.colorA.a * edge * maskOpacity(maskParameter(local));
    if (u.flags.z > 0.5)
    {
        float cd = sdRoundedRect(pixel - u.clipRect.xy, u.clipRect.zw, u.clipRadii);
        alpha *= clamp(0.5 - cd, 0.0, 1.0);
    }
    // Not a number is nothing (a NaN passes `alpha <= 0`), and no alpha is more than the texel: the Reference
    // backend skips and caps the same.
    if (!(alpha > 0.0)) discard;

    return texel * min(alpha, 1.0);
}
