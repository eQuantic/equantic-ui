using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// <see cref="ThemeColor"/> (#2568): a token of its own, a role of the theme or none, at an opacity and laid over another,
/// resolved where the component builds from the theme in hand.
/// </summary>
public class ThemeColorTests
{
    private static readonly IAppTheme Photon = PhotonTheme.Instance;
    private static readonly IAppTheme Material = MaterialTheme.Instance;
    private static readonly ColorToken Brand = new(Color.FromRgb(0x12, 0xAB, 0x34), Color.FromRgb(0x56, 0xCD, 0x78));

    [Fact]
    public void ALiteral_ResolvesToItself_UnderAnyTheme()
    {
        ThemeColor literal = Brand;
        literal.Resolve(Photon).Should().Be(Brand);
        literal.Resolve(Material, Variant.Destructive).Should().Be(Brand);
    }

    [Fact]
    public void ARole_FollowsTheVariantItIsDrawnIn_AndTheOneItNames()
    {
        ThemeColor role = ColorRole.Base;
        role.Resolve(Photon).Should().Be(Photon.Colors(Variant.Primary).Base);
        role.Resolve(Photon, Variant.Success).Should().Be(Photon.Colors(Variant.Success).Base, "the part is drawn in Success");

        var named = ThemeColor.Of(ColorRole.Base, Variant.Info);
        named.Resolve(Photon, Variant.Success).Should().Be(Photon.Colors(Variant.Info).Base, "the colour names its own variant");

        ((ThemeColor)ColorRole.BorderStrong).Resolve(Material, Variant.Success).Should().Be(Material.BorderStrong,
            "a role of the theme does not depend on a variant");
    }

    [Fact]
    public void AnOpacity_ScalesEveryLeg_OfAnyColour()
    {
        var withMore = Brand.WithMore(Color.FromRgb(1, 2, 3), Color.FromRgb(4, 5, 6));
        ThemeColor token = withMore;
        token.WithOpacity(0.5f).Resolve(Photon).Should().Be(withMore.WithOpacity(0.5f));

        var role = ((ThemeColor)ColorRole.OnBase).WithOpacity(0.08f);
        role.Resolve(Photon).Should().Be(Photon.Colors(Variant.Primary).OnBase.WithOpacity(0.08f));
        role.Resolve(Photon).Should().NotBe(Photon.Colors(Variant.Primary).OnBase);

        // An opacity of an opacity is their product, and the same value however it was reached.
        ((ThemeColor)ColorRole.OnBase).WithOpacity(0.5f).WithOpacity(0.5f).Should().Be(((ThemeColor)ColorRole.OnBase).WithOpacity(0.25f));
        ((ThemeColor)Brand).WithOpacity(0.5f).Should().Be((ThemeColor)Brand.WithOpacity(0.5f));
    }

    [Fact]
    public void ALayerOverARole_IsCompositedLegByLeg_FromEachOfThemesOwnLegs()
    {
        var state = ColorRole.OnBase.WithOpacity(0.08f).Over(ColorRole.Base);
        var colours = Material.Colors(Variant.Primary);
        var expected = colours.OnBase.WithOpacity(0.08f).Over(colours.Base);

        state.Resolve(Material).Should().Be(expected);
        state.Resolve(Material)!.Value.Light.Should().Be(colours.OnBase.Light.WithOpacity(0.08f).Over(colours.Base.Light));
        state.Resolve(Material)!.Value.Dark.Should().Be(colours.OnBase.Dark.WithOpacity(0.08f).Over(colours.Base.Dark),
            "the dark leg is composed from the dark legs, not the light");
        state.Resolve(Material)!.Value.Light.Should().NotBe(state.Resolve(Material)!.Value.Dark);
    }

    [Fact]
    public void AnOpacityOfAComposite_ScalesTheComposite_NotItsLayer()
    {
        var composite = ((ThemeColor)ColorRole.OnBase).Over(ColorRole.Base).WithOpacity(0.5f);
        var colours = Photon.Colors(Variant.Primary);
        composite.Resolve(Photon).Should().Be(colours.OnBase.Over(colours.Base).WithOpacity(0.5f));
    }

    [Fact]
    public void None_AnswersNull_AndStaysNone_UnderEveryOperation()
    {
        ThemeColor.None.Resolve(Photon).Should().BeNull();
        default(ThemeColor).Should().Be(ThemeColor.None);
        ThemeColor.None.IsNone.Should().BeTrue();
        ThemeColor.None.WithOpacity(0.5f).Should().Be(ThemeColor.None);

        ThemeColor role = ColorRole.Base;
        ThemeColor.None.Over(role).Should().Be(role, "no colour over a colour is that colour");
        role.Over(ThemeColor.None).Should().Be(role, "a colour over nothing is itself");
        role.IsNone.Should().BeFalse();
    }

