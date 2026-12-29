using System.Text;
using System.Text.Json;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// ONE FIXTURE FOR BOTH SIDES OF A PART LOOK (#2568, task 3.5): a theme the server writes, with a slot that states a role, a
/// role at an opacity laid over another and a literal, and what C# resolves each of its looks to, for the browser's twin to
/// read the same theme (<c>theme-bridge.spec.ts</c>) and answer the same colours. The C# is the oracle: its numbers are
/// pinned here, byte for byte, and the browser's spec compares its own against them.
/// <para>
/// Regenerate after an intentional change: <c>EQ_UPDATE_PART_STYLE_FIXTURE=1 dotnet test tests/eQuantic.UI.Web.Tests</c>.
/// </para>
/// </summary>
public class PartStyleFixtureTests
{
    private static readonly ColorToken Brand = new(Color.FromRgb(0x12, 0xAB, 0x34), Color.FromRgb(0x56, 0xCD, 0x78));

    /// <summary>The theme of the fixture: Photon's, with a primary kind that names a role, a literal and a state layer.</summary>
    private static IAppTheme Theme() => PhotonTheme.Instance.With(button: new ButtonTheme
    {
        Container = new VariantStyles
        {
            Primary = new PartStyle
            {
                Background = ColorRole.Base,
                Foreground = Brand,
                Border = new ThemeBorder(1, ColorRole.BorderStrong.WithOpacity(0.5f)),
                Hover = new PartDiff { Background = ColorRole.OnBase.WithOpacity(0.08f).Over(ColorRole.Base) },
                // A third is not four decimals: the opacity crosses as the single it is.
                Pressed = new PartDiff { Background = ColorRole.Pressed.WithOpacity(1f / 3f) },
                Disabled = new PartDiff
                {
                    Background = ColorRole.TextPrimary.WithOpacity(0.1f),
                    Foreground = ThemeColor.Of(ColorRole.OnBase, Variant.Info).WithOpacity(0.38f),
                },
            },
        },
    });

    private static string FixturePath()
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !Directory.Exists(Path.Combine(here.FullName, "src", "eQuantic.UI.Runtime"))) here = here.Parent;
        return Path.Combine(here!.FullName, "src", "eQuantic.UI.Runtime", "src", "shared", "part-style.fixture.json");
    }

    /// <summary>The colour of a look's fill, which the fixture's looks paint as one.</summary>
    private static ColorToken? Solid(Brush? fill) => fill is null ? null : ((SolidBrush)fill).Color;

    private static string Legs(ColorToken? token)
    {
        if (token is not { } t) return "null";
        static string Leg(Color c) => $"[{c.R},{c.G},{c.B},{c.A}]";
        return $"[{Leg(t.Light)},{Leg(t.Dark)},{Leg(t.MoreLight)},{Leg(t.MoreDark)},{Leg(t.MediumLight)},{Leg(t.MediumDark)}]";
    }

    [Fact]
    public void TheBrowsersPartLook_ResolvesWhatCSharpResolves()
    {
        var theme = Theme();
        var look = theme.Button!.Container!;
        var text = new StringBuilder("{\n  \"theme\": ").Append(ThemeBridge.SerializeJson(theme)).Append(",\n  \"cases\": [\n");
        var cases = new List<string>();
        foreach (var variant in new[] { Variant.Primary, Variant.Destructive })
            foreach (var disabled in new[] { false, true })
            {
                var box = look.Of(variant).ApplyTo(default, theme, variant, disabled);
                var name = char.ToLowerInvariant(variant.ToString()[0]) + variant.ToString()[1..];
                cases.Add($"    {{\"variant\":\"{name}\",\"disabled\":{(disabled ? "true" : "false")},"
                    + $"\"background\":{Legs(Solid(box.Background))},\"foreground\":{Legs(box.Foreground)},\"borderColor\":{Legs(box.Border.IsNone ? (ColorToken?)null : box.Border.Start.Color)},"
                    + $"\"hoverBackground\":{Legs(Solid(box.Hover?.Background))},\"pressedBackground\":{Legs(Solid(box.Pressed?.Background))}}}");
            }
        text.Append(string.Join(",\n", cases)).Append("\n  ]\n}\n");
        var json = text.ToString();
        using (JsonDocument.Parse(json)) { }

        var path = FixturePath();
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_PART_STYLE_FIXTURE") == "1")
        {
            File.WriteAllText(path, json);
            return;
        }
        File.Exists(path).Should().BeTrue("the fixture is written once with EQ_UPDATE_PART_STYLE_FIXTURE=1 and committed");
        File.ReadAllText(path).Should().Be(json,
            "the fixture is what C# resolves; a change that is right is written with EQ_UPDATE_PART_STYLE_FIXTURE=1 and its diff read");

        // The cases say something: the primary kind's states differ from its rest, and a variant is read for the variant.
        cases.Distinct().Should().HaveCount(4);
        look.Of(Variant.Primary).ApplyTo(default, theme, Variant.Destructive).Background
            .Should().Be(Brush.Solid(theme.Colors(Variant.Destructive).Base), "a role of a variant is read for the variant the part is drawn in");
    }
}
