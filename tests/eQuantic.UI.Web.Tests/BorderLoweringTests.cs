using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What the web writes for a box's border and for the borders its states state (#712, the design's D3, D4 and D7):
/// CSS's own border by side where it keeps room, an outline where it takes none, and a state's border in the room the
/// resting one keeps. Each case is read here declaration by declaration, and its classes are written to a fixture the
/// TypeScript twin replays (<c>border-lowering.spec.ts</c>), a class being the name of one declaration, so the two write
/// the same bytes. Refresh with <c>EQ_UPDATE_BORDER_FIXTURE=1</c>.
/// </summary>
public class BorderLoweringTests
{
    private static readonly PhotonTheme Theme = PhotonTheme.Instance;

    private static ColorToken Edge => Theme.Border;
    private static ColorToken Strong => Theme.BorderStrong;
    private static ColorToken Ring => Theme.FocusRing;

    private static string E => Themed("border", Edge);
    private static string S => Themed("border-strong", Strong);

    /// <summary>A theme's colour as a declaration reads it: through its variable.</summary>
    private static string Themed(string name, ColorToken token) =>
        $"var(--eq-color-{name}, {TokenCss.ValueAt(token, ContrastLevel.Standard)})";

    /// <summary>The cases, each by the name the twin builds it under.</summary>
    private static readonly (string Name, BoxStyle Style)[] Cases =
    [
        ("sides-alike", new() { Border = new Border(1, Edge) }),
        ("one-colour-apart", new() { CornerRadius = new CornerRadii(4), Border = new Border(new(1, Edge), new(1, Edge), new(1, Edge), new(1, Strong)) }),
        ("start-apart-from-end", new() { Border = new Border(new(4, Strong), new(1, Edge), new(2, Edge), new(1, Edge)) }),
        ("one-side", new() { Border = Border.Only(BorderSides.Bottom, 1, Strong) }),
        ("dashed", new() { Border = new Border(1, Strong, BorderLine.Dashed) }),
        ("dotted-ends", new() { Border = new Border(new(2, Strong, BorderLine.Dotted), new(1, Edge), new(2, Strong, BorderLine.Dotted), new(1, Edge)) }),
        ("overlaid", new() { Padding = EdgeInsets.All(4), Border = new Border(2, Strong) { Overlay = true } }),
        ("centred", new() { Padding = EdgeInsets.All(4), Border = new Border(2, Strong) { Align = BorderAlign.Center } }),
        ("outside", new() { Padding = EdgeInsets.All(4), Border = new Border(2, Strong) { Align = BorderAlign.Outside } }),
        ("overlaid-centred", new() { Border = new Border(2, Strong) { Overlay = true, Align = BorderAlign.Center } }),
        ("overlaid-outside", new() { Border = new Border(2, Strong) { Overlay = true, Align = BorderAlign.Outside } }),
        ("state-takes-padding", new() { Padding = EdgeInsets.All(4), Border = new Border(1, Edge), Hover = new StyleDiff { Border = new Border(3, Strong) } }),
        ("state-no-room", new() { Hover = new StyleDiff { Border = new Border(2, Strong) } }),
        ("state-no-room-one-side", new() { Hover = new StyleDiff { Border = Border.Only(BorderSides.Bottom, 6, Strong) } }),
        ("state-past-the-padding", new() { Padding = EdgeInsets.All(1), Border = new Border(1, Edge), Hover = new StyleDiff { Border = new Border(4, Strong) } }),
        ("two-states", new() { Focus = new StyleDiff { Border = new Border(2, Ring) }, Pressed = new StyleDiff { Elevation = 2 } }),
        ("a-state-that-fits-beside-one-that-does-not", new() { Padding = EdgeInsets.All(2), Hover = new StyleDiff { Border = new Border(4, Strong) }, Pressed = new StyleDiff { Border = new Border(1, Strong) } }),
        ("outline-over-a-border", new() { Border = new Border(1, Edge), Hover = new StyleDiff { Border = new Border(2, Strong) { Overlay = true } } }),
        ("border-over-an-outline", new() { Padding = EdgeInsets.All(4), Border = new Border(1, Edge) { Overlay = true }, Hover = new StyleDiff { Border = new Border(2, Strong) } }),
        ("state-takes-it-away", new() { Border = new Border(1, Edge), Hover = new StyleDiff { Border = default(Border) } }),
        ("state-takes-an-outline-away", new() { Border = new Border(1, Edge) { Overlay = true }, Hover = new StyleDiff { Border = default(Border) } }),
        ("states-of-both-kinds", new()
        {
            Padding = EdgeInsets.All(4), Border = new Border(1, Edge),
            Populated = new StyleDiff { Border = new Border(2, Strong) { Overlay = true } },
            Focus = new StyleDiff { Border = new Border(2, Ring) },
            Pressed = new StyleDiff { Border = default(Border) },
        }),
        ("a-state-draws-the-only-border", new()
        {
            Padding = EdgeInsets.All(4),
            Populated = new StyleDiff { Border = new Border(2, Strong) },
            Hover = new StyleDiff { Border = new Border(2, Strong) { Align = BorderAlign.Outside } },
        }),
        ("centred-on-a-step", new() { Padding = EdgeInsets.All(Step(SpaceStep.S4)), Border = new Border(2, Strong) { Align = BorderAlign.Center } }),
        ("state-takes-a-step", new() { Padding = EdgeInsets.Symmetric(Step(SpaceStep.S4), 4), Border = new Border(1, Edge), Hover = new StyleDiff { Border = new Border(3, Strong) } }),
        ("state-past-a-step", PastAStep),
        ("outline-glides", new() { Border = new Border(1, Edge) { Overlay = true }, Transition = new TransitionSpec(StyleChannels.Colors, 200) }),
    ];

