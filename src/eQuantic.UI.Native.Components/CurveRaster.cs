using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Where a curve is rasterized and drawn (#2430): <paramref name="Quad"/>, in the space of the node, is exactly the
/// device pixels <paramref name="Pixels"/> counts, so a texel is one device pixel. A coverage texture is sampled
/// <c>Nearest</c>, and any other size repeats a row of texels or leaves one out, which steps every edge that crosses it.
/// <paramref name="Scaled"/> says a transform gave it another size than the device's scale does.
/// </summary>
internal readonly record struct CurveRaster(Rect Quad, CurvePixels Pixels, bool Scaled = false)
{
    /// <summary>The longest side a scale asks a raster for, in device pixels: past it the raster is magnified, rather
    /// than asking for a texture a GPU may refuse.</summary>
    internal const float LongestSide = 4096;

    /// <summary>How finely a pixel is divided: an edge is drawn within a 128th of a pixel of where it is, and a curve
    /// that stands still keeps its raster whatever a float's last digits do.</summary>
    private const float Steps = 64;

    /// <summary>
    /// The raster of a curve whose box is <paramref name="box"/>, under the transform <paramref name="builder"/> draws
    /// with now.
    /// <list type="bullet">
    /// <item>With nothing but the device's own scale around it (<paramref name="deviceScale"/>), the box stands on whole
    /// device pixels as a fill does (#1344), and as a browser places an <c>&lt;svg&gt;</c>.</item>
    /// <item>Under a scale it stands exactly where the transform puts it, a fraction of a pixel included, and each axis
    /// has its own scale, as Skia draws a path and a browser an <c>&lt;svg&gt;</c> under a CSS transform. Moved to whole
    /// pixels there, a curve that grows would grow in jumps.</item>
    /// <item>Turned or skewed, no pixel grid lines up with it, and past the largest raster it is magnified: it is made at
    /// <paramref name="drawnScale"/>, the scale a text is, or at the largest raster's.</item>
    /// </list>
    /// Under a transform of the paint, a loop that pulses, the box is first where it lands on its pixels, as a fill's is.
    /// </summary>
    public static CurveRaster Of(DisplayListBuilder builder, Rect box, float deviceScale, float drawnScale)
    {
        if (builder.MovesPaint) box = builder.OnDevicePixels(box);
        var transform = builder.CurrentTransform;
        if (transform.M12 != 0 || transform.M21 != 0 || transform.M11 <= 0 || transform.M22 <= 0)
            return AtScale(box, drawnScale, deviceScale);

        if (transform.M11 == deviceScale && transform.M22 == deviceScale)
        {
            var quad = builder.OnDevicePixels(box);
            return new CurveRaster(quad, new CurvePixels(
                Math.Max(1, (int)MathF.Round(quad.Width * deviceScale)), Math.Max(1, (int)MathF.Round(quad.Height * deviceScale))));
        }

        var longest = MathF.Max(LongestSide, MathF.Max(box.Width, box.Height) * deviceScale);
        if (box.Width * transform.M11 > longest || box.Height * transform.M22 > longest)
            return AtScale(box, drawnScale, deviceScale);

        var (x, width, left, boxWidth) = Span(box.Left * transform.M11 + transform.M31, box.Right * transform.M11 + transform.M31);
        var (y, height, top, boxHeight) = Span(box.Top * transform.M22 + transform.M32, box.Bottom * transform.M22 + transform.M32);
        return new CurveRaster(
            Rect.FromLTRB((x - transform.M31) / transform.M11, (y - transform.M32) / transform.M22,
                (x + width - transform.M31) / transform.M11, (y + height - transform.M32) / transform.M22),
            new CurvePixels(width, height, left, top, boxWidth, boxHeight), Scaled: true);
    }

    /// <summary>The whole box at one scale, what is left when no texel can be a device pixel: <paramref name="scale"/>,
    /// or less where a side would pass <see cref="LongestSide"/>, and never less than the device's for that.</summary>
    public static CurveRaster AtScale(Rect box, float scale, float deviceScale)
    {
        scale = MathF.Min(scale, MathF.Max(deviceScale, LongestSide / MathF.Max(MathF.Max(box.Width, box.Height), 1)));
        return new CurveRaster(box, new CurvePixels(
            Math.Max(1, (int)MathF.Ceiling(box.Width * scale)), Math.Max(1, (int)MathF.Ceiling(box.Height * scale))),
            Scaled: scale != deviceScale);
    }

    /// <summary>
    /// The part of this raster that <paramref name="reach"/> meets, a rect in the space of the node: the same pixels, and
    /// only them. Null where it meets none. A map's shape covers a hundredth of the map, and a raster of the whole map for
    /// each shape of it is gigabytes once the map is magnified.
    /// </summary>
    public CurveRaster? Cut(Rect reach)
    {
        var (unitX, unitY) = (Quad.Width / Pixels.Width, Quad.Height / Pixels.Height);
        if (!(unitX > 0) || !(unitY > 0)) return null;
        // One pixel more on each side: an edge that ends on a pixel's border is antialiased into the next.
        var left = (int)Math.Clamp(MathF.Floor((reach.Left - Quad.Left) / unitX) - 1, 0, Pixels.Width);
        var top = (int)Math.Clamp(MathF.Floor((reach.Top - Quad.Top) / unitY) - 1, 0, Pixels.Height);
        var right = (int)Math.Clamp(MathF.Ceiling((reach.Right - Quad.Left) / unitX) + 1, 0, Pixels.Width);
        var bottom = (int)Math.Clamp(MathF.Ceiling((reach.Bottom - Quad.Top) / unitY) + 1, 0, Pixels.Height);
        if (right <= left || bottom <= top) return null;
        return this with
        {
            Quad = Rect.FromLTRB(Quad.Left + left * unitX, Quad.Top + top * unitY, Quad.Left + right * unitX, Quad.Top + bottom * unitY),
            Pixels = Pixels with { Width = right - left, Height = bottom - top, Left = Pixels.Left - left, Top = Pixels.Top - top },
        };
    }

    /// <summary>The whole pixels between two edges, and where the edges stand in them.</summary>
    private static (float First, int Count, float From, float Extent) Span(float from, float to)
    {
        from = MathF.Round(from * Steps) / Steps;
        to = MathF.Max(MathF.Round(to * Steps) / Steps, from + 1 / Steps);
        var first = MathF.Floor(from);
        return (first, Math.Max(1, (int)(MathF.Ceiling(to) - first)), from - first, to - from);
    }
}
