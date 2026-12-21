using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The web's half of #1614's style: every list and table component takes its family's slot record as
/// <c>style</c>, and resolves it ahead of the theme's slot, member by member (<c>docs/ELEMENT-TREE-PLAN.md</c>
/// §3.10, the first step of the order). Read from the declarations the lowering writes, in the atomic stylesheet
/// and inline. A list and a list-detail lay their style over the slot for what they hold. Photon's half is
/// <c>ListsAndTablesStyleTests</c>.
/// </summary>
public class ListsAndTablesStyleRealizerTests
{
    private static readonly PhotonTheme Photon = PhotonTheme.Instance;

    /// <summary>A component built with no style and with its own, a theme whose slot names one value, and the
    /// declaration each value writes.</summary>
    public sealed record Case(string Component, Func<VisualNode> Plain, Func<VisualNode> Own, IAppTheme Theme,
        string Slot, string Mine)
    {
        public override string ToString() => Component;
    }

    private static VisualNode Block() => new Box(new BoxStyle { Width = 50, Height = 20 });
    private static readonly string[] Columns = ["Name", "Amount"];
    private static readonly IReadOnlyList<string>[] Rows = [["Ana", "12"], ["Rui", "7"]];

    private static DataTable Data(TableTheme? style) =>
        new([new DataColumn("Name", GridTrack.Flex()), new DataColumn("Amount", GridTrack.Flex())],
            [new DataRow("a", [new Text("Ana", TypeRole.BodyM)])], style: style);

    private static ListDetail TwoPanes(ListTheme? style) =>
        new(() => new Text("list", TypeRole.BodyM), style: style) { TwoPaneFrom = 100, ListWidth = 120 };

    public static TheoryData<Case> Cases => new()
    {
        new Case("Accordion", () => new Accordion([new AccordionItem("One")]),
            () => new Accordion([new AccordionItem("One")], style: new ListTheme { HeaderHeight = 47 }),
            Photon.With(list: new ListTheme { HeaderHeight = 41 }), "height:41px", "height:47px"),
        new Case("Card", () => new Card(Block(), CardKind.Outlined),
            () => new Card(Block(), CardKind.Outlined, new CardTheme { BorderWidth = 5 }),
            Photon.With(card: new CardTheme { BorderWidth = 3 }), "border:3px solid", "border:5px solid"),
        new Case("Divider", () => new Divider(), () => new Divider(style: new ListTheme { DividerThickness = 5 }),
            Photon.With(list: new ListTheme { DividerThickness = 3 }), "height:3px", "height:5px"),
        new Case("ListItem", () => new ListItem("Inbox"),
            () => new ListItem("Inbox", style: new ListTheme { ItemHeight = 61 }),
            Photon.With(list: new ListTheme { ItemHeight = 53 }), "min-height:53px", "min-height:61px"),
        new Case("List", () => new List([new ListItem("Inbox"), new ListItem("Sent")]),
            () => new List([new ListItem("Inbox"), new ListItem("Sent")], style: new ListTheme { ItemHeight = 61 }),
            Photon.With(list: new ListTheme { ItemHeight = 53 }), "min-height:53px", "min-height:61px"),
        new Case("ListDetail", () => TwoPanes(null), () => TwoPanes(new ListTheme { DividerThickness = 5 }),
            Photon.With(list: new ListTheme { DividerThickness = 3 }), "width:3px", "width:5px"),
        new Case("SwipeableRow", () => new SwipeableRow(Block(), "Dispute", new Icon(Icons.Warning)),
            () => new SwipeableRow(Block(), "Dispute", new Icon(Icons.Warning), style: new ListTheme { SwipeActionWidth = 97 }),
            Photon.With(list: new ListTheme { SwipeActionWidth = 89 }), "width:89px", "width:97px"),
        new Case("Table", () => new Table(Columns, Rows),
            () => new Table(Columns, Rows, style: new TableTheme { RowMinHeight = 53 }),
            Photon.With(table: new TableTheme { RowMinHeight = 47 }), "min-height:47px", "min-height:53px"),
        new Case("DataTable", () => Data(null), () => Data(new TableTheme { DataRowHeight = 59 }),
            Photon.With(table: new TableTheme { DataRowHeight = 55 }), "min-height:55px", "min-height:59px"),
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void AComponentsOwnStyle_ComesAheadOfTheThemesSlot(Case c)
    {
        var plain = Declarations(c.Plain(), Photon);
        plain.Should().NotContain(c.Slot, $"no {c.Component} writes {c.Slot} under Photon, so it is the style's");
        plain.Should().NotContain(c.Mine, $"no {c.Component} writes {c.Mine} under Photon, so it is the style's");
        Declarations(c.Plain(), c.Theme).Should().Contain(c.Slot,
            $"with no style of its own, the {c.Component} writes the slot's {c.Slot}");

        var own = Declarations(c.Own(), c.Theme);
        own.Should().Contain(c.Mine, $"the {c.Component}'s own {c.Mine} wins");
        own.Should().NotContain(c.Slot, $"the slot's {c.Slot} is laid under it");
    }

    /// <summary>A list's style reaches the rows it holds, and a row's own wins over its list's.</summary>
    [Fact]
    public void AListsStyle_ReachesItsRows_AndARowsOwnWins()
    {
        var theme = Photon.With(list: new ListTheme { ItemHeight = 53 });
        var declarations = Declarations(new List([new ListItem("Inbox"),
            new ListItem("Sent", style: new ListTheme { ItemHeight = 71 })], style: new ListTheme { ItemHeight = 61 }), theme);
        declarations.Should().Contain("min-height:61px", "the plain row takes the list's style");
        declarations.Should().Contain("min-height:71px", "the row with a style of its own keeps it");
        declarations.Should().NotContain("min-height:53px", "the slot's height is laid under both");
    }

    /// <summary>The atomic stylesheet and every inline style, with the space after a colon dropped, so one
    /// spelling reads both.</summary>
    private static string Declarations(VisualNode node, IAppTheme theme)
    {
        var sink = new StyleSink();
        var root = WebRealizer.Lower(node, theme, TypeScale.None, sink, Density.Comfortable).Render();
        var inline = new List<string>();
        Collect(root, inline);
        return (sink.Css + ";" + string.Join(";", inline)).Replace(": ", ":", StringComparison.Ordinal);
    }

    private static void Collect(HtmlNode node, List<string> styles)
    {
        if (node.Attributes.TryGetValue("style", out var style) && style is not null) styles.Add(style);
        foreach (var child in node.Children) Collect(child, styles);
    }
}
