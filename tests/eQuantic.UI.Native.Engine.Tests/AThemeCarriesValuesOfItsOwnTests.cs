using eQuantic.UI.Material;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Photon's half of a theme's own values (#2464): a component reads a record the theme carries as it reads the
/// theme's members, and the frame paints the record's colour by its mode and its contrast level, as it paints a
/// colour of the theme's own; a subtree that lays another record over the theme draws with it, and a record the
/// theme lacks is a failure that names both. Photon reads the theme directly, so nothing crosses here.
/// </summary>
public class AThemeCarriesValuesOfItsOwnTests
{
    /// <summary>An app's inks, each with its four legs: light, dark, and both at More.</summary>
    private sealed record Inks
    {
        public ColorToken Forest { get; init; } =
            new ColorToken(Color.FromRgb(0x1B, 0x5E, 0x4B), Color.FromRgb(0x9C, 0xCB, 0xAB))
                .WithMore(Color.FromRgb(0x0B, 0x3A, 0x2E), Color.FromRgb(0xC8, 0xEC, 0xD2));
    }

    /// <summary>A record no theme here carries.</summary>
    private sealed record Unknown(float Gutter);

    private static readonly Inks AppInks = new();

    private static readonly Inks SectionInks = AppInks with
    {
        Forest = new ColorToken(Color.FromRgb(0x7A, 0x2E, 0x1F), Color.FromRgb(0xF0, 0xB4, 0xA6))
            .WithMore(Color.FromRgb(0x4D, 0x14, 0x0A), Color.FromRgb(0xFF, 0xD9, 0xD0)),
    };

    /// <summary>A box filled with the record's colour, read from the theme of its position.</summary>
    private sealed class Swatch : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Box(new BoxStyle { Width = 40, Height = 40, Background = context.Theme.Value<Inks>().Forest });
    }

    /// <summary>A box sized by a record no theme carries.</summary>
    private sealed class Stray : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Box(new BoxStyle { Width = context.Theme.Value<Unknown>().Gutter, Height = 40 });
    }

    /// <summary>Material's theme, carrying the app's inks, as an app's theme declares them.</summary>
    private static IAppTheme App() => MaterialTheme.Instance.With(values: [AppInks]);

    private static Color[] Fills(VisualNode root, ThemeMode mode, ContrastLevel contrast, ComponentBoundary? boundary = null)
    {
        var host = new PhotonHost(root, App(), TestSettings.In(mode) with { Contrast = contrast }, 300, 200, boundary: boundary);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        return builder.Build().Commands.ToArray().Where(command => command.Kind == DrawCommandKind.FillRRect)
            .Select(command => command.Paint.Color).ToArray();
    }

    /// <summary>
    /// Each mode and each level paints its own leg of the record's token, and none of the other three: the four
    /// legs differ, so a frame that resolved the token by the wrong mode or the wrong level paints another colour.
    /// </summary>
    [Theory]
    [InlineData(ThemeMode.Light, ContrastLevel.Standard)]
    [InlineData(ThemeMode.Dark, ContrastLevel.Standard)]
    [InlineData(ThemeMode.Light, ContrastLevel.More)]
    [InlineData(ThemeMode.Dark, ContrastLevel.More)]
    public void ARecordsColour_PaintsTheLegOfTheModeAndTheLevel(ThemeMode mode, ContrastLevel contrast)
    {
        var token = AppInks.Forest;
        var legs = new[] { token.Light, token.Dark, token.MoreLight, token.MoreDark };
        legs.Distinct().Should().HaveCount(4, "every leg must differ, or a wrong one could pass");

        var painted = Fills(new Swatch(), mode, contrast);

        var wanted = token.Resolve(mode, contrast);
        painted.Should().Contain(wanted);
        painted.Should().NotContain(legs.Where(leg => leg != wanted), "the other three legs belong to other frames");
    }

    /// <summary>
    /// A section that lays its own inks over the theme draws with them, and the swatch beside it with the app's:
    /// the record a component reads is the one of the theme at its position.
    /// </summary>
    [Fact]
    public void ASubtreeThatLaysARecordOver_DrawsWithIt_AndItsSiblingWithTheThemes()
    {
        var page = new Column
        {
            new Swatch(),
            new Theme(App().With(values: [SectionInks]), new Swatch()),
        };

        var painted = Fills(page, ThemeMode.Dark, ContrastLevel.Standard);

        painted.Should().Contain(AppInks.Forest.Dark, "the swatch outside the section reads the app's inks")
            .And.Contain(SectionInks.Forest.Dark, "the swatch inside it reads the section's");
    }

    /// <summary>A record the theme does not carry fails the component that reads it, and the failure names the
    /// record and the theme the app chose.</summary>
    [Fact]
    public void ARecordTheThemeLacks_FailsNamingBoth()
    {
        Exception? reported = null;
        var boundary = new ComponentBoundary { Report = (_, error) => reported = error };

        Fills(new Stray(), ThemeMode.Light, ContrastLevel.Standard, boundary);

        boundary.Contained.Should().Contain(nameof(Stray));
        reported.Should().BeOfType<InvalidOperationException>()
            .Which.Message.Should().StartWith("The theme MaterialTheme carries no Unknown.");
    }
}
