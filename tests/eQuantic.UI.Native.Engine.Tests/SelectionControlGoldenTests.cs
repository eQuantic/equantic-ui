using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// THE SELECTION CONTROLS, DRAWN ON BOTH TARGETS (#2998): a checkbox in each of its conditions, a radio group, a switch off
/// and on and a slider, at rest, under a pointer and disabled, under Photon and Material 3, light and dark: the web's
/// markup and rules as a text golden and Photon's reference backend as a PNG, with an assertion beside each of what the
/// checked box, the switch that is on and the state layer are filled with (<c>docs/PROVING.md</c>, 8).
/// </summary>
public class SelectionControlGoldenTests
{
    private static readonly (string Name, Func<bool, VisualNode> Make)[] Controls =
    [
        ("Unchecked", disabled => new Checkbox(false, () => { }) { Label = "Unchecked", Disabled = disabled }),
        ("Checked", disabled => new Checkbox(true, () => { }) { Label = "Checked", Disabled = disabled }),
        ("Mixed", disabled => new Checkbox(false, () => { }) { Label = "Mixed", Indeterminate = true, Disabled = disabled }),
        ("Unchecked in error", disabled => new Checkbox(false, () => { }) { Label = "Unchecked in error", Error = true, Disabled = disabled }),
        ("Checked in error", disabled => new Checkbox(true, () => { }) { Label = "Checked in error", Error = true, Disabled = disabled }),
        ("Card", disabled => new RadioGroup(["Card", "Cash"], 0, _ => { }) { Disabled = disabled }),
        ("Off", disabled => new Switch(false, () => { }) { Label = "Off", Disabled = disabled }),
        ("On", disabled => new Switch(true, () => { }) { Label = "On", Disabled = disabled }),
        ("Volume", disabled => new Slider(0.4f, _ => { }) { Label = "Volume", Disabled = disabled }),
    ];

    private const int Box = 1;
    private const int Off = 6;
    private const int On = 7;

    public static TheoryData<bool, ThemeMode, ButtonLook> Sheets()
    {
        var data = new TheoryData<bool, ThemeMode, ButtonLook>();
        foreach (var material in new[] { false, true })
            foreach (var mode in new[] { ThemeMode.Light, ThemeMode.Dark })
                foreach (var look in new[] { ButtonLook.Rest, ButtonLook.Hovered, ButtonLook.Disabled })
                    data.Add(material, mode, look);
        return data;
    }

    [Theory]
    [MemberData(nameof(Sheets))]
    public void SelectionControls_AreDrawnFromTheTheme(bool material, ThemeMode mode, ButtonLook look)
    {
        var theme = material ? MaterialTheme.Instance : (IAppTheme)PhotonTheme.Instance;
        var sheet = new ButtonSheet(theme, Controls, look, width: 200, height: 520, gap: 20, mode: mode,
            // The last is the slider, which a reader hears nothing of while disabled.
            anchored: Controls.Length - 1);
        var name = $"selection-controls-{(material ? "material" : "photon")}-{mode.ToString().ToLowerInvariant()}-{look.ToString().ToLowerInvariant()}";
        var drawn = sheet.Photon();
        GoldenImage.Match(drawn.Width, drawn.Height, drawn.Pixels, name);
        if (mode == ThemeMode.Light) GoldenImage.MatchText(sheet.Web(), name + "-web");

        Color Over(ColorToken token) => token.Resolve(mode, ContrastLevel.Standard).Over(drawn.Page);
        var primary = theme.Colors(Variant.Primary).Base;
        var box = drawn.Buttons[Box];
        var on = drawn.Buttons[On];

        // The checked box, in the corner its mark leaves (the reference backend draws an icon as a disc), and the track of the switch that is on, left of its handle.
        var disabled = look == ButtonLook.Disabled;
        var filled = disabled && material ? theme.TextPrimary.WithOpacity(0.38f) : primary;
        Near(drawn.At((int)box.X + 1, (int)box.Y + 2), Over(filled), "the checked box");
        var track = !disabled ? primary
            : material ? theme.TextPrimary.WithOpacity(0.12f)
            : primary.WithOpacity(theme.DisabledOpacity);
        Near(drawn.At((int)on.X + 8, (int)(on.Y + on.Height / 2)), Over(track), "the switch that is on");

        // Beside the box, where only a state layer paints.
        var beside = drawn.At((int)box.X - 6, (int)(box.Y + box.Height / 2));
        Near(beside, material && look == ButtonLook.Hovered ? Over(primary.WithOpacity(0.08f)) : drawn.Page, "beside the box");

        drawn.Buttons[Off].Height.Should().Be(on.Height);
    }

    private static void Near(Color drawn, Color expected, string what) =>
        (Math.Abs(drawn.R - expected.R) <= 2 && Math.Abs(drawn.G - expected.G) <= 2 && Math.Abs(drawn.B - expected.B) <= 2)
            .Should().BeTrue($"{what} is {drawn}, and the theme makes it {expected}");
}
