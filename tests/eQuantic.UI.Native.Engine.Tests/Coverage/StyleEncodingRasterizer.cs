using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.Coverage;

/// <summary>
/// A text service for the style coverage suite (#2527): it draws every block as a coverage pattern that is a function
/// of EVERYTHING the realizer handed it (the content, each member of the type style, the scale, the width, the line
/// limit and the alignment), so two blocks the realizer handed differently draw different pixels.
/// <para>
/// The realizer's part of a text ends where it hands the platform's text service a style: CoreText, DirectWrite and
/// Android's layout draw the slant, the weight and the face from it, and none of them runs where this suite runs. A
/// service that drew boxes and read no style would report every member of a type style as undrawn on Photon, for a
/// reason that is not Photon's; this one reports exactly the members the realizer never hands on.
/// </para>
/// </summary>
internal sealed class StyleEncodingRasterizer : ITextRasterizer
{
    public TextRaster? Rasterize(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines,
        float scale, TextAlignment align)
    {
        if (string.IsNullOrEmpty(content)) return null;
        var size = style.ScaledSize(typeScale);
        var natural = content.Length * (size * 0.55f + style.Tracking);
        var lines = maxWidth > 0 && float.IsFinite(maxWidth) ? Math.Max(1, (int)MathF.Ceiling(natural / maxWidth)) : 1;
        if (maxLines > 0) lines = Math.Min(lines, maxLines);
        var widthDp = maxWidth > 0 && float.IsFinite(maxWidth) ? Math.Min(natural, maxWidth) : natural;
        var width = Math.Max(1, (int)(widthDp * scale));
        var height = Math.Max(1, (int)(lines * style.LineHeight * scale));

        var seed = HashCode.Combine(
            HashCode.Combine(content, style.Size, style.LineHeight, style.Weight, style.Tracking, style.Scaling, style.Mono, style.Italic),
            style.Family?.Name, style.Fluid, typeScale, maxLines, align, lines);
        // Every pixel lit or not by a hash of the seed and its place: two hand-overs that differ in anything draw
        // different coverage everywhere, however short the block. One pixel in eight, so the block hides little of what
        // is painted under it (a glow's centre, a pattern).
        var alpha = new byte[width * height];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                if ((HashCode.Combine(seed, x, y) & 7) == 0)
                    alpha[y * width + x] = 255;
        return new TextRaster(width, height, alpha);
    }
}
