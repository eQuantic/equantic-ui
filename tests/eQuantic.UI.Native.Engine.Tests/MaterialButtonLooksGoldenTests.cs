using System.Globalization;
using System.Text.RegularExpressions;
using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// MATERIAL 3'S FIVE BUTTONS, DRAWN IN EVERY STATE ON BOTH TARGETS (#2568, task 6.5): filled, filled tonal, outlined, text and
/// elevated, each at rest, hovered, focused, pressed and disabled, the web's markup and rules as a text golden and Photon's
/// reference backend as a PNG, and beside each an assertion of the token file's value (Compose Material 3 at 41.1.19): the
/// fill as it is composited (the label's colour at 0.08 over the container for a hover, at 0.1 for a focus and a press,
/// <c>OnSurface</c> at 0.1 for a disabled container), the label's colour, and the elevation's shadow. A golden alone proves
/// nothing of a state (<c>docs/PROVING.md</c>, 8).
/// </summary>
public class MaterialButtonLooksGoldenTests
{
    private static readonly IAppTheme M = MaterialTheme.Instance;

    private static readonly (string Name, Func<bool, VisualNode> Make)[] Kinds =
    [
        ("Filled", disabled => new Button("Filled", Variant.Primary) { Disabled = disabled }),
        ("Tonal", disabled => new Button("Tonal", Variant.Secondary) { Disabled = disabled }),
        ("Outlined", disabled => new Button("Outlined", Variant.Outline) { Disabled = disabled }),
        ("Text", disabled => new Button("Text", Variant.Ghost) { Disabled = disabled }),
        // The elevated button is no variant: it is a style, and draws the same whatever variant the button names.
        ("Elevated", disabled => new Button("Elevated", Variant.Link, style: MaterialButtons.Elevated) { Disabled = disabled }),
    ];

    public static TheoryData<ButtonLook> Looks() => new(Enum.GetValues<ButtonLook>());

    /// <summary>What the token files say each kind is in each state: the container, the label's colour, the elevation level.</summary>
    private sealed record Token(ColorToken? Container, float ContainerOpacity, ColorToken Label, float LabelOpacity, ColorToken? Layer,
        float LayerOpacity, int Elevation);

    private static Token Of(string kind, ButtonLook look)
    {
        var primary = M.Colors(Variant.Primary);
        var secondary = M.Colors(Variant.Secondary);
        // The container and the ink at rest, per kind (Filled/Tonal/ElevatedButtonTokens, Outlined/TextButtonTokens).
        var (container, ink, rest, hover, press) = kind switch
        {
            "Filled" => ((ColorToken?)primary.Base, primary.OnBase, 0, 1, 0),
            "Tonal" => (secondary.Subtle, secondary.OnSubtle, 0, 1, 0),
            "Outlined" => ((ColorToken?)null, M.TextSecondary, 0, 0, 0),
            "Text" => (null, primary.Base, 0, 0, 0),
            _ => (M.Surface, primary.Base, 1, 2, 1),
        };
        var focus = kind == "Elevated" ? 1 : 0;
        return look switch
        {
            ButtonLook.Rest => new Token(container, 1, ink, 1, null, 0, rest),
            ButtonLook.Hovered => new Token(container, 1, ink, 1, ink, 0.08f, hover),
            ButtonLook.Focused => new Token(container, 1, ink, 1, ink, 0.1f, focus),
            ButtonLook.Pressed => new Token(container, 1, ink, 1, ink, 0.1f, press),
            // Disabled: the container is OnSurface at 0.1 where there is one, and the label OnSurfaceVariant at 0.38.
            _ => new Token(container is null ? null : M.TextPrimary, container is null ? 1 : 0.1f, M.TextSecondary, 0.38f, null, 0, 0),
        };
    }

    private static ButtonSheet Sheet(ButtonLook look) => new(M, Kinds, look);

    /// <summary>The colour a token composites to over the page, in the light mode, by the arithmetic written out here: the
    /// layer's share of each channel and the page's share of the rest.</summary>
    private static Color Composite(Color layer, Color page)
    {
        var alpha = layer.A / 255.0;
        byte Channel(byte over, byte under) => (byte)Math.Round(over * alpha + under * (1 - alpha));
        return Color.FromRgb(Channel(layer.R, page.R), Channel(layer.G, page.G), Channel(layer.B, page.B));
    }

    private static Color Light(ColorToken token, float opacity = 1) => token.WithOpacity(opacity).Resolve(ThemeMode.Light, ContrastLevel.Standard);

    private static Color Dark(ColorToken token, float opacity = 1) => token.WithOpacity(opacity).Resolve(ThemeMode.Dark, ContrastLevel.Standard);

    /// <summary>What Photon paints in the container: the container (at its opacity) with the state layer over it, over the page.</summary>
    private static Color Painted(Token token, Color page, Func<ColorToken, float, Color> resolve)
    {
        var below = token.Container is { } container ? Composite(resolve(container, token.ContainerOpacity), page) : page;
        return token.Layer is { } layer ? Composite(resolve(layer, token.LayerOpacity), below) : below;
    }

