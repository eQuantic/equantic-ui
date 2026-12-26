using System.Text.RegularExpressions;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A menu's item builder on the web (#1612): the builder draws what an item shows, and the menu keeps the row,
/// its press and the menuitem role, and the item's label, which stays its accessible name. The content takes the
/// item's colour where it names none. Photon's half is <c>MenuItemBuilderTests</c>; the context menu, which the
/// browser opens, is read in the runtime's <c>menu-style-and-builder.spec.ts</c>.
/// </summary>
public class MenuItemBuilderRealizerTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;
    private static readonly string[] Labels = ["Rename", "Delete"];
    private static readonly string[] Shown = ["Rename the report", "Delete it for good"];

    private static Menu Built(params MenuItem[] items) =>
        new(new Text("Actions", TypeRole.Label), items, itemBuilder: index => new Text(Shown[index]));

    [Fact]
    public void TheBuilderDrawsTheContent_AndTheLabelsStayTheItemsNames()
    {
        var nodes = Walk(Opened(Built(new MenuItem(Labels[0]), new MenuItem(Labels[1]) { Destructive = true }), new StyleSink()))
            .ToList();

        nodes.Where(node => node.Attributes.GetValueOrDefault("role") == "menuitem")
            .Select(node => node.Attributes.GetValueOrDefault("aria-label"))
            .Should().Equal(Labels, "an item's label is its accessible name, whatever the builder draws");
        var texts = nodes.Select(node => node.TextContent).OfType<string>().ToList();
        texts.Should().Contain(Shown, "the builder draws what each item shows");
        texts.Should().NotContain(Labels, "the labels are not drawn beside the builder's content");
    }

    /// <summary>
    /// A text the builder gives no colour takes the item's: the destructive one for a destructive item, and the
    /// primary text colour for an ordinary one. The colour is the one the text is DRAWN in, the last declared on the
    /// way down to it (<see cref="DrawnIn"/>), so a text that wrote a colour of its own over the row's fails here. It
    /// is compared with the declaration the same writer writes for a text in that colour, so the test follows however
    /// a token is spelled in CSS.
    /// </summary>
    [Fact]
    public void TheBuildersText_TakesTheItemsColour()
    {
        DrawnIn(Built(new MenuItem(Labels[1]) { Destructive = true }), Shown[0])
            .Should().Be(ColourDeclaration(Theme.Colors(Variant.Destructive).Base),
                "a destructive item's built text draws in the destructive colour");
        DrawnIn(Built(new MenuItem(Labels[0])), Shown[0]).Should().Be(ColourDeclaration(Theme.TextPrimary),
            "an ordinary item's draws in the primary text colour");
    }

    private static readonly Regex Colour = new(@"(?<![-\w])color:[^;}]+");

    /// <summary>
    /// The colour <paramref name="text"/> is drawn in once the menu is open: the last <c>color</c> declared on the
    /// way from the menu down to the element that holds it, its own included, read from the atomic class each
    /// element carries and from its inline style. A <c>color:inherit</c> (a button's reset) declares nothing.
    /// </summary>
    private static string? DrawnIn(Menu menu, string text)
    {
        var sink = new StyleSink();
        var path = PathTo(Opened(menu, sink), text);
        path.Should().NotBeNull($"an element draws \"{text}\"");
        string? drawn = null;
        foreach (var node in path!)
            foreach (var declarations in DeclarationsOf(node, sink.Css))
                foreach (Match match in Colour.Matches(declarations))
                    if (match.Value != "color:inherit") drawn = match.Value.TrimEnd();
        return drawn;
    }

    private static List<HtmlNode>? PathTo(HtmlNode node, string text)
    {
        if (node.TextContent == text) return [node];
        foreach (var child in node.Children)
            if (PathTo(child, text) is { } below) return [node, .. below];
        return null;
    }

    /// <summary>The rule body of each class <paramref name="node"/> carries, and its inline style, with the space
    /// after a colon dropped so one spelling reads both.</summary>
    private static IEnumerable<string> DeclarationsOf(HtmlNode node, string css)
    {
        var classes = node.Attributes.GetValueOrDefault("class") ?? "";
        foreach (var name in classes.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            foreach (Match rule in Regex.Matches(css, @"\." + Regex.Escape(name) + @"\{([^}]*)\}"))
                yield return rule.Groups[1].Value;
        if (node.Attributes.GetValueOrDefault("style") is { } inline)
            yield return inline.Replace(": ", ":", StringComparison.Ordinal);
    }

    /// <summary>The <c>color</c> declaration a text in <paramref name="token"/> writes.</summary>
    private static string ColourDeclaration(ColorToken token)
    {
        var sink = new StyleSink();
        WebRealizer.Lower(new Text("x", TypeRole.BodyM, token), Theme, TypeScale.None, sink, Density.Comfortable).Render();
        var match = Colour.Match(sink.Css);
        match.Success.Should().BeTrue("a coloured text writes its colour");
        return match.Value;
    }

    /// <summary>The menu after a press of its trigger: the instance keeps its open state, and the next lowering
    /// draws its panel.</summary>
    private static HtmlNode Opened(Menu menu, StyleSink sink)
    {
        var button = Walk(WebRealizer.Lower(menu, Theme).Render())
            .First(node => node.Tag == "button" && node.Events.ContainsKey("click"));
        ((Action)button.Events["click"])();
        return WebRealizer.Lower(menu, Theme, TypeScale.None, sink, Density.Comfortable).Render();
    }

    private static IEnumerable<HtmlNode> Walk(HtmlNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Walk(child))
                yield return below;
    }
}
