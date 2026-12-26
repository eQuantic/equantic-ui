using eQuantic.UI.Components;
using eQuantic.UI.Material;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What a checkbox, a radio group, a switch and a slider SAY on the web: the role, the name, the value, the state and the
/// tab stop of each element that has a role, pinned before their looks moved to the theme (#2998) and the same under both
/// themes. Photon's half is <c>SelectionControlsSemanticsTests</c>.
/// </summary>
public class SelectionControlsSayTheSameTests
{
    private static readonly string[] Said =
    [
        "role", "aria-label", "aria-checked", "aria-disabled", "disabled", "aria-valuenow", "aria-valuemin",
        "aria-valuemax", "aria-valuetext", "tabindex",
    ];

    private static string Dump(VisualNode node, IAppTheme theme)
    {
        var found = new List<string>();
        void Walk(HtmlNode at)
        {
            if (at.Attributes.ContainsKey("role") || at.Tag == "button")
                found.Add(at.Tag + " " + string.Join(" ", Said.Where(at.Attributes.ContainsKey)
                    .Select(name => $"{name}={at.Attributes[name]}")));
            foreach (var child in at.Children) Walk(child);
        }
        Walk(WebRealizer.Lower(node, theme).Render());
        return string.Join(" | ", found);
    }

    public static TheoryData<string, string> Cases() => new()
    {
        { "checkbox-off",
            "button role=checkbox aria-checked=false" },
        { "checkbox-on",
            "button role=checkbox aria-checked=true" },
        { "checkbox-mixed",
            "button role=checkbox aria-checked=mixed" },
        { "checkbox-disabled",
            "button role=checkbox aria-checked=true disabled=" },
        { "checkbox-error",
            "button role=checkbox aria-label=Terms aria-checked=false" },
        { "radio",
            "div role=radiogroup tabindex=0 | button role=radio aria-label=Card aria-checked=true tabindex=-1 | button role=radio aria-label=Cash aria-checked=false tabindex=-1" },
        { "radio-disabled",
            "button role=radio aria-label=Card aria-checked=false disabled= tabindex=-1 | button role=radio aria-label=Cash aria-checked=true disabled= tabindex=-1" },
        { "switch-off",
            "button role=switch aria-label=Dark aria-checked=false" },
        { "switch-on",
            "button role=switch aria-label=Dark aria-checked=true" },
        { "switch-disabled",
            "button role=switch aria-label=Dark aria-checked=true disabled=" },
        { "slider",
            "div role=slider aria-label=Volume aria-valuenow=0.4 aria-valuemin=0 aria-valuemax=1 aria-valuetext=40% tabindex=0 | button aria-label=Decrease | button aria-label=Increase" },
        { "slider-disabled", "" },
    };

    private static VisualNode Build(string name) => name switch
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
        foreach (var theme in new IAppTheme[] { PhotonTheme.Instance, MaterialTheme.Instance })
        {
            var said = Dump(Build(name), theme);
            said.Should().Be(expected, "{0} said: {1}", name, said);
        }
    }
}
