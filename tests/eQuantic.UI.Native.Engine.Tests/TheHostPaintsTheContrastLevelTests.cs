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
/// leaves where it is does not. Since #2480 a token has a leg at each of three levels, and the proof enumerates
/// <see cref="ContrastLevel"/> (<c>Enum.GetValues</c>), so a level added later is drawn without it being changed.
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
            new Box(new BoxStyle { Width = 64, Height = 64, Background = new GridPattern(16, ink) }),
        };
        var host = new PhotonHost(page, Material.MaterialTheme.FromSeed(Color.FromRgb(0x67, 0x50, 0xA4)), TestSettings.Light with { Contrast = contrast }, 300, 200);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var painted = builder.Build().Commands.ToArray().Select(command => command.Paint.Color).ToHashSet();

        var (wanted, other) = contrast == ContrastLevel.More ? (ink.MoreLight, ink.Light) : (ink.Light, ink.MoreLight);
        painted.Should().Contain(wanted, "the text and the tile paint the leg of the level").And.NotContain(other);
    }

    /// <summary>A token whose six legs are six colours, and the leg each mode and level answers, named here and not
    /// read back from <see cref="ColorToken.Resolve"/>: the frame is held to what the token states, and a level added to
    /// the vocabulary is refused by name until it is given its leg.</summary>
    private static readonly ColorToken SixLegs = new ColorToken(Color.FromRgb(0x10, 0x10, 0x10), Color.FromRgb(0x20, 0x20, 0x20))
        .WithMedium(Color.FromRgb(0x31, 0x32, 0x33), Color.FromRgb(0x41, 0x42, 0x43))
        .WithMore(Color.FromRgb(0x51, 0x52, 0x53), Color.FromRgb(0x61, 0x62, 0x63));

    private static Color LegOf(ThemeMode mode, ContrastLevel level) => (mode, level) switch
    {
        (ThemeMode.Light, ContrastLevel.Standard) => Color.FromRgb(0x10, 0x10, 0x10),
        (ThemeMode.Dark, ContrastLevel.Standard) => Color.FromRgb(0x20, 0x20, 0x20),
        (ThemeMode.Light, ContrastLevel.Medium) => Color.FromRgb(0x31, 0x32, 0x33),
        (ThemeMode.Dark, ContrastLevel.Medium) => Color.FromRgb(0x41, 0x42, 0x43),
        (ThemeMode.Light, ContrastLevel.More) => Color.FromRgb(0x51, 0x52, 0x53),
        (ThemeMode.Dark, ContrastLevel.More) => Color.FromRgb(0x61, 0x62, 0x63),
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "a contrast level this test names no leg for: state it above"),
    };

    public static IEnumerable<object[]> EveryModeAtEveryLevel() =>
        from mode in Enum.GetValues<ThemeMode>()
        from level in Enum.GetValues<ContrastLevel>()
        select new object[] { mode, level };

    private static Box SixLegFill() => new(new BoxStyle { Width = 60, Height = 30, Background = SixLegs });

    private static Color[] PaintedAt(ThemeMode mode, ContrastLevel level)
    {
        var settings = TestSettings.Light with { Mode = mode, Contrast = level };
        var host = new PhotonHost(new Column { SixLegFill() }, Theme, settings, 300, 200);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        return builder.Build().Commands.ToArray().Where(command => command.Kind == DrawCommandKind.FillRRect)
            .Select(command => command.Paint.Color).ToArray();
    }

    /// <summary>The same tree, drawn at every member of the enum in each mode (<c>Enum.GetValues</c>, so a level added
    /// later is drawn without this being changed): each frame paints the leg of its mode and level, and no other.</summary>
    [Theory]
    [MemberData(nameof(EveryModeAtEveryLevel))]
    public void AFillWhoseTokenStatesSixLegs_PaintsTheLegOfItsModeAndLevel(ThemeMode mode, ContrastLevel level)
    {
        var painted = PaintedAt(mode, level);
        var wanted = LegOf(mode, level);
        var others = from m in Enum.GetValues<ThemeMode>() from l in Enum.GetValues<ContrastLevel>()
                     where (m, l) != (mode, level) select LegOf(m, l);

        painted.Should().Contain(wanted, $"{mode} at {level} paints its own leg");
        painted.Should().NotContain(others, $"{mode} at {level} paints no other leg of the token");
    }

    [Fact]
    public void AtMedium_PhotonsDarkPrimary_PaintsTheMoreLeg()
    {
        var primary = Theme.Colors(Variant.Primary).Base;
        var host = new PhotonHost(Fills(), Theme, TestSettings.Dark with { Contrast = ContrastLevel.Medium }, 300, 200);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);

        builder.Build().Commands.ToArray().Where(command => command.Kind == DrawCommandKind.FillRRect)
            .Select(command => command.Paint.Color)
            .Should().Contain(Color.FromRgb(0xAE, 0xD5, 0xFE), "the handoff defines two levels, so Medium paints what More paints")
            .And.NotContain(primary.Dark);
    }

    /// <summary>A component that counts its builds, beside a fill.</summary>
    private sealed class Counted(int[] builds) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            builds[0]++;
            return new Text("counted", TypeRole.BodyM);
        }
    }

    [Theory]
    [MemberData(nameof(EveryModeAtEveryLevel))]
    public void AChangeOfLevelAlone_AsksForAFrame_PaintsItsLeg_AndBuildsNoComponent(ThemeMode mode, ContrastLevel level)
    {
        var from = Enum.GetValues<ContrastLevel>().First(other => other != level);
        var builds = new[] { 0 };
        var host = new PhotonHost(new Column { new Counted(builds), SixLegFill() }, Theme, TestSettings.Light with { Mode = mode, Contrast = from }, 300, 200);
        host.RenderFrame(new DisplayListBuilder());
        host.NeedsRender.Should().BeFalse("nothing asked for a frame after the first");
        builds[0] = 0;

        host.Settings = host.Settings with { Contrast = level };

        host.NeedsRender.Should().BeTrue($"{from} to {level} changes what a frame paints");
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        builder.Build().Commands.ToArray().Where(command => command.Kind == DrawCommandKind.FillRRect)
            .Select(command => command.Paint.Color).Should().Contain(LegOf(mode, level));
        builds[0].Should().Be(0, "no build can read the contrast: a colour is a token the frame resolves when it paints");
    }
}
