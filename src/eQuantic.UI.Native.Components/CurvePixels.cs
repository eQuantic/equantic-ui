using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The device pixels a curve's raster holds, <paramref name="Width"/> by <paramref name="Height"/>, and where the
/// curve's box stands in them: its corner at (<paramref name="Left"/>, <paramref name="Top"/>), within the first pixel,
/// and its extent, <paramref name="BoxWidth"/> by <paramref name="BoxHeight"/>, neither of which need be whole (#2430).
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
}
