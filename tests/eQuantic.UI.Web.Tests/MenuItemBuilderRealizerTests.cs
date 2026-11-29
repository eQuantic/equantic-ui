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
    /// A text the builder gives no colour takes the item's: the destructive one for a destructive item. The colour
    /// is read as the declaration the same writer writes for a text in that colour, so the test follows however a
    /// token is spelled in CSS.
    /// </summary>
    [Fact]
    public void TheBuildersText_TakesTheItemsColour()
    {
        var destructive = ColourDeclaration(Theme.Colors(Variant.Destructive).Base);

        Css(Built(new MenuItem(Labels[1]) { Destructive = true })).Should().Contain(destructive,
            "a destructive item's built text draws in the destructive colour");
        Css(Built(new MenuItem(Labels[0]))).Should().NotContain(destructive,
            "an ordinary item's does not");
    }

    private static string Css(Menu menu)
    {
        var sink = new StyleSink();
        Opened(menu, sink);
        return sink.Css;
    }

    /// <summary>The <c>color</c> declaration a text in <paramref name="token"/> writes.</summary>
    private static string ColourDeclaration(ColorToken token)
    {
        var sink = new StyleSink();
        WebRealizer.Lower(new Text("x", TypeRole.BodyM, token), Theme, 1f, sink, Density.Comfortable).Render();
        var match = Regex.Match(sink.Css, @"(?<![-\w])color:[^;}]+");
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
        return WebRealizer.Lower(menu, Theme, 1f, sink, Density.Comfortable).Render();
    }

    private static IEnumerable<HtmlNode> Walk(HtmlNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Walk(child))
                yield return below;
    }
}
