using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>A part look's fill (#2528): a brush whose colours name the theme's roles, resolved where the part is
/// built.</summary>
public class ThemeBrushTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;
    private static readonly ColorToken Black = new(Color.Black);

    [Fact]
    public void AColour_IsAFillWithNoShape_AndSoIsAPlainSolid()
    {
        ((ThemeBrush)ColorRole.Surface).Shape.Should().BeNull();
        ((ThemeBrush)(Brush)Black).Shape.Should().BeNull();
        ThemeBrush.Of(Brush.Solid(Black), ColorRole.Surface).Should().Be((ThemeBrush)ColorRole.Surface);
        // A solid clipped elsewhere keeps its shape, or the clip would be lost.
        ThemeBrush.Of(new SolidBrush(Black) { ClipTo = BoxArea.Padding }, ColorRole.Surface).Shape.Should().NotBeNull();
    }

    [Fact]
    public void ABrushOfRoles_ResolvesEachColourForTheVariant_AndNoColourIsTransparent()
    {
        var sheen = Brush.Linear(GradientDirection.ToRight, Black, Black, Black);
        var fill = ThemeBrush.Of(sheen, ColorRole.Base, ColorRole.Hover, ThemeColor.None);

        var drawn = fill.Resolve(Theme, Variant.Destructive);

        var colors = Theme.Colors(Variant.Destructive);
        drawn.Should().Be(Brush.Linear(GradientDirection.ToRight,
            colors.Base, colors.Hover, new ColorToken(Color.Transparent)));
    }

    [Fact]
    public void ABrushNeedsOneColourForEachOfItsOwn()
    {
        var sheen = Brush.Linear(GradientDirection.ToRight, Black, Black);
        var few = () => ThemeBrush.Of(sheen, ColorRole.Base);
        var shapeless = () => new ThemeBrush(null, [ColorRole.Base, ColorRole.Hover]);
        few.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("colors");
        shapeless.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("colors");
    }

    [Fact]
    public void AnOpacity_DimsASolidsColour_AndAWholeBrushAsTheBrushFadesItself()
    {
        ThemeBrush solid = ColorRole.Surface;
        var half = solid.WithOpacity(0.5f);
        half.Opacity.Should().Be(1);
        half.Resolve(Theme).Should().Be(Brush.Solid(Theme.Surface.WithOpacity(0.5f)));

        var sheen = ThemeBrush.Of(Brush.Linear(GradientDirection.ToRight, Black, Black), ColorRole.Surface, ColorRole.Surface);
        var faded = sheen.WithOpacity(0.5f);
        faded.Opacity.Should().Be(0.5f);
        faded.Resolve(Theme).Should().Be(Brush.Linear(GradientDirection.ToRight, Theme.Surface, Theme.Surface).WithOpacity(0.5f));

        ThemeBrush.None.WithOpacity(0.5f).Should().Be(ThemeBrush.None);
        ThemeBrush.None.Resolve(Theme).Should().BeNull();
    }

    [Fact]
    public void ALooksGradient_ReachesTheBoxWithTheThemesColours()
    {
        var look = new PartStyle
        {
            Background = ThemeBrush.Of(Brush.Linear(GradientDirection.ToBottom, Black, Black),
                ColorRole.Surface, ColorRole.SurfaceSubtle),
        };

        look.ApplyTo(default, Theme).Background.Should()
            .Be(Brush.Linear(GradientDirection.ToBottom, Theme.Surface, Theme.SurfaceSubtle));
    }

    /// <summary>A slot's gradient of two roles is resolved in the theme the component is built in, so a theme that wraps
    /// the one filling the slot draws its own colours. Photon's half is <c>AThemesGradientFollowsTheThemeAroundItTests</c>.
    /// </summary>
    [Fact]
    public void AThemesGradient_FollowsTheThemeAroundIt()
    {
        var red = new ColorToken(Color.FromRgb(255, 0, 0));
        var blue = new ColorToken(Color.FromRgb(0, 0, 255));
        var gradients = Theme.With(button: new ButtonTheme
        {
            Container = new VariantStyles
            {
                All = new PartStyle
                {
                    Background = ThemeBrush.Of(Brush.Linear(GradientDirection.ToRight, Black, Black),
                        ColorRole.Surface, ColorRole.SurfaceSubtle),
                },
            },
        });
        var sink = new StyleSink();

        WebRealizer.Lower(new Button(" "), RecolouredSurfaces.Over(gradients, red, blue), TypeScale.None, sink).Render();

        sink.Css.Should().Contain($"linear-gradient(to right, {TokenCss.Value(red)}, {TokenCss.Value(blue)})");
    }
}
