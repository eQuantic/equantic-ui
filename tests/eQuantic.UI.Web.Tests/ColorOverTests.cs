using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// <see cref="Color.Over"/> and <see cref="ColorToken.Over"/>: source-over of straight alpha in sRGB, the rule a part's
/// state layer is laid over its container by (#2568).
/// <para>
/// A/B (<c>docs/PROVING.md</c>): an <c>Over</c> that ignores the under colour's alpha (the layer weighed against an opaque
/// ground, <c>alpha = layer + (1 - layer)</c>) fails <see cref="OverATranslucentColour_CompositesBothAlphas"/> (alpha 255
/// where the rule says 192) and the token's More legs case, and passes the opaque ground, which is why that case is not the
/// proof. Measured by writing it.
/// </para>
/// </summary>
public class ColorOverTests
{
    [Fact]
    public void OverAnOpaqueColour_IsTheLayerWeighedAgainstIt()
    {
        // White at 20 of 255 over #6750A4: 255 (20/255) + 103 (235/255) = 114.9, 94 for green at 93.7, 171 for blue.
        new Color(255, 255, 255, 20).Over(new Color(0x67, 0x50, 0xA4, 255)).Should().Be(new Color(115, 94, 171, 255));
    }

    [Fact]
    public void OverATranslucentColour_CompositesBothAlphas()
    {
        // 128/255 white over 128/255 black: alpha 0.502 + 0.502 (0.498) = 0.752, which is 192; the white's share of
        // each channel is 255 (0.502) / 0.752 = 170.
        new Color(255, 255, 255, 128).Over(new Color(0, 0, 0, 128)).Should().Be(new Color(170, 170, 170, 192));
    }

    [Fact]
    public void OverNothing_IsTheLayerItself_AndAnOpaqueLayerHidesWhatIsUnderIt()
    {
        var layer = new Color(10, 20, 30, 40);
        layer.Over(Color.Transparent).Should().Be(layer);
        Color.Transparent.Over(new Color(1, 2, 3, 77)).Should().Be(new Color(1, 2, 3, 77));
        new Color(9, 8, 7, 255).Over(new Color(1, 2, 3, 77)).Should().Be(new Color(9, 8, 7, 255));
    }

    [Fact]
    public void ATokenLaidOver_IsLaidLegByLeg_TheMoreLegsFromTheMoreLegs()
    {
        var layer = new ColorToken(new Color(255, 255, 255, 20), new Color(0, 0, 0, 20))
            .WithMore(new Color(255, 255, 255, 60), new Color(0, 0, 0, 60))
            .WithMedium(new Color(255, 255, 255, 40), new Color(0, 0, 0, 40));
        var under = new ColorToken(new Color(0x67, 0x50, 0xA4, 255), new Color(0xD0, 0xBC, 0xFF, 255))
            .WithMore(new Color(0x30, 0x20, 0x70, 255), new Color(0xE0, 0xD0, 0xFF, 255))
            .WithMedium(new Color(0x50, 0x38, 0x90, 255), new Color(0xD8, 0xC8, 0xFF, 255));

        var over = layer.Over(under);

        over.Light.Should().Be(layer.Light.Over(under.Light));
        over.Dark.Should().Be(layer.Dark.Over(under.Dark));
        over.MoreLight.Should().Be(layer.MoreLight.Over(under.MoreLight), "the More legs are composed from the More legs");
        over.MoreDark.Should().Be(layer.MoreDark.Over(under.MoreDark));
        over.MediumLight.Should().Be(layer.MediumLight.Over(under.MediumLight), "the Medium legs are composed from the Medium legs");
        over.MediumDark.Should().Be(layer.MediumDark.Over(under.MediumDark));
        over.MediumLight.Should().NotBe(over.MoreLight, "the token's Medium legs differ from its More legs, so the result's do");
        over.MoreLight.Should().NotBe(over.Light, "the token's More legs differ, so the result's do");
    }
}
