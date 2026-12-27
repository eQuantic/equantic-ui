using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The device pixels a curve's raster holds, <paramref name="Width"/> by <paramref name="Height"/>, and where the
/// curve's box stands in them: its corner at (<paramref name="Left"/>, <paramref name="Top"/>), within the first pixel
/// or before it when the raster is a part of the box, and its extent, <paramref name="BoxWidth"/> by
/// <paramref name="BoxHeight"/>, neither of which need be whole (#2430).
/// </summary>
internal readonly record struct CurvePixels(int Width, int Height, float Left, float Top, float BoxWidth, float BoxHeight)
{
    /// <summary>A box that fills its pixels.</summary>
    public CurvePixels(int width, int height) : this(width, height, 0, 0, width, height) { }

    /// <summary>
    /// <paramref name="glyph"/> with the viewBox that fills these pixels when the glyph's own fills the box in them. A
    /// rasterizer fits a viewBox to the raster it makes, so the curve lands on its fraction of a pixel with nothing
    /// asked of a rasterizer that the platforms' four do not do already.
    /// </summary>
    public IconGlyph Framed(IconGlyph glyph)
    {
        if (Left == 0 && Top == 0 && BoxWidth == Width && BoxHeight == Height) return glyph;
        if (!GlyphViewBox.TryRead(glyph.ViewBox, out var box)) return glyph;
        var (unitX, unitY) = (box.Width / BoxWidth, box.Height / BoxHeight);
        var framed = new GlyphViewBox(box.MinX - Left * unitX, box.MinY - Top * unitY, Width * unitX, Height * unitY);
        return glyph with { ViewBox = framed.ToString() };
    }

    /// <summary>
    /// Holds ink that runs past the viewBox to the box: no pixel of <paramref name="alpha"/> covers more than the box
    /// covers of it. The box meets every pixel here, so only the first and the last of a row or a column can be met in
    /// part, and ink inside the box covers no more than that already.
    /// </summary>
    public void Bound(byte[] alpha)
    {
        if (alpha.Length != Width * Height) return;
        for (var y = 0; y < Height; y++)
        {
            var row = Met(y, Top, BoxHeight);
            var step = row < 1 ? 1 : Math.Max(1, Width - 1);
            for (var x = 0; x < Width; x += step)
            {
                var most = (byte)MathF.Ceiling(255 * row * Met(x, Left, BoxWidth));
                ref var pixel = ref alpha[y * Width + x];
                if (pixel > most) pixel = most;
            }
        }

        static float Met(int at, float from, float extent) =>
            Math.Clamp(MathF.Min(at + 1, from + extent) - MathF.Max(at, from), 0, 1);
    }
}