    [Theory]
    [MemberData(nameof(Looks))]
    public void PhotonDrawsEveryKind_FromTheTokenFilesValues(ButtonLook look)
    {
        var sheet = Sheet(look).Photon();
        GoldenImage.Match(sheet.Width, sheet.Height, sheet.Pixels, $"material-button-looks-{look.ToString().ToLowerInvariant()}");

        var failures = new List<string>();
        for (var i = 0; i < Kinds.Length; i++)
        {
            var wanted = Painted(Of(Kinds[i].Name, look), sheet.Page, Light);
            var drawn = sheet.Inside(i);
            if (Math.Abs(drawn.R - wanted.R) > 2 || Math.Abs(drawn.G - wanted.G) > 2 || Math.Abs(drawn.B - wanted.B) > 2)
                failures.Add($"{Kinds[i].Name}: the container is {drawn}, the token files make it {wanted}");
        }
        failures.Should().BeEmpty($"{look}: Photon paints each kind's container as Material states it");

        // The shape (#2569), read on the filled button: Material's pill, held to half of its 40, and PressedContainerShape,
        // CornerSmall (8), while pressed. Three pixels in from the corner is outside a radius of 20 and inside one of 8.
        if (look != ButtonLook.Disabled)
        {
            var filled = sheet.Buttons[0];
            Near(sheet.At((int)filled.X + 3, (int)filled.Y + 3), sheet.Inside(0)).Should()
                .Be(look == ButtonLook.Pressed, $"{look}: the corner is square enough to hold that point only while pressed");
        }
    }

    private static readonly Regex Fills = new(@"background-color:[^;}]*?light-dark\(#(?<l>[0-9a-f]{6})(?<la>[0-9a-f]{2})?, #(?<d>[0-9a-f]{6})(?<da>[0-9a-f]{2})?\)", RegexOptions.CultureInvariant);

    private static Color Hex(string rgb, string alpha) => Color.FromRgba(
        byte.Parse(rgb[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture),
        byte.Parse(rgb[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture),
        byte.Parse(rgb[4..], NumberStyles.HexNumber, CultureInfo.InvariantCulture),
        alpha.Length == 0 ? (byte)255 : byte.Parse(alpha, NumberStyles.HexNumber, CultureInfo.InvariantCulture));

    private static bool Near(Color a, Color b) =>
        Math.Abs(a.R - b.R) <= 1 && Math.Abs(a.G - b.G) <= 1 && Math.Abs(a.B - b.B) <= 1 && Math.Abs(a.A - b.A) <= 1;

    [Theory]
    [MemberData(nameof(Looks))]
    public void TheWebDrawsEveryKind_FromTheTokenFilesValues(ButtonLook look)
    {
        var sheet = Sheet(look);
        GoldenImage.MatchText(sheet.Web(), $"material-button-looks-{look.ToString().ToLowerInvariant()}-web");

        var failures = new List<string>();
        for (var i = 0; i < Kinds.Length; i++)
        {
            var token = Of(Kinds[i].Name, look);
            var css = sheet.WebCss(i);

            // The container, as the web writes the one fill it paints: the token's colour, or its state layer composited over
            // it, in both modes (the web writes the two legs), a channel's rounding apart at most.
            if (token.Container is { } || token.Layer is { })
            {
                var wantedLight = token.Container is { } c
                    ? Light(c, token.ContainerOpacity) : Color.Transparent;
                var wantedDark = token.Container is { } d ? Dark(d, token.ContainerOpacity) : Color.Transparent;
                if (token.Layer is { } layer)
                {
                    wantedLight = Light(layer, token.LayerOpacity).Over(wantedLight);
                    wantedDark = Dark(layer, token.LayerOpacity).Over(wantedDark);
                }
                var found = Fills.Matches(css).Select(m => (Light: Hex(m.Groups["l"].Value, m.Groups["la"].Value), Dark: Hex(m.Groups["d"].Value, m.Groups["da"].Value)));
                if (!found.Any(fill => Near(fill.Light, wantedLight) && Near(fill.Dark, wantedDark)))
                    failures.Add($"{Kinds[i].Name}: no fill of {wantedLight} / {wantedDark} in the rules");
            }

            // The label's colour.
            var ink = TokenCss.ValueAt(token.Label.WithOpacity(token.LabelOpacity), ContrastLevel.Standard);
            if (!css.Contains(ink, StringComparison.Ordinal)) failures.Add($"{Kinds[i].Name}: the label is not {ink}");

            // The elevation's shadow: the theme's level is among the rules. A state's rules are written beside the rest, so the
            // other levels may be too; the exact level of each state is held on the box itself (MaterialButtonsTests) and on
            // Photon's pixels above, and level 0 has no shadow of its own to find.
            if (token.Elevation > 0)
            {
                foreach (var shadow in M.Elevation(token.Elevation).Select(TokenCss.Shadow))
                    if (!css.Contains(shadow, StringComparison.Ordinal)) failures.Add($"{Kinds[i].Name}: no shadow of level {token.Elevation} ({shadow})");
            }
        }
        failures.Should().BeEmpty($"{look}: the web draws each kind as Material states it");

        // The shape (#2569): the pill held to half the button's 40, and CornerSmall in the pressed look. A disabled
        // button has no pressed look, and keeps the pill as it is written.
        var filled = sheet.WebCss(0);
        if (look == ButtonLook.Disabled)
            filled.Should().Contain("{border-radius:999px}").And.NotContain("{border-radius:8px}");
        else
            filled.Should().Contain("{border-radius:8px}");
        if (look is not (ButtonLook.Pressed or ButtonLook.Disabled)) filled.Should().Contain("{border-radius:20px}");
    }

    /// <summary>The outlined button's 1dp outline is <c>OutlineVariant</c> in every state, disabled included.</summary>
    [Theory]
    [MemberData(nameof(Looks))]
    public void TheOutlinedButton_KeepsItsOutline_InEveryState(ButtonLook look)
    {
        var css = Sheet(look).WebCss(2);
        // An outline, not a border: Compose draws it over the container and it takes no room (#712).
        css.Should().Contain("outline:1px solid", "ButtonSmallTokens.OutlinedOutlineWidth is 1dp");
        css.Should().Contain(TokenCss.ValueAt(M.Border, ContrastLevel.Standard), "its colour is OutlineVariant");
    }
}
