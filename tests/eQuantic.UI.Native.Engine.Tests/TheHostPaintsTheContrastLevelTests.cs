using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Photon's half of contrast levels (#340): the shell reads the system's setting into
/// <see cref="PhotonHost.Settings"/>, and every token the frame paints resolves with it beside the
/// mode. The same tree, the same mode, two levels: the fill a theme steps up changes, and one it
/// leaves where it is does not.
/// </summary>
public class TheHostPaintsTheContrastLevelTests
{
    private static readonly PhotonTheme Theme = PhotonTheme.Instance;

    private static VisualNode Fills() => new Column
    {
        new Box(new BoxStyle { Width = 60, Height = 30, Background = Theme.Colors(Variant.Primary).Base }),
        new Box(new BoxStyle { Width = 60, Height = 30, Background = Theme.SurfaceSubtle }),
    };

    private static Color[] PaintedFills(ContrastLevel contrast)
    {
        var host = new PhotonHost(Fills(), Theme, TestSettings.Dark with { Contrast = contrast }, 300, 200);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        return builder.Build().Commands.ToArray().Where(command => command.Kind == DrawCommandKind.FillRRect)
            .Select(command => command.Paint.Color).ToArray();
    }

    [Fact]
    public void AtMore_AFillTheThemeStepsUp_PaintsItsMoreLeg()
    {
        var primary = Theme.Colors(Variant.Primary).Base;

        PaintedFills(ContrastLevel.Standard).Should().Contain(primary.Dark).And.NotContain(primary.MoreDark);
        PaintedFills(ContrastLevel.More).Should().Contain(primary.MoreDark).And.NotContain(primary.Dark);
        primary.MoreDark.Should().Be(Color.FromRgb(0xAE, 0xD5, 0xFE), "the handoff's More fill for Primary in dark mode");
    }

    [Fact]
    public void AtMore_AFillTheThemeLeavesAlone_PaintsTheSame()
    {
        Theme.SurfaceSubtle.DiffersAtMore.Should().BeFalse();
        PaintedFills(ContrastLevel.More).Should().Contain(Theme.SurfaceSubtle.Dark);
    }

    [Fact]
    public void AChangeOfLevel_RepaintsTheSameHost()
    {
        var host = new PhotonHost(Fills(), Theme, TestSettings.Dark, 300, 200);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        host.Settings = host.Settings with { Contrast = ContrastLevel.More };
        host.Invalidate();
        builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        builder.Build().Commands.ToArray().Where(command => command.Kind == DrawCommandKind.FillRRect)
            .Select(command => command.Paint.Color)
            .Should().Contain(Theme.Colors(Variant.Primary).Base.MoreDark, "the shell sets the level and asks for a frame");
    }

    /// <summary>
    /// An app's own token with a More pair (#1951), tinting a text and a tile under a theme with no More palette
    /// of its own: the host resolves it at its level as it resolves a theme's, so the text and the grid's lines
    /// paint the More leg at More and the Standard one otherwise. The web writes the same token behind the
    /// contrast toggles (ContrastLevelStylesheetTests).
    /// </summary>
    [Theory]
    [InlineData(ContrastLevel.Standard)]
    [InlineData(ContrastLevel.More)]
    public void AnAppsTokenWithAMorePair_PaintsTheLegOfTheLevel(ContrastLevel contrast)
    {
        var ink = new ColorToken(Color.FromRgb(0x5F, 0x6B, 0x7A), Color.FromRgb(0xAC, 0xB7, 0xC5))
            .WithMore(Color.FromRgb(0x2A, 0x30, 0x38), Color.FromRgb(0xE8, 0xEE, 0xF4));
        var page = new Column
        {
            new Text("Muted", TypeRole.BodyM, ink),
            new Box(new BoxStyle { Width = 64, Height = 64, Patterns = [new GridPattern(16, ink)] }),
        };
        var host = new PhotonHost(page, Material.MaterialTheme.FromSeed(Color.FromRgb(0x67, 0x50, 0xA4)), TestSettings.Light with { Contrast = contrast }, 300, 200);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var painted = builder.Build().Commands.ToArray().Select(command => command.Paint.Color).ToHashSet();

        var (wanted, other) = contrast == ContrastLevel.More ? (ink.MoreLight, ink.Light) : (ink.Light, ink.MoreLight);
        painted.Should().Contain(wanted, "the text and the tile paint the leg of the level").And.NotContain(other);
    }
}