    /// <summary>A pinned header whose scrolled style states a border: a state of a node that is no box, over no resting
    /// style (#506).</summary>
    private const string PinnedHeader = "pinned-scrolled";

    /// <summary>A state's border a step of the scale is too narrow for on the 4dp grid, and wide enough for on a 6dp one.</summary>
    private static BoxStyle PastAStep => new()
    {
        Padding = EdgeInsets.All(Step(SpaceStep.S1)), Hover = new StyleDiff { Border = new Border(5, Strong) },
    };

    /// <summary>The same box in a section on a 6dp grid.</summary>
    private const string OnItsSectionsScale = "state-fits-a-step-of-its-section";

    private static Space Step(SpaceStep step) => new(step, 1);

    private static VisualNode Node(string name) => name == OnItsSectionsScale
        ? new Primitives.Theme(Theme.With(spacing: SpaceScale.OnGrid(6)), new Primitives.Box(PastAStep))
        : name == PinnedHeader
        ? new Pinned(new Primitives.Box(new BoxStyle { Height = 40 }),
            scrolledStyle: new StyleDiff { Border = Border.Only(BorderSides.Bottom, 1, Edge) })
        : new Primitives.Box(Cases.Single(c => c.Name == name).Style);

    private static IEnumerable<string> Names => Cases.Select(c => c.Name).Append(PinnedHeader).Append(OnItsSectionsScale);

