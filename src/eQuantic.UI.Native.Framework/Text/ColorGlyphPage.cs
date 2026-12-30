namespace eQuantic.UI.Native.Framework;

/// <summary>
/// A part of a text's raster whose glyphs carry their OWN colours (#1073): a color emoji, a flag, a glyph of a color
/// font. It is drawn over the coverage without the text's ink, which gives it its opacity and nothing else, as a browser
/// and Flutter draw one. A page is no larger than the glyphs it holds, so a text with none has none.
/// </summary>
/// <param name="X">The page's left edge, in device pixels from the raster's.</param>
/// <param name="Y">The page's top edge, in device pixels from the raster's.</param>
/// <param name="Width">The page's width in device pixels.</param>
/// <param name="Height">The page's height in device pixels.</param>
/// <param name="Rgba">The glyphs' colours, straight sRGB, four bytes a pixel, row-major.</param>
public sealed record ColorGlyphPage(int X, int Y, int Width, int Height, byte[] Rgba);
