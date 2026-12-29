using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The border a box shows in a state is that state's, whichever state under it is in force too (#712, #3010): a field that
/// holds text stays populated while the pointer is over it, so what its populated border wrote is still there under the
/// hover's. CSS keeps every property the higher rule leaves out, so each state has to write what the others do. The rules are
/// applied here as a browser applies them, the higher over the lower property by property, and what is left to paint is
/// compared with the same box without the lower state. Photon takes the whole border of the highest state.
/// </summary>
public class StateBorderCascadeTests
{
    private static ColorToken Edge => PhotonTheme.Instance.Border;
    private static ColorToken Strong => PhotonTheme.Instance.BorderStrong;

    private static readonly (string Name, Border Border)[] Borders =
    [
        ("none", default),
        ("one", new Border(1, Edge)),
        ("three", new Border(3, Strong)),
        ("past the padding", new Border(8, Strong)),
        ("a bottom side", Border.Only(BorderSides.Bottom, 2, Strong)),
        ("a start side", Border.Only(BorderSides.Start, 4, Strong)),
        ("laid over", new Border(2, Strong) { Overlay = true }),
        ("outside", new Border(2, Edge) { Align = BorderAlign.Outside }),
    ];

    /// <summary>No padding, one of 4dp, and the step the scale makes 4dp, whose declarations keep the step's variable.</summary>
    private static readonly (string Name, Space Padding)[] Paddings =
        [("0", 0), ("4dp", 4), ("a step", new Space(SpaceStep.S1, 1))];

    [Fact]
    public void AStatesBorder_IsDrawnTheSame_WhicheverStateIsUnderIt()
    {
        var wrong = new List<string>();
        foreach (var (inside, padding) in Paddings)
            foreach (var (atRest, resting) in Borders)
                foreach (var (under, lower) in Borders)
                    foreach (var (over, higher) in Borders)
                    {
                        var style = new BoxStyle
                        {
                            Padding = EdgeInsets.All(padding), Border = resting,
                            Populated = new StyleDiff { Border = lower }, Hover = new StyleDiff { Border = higher },
                        };
                        var (alone, both) = (Painted(style, higher), Painted(style, lower, higher));
                        if (alone != both) wrong.Add($"padding {inside}, {atRest} at rest, {over} over {under}: {both} and alone {alone}");
                    }

        wrong.Should().BeEmpty();
    }

    /// <summary>A step draws what the dp it is on the scale draws: the same border, slot and distance to the content.</summary>
    [Fact]
    public void APaddingOfAStep_IsDrawnAsTheDpItIs()
    {
        var wrong = new List<string>();
        foreach (var (atRest, resting) in Borders)
            foreach (var (over, higher) in Borders)
            {
                string With(Space padding) => Painted(new BoxStyle
                {
                    Padding = EdgeInsets.All(padding), Border = resting, Hover = new StyleDiff { Border = higher },
                }, higher);
                var (dp, step) = (With(4), With(new Space(SpaceStep.S1, 1)));
                if (dp != step) wrong.Add($"{atRest} at rest, {over} over it: {step} for a step and {dp} for its dp");
            }

        wrong.Should().BeEmpty();
    }

    /// <summary>What the box paints and how far its content is from its edge, with <paramref name="states"/> in force from the
    /// lowest to the highest.</summary>
    private static string Painted(BoxStyle style, params Border[] states)
    {
        var borders = new StateBorders(style, SpaceScale.Default);
        var resting = new CssBorder(style.Border);
        var held = new Dictionary<string, string>();
        foreach (var side in Sides) (held[$"{side} width"], held[$"{side} style"], held[$"{side} color"]) = ("3px", "none", "currentcolor");
        foreach (var (property, value) in CssPadding.Of(style.Padding, resting.Kept).Declarations()) Set(held, property, value);
        held["slot"] = borders.SlotValue(null);
        foreach (var (property, value) in resting.Declarations()) Set(held, property, value);
        foreach (var state in states)
        {
            foreach (var (property, value) in borders.Declarations(state)) Set(held, property, value);
            held["slot"] = borders.SlotValue(state);
        }

        float Wide(string side) => held[$"{side} style"] == "none" ? 0 : Number(held[$"{side} width"]);
        var sides = Sides.Select(side => $"{side} {Wide(side) + Number(held[$"{side} padding"])}"
            + (Wide(side) == 0 || held[$"{side} color"] == "transparent" ? "" : $" [{Wide(side)} {held[$"{side} style"]} {held[$"{side} color"]}]"));
        var outline = held.GetValueOrDefault("outline", "none");
        return string.Join(", ", sides) + (outline == "none" ? "" : $", outline {outline} at {held["outline-offset"]}")
            + (borders.SlotLayers == 0 ? "" : $", slot {held["slot"]}");
    }

    private static readonly string[] Sides = ["top", "right", "bottom", "left"];

    /// <summary>A length in dp, as the browser computes it: a number, the step the page's scale declares, or the sum of both.</summary>
    private static float Number(string length)
    {
        var terms = length.Replace("var(--eq-space-s1)", "4px").Replace("calc(", "").Replace(")", "").Replace("px", "").Split(' ');
        var sum = Dp(terms[0]);
        for (var at = 1; at < terms.Length; at += 2) sum += terms[at] == "-" ? -Dp(terms[at + 1]) : Dp(terms[at + 1]);
        return sum;
    }

    private static float Dp(string number) => float.Parse(number, System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>One declaration over what is held: a shorthand sets each of its sides, the logical ones as a page read from the
    /// left has them.</summary>
    private static void Set(Dictionary<string, string> held, string property, string value)
    {
        var parts = Split(value);
        void Each(string member, string[] sides, IReadOnlyList<string> values)
        {
            for (var at = 0; at < sides.Length; at++) held[$"{sides[at]} {member}"] = values[at % values.Count];
        }
        if (property == "border")
        {
            Each("width", Sides, [parts[0]]);
            Each("style", Sides, [parts[1]]);
            Each("color", Sides, [parts[2]]);
        }
        else if (property == "padding") Each("padding", Sides, parts);
        else if (property.StartsWith("padding-", StringComparison.Ordinal)) Each("padding", Ends(property), parts);
        else if (property.StartsWith("border-block-", StringComparison.Ordinal) || property.StartsWith("border-inline-", StringComparison.Ordinal))
            Each(property[(property.LastIndexOf('-') + 1)..], Ends(property), parts);
        else if (property.StartsWith("border-", StringComparison.Ordinal)) Each(property["border-".Length..], Sides, parts);
        else held[property] = value;
    }

    private static string[] Ends(string property) => property.Contains("block") ? ["top", "bottom"] : ["left", "right"];

    /// <summary>The value's parts, a function's own spaces kept in it.</summary>
    private static List<string> Split(string value)
    {
        var parts = new List<string> { "" };
        var depth = 0;
        foreach (var letter in value)
        {
            depth += letter == '(' ? 1 : letter == ')' ? -1 : 0;
            if (letter == ' ' && depth == 0) parts.Add("");
            else parts[^1] += letter;
        }
        return parts;
    }
}
