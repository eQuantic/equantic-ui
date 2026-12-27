using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// WHAT A FIELD SAYS DOES NOT MOVE WITH WHAT IT LOOKS LIKE (#815). Every control of the family announces a role, a name,
/// a value, its states and a description, in a reading order; each is pinned here for both targets, as they were before
/// the family was drawn by one <c>Field</c>. The web's is read through <see cref="ComponentTester"/> and Photon's through
/// <see cref="PhotonHost.Semantics"/>. <c>EQ_UPDATE_FIELD_SAYS=1</c> writes the pins again: read the diff, since a line
/// that moves is a field that says something else.
/// </summary>
public class TheFieldsSayWhatTheySaidTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static FormController Form()
    {
        var form = new FormController();
        form.Add("email", rules: [Rules.Required()]);
        return form;
    }

    private static readonly DateOnly Day = new(2026, 3, 14);

    private static VisualNode Clear() =>
        new Pressable(new Icon(Icons.Close), () => { }, label: "Clear");

    /// <summary>Each control of the family, in the forms that change what it says.</summary>
    private static readonly (string Name, Func<VisualNode> Build)[] Scenarios =
    [
        ("text plain", () => new TextInput("", _ => { })),
        ("text titled with a helper", () => new TextInput("", _ => { }, title: "Email", helper: "We never share it")),
        ("text titled with an error", () => new TextInput("ana", _ => { }, title: "Email", helper: "We never share it", error: "Enter an address")),
        ("text disabled with a placeholder", () => new TextInput("", _ => { }, title: "Email", placeholder: "name@example.com", disabled: true)),
        ("text holding a value", () => new TextInput("ana@equantic.tech", _ => { }, title: "Email", placeholder: "name@example.com")),
        ("text named, hidden title, affixes", () => new TextInput("12", _ => { }, title: "Price", semanticLabel: "Price", prefix: "R$", suffix: "each") { TitleHidden = true }),
        ("text titled with affixes", () => new TextInput("12", _ => { }, title: "Price", prefix: "R$", suffix: "each")),
        ("text with glyph and a trailing button", () => new TextInput("ana", _ => { }, title: "Email", helper: "Work address", leading: new Icon(Icons.Search), trailing: Clear())),
        ("text obscured", () => new TextInput("secret", _ => { }, title: "Password", obscure: true)),
        ("search empty", () => new SearchField("", _ => { })),
        ("search with a query", () => new SearchField("ana", _ => { }, placeholder: "Find people")),
        ("select titled with a choice", () => new Select(["Brazil", "Portugal"], 1, _ => { }, title: "Country")),
        ("select named, no choice", () => new Select(["Brazil", "Portugal"], -1, _ => { }, semanticLabel: "Country")),
        ("select disabled", () => new Select(["Brazil"], 0, _ => { }, title: "Country", disabled: true)),
        ("time titled with a choice", () => new TimePicker(new TimeOnly(9, 30), _ => { }, title: "Starts")),
        ("time untitled", () => new TimePicker(null, _ => { })),
        ("time disabled", () => new TimePicker(null, _ => { }, title: "Starts", disabled: true)),
        ("number", () => new NumberInput(3, _ => { }, "Lead time", unit: "days", helper: "Whole days")),
        ("money", () => new MoneyInput(1250, _ => { }, "Price", new Currency("EUR", "€", 2))),
        ("form", () => new FormInput(Form(), "email", "Email", placeholder: "name@example.com", helper: "We never share it")),
        ("date", () => new DatePicker(Day, _ => { }, title: "Arrival")),
        ("date and time", () => new DateTimePicker(Day.ToDateTime(new TimeOnly(9, 30)), _ => { }, dateTitle: "Date", timeTitle: "Time")),
    ];

    private static string Web(VisualNode tree)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(tree);
        return string.Join("\n", tester.Semantics.Select(stop => $"  {stop}"));
    }

    private static string Photon(VisualNode tree)
    {
        var host = new PhotonHost(tree, Theme, TestSettings.Light, 800, 600);
        host.RenderFrame(new DisplayListBuilder());
        return string.Join("\n", host.Semantics().Select(stop =>
        {
            var states = new List<string>();
            if (stop.Value is { } value) states.Add($"value \"{value}\"");
            if (stop.Placeholder is { } placeholder) states.Add($"placeholder \"{placeholder}\"");
            if (stop.Disabled) states.Add("disabled");
            if (stop.ReadOnly) states.Add("read-only");
            if (stop.Invalid) states.Add("invalid");
            if (stop.Obscured) states.Add("obscured");
            if (stop.Expanded is { } expanded) states.Add(expanded ? "expanded" : "collapsed");
            if (stop.Live is { } live) states.Add($"live {live}");
            var text = $"  {stop.Role} \"{stop.Label}\"";
            if (states.Count > 0) text += $" ({string.Join(", ", states)})";
            return stop.Description is { } description ? $"{text}, \"{description}\"" : text;
        }));
    }

    private static string Said(Func<VisualNode, string> target) =>
        string.Concat(Scenarios.Select(scenario => $"{scenario.Name}\n{target(scenario.Build())}\n"));

    private static string PathOf(string name, [System.Runtime.CompilerServices.CallerFilePath] string source = "") =>
        Path.Combine(Path.GetDirectoryName(source)!, "Fields", name);

    private static void Holds(string file, string said)
    {
        var path = PathOf(file);
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_FIELD_SAYS") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, said);
            return;
        }
        File.Exists(path).Should().BeTrue($"write {file} once with EQ_UPDATE_FIELD_SAYS=1");
        // Line by line, so a failure names the field and the stop that moved rather than two long strings.
        said.Split('\n').Should().Equal(File.ReadAllText(path).ReplaceLineEndings("\n").Split('\n'));
    }

    [Fact]
    public void EveryFieldSaysOnTheWebWhatItSaid() => Holds("says.web.txt", Said(Web));

    [Fact]
    public void EveryFieldSaysOnPhotonWhatItSaid() => Holds("says.photon.txt", Said(Photon));
}
