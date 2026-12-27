using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a checkbox, a radio group, a switch and a slider SAY on Photon: their roles, names, values and states, pinned
/// before their looks moved to the theme (#2998) and the same under both themes. The web's half is
/// <c>SelectionControlsSayTheSameTests</c>.
/// </summary>
public class SelectionControlsSemanticsTests
{
    private static string Said(VisualNode node, IAppTheme theme)
    {
        var column = new Column(gap: 8) { Width = SizeValue.Fill };
        column.Add(node);
        var host = new PhotonHost(column, theme, TestSettings.Light, 400, 300);
        host.RenderFrame(new DisplayListBuilder());
        return string.Join(" | ", host.Semantics().Select(s =>
            $"{s.Role} '{s.Label}' value={s.Value} disabled={s.Disabled} checked={s.Checked} selected={s.Selected}"
            + (s.Range is { } r ? FormattableString.Invariant($" range={r.Now}/{r.Min}/{r.Max}") : "")));
    }

    public static TheoryData<string, string> Cases() => new()
    {
        { "checkbox-off", "Checkbox 'Terms' value= disabled=False checked=Off selected=" },
        { "checkbox-on", "Checkbox 'Terms' value= disabled=False checked=On selected=" },
        { "checkbox-mixed", "Checkbox 'Terms' value= disabled=False checked=Mixed selected=" },
        { "checkbox-disabled", "Checkbox 'Terms' value= disabled=True checked=On selected=" },
        { "checkbox-error", "Checkbox 'Terms' value= disabled=False checked=Off selected=" },
        { "radio", "StaticText 'Payment' value= disabled=False checked= selected= | RadioGroup 'Payment' value= disabled=False checked= selected= | Radio 'Card' value= disabled=False checked=On selected= | Radio 'Cash' value= disabled=False checked=Off selected=" },
        { "radio-disabled", "StaticText 'Payment' value= disabled=False checked= selected= | Radio 'Card' value= disabled=True checked=Off selected= | Radio 'Cash' value= disabled=True checked=On selected=" },
        { "switch-off", "Switch 'Dark' value= disabled=False checked=Off selected=" },
        { "switch-on", "Switch 'Dark' value= disabled=False checked=On selected=" },
        { "switch-disabled", "Switch 'Dark' value= disabled=True checked=On selected=" },
        { "slider", "Slider 'Volume' value=40% disabled=False checked= selected= range=0.4/0/1" },
        { "slider-disabled", "" },
    };

    internal static VisualNode Build(string name) => name switch
    {
        "checkbox-off" => new Checkbox(false, () => { }, "Terms"),
        "checkbox-on" => new Checkbox(true, () => { }, "Terms"),
        "checkbox-mixed" => new Checkbox(false, () => { }, "Terms") { Indeterminate = true },
        "checkbox-disabled" => new Checkbox(true, () => { }, "Terms") { Disabled = true },
        "checkbox-error" => new Checkbox(false, () => { }) { Label = "Terms", Error = true },
        "radio" => new RadioGroup(["Card", "Cash"], 0, _ => { }, "Payment"),
        "radio-disabled" => new RadioGroup(["Card", "Cash"], 1, _ => { }, "Payment") { Disabled = true },
        "switch-off" => new Switch(false, () => { }) { Label = "Dark" },
        "switch-on" => new Switch(true, () => { }) { Label = "Dark" },
        "switch-disabled" => new Switch(true, () => { }) { Label = "Dark", Disabled = true },
        "slider" => new Slider(0.4f, _ => { }) { Label = "Volume", ValueText = "40%" },
        "slider-disabled" => new Slider(0.4f, _ => { }) { Label = "Volume", Disabled = true },
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void AControlSaysWhatItSaid(string name, string expected)
    {
        foreach (var theme in new IAppTheme[] { PhotonTheme.Instance, eQuantic.UI.Material.MaterialTheme.Instance })
        {
            var said = Said(Build(name), theme);
            said.Should().Be(expected, "{0} said: {1}", name, said);
        }
    }
}
