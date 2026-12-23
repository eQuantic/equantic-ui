using System.Text.Json;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// <see cref="IAppTheme.MotionRoles"/>: how a theme times the movements it has a role for (#1561). The design system's own
/// roles by default, Material 3's flight under its theme, laid over another theme by <c>With</c>, and carried to the
/// browser where a theme states its own (<c>motion-roles.spec.ts</c> reads the same payload back).
/// </summary>
public class ThemeMotionRolesTests
{
    private static readonly IAppTheme Photon = PhotonTheme.Instance;

    [Fact]
    public void AThemeThatStatesNoRoles_FliesAsTheDesignSystemDoes()
    {
        IAppTheme theme = new NamedFaceTests.RoleTheme(Photon, TypeRole.BodyM, Photon.Type(TypeRole.BodyM));
        typeof(NamedFaceTests.RoleTheme).GetProperty(nameof(IAppTheme.MotionRoles)).Should().BeNull("it declares no member of its own");

        theme.MotionRoles.Flight.Should().Be(Motion.Flight);
        Photon.MotionRoles.Should().Be(MotionRoles.Default);
    }

    [Fact]
    public void Material_FliesInItsOwnTime_AndKeepsItUnderAnOverride()
    {
        MaterialTheme.Instance.MotionRoles.Flight.Should().Be(new MotionSpec(500, Curve.Standard));
        MaterialTheme.Instance.With(button: new ButtonTheme { MinWidth = 88 }).MotionRoles
            .Should().BeSameAs(MaterialTheme.Instance.MotionRoles, "an override of one family forwards the rest");
    }

    [Fact]
    public void With_LaysTheRolesItIsGivenOverTheThemes()
    {
        var quick = new MotionRoles { Flight = new MotionSpec(120, Curve.Decelerate) };
        var theme = MaterialTheme.Instance.With(motion: quick);

        theme.MotionRoles.Should().BeSameAs(quick);
        theme.With(button: new ButtonTheme { MinWidth = 88 }).MotionRoles.Should().BeSameAs(quick, "a With on the override keeps them");
        theme.Background.Should().Be(MaterialTheme.Instance.Background);
    }

    /// <summary>The payload every app that states no roles has always sent stays as it was, and one that states them sends each
    /// as its duration and its curve's four points.</summary>
    [Fact]
    public void TheRoles_CrossOnlyWhereTheThemeStatesItsOwn()
    {
        using var photon = JsonDocument.Parse(ThemeBridge.SerializeJson(Photon));
        photon.RootElement.TryGetProperty("motionRoles", out _).Should().BeFalse();

        using var material = JsonDocument.Parse(ThemeBridge.SerializeJson(Photon.With(motion: MaterialTheme.Instance.MotionRoles)));
        material.RootElement.GetProperty("motionRoles").GetRawText().Should().Be("{\"flight\":[500,0.2,0,0,1]}");
    }

    /// <summary>The runtime's own copy of a theme says the same, in the class the browser holds.</summary>
    [Fact]
    public void TheGeneratedTheme_CarriesTheRoles()
    {
        Generated(Photon).Should().Be("  motionRoles: MotionRoles.default,");
        Generated(Photon.With(motion: MaterialTheme.Instance.MotionRoles)).Should().Be(
            "  motionRoles: new MotionRoles({ flight: new MotionSpec(500, { x1: 0.20000000298023224, y1: 0, x2: 0, y2: 1 }) }),");
    }

    private static string Generated(IAppTheme theme) =>
        eQuantic.UI.Web.Build.DesignSystemTsGenerator.Generate(theme).Split('\n')
            .Single(line => line.StartsWith("  motionRoles:", StringComparison.Ordinal));
}
