using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A recipe whose shadow names a role is drawn in the colour the theme gives that role, on both targets (#2482, design D3):
/// a component reads the recipe where it builds, from the theme in hand.
/// </summary>
public class ShadowRecipeTests
{
    private static readonly ButtonTheme Ringed = new()
    {
        Container = new VariantStyles
        {
            Primary = new PartStyle { Shadows = [new ThemeShadow(0, 0, 0, 2, ColorRole.Border)] },
        },
    };

    public static TheoryData<bool> Recoloured => new() { false, true };

    [Theory]
    [MemberData(nameof(Recoloured))]
    public void ARecipesShadow_TakesTheThemesColourForItsRole(bool recoloured)
    {
        IAppTheme palette = recoloured ? MaterialTheme.FromSeed(Color.FromRgb(0x00, 0x80, 0x40)) : PhotonTheme.Instance;
        var theme = palette.With(button: Ringed);
        var colour = theme.Border;
        if (recoloured) colour.Should().NotBe(PhotonTheme.Instance.Border, "the role is recoloured, or this proves nothing");

        var sink = new StyleSink();
        WebRealizer.Lower(new Button("Save"), theme, TypeScale.None, sink);
        // The role crosses as its token variable, whose value the theme's sheet carries at every contrast.
        sink.Css.Should().Contain(
            $"0 0 0 2px var(--eq-color-border, light-dark({TokenCss.Hex(colour.Light)}, {TokenCss.Hex(colour.Dark)}))");

        var host = new PhotonHost(new Button("Save"), theme, TestSettings.Light, 200, 100);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        builder.Build().Commands.ToArray().Where(c => c.Kind == DrawCommandKind.ShadowRRect)
            .Should().ContainSingle().Which.Paint.Color.Should().Be(colour.Light);
    }
}
