using eQuantic.UI.Native.Framework;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a text draws in its ink is told from what it draws in colours of its own by drawing it in white and in black
/// (<see cref="ColorGlyphs"/>, #1073). Every shell splits its text here, so the rule is held here, where no font is needed.
/// </summary>
public class ColorGlyphsTests
{
    private readonly record struct Pixel(byte R, byte G, byte B, byte A)
    {
        /// <summary>A pixel of a glyph drawn in the ink, premultiplied: white or black at the glyph's coverage.</summary>
        public static Pixel Ink(byte coverage, bool white) => white ? new(coverage, coverage, coverage, coverage) : new(0, 0, 0, coverage);
    }

    private static readonly Pixel Sun = new(250, 190, 10, 255);

    /// <summary>A drawing of a text in white and in black, whose pixels <paramref name="at"/> says.</summary>
    private static (byte[] InWhite, byte[] InBlack) Drawing(int width, int height, Func<int, int, bool, Pixel> at)
    {
        byte[] Bytes(bool white) => Enumerable.Range(0, width * height)
            .Select(i => at(i % width, i / width, white))
            .SelectMany(pixel => new[] { pixel.R, pixel.G, pixel.B, pixel.A }).ToArray();
        return (Bytes(true), Bytes(false));
    }

    private static (byte[] Coverage, List<ColorGlyphPage> Pages) Separate(int width, int height, Func<int, int, bool, Pixel> at)
    {
        var (inWhite, inBlack) = Drawing(width, height, at);
        var coverage = new byte[width * height];
        var pages = new List<ColorGlyphPage>();
        ColorGlyphs.Separate(inWhite, inBlack, width, height, 0, 0, coverage, width, pages);
        return (coverage, pages);
    }

    [Fact]
    public void ALetter_IsAllInk_AndTakesNoPage()
    {
        var (coverage, pages) = Separate(4, 1, (x, _, white) => Pixel.Ink((byte)(x * 85), white));

        coverage.Should().Equal(0, 85, 170, 255);
        pages.Should().BeEmpty("a text with no colours of its own costs what it always did");
    }

    [Fact]
    public void AnEmoji_KeepsItsColours_AndLeavesNoInk()
    {
        var (coverage, pages) = Separate(6, 3, (x, y, _) => x is 2 or 3 && y == 1 ? Sun : default);

        coverage.Should().OnlyContain(value => value == 0, "nothing of an emoji is drawn in the text's ink");
        var page = pages.Should().ContainSingle().Subject;
        (page.X, page.Y, page.Width, page.Height).Should().Be((2, 1, 2, 1), "a page is no larger than its glyphs");
        page.Rgba.Should().Equal(250, 190, 10, 255, 250, 190, 10, 255);
    }

    /// <summary>The colours come out straight, as the engine reads a texture: the drawing's are premultiplied.</summary>
    [Fact]
    public void AnEmojisSoftEdge_IsItsColourAtItsOpacity()
    {
        var (_, pages) = Separate(1, 1, (_, _, _) => new Pixel(100, 50, 0, 128));

        pages.Single().Rgba.Should().Equal(199, 100, 0, 128);
    }

    /// <summary>Both are the colour of an ink the text is drawn in here, and neither is the ink.</summary>
    [Fact]
    public void WhiteAndBlackInsideAnEmoji_AreItsColours()
    {
        var (coverage, pages) = Separate(2, 1, (x, _, _) => x == 0 ? new Pixel(255, 255, 255, 255) : new Pixel(0, 0, 0, 255));

        coverage.Should().Equal(0, 0);
        pages.Single().Rgba.Should().Equal(255, 255, 255, 255, 0, 0, 0, 255);
    }

    /// <summary>A color font may draw a part of a glyph in the text's own ink: that part goes on taking it.</summary>
    [Fact]
    public void AGlyphOfBoth_IsSplit()
    {
        var (coverage, pages) = Separate(1, 1, (_, _, white) => white ? new Pixel(155, 55, 55, 155) : new Pixel(100, 0, 0, 155));

        coverage.Should().Equal(55);
        pages.Single().Rgba.Should().Equal(255, 0, 0, 100);
    }

    [Fact]
    public void EmojiFarApart_TakeAPageEach_AndCloseOnesShareOne()
    {
        // Two apart by 1, no more than the line's 2, and one apart by 5.
        var (_, pages) = Separate(10, 2, (x, _, _) => x is 0 or 2 or 8 ? Sun : default);

        pages.Select(page => (page.X, page.Width)).Should().Equal((0, 3), (8, 1));
    }

    [Fact]
    public void ALinesInk_IsLaidOverWhatIsThere()
    {
        var (inWhite, inBlack) = Drawing(3, 1, (x, _, white) => x == 0 ? default : Pixel.Ink(128, white));
        var coverage = new byte[] { 40, 128, 0 };

        ColorGlyphs.Separate(inWhite, inBlack, 3, 1, 0, 0, coverage, 3, []);

        coverage.Should().Equal(40, 192, 128);
    }

    [Fact]
    public void ABlock_IsSplitLineByLine()
    {
        // An emoji on the first and on the third of three lines, 4 rows each.
        var (inWhite, inBlack) = Drawing(4, 12, (x, y, white) => x == 0 && y is 1 or 9 ? Sun : x == 3 ? Pixel.Ink(200, white) : default);
        var coverage = Enumerable.Repeat((byte)9, 48).ToArray();

        var pages = ColorGlyphs.SeparateLines(inWhite, inBlack, 4, 12, 0, 4, coverage);

        pages!.Select(page => (page.Y, page.Height)).Should().Equal([(1, 1), (9, 1)], "the rows between them are not held");
        coverage.Where((_, i) => i % 4 == 3).Should().OnlyContain(value => value == 200);
        coverage.Where((_, i) => i % 4 != 3).Should().OnlyContain(value => value == 0, "what the coverage held before is gone");
    }

    /// <summary>The rows above the first line box and below the last one belong to those lines.</summary>
    [Fact]
    public void ABlocksPads_AreItsFirstAndLastLines()
    {
        var (inWhite, inBlack) = Drawing(1, 12, (_, _, _) => Sun);

        var pages = ColorGlyphs.SeparateLines(inWhite, inBlack, 1, 12, 1, 5, new byte[12]);

        pages!.Select(page => (page.Y, page.Height)).Should().Equal((0, 6), (6, 6));
    }

    [Fact]
    public void ABlockOfInkAlone_HasNoPages()
    {
        var (inWhite, inBlack) = Drawing(2, 4, (_, _, white) => Pixel.Ink(90, white));

        ColorGlyphs.SeparateLines(inWhite, inBlack, 2, 4, 0, 2, new byte[8]).Should().BeNull("a `✓` is asked about and is ink");
    }

    [Theory]
    [InlineData("⬜", true)]
    [InlineData("◻️", true)]
    [InlineData("◽", true)]
    [InlineData("a ☀️ day", true)]
    [InlineData("😀", true)]
    [InlineData("plain text, 1 + 1 → 2", false)]
    [InlineData("漢字かな", false)]
    public void ASymbolAColorFontMayDrawInWhite_IsAskedAbout(string content, bool symbol) =>
        ColorGlyphs.HasSymbol(content).Should().Be(symbol);
}
