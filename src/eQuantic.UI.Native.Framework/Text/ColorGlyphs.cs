using System.Globalization;
using System.Text;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// Tells what a text draws in its ink from what it draws in colours of its own (#1073), for every shell alike.
/// <para>
/// The two are told apart by the PIXELS, never by a list of characters or of fonts: the same text is drawn in white and
/// in black, and what changed between the two is the ink. So a color emoji keeps its colours whatever font it comes from,
/// a letter of a color font that has no colours of its own keeps the ink, and a glyph that mixes both is split. What a
/// platform draws as a colour glyph is the platform's to say, as on every other line of text: `☀` alone is text, and
/// `☀` with an emoji selector is an emoji.
/// </para>
/// </summary>
public static class ColorGlyphs
{
    private const int Channels = 4;

    /// <summary>
    /// Splits a drawing of <paramref name="width"/> by <paramref name="height"/> pixels, which stands at
    /// (<paramref name="x"/>, <paramref name="y"/>) in the raster: its ink is laid over <paramref name="coverage"/>, and
    /// its colours are added to <paramref name="pages"/>, one page for the glyphs that stand near one another. Glyphs
    /// further apart than the drawing is tall take a page each, so a line with an emoji at each end does not hold the
    /// room between them.
    /// </summary>
    /// <param name="inWhite">The text drawn in white over nothing: premultiplied RGBA, four bytes a pixel.</param>
    /// <param name="inBlack">The same text drawn in black over nothing.</param>
    /// <param name="width">The drawing's width in pixels.</param>
    /// <param name="height">The drawing's height in pixels: one line of text.</param>
    /// <param name="x">Where the drawing's left edge stands in the raster.</param>
    /// <param name="y">Where the drawing's top edge stands in the raster.</param>
    /// <param name="coverage">The raster's A8 coverage, which the ink is laid over.</param>
    /// <param name="coverageWidth">The raster's width in pixels.</param>
    /// <param name="pages">Where the pages go.</param>
    public static void Separate(ReadOnlySpan<byte> inWhite, ReadOnlySpan<byte> inBlack, int width, int height, int x, int y,
        Span<byte> coverage, int coverageWidth, List<ColorGlyphPage> pages)
    {
        // The rows a column's colours reach, or none: what a page is cut from.
        var tops = new int[width];
        var bottoms = new int[width];
        Array.Fill(tops, height);
        for (var row = 0; row < height; row++)
        {
            var line = coverage.Slice((y + row) * coverageWidth + x, width);
            for (var column = 0; column < width; column++)
            {
                var at = (row * width + column) * Channels;
                var alpha = inWhite[at + 3];
                if (alpha == 0) continue;
                var ink = InkAt(inWhite, inBlack, at);
                line[column] = Over(ink, line[column]);
                if (alpha <= ink) continue;
                tops[column] = Math.Min(tops[column], row);
                bottoms[column] = row + 1;
            }
        }

        for (var start = NextColored(bottoms, 0); start < width;)
        {
            var end = start + 1;
            var next = NextColored(bottoms, end);
            while (next < width && next - end <= height)
            {
                end = next + 1;
                next = NextColored(bottoms, end);
            }
            pages.Add(Page(inWhite, inBlack, width, x, y, start, end,
                tops.AsSpan(start, end - start), bottoms.AsSpan(start, end - start)));
            start = next;
        }
    }

