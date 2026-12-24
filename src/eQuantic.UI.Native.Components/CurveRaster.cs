using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Where a curve is rasterized and drawn (#2430): <paramref name="Quad"/>, in the space of the node, is exactly the
/// device pixels <paramref name="Pixels"/> counts, so a texel is one device pixel. A coverage texture is sampled
/// <c>Nearest</c>, and any other size repeats a row of texels or leaves one out, which steps every edge that crosses it.
/// </summary>
internal readonly record struct CurveRaster(Rect Quad, CurvePixels Pixels)
{
    /// <summary>The longest side a scale asks a raster for, in device pixels: past it the raster is magnified, rather
    /// than asking for a texture a GPU may refuse.</summary>
    private const float LongestSide = 4096;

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
    /// <paramref name="drawnScale"/>, the scale a text is.</item>
    /// </list>
    /// </summary>
    public static CurveRaster Of(DisplayListBuilder builder, Rect box, float deviceScale, float drawnScale)
    {
        var transform = builder.CurrentTransform;
        if (transform.M12 != 0 || transform.M21 != 0 || transform.M11 <= 0 || transform.M22 <= 0)
            return AtScale(box, drawnScale);

        if (transform.M11 == deviceScale && transform.M22 == deviceScale)
        {
            var quad = builder.OnDevicePixels(box);
            return new CurveRaster(quad, new CurvePixels(
                Math.Max(1, (int)MathF.Round(quad.Width * deviceScale)), Math.Max(1, (int)MathF.Round(quad.Height * deviceScale))));
        }

        var longest = MathF.Max(LongestSide, MathF.Max(box.Width, box.Height) * deviceScale);
        if (box.Width * transform.M11 > longest || box.Height * transform.M22 > longest)
            return AtScale(box, MathF.Min(drawnScale, longest / MathF.Max(box.Width, box.Height)));

        var (x, width, left, boxWidth) = Span(box.Left * transform.M11 + transform.M31, box.Right * transform.M11 + transform.M31);
        var (y, height, top, boxHeight) = Span(box.Top * transform.M22 + transform.M32, box.Bottom * transform.M22 + transform.M32);
        return new CurveRaster(
            Rect.FromLTRB((x - transform.M31) / transform.M11, (y - transform.M32) / transform.M22,
                (x + width - transform.M31) / transform.M11, (y + height - transform.M32) / transform.M22),
            new CurvePixels(width, height, left, top, boxWidth, boxHeight));
    }

    /// <summary>The whole box at one scale: what is left when no texel can be a device pixel.</summary>
    private static CurveRaster AtScale(Rect box, float scale) => new(box, new CurvePixels(
        Math.Max(1, (int)MathF.Ceiling(box.Width * scale)), Math.Max(1, (int)MathF.Ceiling(box.Height * scale))));

    /// <summary>The whole pixels between two edges, and where the edges stand in them.</summary>
    private static (float First, int Count, float From, float Extent) Span(float from, float to)
    {
        from = MathF.Round(from * Steps) / Steps;
        to = MathF.Max(MathF.Round(to * Steps) / Steps, from + 1 / Steps);
        var first = MathF.Floor(from);
        return (first, Math.Max(1, (int)(MathF.Ceiling(to) - first)), from - first, to - from);
    }
}