    /// <summary>The node's element and, per family of state, every declaration its classes write.</summary>
    private static (string Classes, List<string> Written) Lowered(string name)
    {
        var sink = new StyleSink();
        var element = WebRealizer.Lower(Node(name), Theme, TypeScale.None, sink);
        var written = new List<string>();
        foreach (var cls in (element.ClassName ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
            foreach (Match rule in Regex.Matches(sink.Css, $@"([^{{}}]*\.{Regex.Escape(cls)}(?![\w-])[^{{}}]*)\{{([^{{}}]*)\}}"))
            {
                var selector = rule.Groups[1].Value;
                var family = selector.Contains("[data-eq-scrolled]") ? "scrolled "
                    : selector.Contains(".eq-populated") ? "populated " : selector.Contains(":active") ? "pressed " : selector.Contains(":focus") ? "focus "
                    : selector.Contains(":hover") ? "hover " : "";
                written.Add(family + rule.Groups[2].Value);
            }
        return (element.ClassName ?? "", written);
    }

    private static void Writes(string name, params string[] declarations) =>
        Lowered(name).Written.Should().Contain(declarations, name);

    private static void WritesNo(string name, string property) =>
        Lowered(name).Written.Should().NotContain(written => written.StartsWith(property + ":", StringComparison.Ordinal), name);

    [Fact]
    public void SidesAlike_AreOneShorthand() => Writes("sides-alike", $"border:1px solid {E}");

    [Fact]
    public void SidesThatDiffer_AreWrittenBySide()
    {
        // CSS's order, top, right, bottom and left: where the two inline sides are alike, none of it turns with the direction.
        Writes("one-colour-apart", "border-width:1px 1px 1px 1px", "border-style:solid", $"border-color:{E} {E} {S} {E}");
        Writes("start-apart-from-end", "border-block-width:1px", "border-inline-width:4px 2px", $"border-inline-color:{S} {E}");
        Writes("dotted-ends", "border-width:1px 2px 1px 2px", "border-style:solid dotted solid dotted");
        WritesNo("one-colour-apart", "border");
    }

    /// <summary>A side of no width takes no colour of its own, so a side alone is its width alone.</summary>
    [Fact]
    public void ASideAlone_IsItsWidth() => Writes("one-side", "border-width:0 0 1px 0", "border-style:solid", $"border-color:{S}");

    [Fact]
    public void ADashedBorder_SaysItsLine() => Writes("dashed", $"border:1px dashed {S}");

    [Fact]
    public void ABorderThatTakesNoRoom_IsAnOutline_AtItsOffset()
    {
        Writes("overlaid", $"outline:2px solid {S}", "outline-offset:-2px", "padding:4px 4px 4px 4px");
        Writes("centred", $"outline:2px solid {S}", "outline-offset:-1px", "padding:5px 5px 5px 5px");
        Writes("outside", $"outline:2px solid {S}", "outline-offset:0", "padding:4px 4px 4px 4px");
        WritesNo("overlaid", "border");
        // Where it sits is the alignment's to say, over the box or not, as Photon draws it.
        Writes("overlaid-centred", $"outline:2px solid {S}", "outline-offset:-1px");
        Writes("overlaid-outside", $"outline:2px solid {S}", "outline-offset:0");
    }

    [Fact]
    public void AStatesWiderBorder_TakesTheDifferenceFromThePadding() =>
        Writes("state-takes-padding", $"border:1px solid {E}", "padding:4px 4px 4px 4px",
            $"hover border:3px solid {S}", "hover padding:2px 2px 2px 2px");

    /// <summary>A step keeps its variable, whose dp only the cascade knows, and the border's room is a term beside it; a side
    /// that is a number of dp is summed.</summary>
    [Fact]
    public void ThePaddingOfABorder_KeepsTheStepItIsMadeOf()
    {
        var more = "calc(var(--eq-space-s4) + 1px)";
        Writes("centred-on-a-step", $"padding:{more} {more} {more} {more}");
        var less = "calc(var(--eq-space-s4) - 2px)";
        Writes("state-takes-a-step", "padding:4px var(--eq-space-s4) 4px var(--eq-space-s4)", $"hover padding:2px {less} 2px {less}");
    }

    /// <summary>Whether a state's side fits in a step is read on the scale of the section the box is drawn in.</summary>
    [Fact]
    public void AStep_HoldsTheBorderItsSectionsScaleHasRoomFor()
    {
        Writes("state-past-a-step", $"hover --eq-border-inset:inset 0 0 0 5px {S}");
        WritesNo("state-past-a-step", "hover padding");
        var rest = "calc(var(--eq-space-s1) - 5px)";
        Writes(OnItsSectionsScale, $"hover border:5px solid {S}", $"hover padding:{rest} {rest} {rest} {rest}");
        WritesNo(OnItsSectionsScale, "hover --eq-border-inset");
    }

    [Fact]
    public void WhatThePaddingCannotHold_IsDrawnInTheSlot_BlankAtRest()
    {
        var one = "inset 0 0 0 0 transparent";
        Writes("state-no-room", $"--eq-border-inset:{one}", $"hover --eq-border-inset:inset 0 0 0 2px {S}",
            "box-shadow:var(--eq-ring, 0 0 #0000, 0 0 #0000), var(--eq-border-inset)");
        Lowered("state-no-room").Written.Should().NotContain(written => written.StartsWith("hover box-shadow"),
            "a state of a border alone writes the property and leaves the list");
        Writes("state-no-room-one-side", $"--eq-border-inset:{one}, {one}, {one}, {one}",
            $"hover --eq-border-inset:{one}, {one}, inset 0 -6px 0 0 {S}, {one}");
        // The resting border's 1 and the padding's 1 hold 2 of the state's 4, which stays at 1: the slot draws 3.
        Writes("state-past-the-padding", $"hover --eq-border-inset:inset 0 0 0 3px {S}", $"hover border:1px solid {S}");
    }

    [Fact]
    public void AStateOfAShadowAlone_LeavesTheSlot()
    {
        var written = Lowered("two-states").Written;
        written.Should().Contain($"focus --eq-border-inset:inset 0 0 0 2px {Themed("focus", Ring)}");
        written.Should().Contain(line => line.StartsWith("pressed box-shadow:") && line.Contains("var(--eq-border-inset)"));
        written.Should().NotContain(line => line.StartsWith("pressed --eq-border-inset"));
    }

    [Fact]
    public void EveryStateThatStatesABorder_WritesTheSlot_BlankWhereItFits() =>
        Writes("a-state-that-fits-beside-one-that-does-not", "pressed --eq-border-inset:inset 0 0 0 0 transparent",
            $"hover --eq-border-inset:inset 0 0 0 4px {S}");

    [Fact]
    public void AStateOfTheOtherKind_PutsTheRestingOneAway()
    {
        Writes("outline-over-a-border", $"hover outline:2px solid {S}", "hover border-color:transparent");
        Writes("border-over-an-outline", "hover outline:none", $"hover border:2px solid {S}");
        Writes("state-takes-it-away", "hover border-color:transparent");
        Writes("state-takes-an-outline-away", "hover outline:none");
        // A state under it may be in force too: the focus puts the populated outline away, and the press the focus's width.
        Writes("states-of-both-kinds", "focus outline:none", "pressed outline:none", "pressed border-width:1px", "pressed border-color:transparent");
        Writes("a-state-draws-the-only-border", "hover border-width:0", $"hover outline:2px solid {S}");
    }

    /// <summary>A custom property draws nothing by itself: whatever states the slot, the node declares it blank at rest,
    /// so none is inherited, and reads it from its shadow list.</summary>
    [Fact]
    public void WhoeverWritesTheSlot_DeclaresItBlankAtRest_AndReadsItInItsList()
    {
        var unread = new List<string>();
        foreach (var name in Names)
        {
            var written = Lowered(name).Written;
            if (!written.Any(line => line.Contains("--eq-border-inset:"))) continue;
            var atRest = written.Any(line => line.StartsWith("--eq-border-inset:inset 0 0 0 0 transparent", StringComparison.Ordinal));
            var read = written.Any(line => line.StartsWith("box-shadow:", StringComparison.Ordinal) && line.Contains("var(--eq-border-inset)"));
            if (!atRest || !read) unread.Add($"{name} (blank at rest: {atRest}, read: {read})");
        }
        unread.Should().BeEmpty();
    }

    [Fact]
    public void AnOutlinesColour_GlidesWithTheColours() =>
        Lowered("outline-glides").Written.Should().Contain(line => line.StartsWith("transition:") && line.Contains("outline-color"));

    [Fact]
    public void TheTwin_WritesTheSameClasses()
    {
        var expected = new SortedDictionary<string, string>(Names.ToDictionary(name => name, name => Lowered(name).Classes), StringComparer.Ordinal);
        var path = FixturePath();
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_BORDER_FIXTURE") == "1")
            File.WriteAllText(path, FixtureJson.Write(expected));
        File.Exists(path).Should().BeTrue($"run once with EQ_UPDATE_BORDER_FIXTURE=1 to create {path}");
        JsonSerializer.Deserialize<SortedDictionary<string, string>>(File.ReadAllText(path))
            .Should().Equal(expected, "regenerate with EQ_UPDATE_BORDER_FIXTURE=1, read the diff and run vitest");
    }

    private static string FixturePath([CallerFilePath] string source = "") => Path.GetFullPath(Path.Combine(
        Path.GetDirectoryName(source)!, "..", "..", "src", "eQuantic.UI.Runtime", "src", "shared", "border-lowering.fixture.json"));
}
