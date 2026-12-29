using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A disabled chip that is a control SAYS it is disabled, the one with no press of its own included (#2997): an input chip
/// and a filter chip with no press are plain boxes while enabled, and dimming alone told a reader nothing. A tag is no
/// control, so it says neither, as Flutter's <c>Chip</c>: ARIA has no disabled state for plain text. Photon's half is
/// <c>DisabledChipSemanticsTests</c> of the engine's tests.
/// </summary>
public class DisabledChipSemanticsTests
{
    private static HtmlNode Render(VisualNode node) => WebRealizer.Lower(node, PhotonTheme.Instance).Render();

    private static IEnumerable<HtmlNode> Walk(HtmlNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var descendant in Walk(child))
                yield return descendant;
    }

    private static string Words(HtmlNode node) =>
        string.Concat(Walk(node).Where(part => part.Tag == "#text").Select(part => part.TextContent));

    private static List<HtmlNode> SaidDisabled(HtmlNode tree) => Walk(tree)
        .Where(node => node.Attributes.ContainsKey("disabled")
            || node.Attributes.GetValueOrDefault("aria-disabled") == "true")
        .ToList();

    private static bool IsControl(HtmlNode node) =>
        node.Tag == "button" || node.Attributes.GetValueOrDefault("role") == "button";

    public static TheoryData<string, bool> Chips => new()
    {
        { "tag", false },
        { "tag", true },
        { "input", false },
        { "input", true },
        { "filter", false },
        { "filter", true },
    };

    private static Chip Built(string which, bool disabled) => which switch
    {
        "tag" => new Chip("Tokyo", ChipKind.Tag, disabled: disabled),
        "input" => new Chip("Tokyo", ChipKind.Input, disabled: disabled),
        _ => new Chip("Tokyo", ChipKind.Filter, selected: true, disabled: disabled),
    };

    [Theory]
    [MemberData(nameof(Chips))]
    public void AChipNobodyCanPress_IsSaidDisabled_OnlyWhereItIsAControl(string which, bool disabled)
    {
        var tree = Render(Built(which, disabled));

        if (!disabled || which == "tag")
        {
            SaidDisabled(tree).Should().BeEmpty();
            Walk(tree).Should().NotContain(node => IsControl(node), "a tag, and an enabled chip nobody can press, is no control");
            return;
        }

        var said = SaidDisabled(tree).Should().ContainSingle().Subject;
        Words(said).Should().Be("Tokyo");
        IsControl(said).Should().BeTrue("disabled is said of a control");
        if (which == "filter") said.Attributes.GetValueOrDefault("aria-pressed").Should().Be("true");
    }

    [Fact]
    public void ADisabledInputChipWithARemoveGlyph_SaysBothDisabled_AndNestsNoControl()
    {
        var tree = Render(new Chip("Tokyo", ChipKind.Input, onRemove: () => { }, disabled: true));

        var said = SaidDisabled(tree);
        said.Should().HaveCount(2);
        said.Should().ContainSingle(node => Words(node) == "Tokyo");
        foreach (var control in Walk(tree).Where(IsControl))
            Walk(control).Skip(1).Should().NotContain(node => IsControl(node), "a control holds no control");
    }
}
