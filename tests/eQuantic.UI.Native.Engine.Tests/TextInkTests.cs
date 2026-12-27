using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// NO GLYPH IS EVER CLIPPED. The line box belongs to layout and the ink belongs to the font, and
/// the two disagree all the time — a 17dp label in a 16dp line, an accent, a deep 'g' tail. The
/// rasterizer's job is to hold the ink and say how far above the line box it had to reach; the
/// realizer raises the draw by exactly that, so the line box still lands where layout put it.
/// <para>
/// The Edgar test: he read "Large 40" off a button and saw the tail of the 'g' cut off.
/// </para>
/// </summary>
public class TextInkTests
{
    private static int MaxAlpha(TextRaster raster, int row)
    {
        var max = 0;
        for (var x = 0; x < raster.Width; x++)
            max = Math.Max(max, raster.Alpha[row * raster.Width + x]);
        return max;
    }

    [MacTheory]
    [InlineData(SizeVariant.Small)]
    [InlineData(SizeVariant.Medium)]
    [InlineData(SizeVariant.Large)]
    [InlineData(SizeVariant.XLarge)]
    public void ADescenderNeverTouchesTheEdgeOfItsBitmap(SizeVariant size)
    {
        var service = new CoreTextService();
        // Exactly how a Button dresses its label: the ladder's size, the role's everything else.
        var style = TypeStyle.OfSize(Sizing.LabelSize(size), FontWeight.SemiBold, 0.1f, TypeScaling.Platform);

        var raster = service.Rasterize("Large gjpqy", style, TypeScale.None, float.PositiveInfinity, 1, 2f, TextAlignment.Start);

        raster.Should().NotBeNull();
        MaxAlpha(raster!, raster!.Height - 1).Should().Be(0,
            $"the descender runs into the bottom edge at {size} — that is a cut 'g'");
        MaxAlpha(raster, 0).Should().Be(0,
            $"the ascender runs into the top edge at {size}");
    }

    /// <summary>
    /// Even when the line box is deliberately too small for the glyphs, the bitmap holds them and
    /// reports the overshoot — the guarantee that no style anyone writes can cut a letter.
    /// </summary>
    [MacFact]
    public void ATooSmallLineBoxGrowsTheBitmapInsteadOfCuttingTheGlyphs()
    {
        var service = new CoreTextService();
        var cramped = new TypeStyle(20, 12, FontWeight.Regular, 0f, TypeScaling.Linear(1, 1.3f));

        var raster = service.Rasterize("gjpqy", cramped, TypeScale.None, float.PositiveInfinity, 1, 2f, TextAlignment.Start);

        raster.Should().NotBeNull();
        raster!.Height.Should().BeGreaterThan((int)(cramped.LineHeight * 2),
            "a 20dp glyph does not fit a 12dp line, so the bitmap has to be taller than the line");
        raster.PadTop.Should().BeGreaterThan(0,
            "the ink starts above the line box, and the realizer needs to know by how much");
        MaxAlpha(raster, raster.Height - 1).Should().Be(0);
        MaxAlpha(raster, 0).Should().Be(0);
    }

    /// <summary>A heading of a stated number of lines, whose line is tighter than its font, keeps the tails of its last line
    /// and the accents of its first, whether or not it was cut there (#3139): the web's half is <c>clamped-text.spec.ts</c>'s.</summary>
    [MacTheory]
    [InlineData("Épj\ngjpq", 2)]
    [InlineData("Épj\ngjpq", 8)]
    [InlineData("Épj\ngjpq\nHdlk", 2)]
    public void ATightHeadingOfAStatedNumberOfLines_KeepsItsInkWhole(string words, int maxLines)
    {
        var tight = new TypeStyle(56, 59.4f, FontWeight.Regular, 0f, TypeScaling.Fixed);

        var raster = new CoreTextService().Rasterize(words, tight, TypeScale.None, 420, maxLines, 1f, TextAlignment.Start);

        raster.Should().NotBeNull();
        MaxAlpha(raster!, 0).Should().Be(0, "the accent of the first line stands inside the bitmap");
        MaxAlpha(raster, raster!.Height - 1).Should().Be(0, "and so do the tails of the last");
        (raster.Height - raster.PadTop).Should().BeInRange(119, 119 + 20, "two lines and their tails, with no third line drawn");
    }

    /// <summary>The common case pays nothing: text that fits its line reports no padding.</summary>
    [MacFact]
    public void TextThatFitsItsLineReportsNoPaddingWorthMentioning()
    {
        var service = new CoreTextService();
        var roomy = new TypeStyle(12, 20, FontWeight.Regular, 0f, TypeScaling.Linear(1, 1.3f));

        var raster = service.Rasterize("Roomy", roomy, TypeScale.None, float.PositiveInfinity, 1, 2f, TextAlignment.Start);

        raster!.PadTop.Should().BeLessThanOrEqualTo(2, "one dp of antialiasing guard, no more");
    }
}
