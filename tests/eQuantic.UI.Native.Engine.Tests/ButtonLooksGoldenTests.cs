using eQuantic.UI.Components;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// THE SDK'S OWN BUTTON, DRAWN IN EVERY KIND AND STATE ON BOTH TARGETS (#2568, task 8.1). A sheet of the ten
/// variants in each of five states, under <see cref="PhotonTheme"/> and under a theme that answers no slot and has a
/// palette of its own (<see cref="BrandTheme"/>, the shape of every app measured): the web's markup and rules as a text
/// golden, Photon's reference backend as a PNG, and beside each an assertion of what the kind IS, written here as the
/// table of what Photon's button has always drawn and read from the palette's members: a filled kind's fill, hover
/// and pressed fill, a quiet kind's subtle surface, the ink on each, an outline's border, and every one of them dimmed by
/// the theme's own disabled opacity.
/// <para>
/// A golden alone proves nothing of a state (<c>docs/PROVING.md</c>, 8), and these were first written from the button as
/// it stood before its kinds became recipes of its slot: the goldens did not move when it did, which is the claim that
/// the switch became data and nothing else. The second theme is the one a recipe that copied Photon's colours would fail.
/// </para>
/// </summary>
public class ButtonLooksGoldenTests
{
    private static readonly IAppTheme[] Themes = [PhotonTheme.Instance, new BrandTheme()];

    public static TheoryData<int, ButtonLook> Cells()
    {
        var cells = new TheoryData<int, ButtonLook>();
        for (var theme = 0; theme < Themes.Length; theme++)
            foreach (var look in Enum.GetValues<ButtonLook>()) cells.Add(theme, look);
        return cells;
    }

    private static string Name(int theme) => theme == 0 ? "photon" : "brand";

    private static ButtonSheet SheetOf(int theme, ButtonLook look) => new(Themes[theme],
        Enum.GetValues<Variant>().Select<Variant, (string, Func<bool, VisualNode>)>(variant =>
            (variant.ToString(), disabled => new Button(variant.ToString(), variant) { Disabled = disabled })).ToList(), look);

    /// <summary>What each kind of Photon's button is in each state, from the palette alone: the fill the pointer, the
    /// press and the page's rest leave, and the ink and the border on it.</summary>
    private sealed record Expected(ColorToken? Fill, ColorToken Ink, ColorToken? Border);

    private static Expected Of(IAppTheme theme, Variant variant, ButtonLook look)
    {
        var colors = theme.Colors(variant);
        var filled = variant is not (Variant.Outline or Variant.Ghost or Variant.Link);
        var quiet = variant is Variant.Outline or Variant.Ghost;
        ColorToken? fill = look switch
        {
            ButtonLook.Hovered => filled ? colors.Hover : quiet ? theme.SurfaceSubtle : null,
            ButtonLook.Pressed => filled ? colors.Pressed : quiet ? theme.SurfaceSubtle : null,
            _ => filled ? colors.Base : null,
        };
        var ink = colors.OnBase;
        ColorToken? border = variant == Variant.Outline ? theme.BorderStrong : null;
        if (look != ButtonLook.Disabled) return new Expected(fill, ink, border);
        var dim = theme.DisabledOpacity;
        return new Expected(fill?.WithOpacity(dim), ink.WithOpacity(dim), border?.WithOpacity(dim));
    }

    [Theory]
    [MemberData(nameof(Cells))]
    public void TheWebDrawsEveryKind_AsItAlwaysHas(int themeIndex, ButtonLook look)
    {
        var theme = Themes[themeIndex];
        var sheet = SheetOf(themeIndex, look);
        GoldenImage.MatchText(sheet.Web(), $"button-looks-{Name(themeIndex)}-{look.ToString().ToLowerInvariant()}-web");

        var failures = new List<string>();
        foreach (var (variant, index) in Enum.GetValues<Variant>().Select((variant, index) => (variant, index)))
        {
            var expected = Of(theme, variant, look);
            var css = sheet.WebCss(index);
            if (expected.Fill is { } fill && !css.Contains(Standard(fill), StringComparison.Ordinal))
                failures.Add($"{variant}: the fill is not {Standard(fill)}");
            if (!css.Contains(Standard(expected.Ink), StringComparison.Ordinal))
                failures.Add($"{variant}: the ink is not {Standard(expected.Ink)}");
            if (expected.Border is { } border && !css.Contains(Standard(border), StringComparison.Ordinal))
                failures.Add($"{variant}: the outline is not {Standard(border)}");
            if (expected.Border is null && css.Contains("border-color", StringComparison.Ordinal))
                failures.Add($"{variant}: it has an outline, which this kind has none of");
        }
        failures.Should().BeEmpty($"{Name(themeIndex)} · {look}: the web draws each kind from the palette's members");
    }

    [Theory]
    [MemberData(nameof(Cells))]
    public void PhotonDrawsEveryKind_AsItAlwaysHas(int themeIndex, ButtonLook look)
    {
        var theme = Themes[themeIndex];
        var sheet = SheetOf(themeIndex, look).Photon();
        GoldenImage.Match(sheet.Width, sheet.Height, sheet.Pixels, $"button-looks-{Name(themeIndex)}-{look.ToString().ToLowerInvariant()}");

        var failures = new List<string>();
        foreach (var (variant, index) in Enum.GetValues<Variant>().Select((variant, index) => (variant, index)))
        {
            var expected = Of(theme, variant, look);
            var wanted = expected.Fill is { } fill
                ? Composite(fill.Resolve(ThemeMode.Light, ContrastLevel.Standard), sheet.Page)
                : sheet.Page;
            var drawn = sheet.Inside(index);
            if (Math.Abs(drawn.R - wanted.R) > 2 || Math.Abs(drawn.G - wanted.G) > 2 || Math.Abs(drawn.B - wanted.B) > 2)
                failures.Add($"{variant}: the container is {drawn}, the palette's member makes it {wanted}");
        }
        failures.Should().BeEmpty($"{Name(themeIndex)} · {look}: Photon paints each kind's container from the palette's members");
    }

    /// <summary>A token's pair as the web writes it at the standard contrast, which is where a page is drawn.</summary>
    private static string Standard(ColorToken token) => TokenCss.ValueAt(token, ContrastLevel.Standard);

    /// <summary>Source-over of straight alpha, written out for the oracle: the layer's share of each channel and the page's
    /// share of the rest.</summary>
    private static Color Composite(Color layer, Color page)
    {
        var alpha = layer.A / 255.0;
        byte Channel(byte over, byte under) => (byte)Math.Round(over * alpha + under * (1 - alpha));
        return Color.FromRgb(Channel(layer.R, page.R), Channel(layer.G, page.G), Channel(layer.B, page.B));
    }
}