    /// <summary>
    /// Splits a whole block drawn at once, line by line (<see cref="Separate"/>), and answers its pages, null where it has
    /// no colour.
    /// </summary>
    /// <param name="inWhite">The block drawn in white over nothing: premultiplied RGBA, four bytes a pixel.</param>
    /// <param name="inBlack">The same block drawn in black over nothing.</param>
    /// <param name="width">The block's width in pixels, the raster's.</param>
    /// <param name="height">The block's height in pixels, the raster's.</param>
    /// <param name="top">The rows above the first line box.</param>
    /// <param name="lineHeight">The height of a line box in pixels.</param>
    /// <param name="coverage">The raster's A8 coverage, which becomes the ink's alone.</param>
    public static IReadOnlyList<ColorGlyphPage>? SeparateLines(ReadOnlySpan<byte> inWhite, ReadOnlySpan<byte> inBlack,
        int width, int height, float top, float lineHeight, byte[] coverage)
    {
        Array.Clear(coverage);
        var pages = new List<ColorGlyphPage>();
        var from = 0;
        for (var line = 1; from < height; line++)
        {
            // The last line keeps what reaches past its box, as the first keeps what reaches above it.
            var end = top + line * lineHeight;
            var to = lineHeight >= 1 && end + lineHeight / 2 < height ? (int)MathF.Round(end) : height;
            if (to <= from) continue;
            var (at, length) = (from * width * Channels, (to - from) * width * Channels);
            Separate(inWhite.Slice(at, length), inBlack.Slice(at, length), width, to - from, 0, from, coverage, width, pages);
            from = to;
        }
        return pages.Count > 0 ? pages : null;
    }

    /// <summary>
    /// Whether <paramref name="content"/> holds a symbol a color font may draw all in WHITE, which a drawing in white
    /// cannot tell from the ink (`⬜`). A shell that looks for colours in the drawing it already made asks this too, and
    /// draws the text again in black where either answers.
    /// </summary>
    public static bool HasSymbol(string content)
    {
        foreach (var rune in content.EnumerateRunes())
            // The four medium squares are emoji too, and Unicode files them under mathematics.
            if (Rune.GetUnicodeCategory(rune) == UnicodeCategory.OtherSymbol || rune.Value is >= 0x25FB and <= 0x25FE) return true;
        return false;
    }

    private static int NextColored(int[] bottoms, int from)
    {
        while (from < bottoms.Length && bottoms[from] == 0) from++;
        return from;
    }

    /// <summary>The ink's coverage at a pixel: what turning the ink from black to white added to it. A colour of the
    /// glyph's own is in both drawings alike and adds nothing.</summary>
    private static byte InkAt(ReadOnlySpan<byte> inWhite, ReadOnlySpan<byte> inBlack, int at) => (byte)Math.Max(0,
        Math.Max(inWhite[at] - inBlack[at], Math.Max(inWhite[at + 1] - inBlack[at + 1], inWhite[at + 2] - inBlack[at + 2])));

    /// <summary>Coverage laid over coverage, as one drawing over another: a line's ink may reach into the next one's.</summary>
    private static byte Over(byte ink, byte under) => under == 0 ? ink : (byte)(ink + (under * (255 - ink) + 127) / 255);

    private static ColorGlyphPage Page(ReadOnlySpan<byte> inWhite, ReadOnlySpan<byte> inBlack, int width, int x, int y,
        int start, int end, ReadOnlySpan<int> tops, ReadOnlySpan<int> bottoms)
    {
        var top = int.MaxValue;
        var bottom = 0;
        for (var i = 0; i < tops.Length; i++)
        {
            top = Math.Min(top, tops[i]);
            bottom = Math.Max(bottom, bottoms[i]);
        }

        var rgba = new byte[(end - start) * (bottom - top) * Channels];
        var to = 0;
        for (var row = top; row < bottom; row++)
        {
            for (var column = start; column < end; column++, to += Channels)
            {
                var at = (row * width + column) * Channels;
                // The black ink adds no colour, so the drawing in black holds the glyphs' own and nothing else.
                var alpha = inWhite[at + 3] - InkAt(inWhite, inBlack, at);
                if (alpha <= 0) continue;
                for (var channel = 0; channel < 3; channel++)
                    rgba[to + channel] = (byte)Math.Min(255, (inBlack[at + channel] * 255 + alpha / 2) / alpha);
                rgba[to + 3] = (byte)alpha;
            }
        }
        return new ColorGlyphPage(x + start, y + top, end - start, bottom - top, rgba);
    }
}
