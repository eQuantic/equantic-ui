using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// A rasterized text BLOCK (W4): A8 coverage at device scale — color is the draw command's
/// tint, so one raster serves every theme mode — and, where a glyph has colours of its own, the
/// pages that hold them. Width/Height are PIXELS (dp × scale).
/// </summary>
/// <param name="Width">The raster's width in device PIXELS (dp × scale).</param>
/// <param name="Height">The raster's height in device PIXELS.</param>
/// <param name="Alpha">The A8 coverage, one byte per pixel, row-major.</param>
/// <param name="PadTop">
/// Device pixels of INK the rasterizer had to add ABOVE the line box — an ascender or an accent
/// that does not fit inside it. The caller draws the bitmap that much higher, so the line box
/// still lands where layout put it and nothing is clipped. Zero for text that fits, which is most.
/// </param>
/// <param name="PadRight">
/// Device pixels of INK the rasterizer had to add past the block's right edge: a letter is wider than
/// its advance when it leans over the next one, or when the style's tracking is negative and takes the
/// room after the last one too. <paramref name="Width"/> holds them, so the text is as wide as
/// <paramref name="Width"/> less this, and a caret after it stands there.
/// </param>
/// <param name="ColorPages">
/// The glyphs with colours of their own, a color emoji above all (#1073), which <paramref name="Alpha"/> does not hold: each
/// page is drawn over the coverage, without the ink. Null for a text with none, which is most, and costs nothing.
/// </param>
public sealed record TextRaster(int Width, int Height, byte[] Alpha, int PadTop = 0, int PadRight = 0,
    IReadOnlyList<ColorGlyphPage>? ColorPages = null);

/// <summary>
/// The platform text service (W4): turns a measured text block into an A8 coverage raster the
/// engine's Texture command draws, and the pages of its color glyphs (<see cref="ColorGlyphs"/>). Platform-owned and ZERO third-party by design — macOS uses
/// CoreText (a system framework, like AppKit/Metal); other platforms plug their own. The SAME
/// engine must also serve <see cref="ITextMeasurer"/>, so layout line breaks and raster line
/// breaks agree by construction. Null (tests, headless) keeps the deterministic placeholder bars.
/// </summary>
public interface ITextRasterizer
{
    /// <summary>
    /// Rasterizes <paramref name="content"/> in <paramref name="style"/> (set at the size the person's text size
    /// gives it, <paramref name="typeScale"/>), wrapped at <paramref name="maxWidth"/> dp
    /// (<see cref="float.PositiveInfinity"/> = unconstrained, as it is measured) and truncated to
    /// <paramref name="maxLines"/> (0 = unlimited), at <paramref name="scale"/> device pixels per
    /// dp. Lines sit on the STYLE's line-height grid (the layout's contract), not the font's.
    /// Null = the platform cannot rasterize this block (the caller falls back to bars).
    /// <para>
    /// <paramref name="align"/> places each line inside the block (<see cref="TextAlignmentExtensions"/>
    /// owns that arithmetic, so the three platforms cannot drift). It carries NO default on purpose:
    /// this parameter exists because every implementation silently dropped the property when there
    /// was nowhere to pass it, and a default would let the next one do the same. For anything but
    /// <see cref="TextAlignment.Start"/> the raster widens from the content to the box, since a
    /// centred line needs the space it is centred in.
    /// </para>
    /// </summary>
    TextRaster? Rasterize(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines,
        float scale, TextAlignment align);
}
