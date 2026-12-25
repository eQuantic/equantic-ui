using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A box's shadows as one <c>box-shadow</c> list (#2482): its own over its elevation's, the first on top, the outer layers
/// before the inner ones, every number written as its author states it, and every list of the box padded so a change
/// between two of them glides.
/// </summary>
public class ShadowListRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;
    private static readonly ColorToken Red = new(Color.FromRgb(0xFF, 0, 0));
    private static readonly ColorToken Blue = new(Color.FromRgb(0, 0, 0xFF));

    private static string Css(VisualNode node)
    {
        var sink = new StyleSink();
        WebRealizer.Lower(node, Theme, 1f, sink);
        return sink.Css;
    }

    private static string Css(BoxStyle style) => Css(new Box(style));

    private static string Layer(ShadowSpec spec) => TokenCss.Shadow(spec);

    [Fact]
    public void TheFirstOfTheList_IsTheFirstOfTheDeclaration_WhichPaintsItOnTop()
    {
        var css = Css(new BoxStyle { Shadows = [new ShadowSpec(0, 0, 0, 10, Red), new ShadowSpec(0, 0, 0, 20, Blue)] });

        css.Should().Contain($"{{box-shadow:{TokenCss.RingSlot}, 0 0 0 10px {TokenCss.Value(Red)}, 0 0 0 20px {TokenCss.Value(Blue)}}}");
    }

    [Fact]
    public void TheBoxsOwn_IsWrittenOverItsElevations_AndTheInnerAfterTheOuter()
    {
        var inner = new ShadowSpec(0, 1, 0, 0, Blue) { Inner = true };
        var css = Css(new BoxStyle { Elevation = 3, Shadows = [inner, new ShadowSpec(0, 0, 0, 1, Red)] });

        css.Should().Contain($"{{box-shadow:{TokenCss.WideRingSlot}, {Layer(new ShadowSpec(0, 0, 0, 1, Red))}, "
            + $"{Layer(Theme.Elevation(3).Single())}, {Layer(inner)}}}");
        Layer(inner).Should().Be($"inset 0 1px 0 0 {TokenCss.Value(Blue)}");
    }

    /// <summary>A browser drops the whole declaration of a list with a negative blur, where Photon would draw the rest, so
    /// it is refused where it is written, a state's list included.</summary>
    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void ABlurNoTargetCouldDraw_IsRefusedWhereItIsWritten(float blur)
    {
        IReadOnlyList<ShadowSpec> shadows = [new ShadowSpec(0, 0, blur, 0, Red)];

        FluentActions.Invoking(() => new BoxStyle { Shadows = shadows })
            .Should().Throw<ArgumentOutOfRangeException>().WithParameterName("Shadows");
        FluentActions.Invoking(() => new StyleDiff { Shadows = shadows })
            .Should().Throw<ArgumentOutOfRangeException>().WithParameterName("Shadows");
    }

    /// <summary>A shadow cast sideways is cast to the same side on a right-to-left page: a light does not mirror.</summary>
    [Fact]
    public void AnOffsetOnBothAxes_IsWrittenAsStated_InEitherDirection()
    {
        var box = new Box(new BoxStyle { Shadows = [new ShadowSpec(-6, 2, 16, -4, Red)] });
        var written = $"-6px 2px 16px -4px {TokenCss.Value(Red)}";

        Css(box).Should().Contain(written);
        Css(new Directionality(TextDirection.Rtl, box)).Should().Contain(written);
    }

    /// <summary>With an inner shadow in one of its lists, every list of a box holds as many outer layers as the longest of
    /// them, so CSS pairs the inner ones and glides the change.</summary>
    [Fact]
    public void AStateThatAddsAnOuterShadow_AheadOfAnInnerOne_PadsTheRestingList()
    {
        var inner = new ShadowSpec(0, 1, 0, 0, Blue) { Inner = true };
        var outer = new ShadowSpec(0, 4, 8, 0, Red);
        var css = Css(new BoxStyle { Shadows = [inner], Hover = new StyleDiff { Shadows = [outer, inner] } });

        css.Should().Contain($"{{box-shadow:{TokenCss.WideRingSlot}, 0 0 0 0 transparent, {Layer(inner)}}}");
        css.Should().Contain($":hover{{box-shadow:{TokenCss.WideRingSlot}, {Layer(outer)}, {Layer(inner)}}}");
    }

    [Fact]
    public void ABoxWithNoInnerShadow_WritesItsListsAsTheyAre()
    {
        var css = Css(new BoxStyle { Elevation = 1, Hover = new StyleDiff { Shadows = [new ShadowSpec(0, 4, 8, 0, Red)] } });

        css.Should().NotContain("transparent").And.NotContain(TokenCss.WideRingSlot);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void ABlurBelowZeroOrNotANumber_IsRefused_WhereItIsWritten(float blur)
    {
        var shadows = new[] { new ShadowSpec(0, 0, blur, 0, Red) };

        var box = () => new BoxStyle { Shadows = shadows };
        var diff = () => new StyleDiff { Shadows = shadows };

        box.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be(nameof(BoxStyle.Shadows));
        diff.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be(nameof(StyleDiff.Shadows));
    }
}
