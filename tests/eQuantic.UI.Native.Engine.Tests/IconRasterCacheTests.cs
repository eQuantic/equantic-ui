using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A drawing that fills its parent is rasterized at every width a resize passes through. The cache
/// keeps a screen's worth and starts over past that, rather than holding every width for the session.
/// </summary>
public class IconRasterCacheTests
{
    private static readonly IconGlyph Glyph = new("", "M0 0 L10 0 L10 10 Z", ViewBox: "0 0 10 10");

    [Fact]
    public void ARepeatedSize_IsRasterizedOnce()
    {
        var cache = new IconRasterCache();
        var rasterizer = new CountingRasterizer();

        cache.Get(rasterizer, Glyph, new CurvePixels(48, 48));
        cache.Get(rasterizer, Glyph, new CurvePixels(48, 48));

        rasterizer.Calls.Should().Be(1);
    }

    [Fact]
    public void AResizeSweep_DoesNotKeepEveryWidth()
    {
        var cache = new IconRasterCache();
        var rasterizer = new CountingRasterizer();

        // 600 widths, then the first again: had every one been kept, the first would be a hit.
        for (var w = 1; w <= 600; w++) cache.Get(rasterizer, Glyph, new CurvePixels(w, 10));
        cache.Get(rasterizer, Glyph, new CurvePixels(1, 10));

        rasterizer.Calls.Should().Be(601, "the oldest widths were evicted, the first among them");
    }

    /// <summary>
    /// What is in use stays: a shape asked for every frame survives a sweep of 600 others, because
    /// the least recently used goes first, not everything at once.
    /// </summary>
    [Fact]
    public void AShapeInUse_SurvivesASweep()
    {
        var cache = new IconRasterCache();
        var rasterizer = new CountingRasterizer();

        cache.Get(rasterizer, Glyph, new CurvePixels(24, 24));
        for (var w = 1; w <= 600; w++)
        {
            cache.Get(rasterizer, Glyph, new CurvePixels(1000 + w, 10));
            cache.Get(rasterizer, Glyph, new CurvePixels(24, 24)); // the shape on screen, every frame
        }

        rasterizer.Calls.Should().Be(601, "the shape in use was rasterized once, the 600 widths once each");
    }

    /// <summary>
    /// A curve whose scale animates covers other pixels at every frame (#2430): what older frames drew goes once the bytes
    /// pass the budget, and what a frame draws stays whole for the next one, however much it is.
    /// </summary>
    [Fact]
    public void RastersOfOlderFrames_GoByTheirBytes_AndAFramesOwnStay()
    {
        var cache = new IconRasterCache();
        var rasterizer = new CountingRasterizer(wholeSize: true);
        const int side = 2048;                                   // 4 MiB each: 16 of them are the budget
        CurvePixels At(int frame, int shape) => new(side, side, 0, 0, side - frame, side - shape);

        for (var frame = 1; frame <= 20; frame++)
        {
            cache.BeginFrame();
            cache.Get(rasterizer, Glyph, At(frame, 0));
        }
        cache.Bytes.Should().BeLessThanOrEqualTo(PatternTileCache.BudgetBytes, "twenty frames were drawn, and sixteen fit");

        // A frame of twenty shapes is over the budget by itself, and is drawn again with nothing rasterized.
        for (var pass = 0; pass < 2; pass++)
        {
            cache.BeginFrame();
            for (var shape = 1; shape <= 20; shape++) cache.Get(rasterizer, Glyph, At(100, shape));
        }
        rasterizer.Calls.Should().Be(40, "the second pass found the twenty the first one made");
    }

    private sealed class CountingRasterizer(bool wholeSize = false) : IIconRasterizer
    {
        public int Calls { get; private set; }

        public TextRaster? Rasterize(IconGlyph glyph, float widthDp, float heightDp, float scale)
        {
            Calls++;
            return wholeSize
                ? new TextRaster((int)widthDp, (int)heightDp, new byte[(int)widthDp * (int)heightDp])
                : new TextRaster(1, 1, [255]);
        }
    }
}