    [Fact]
    public void TwoColoursStatedTheSameWay_AreEqual()
    {
        ThemeColor Role(ColorRole role) => role;
        Role(ColorRole.Base).Should().Be(Role(ColorRole.Base));
        Role(ColorRole.Base).Should().NotBe(Role(ColorRole.OnBase));
        ((ThemeColor)Brand).Should().Be((ThemeColor)Brand);
        ThemeColor.Of(ColorRole.Base, Variant.Info).Should().NotBe(Role(ColorRole.Base));
        ColorRole.OnBase.WithOpacity(0.08f).Over(ColorRole.Base).Should().Be(ColorRole.OnBase.WithOpacity(0.08f).Over(ColorRole.Base));
        ColorRole.OnBase.WithOpacity(0.08f).Over(ColorRole.Base).Should().NotBe(ColorRole.OnBase.WithOpacity(0.1f).Over(ColorRole.Base));
    }

    [Fact]
    public void WhatIsReadBack_IsWhatWasStated()
    {
        ((ThemeColor)ColorRole.Base).Role.Should().Be(ColorRole.Base);
        ((ThemeColor)Brand).Token.Should().Be(Brand);
        var layered = ColorRole.OnBase.WithOpacity(0.08f).Over(ThemeColor.Of(ColorRole.Base, Variant.Info));
        layered.Role.Should().Be(ColorRole.OnBase);
        layered.Opacity.Should().BeApproximately(0.08f, 1e-6f);
        layered.Under!.Value.Role.Should().Be(ColorRole.Base);
        layered.Under.Value.RoleVariant.Should().Be(Variant.Info);
    }

    /// <summary>Half way between two colours (#2997), Photon's hover on a tinted surface (spec §10), leg by leg at every
    /// contrast level: the same value <see cref="ColorToken.MidpointWith"/> computes, before the opacity and the layer.</summary>
    [Fact]
    public void AMidpoint_IsTheTokensOwnMidpoint_AtEveryContrastLevel()
    {
        var one = Brand.WithMore(Color.FromRgb(1, 2, 3), Color.FromRgb(4, 5, 6))
            .WithMedium(Color.FromRgb(7, 8, 9), Color.FromRgb(10, 11, 12));
        var other = new ColorToken(Color.FromRgb(0xF0, 0xE0, 0xD0), Color.FromRgb(0x20, 0x30, 0x40))
            .WithMore(Color.FromRgb(101, 102, 103), Color.FromRgb(104, 105, 106));

        ((ThemeColor)one).MidpointWith(other).Resolve(Photon).Should().Be(one.MidpointWith(other), "two literals");
        ((ThemeColor)one).MidpointWith(other).Token.Should().Be(one.MidpointWith(other), "are one literal");

        var colors = Photon.Colors(Variant.Primary);
        ColorRole.Subtle.MidpointWith(ColorRole.Base).Resolve(Photon).Should().Be(colors.Subtle.MidpointWith(colors.Base));
        ColorRole.Subtle.MidpointWith(ColorRole.Pressed.WithOpacity(0.24f)).Resolve(Photon, Variant.Success).Should().Be(
            Photon.Colors(Variant.Success).Subtle.MidpointWith(Photon.Colors(Variant.Success).Pressed.WithOpacity(0.24f)),
            "both sides follow the variant the part is drawn in");
        ColorRole.Base.MidpointWith(one).WithOpacity(0.5f).Resolve(Photon).Should()
            .Be(colors.Base.MidpointWith(one).WithOpacity(0.5f), "the opacity is taken of the midpoint");
        ColorRole.Base.MidpointWith(one).Over(ColorRole.Surface).Resolve(Photon).Should()
            .Be(colors.Base.MidpointWith(one).Over(Photon.Surface));
    }

    [Fact]
    public void AMidpointWithNoColour_IsTheOtherOne()
    {
        ThemeColor.None.MidpointWith(ColorRole.Base).Should().Be(Role(ColorRole.Base));
        Role(ColorRole.Base).MidpointWith(ThemeColor.None).Should().Be(Role(ColorRole.Base));
        ThemeColor.None.MidpointWith(ThemeColor.None).IsNone.Should().BeTrue();
        Role(ColorRole.Base).MidpointWith(ColorRole.Pressed).Midpoint.Should().Be(Role(ColorRole.Pressed));
        Role(ColorRole.Base).MidpointWith(ColorRole.Pressed).Should().NotBe(Role(ColorRole.Base));
    }

    private static ThemeColor Role(ColorRole role) => role;
}
