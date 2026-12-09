using eQuantic.UI.Native.Framework;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A decoded image's buffer is counted in a type no product of two pixel counts overflows, and an image whose pixels
/// an array cannot hold is refused with its size before anything is allocated (#1949). Counted in <c>int</c>, a
/// header claiming 65,536 by 65,537 pixels came to 262,144 bytes: a buffer far shorter than its pixels, which a raster
/// tile then read past in the middle of a frame.
/// <para>
/// The count is tested on its own, as both loaders (CoreGraphics and WIC) ask it before they allocate. A real image
/// past the limit is no test fixture (over 2 GiB of pixels), and ImageIO will not make an image of a PNG that only
/// claims the size: from 10,000 by 10,000 pixels on, a header with no data behind it yields no image at all.
/// </para>
/// </summary>
public class AnImageTooLargeForAnArrayIsRefusedTests
{
    [Theory]
    [InlineData(1UL, 1UL, 4)]
    [InlineData(1920UL, 1080UL, 8_294_400)]
    // The largest square an array of bytes holds as RGBA: 23,170² × 4 = 2,147,395,600, under Array.MaxLength.
    [InlineData(23_170UL, 23_170UL, 2_147_395_600)]
    public void AnImageAnArrayHolds_IsCountedExactly(ulong width, ulong height, int bytes) =>
        RgbaImage.ByteCount(width, height).Should().Be(bytes);

    [Theory]
    // One pixel more each way: 2,147,580,964 bytes, past Array.MaxLength (2,147,483,591).
    [InlineData(23_171UL, 23_171UL)]
    // The product an int wrapped to 262,144, which the loaders allocated and filled short.
    [InlineData(65_536UL, 65_537UL)]
    // Sides an int cannot even hold.
    [InlineData(4_294_967_296UL, 2UL)]
    // Sides whose bytes, (2^63)² × 4 = 2^128, wrapped even a UInt128 back to 0 (round 1 of the review).
    [InlineData(9_223_372_036_854_775_808UL, 9_223_372_036_854_775_808UL)]
    // The largest sides a ulong holds: their product, (2^64 − 1)², still fits a UInt128, under 2^128.
    [InlineData(ulong.MaxValue, ulong.MaxValue)]
    public void AnImageAnArrayCannotHold_IsRefusedWithItsSize(ulong width, ulong height)
    {
        var refuse = () => RgbaImage.ByteCount(width, height);

        refuse.Should().Throw<NotSupportedException>()
            .WithMessage($"An image of {width} × {height} pixels needs * bytes of RGBA, more than an array holds*");
    }

    [Theory]
    [InlineData(0UL, 10UL)]
    [InlineData(10UL, 0UL)]
    public void ASideOfNoPixels_IsRefused(ulong width, ulong height)
    {
        var refuse = () => RgbaImage.ByteCount(width, height);

        refuse.Should().Throw<ArgumentOutOfRangeException>();
    }
}
