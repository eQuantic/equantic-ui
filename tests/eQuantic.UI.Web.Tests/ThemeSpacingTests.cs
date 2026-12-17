using System.Text.Json;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using eQuantic.UI.Tests;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What a THEME says about its spacing (#2448): the scale every theme answers, what <see cref="AppThemeExtensions.With"/>
/// lays over it, the variables the stylesheet declares from it and the wire the browser's theme is rebuilt from.
/// </summary>
public class ThemeSpacingTests
{
    private static readonly IAppTheme Photon = PhotonTheme.Instance;

    /// <summary>A theme written by hand that states no scale: the interface's default, the grid every screen is drawn on.</summary>
    [Fact]
    public void ATheme_ThatStatesNoScale_ResolvesAStepToToday()
    {
        IAppTheme theme = new SubtreeFacesTheme(Photon, text: null, mono: null);

        theme.Spacing.Resolve(new Space(SpaceStep.S4, 1)).Should().Be(16);
        Photon.Spacing.Should().Be(SpaceScale.Default);
        MaterialTheme.Instance.Spacing.Should().Be(SpaceScale.Default);
    }

    [Fact]
    public void With_LaysAScaleOverTheWrappedThemes_AndForwardsEverythingElse()
    {
        var theme = Photon.With(spacing: SpaceScale.OnGrid(6));

        theme.Spacing.S4.Should().Be(24);
        theme.Spacing.Resolve(new Space(SpaceStep.S4, 1)).Should().Be(24);
        theme.Background.Should().Be(Photon.Background);
        Photon.With().Spacing.Should().Be(Photon.Spacing, "an argument left null keeps the scale the theme answers");
    }

    [Fact]
    public void With_OnAWrappedWith_KeepsTheScaleItWasGiven()
    {
        var theme = Photon.With(spacing: SpaceScale.OnGrid(6)).With(button: new ButtonTheme { MinWidth = 88 });

        theme.Spacing.S4.Should().Be(24);
        theme.Button!.MinWidth.Should().Be(88);
    }

    [Fact]
    public void ThePhotonThemeAndTheMaterialThemeStateTheirScale()
    {
        // Declared members, not the interface's default: a theme that states it is one an app can read as the SDK's.
        typeof(PhotonTheme).GetProperty(nameof(IAppTheme.Spacing))!.DeclaringType.Should().Be(typeof(PhotonTheme));
        typeof(MaterialTheme).GetProperty(nameof(IAppTheme.Spacing))!.DeclaringType.Should().Be(typeof(MaterialTheme));
    }

    [Fact]
    public void TheRootStylesheet_DeclaresTheTenVariablesFromTheThemesScale()
    {
        var css = ThemeStylesheet.Generate(Photon.With(spacing: SpaceScale.OnGrid(6)));

        css.Should().Contain("--eq-space-s1: 6px;").And.Contain("--eq-space-s4: 24px;").And.Contain("--eq-space-s16: 96px;");
        css.Should().NotContain("--eq-space-s4: 16px;");
    }

    [Fact]
    public void ADefaultScale_WritesTheSameTenDeclarationsInTheSameOrderAsBefore()
    {
        var css = ThemeStylesheet.Generate(Photon);

        var written = css.Split('\n').Where(line => line.TrimStart().StartsWith("--eq-space-", StringComparison.Ordinal)).Select(line => line.Trim()).ToArray();
        written.Should().Equal("--eq-space-s1: 4px;", "--eq-space-s2: 8px;", "--eq-space-s3: 12px;", "--eq-space-s4: 16px;",
            "--eq-space-s5: 20px;", "--eq-space-s6: 24px;", "--eq-space-s8: 32px;", "--eq-space-s10: 40px;",
            "--eq-space-s12: 48px;", "--eq-space-s16: 64px;");
    }

    [Fact]
    public void TheBridge_CarriesNoScaleForTheDefaultOne_AndTheScaleItIsGivenOtherwise()
    {
        using var plain = JsonDocument.Parse(ThemeBridge.SerializeJson(Photon));
        using var six = JsonDocument.Parse(ThemeBridge.SerializeJson(Photon.With(spacing: SpaceScale.OnGrid(6))));

        plain.RootElement.TryGetProperty("spacing", out _).Should().BeFalse("a theme with no opinion sends the payload it always sent");
        var spacing = six.RootElement.GetProperty("spacing");
        spacing.EnumerateObject().Select(rung => rung.Name).Should().Equal("s1", "s2", "s3", "s4", "s5", "s6", "s8", "s10", "s12", "s16");
        spacing.GetProperty("s4").GetSingle().Should().Be(24);
        spacing.GetProperty("s16").GetSingle().Should().Be(96);
    }
}
