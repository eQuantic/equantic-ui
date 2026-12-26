using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Material;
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

    /// <summary>
    /// The two targets held together (7.3): the line box Photon lays a role out in is the one <c>ScaledLineHeight</c> answers, for every
    /// role of the two shipped themes at three text sizes, and <c>TypeScaleInTheBrowserTests</c> holds the browser's computed line box to the
    /// same answer: so Photon's and the web's agree within the hundredth the browser's computation allows.
    /// </summary>
    [Theory]
    [InlineData("Photon", 1f)]
    [InlineData("Photon", 1.3f)]
    [InlineData("Photon", 53f / 17)]
    [InlineData("Material", 1f)]
    [InlineData("Material", 1.3f)]
    [InlineData("Material", 53f / 17)]
    public void EveryRoleOfAShippedTheme_IsLaidOutInTheLineBoxItsScalingAnswers(string themeName, float factor)
    {
        IAppTheme theme = themeName == "Photon" ? PhotonTheme.Instance : MaterialTheme.FromSeed(Color.FromRgb(0x67, 0x50, 0xA4));
        foreach (var role in Enum.GetValues<TypeRole>())
        {
            using var tester = new PhotonTester(theme, typeScale: factor);
            tester.Pump(new Text("Hello", role, maxLines: 1));
            tester.Root.Bounds.Height.Should().BeApproximately(theme.Type(role).ScaledLineHeight(TypeScale.Proportional(factor)), 0.01f,
                $"{themeName} {role} at {factor}");
        }
    }

    /// <summary>
    /// A run that states a size in a paragraph whose size follows the window grows as the paragraph's own scaling grows a size
    /// of that many dp (the preship review of #343): the window had resolved the paragraph to a fixed, already grown style, and a
    /// run resized from it stayed at its own size. The web writes the same (<c>ARunInAFluidParagraph_IsWrittenAsTheParagraphsScalingGrowsIt</c>).
    /// </summary>
    [Fact]
    public void ARunInAFluidParagraph_GrowsAsTheParagraphsScalingGrowsIt()
    {
        var heading = TypeStyle.OfSize(40, FontWeight.Bold, 0f, TypeScaling.Platform).WithFluidSize(34, 4.2f, 54);
        var text = new Text("", TypeRole.BodyM, spans:
            [
                new TextRun("big ") { StyleOverride = TypeStyle.OfSize(20, FontWeight.Bold, 0f, TypeScaling.Fixed) },
                new TextRun("plain"),
            ]) { StyleOverride = heading };
        var scale = TypeScale.Proportional(2);

        var node = LayoutEngine.Layout(text, 1500, 300, new LayoutContext(PhotonTheme.Instance, ApproximateTextMeasurer.Instance, scale));

        var runs = node.TextRuns!;
        runs.First(fragment => fragment.Content.Contains("big")).Style.ScaledSize(scale).Should().Be(40f, "20dp, as the platform's curve grows it at 2");
        var plain = runs.First(fragment => fragment.Content.Contains("plain")).Style;
        plain.ScaledSize(scale).Should().Be(plain.Size, "a run that states no size takes the window's style, already grown");
    }

    [Fact]
    public void TwoReadsOfOneTextSize_AreOneKeyOfTheRasterCache()
    {
        var cache = new TextRasterCache();
        var rasterizer = new Counting();
        var style = TypeStyle.OfSize(16, FontWeight.Regular, 0f, TypeScaling.Platform);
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
