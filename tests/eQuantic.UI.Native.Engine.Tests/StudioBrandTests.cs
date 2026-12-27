using eQuantic.Samples;
using eQuantic.Studio;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The desktop sample's brand (#2464): the theme the app declares in its <c>Program.cs</c> carries
/// <see cref="BrandInks"/>, and the gallery's layout section draws <see cref="BrandSpecimen"/>, the same file the web
/// dashboard draws on <c>/colors</c>. The frame the shell draws paints each colour's leg for the mode and the contrast
/// level, read from the display list rather than from a picture.
/// </summary>
public class StudioBrandTests
{
    private const float Width = 1180;

    /// <summary>Tall enough that the whole section is on screen, the specimen at its end included.</summary>
    private const float Height = 2400;

    private static readonly IAppTheme AppTheme = Program.CreateApp([]).Theme;

    /// <summary>Every mode at every member of the enum: a level added later is drawn without this being changed.</summary>
    public static IEnumerable<object[]> EveryModeAtEveryLevel() =>
        from mode in Enum.GetValues<ThemeMode>()
        from level in Enum.GetValues<ContrastLevel>()
        select new object[] { mode, level };

    private static DisplayList Frame(ThemeMode mode, ContrastLevel contrast)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["section"] = GallerySection.Layout.ToString() })
            .Build();
        var host = new PhotonHost(new StudioShell(configuration), AppTheme, TestSettings.In(mode) with { Contrast = contrast }, Width, Height);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        return builder.Build();
    }

    /// <summary>
    /// Each mode and each level paints its own leg of the ink and of the wash, and none of the other legs: every leg of
    /// the sample's two colours differs, so a frame that resolved them by the wrong mode or level paints another colour.
    /// </summary>
    [Theory]
    [MemberData(nameof(EveryModeAtEveryLevel))]
    public void TheAppsTheme_CarriesTheBrand_AndTheFramePaintsTheLegOfTheModeAndTheLevel(ThemeMode mode, ContrastLevel contrast)
    {
        var brand = AppTheme.Value<BrandInks>();
        var legs = new[] { brand.Ink, brand.Wash }
            .SelectMany(token => new[] { token.Light, token.Dark, token.MoreLight, token.MoreDark, token.MediumLight, token.MediumDark }).ToArray();
        legs.Distinct().Should().HaveCount(12, "every leg must differ, or a wrong one could pass");

        var fills = Frame(mode, contrast).Commands.ToArray()
            .Where(command => command.Kind == DrawCommandKind.FillRRect).Select(command => command.Paint.Color).ToArray();

        var ink = brand.Ink.Resolve(mode, contrast);
        var wash = brand.Wash.Resolve(mode, contrast);
        fills.Should().Contain(ink, "the ink's swatch").And.Contain(wash, "the wash's swatch and the display line's box");
        fills.Should().NotContain(legs.Where(leg => leg != ink && leg != wash), "the other legs belong to other frames");
    }

    /// <summary>The brand states a Medium pair of its own between its Standard and its More ones, so the real token with
    /// six legs that differ is what both targets draw (#2480).</summary>
    [Fact]
    public void TheBrandsInkAndWash_StateAMediumPairOfTheirOwn()
    {
        var brand = AppTheme.Value<BrandInks>();

        brand.Ink.DiffersAtMedium.Should().BeTrue();
        brand.Wash.DiffersAtMedium.Should().BeTrue();
        brand.Ink.MediumLight.Should().NotBe(brand.Ink.MoreLight).And.NotBe(brand.Ink.Light);
        brand.Wash.MediumDark.Should().NotBe(brand.Wash.MoreDark).And.NotBe(brand.Wash.Dark);
    }
}
