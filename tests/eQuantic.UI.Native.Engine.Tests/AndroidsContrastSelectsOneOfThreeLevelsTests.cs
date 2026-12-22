using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Android's contrast setting selects one of three levels (#2480): the system's number, from -1 to 1, is read as
/// Material Components for Android reads it, <see cref="ContrastLevel.More"/> from 2/3, <see cref="ContrastLevel.Medium"/>
/// from 1/3 and <see cref="ContrastLevel.Standard"/> below. The shell's own code is one call to the function, so the
/// scenarios of the <c>system-settings</c> spec that need no device run here, on every machine; an emulator reads the
/// three settings the system's interface writes (design.md, "Measured").
/// </summary>
public class AndroidsContrastSelectsOneOfThreeLevelsTests
{
    [Theory]
    [InlineData(0f, ContrastLevel.Standard)]
    [InlineData(0.5f, ContrastLevel.Medium)]
    [InlineData(1f, ContrastLevel.More)]
    public void TheThreeSettingsTheSystemOffers_SelectOneLevelEach(float contrast, ContrastLevel expected) =>
        new MaterialContrast(contrast).Level.Should().Be(expected);

    [Theory]
    [InlineData(0.3f, ContrastLevel.Standard)]
    [InlineData(1f / 3f, ContrastLevel.Medium)]
    [InlineData(0.6f, ContrastLevel.Medium)]
    [InlineData(2f / 3f, ContrastLevel.More)]
    [InlineData(0.7f, ContrastLevel.More)]
    public void ANumberBetweenTwoSettings_FollowsMaterialComponentsThresholds(float contrast, ContrastLevel expected) =>
        new MaterialContrast(contrast).Level.Should().Be(expected);

    [Theory]
    [InlineData(-1f)]
    [InlineData(-0.5f)]
    [InlineData(float.NegativeInfinity)]
    [InlineData(float.NaN)]
    public void ANumberBelowStandard_OrNotANumber_IsStandard(float contrast) =>
        new MaterialContrast(contrast).Level.Should().Be(ContrastLevel.Standard);

    [Fact]
    public void ThePhoneMovedFromMediumToHigh_IsHeldAtEachLevelByTheFollower()
    {
        // The shell reads the setting through the same function on start and on every change the system announces.
        var host = new PhotonHost(new Column(), PhotonTheme.Instance, TestSettings.Light with { Contrast = new MaterialContrast(0.5f).Level }, 200, 100);
        var follower = new SystemSettingsFollower(host, host.Settings, followsMode: true);
        host.Settings.Contrast.Should().Be(ContrastLevel.Medium);

        follower.Follow(host.Settings with { Contrast = new MaterialContrast(1f).Level });

        host.Settings.Contrast.Should().Be(ContrastLevel.More);
    }
}
