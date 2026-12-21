using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Testing;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A text on Photon is laid out at the size its style says it grows to at the person's text size (#343): by the
/// platform's own function where the style says <c>Platform</c>, by its growth where it says <c>Linear</c>, and by its
/// table where it says <c>Stops</c>. The frame is driven through <see cref="PhotonTester"/>, which states the platform's
/// function on any machine (<c>platformTypeSize</c>), and the line box is what a text one line tall measures.
/// </summary>
public class ATypeStyleGrowsByItsScalingOnPhotonTests
{
    private static Text OneLine(TypeStyle style) => new("Hello", maxLines: 1, styleOverride: style);

    private static float LineBox(TypeStyle style, float typeScale, Func<float, float>? platform = null)
    {
        using var tester = new PhotonTester(typeScale: typeScale, platformTypeSize: platform);
        tester.Pump(OneLine(style));
        return tester.Root.Bounds.Height;
    }

    private static readonly TypeStyle Body = new(17, 22, FontWeight.Regular, 0,
        TypeScaling.Stops(new TypeStop(14f / 17, 14, 19), new TypeStop(1, 17, 22), new TypeStop(53f / 17, 53, 62)));

    private static float Android13(float size) => size switch { 14 => 18.8f, 45 => 45f, _ => size * 1.3f };

    [Fact]
    public void ARoleThatGrowsByStops_IsLaidOutAtItsStopsLineBox()
    {
        LineBox(Body, 1f).Should().Be(22f);
        LineBox(Body, 14f / 17).Should().Be(19f);
        LineBox(Body, 53f / 17).Should().Be(62f, "Apple's leading at the largest size is not the size's ratio");
    }

    [Fact]
    public void APlatformRole_IsLaidOutAtThePlatformsAnswer_AndALinearOneIgnoresIt()
    {
        var platform = new TypeStyle(14, 20, FontWeight.Regular, 0, TypeScaling.Platform);
        var linear = new TypeStyle(14, 20, FontWeight.Regular, 0, TypeScaling.Linear(1, 2));

        LineBox(platform, 1.3f, Android13).Should().Be(26.857143f, "20 × 18.8 / 14: the platform sizes 14 at 18.8");
        LineBox(linear, 1.3f, Android13).Should().Be(26f, "a growth is the factor's, whatever the platform would answer");
        LineBox(platform, 1.3f).Should().Be(25.999998f, "a tester that states no function is the size times the factor");
    }

    [Fact]
    public void TwoReadsOfOneTextSize_AreOneKeyOfTheRasterCache()
    {
        var cache = new TextRasterCache();
        var rasterizer = new Counting();
        var style = TypeStyle.OfSize(16, FontWeight.Regular);
        Func<float, float> platform = size => size * 1.5f;

        cache.Get(rasterizer, "Fala", style, TypeScale.OfPlatform(1.5f, platform), 400, 1, 1, TextAlignment.Start);
        cache.Get(rasterizer, "Fala", style, TypeScale.OfPlatform(1.5f, platform), 400, 1, 1, TextAlignment.Start);
        rasterizer.Calls.Should().Be(1, "two frames at equal type scales raster nothing twice");

        cache.Get(rasterizer, "Fala", style, TypeScale.OfPlatform(1.5f, size => size * 1.5f), 400, 1, 1, TextAlignment.Start);
        rasterizer.Calls.Should().Be(2, "another function is another answer, and so another raster");
    }

    private sealed class Counting : ITextRasterizer
    {
        public int Calls { get; private set; }

        public TextRaster? Rasterize(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines,
            float scale, TextAlignment align)
        {
            Calls++;
            return new TextRaster(1, 1, [255]);
        }
    }
}
