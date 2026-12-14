using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Photon's half of #1614's style: every list and table component takes its family's slot record as
/// <c>style</c>, and resolves it ahead of the theme's slot, member by member (<c>docs/ELEMENT-TREE-PLAN.md</c>
/// §3.10, the first step of the order). Measured by the boxes the layout placed. A list and a list-detail lay their
/// style over the slot for the rows they hold, and a row's own still wins. The web's half is
/// <c>ListsAndTablesStyleRealizerTests</c>.
/// </summary>
public class ListsAndTablesStyleTests
{
    private static readonly PhotonTheme Photon = PhotonTheme.Instance;

    /// <summary>A component built with no style and with its own, a theme whose slot names one value, and
    /// what the instance names for the same member, read from the boxes by <see cref="Read"/>.</summary>
    public sealed record Case(string Component, Func<VisualNode> Plain, Func<VisualNode> Own, IAppTheme Theme,
        Func<Rect, float> Read, float SlotValue, float OwnValue)
    {
        public override string ToString() => Component;
    }

    private static float Width(Rect r) => r.Width;
    private static float Tall(Rect r) => r.Height;

    private static VisualNode Block() => new Box(new BoxStyle { Width = 50, Height = 20 });
    private static readonly string[] Columns = ["Name", "Amount"];
    private static readonly IReadOnlyList<string>[] Rows = [["Ana", "12"], ["Rui", "7"]];

    private static DataTable Data(TableTheme? style) =>
        new([new DataColumn("Name", GridTrack.Flex()), new DataColumn("Amount", GridTrack.Flex())],
            [new DataRow("a", [new Text("Ana", TypeRole.BodyM)]), new DataRow("b", [new Text("Rui", TypeRole.BodyM)])],
            style: style);

    /// <summary>A list-detail wide enough at 400 to draw both panes, and the hairline between them.</summary>
    private static ListDetail TwoPanes(ListTheme? style) =>
        new(() => new Text("list", TypeRole.BodyM), style: style) { TwoPaneFrom = 100, ListWidth = 120 };

    public static TheoryData<Case> Cases => new()
    {
        new Case("Accordion", () => new Accordion([new AccordionItem("One")]),
            () => new Accordion([new AccordionItem("One")], style: new ListTheme { HeaderHeight = 47 }),
            Photon.With(list: new ListTheme { HeaderHeight = 41 }), Tall, 41, 47),
        new Case("Divider", () => new Divider(), () => new Divider(style: new ListTheme { DividerThickness = 5 }),
            Photon.With(list: new ListTheme { DividerThickness = 3 }), Tall, 3, 5),
        new Case("ListItem", () => new ListItem("Inbox"),
            () => new ListItem("Inbox", style: new ListTheme { ItemHeight = 61 }),
            Photon.With(list: new ListTheme { ItemHeight = 53 }), Tall, 53, 61),
        new Case("List", () => new List([new ListItem("Inbox"), new ListItem("Sent")]),
            () => new List([new ListItem("Inbox"), new ListItem("Sent")], style: new ListTheme { ItemHeight = 61 }),
            Photon.With(list: new ListTheme { ItemHeight = 53 }), Tall, 53, 61),
        new Case("ListDetail", () => TwoPanes(null), () => TwoPanes(new ListTheme { DividerThickness = 5 }),
            Photon.With(list: new ListTheme { DividerThickness = 3 }), Width, 3, 5),
        new Case("SwipeableRow", () => new SwipeableRow(Block(), "Delete", new Icon(Icons.Warning)),
            () => new SwipeableRow(Block(), "Delete", new Icon(Icons.Warning), style: new ListTheme { SwipeActionWidth = 97 }),
            Photon.With(list: new ListTheme { SwipeActionWidth = 89 }), Width, 89, 97),
        new Case("Table", () => new Table(Columns, Rows),
            () => new Table(Columns, Rows, style: new TableTheme { RowMinHeight = 53 }),
            Photon.With(table: new TableTheme { RowMinHeight = 47 }), Tall, 47, 53),
        new Case("DataTable", () => Data(null), () => Data(new TableTheme { DataRowHeight = 59 }),
            Photon.With(table: new TableTheme { DataRowHeight = 55 }), Tall, 55, 59),
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void AComponentsOwnStyle_ComesAheadOfTheThemesSlot(Case c)
    {
        Boxes(c.Plain(), Photon).Should().NotContain(r => Near(c.Read(r), c.SlotValue) || Near(c.Read(r), c.OwnValue),
            $"no {c.Component} box measures either value under Photon, so each one is the style's");
        Boxes(c.Plain(), c.Theme).Should().Contain(r => Near(c.Read(r), c.SlotValue),
            $"with no style of its own, the {c.Component} draws the slot's {c.SlotValue}");

        var own = Boxes(c.Own(), c.Theme);
        own.Should().Contain(r => Near(c.Read(r), c.OwnValue), $"the {c.Component}'s own {c.OwnValue} wins");
        own.Should().NotContain(r => Near(c.Read(r), c.SlotValue), $"the slot's {c.SlotValue} is laid under it");
    }

    /// <summary>A card is read by its fill: a filled card fills with its own colour, and not with the slot's.</summary>
    [Fact]
    public void ACardsOwnStyle_ComesAheadOfTheThemesSlot()
    {
        var slotFill = Photon.Colors(Variant.Success).Base;
        var ownFill = Photon.Colors(Variant.Warning).Base;
        var theme = Photon.With(card: new CardTheme { FilledColor = slotFill });

        Fills(Draw(new Card(Block(), CardKind.Filled), theme), slotFill).Should().BeTrue("the slot's fill, with no style");
        var own = Draw(new Card(Block(), CardKind.Filled, new CardTheme { FilledColor = ownFill }), theme);
        Fills(own, ownFill).Should().BeTrue("the card's own fill wins");
        Fills(own, slotFill).Should().BeFalse("the slot's fill is laid under it");
    }

    /// <summary>What the instance's style leaves null is the slot's: a table that names only its cells' padding across
    /// keeps the row height the slot names.</summary>
    [Fact]
    public void AMemberTheOwnStyleLeavesNull_IsTheSlots()
    {
        var theme = Photon.With(table: new TableTheme { RowMinHeight = 47 });
        var boxes = Boxes(new Table(Columns, Rows, style: new TableTheme { CellPaddingX = 21 }), theme);
        boxes.Should().Contain(r => Near(r.Height, 47), "the row height the slot names, which the table's style leaves null");
    }

    /// <summary>A list's style reaches the rows it holds, and a row's own wins over its list's: one row naming none
    /// is the list's height, one naming its own is that height.</summary>
    [Fact]
    public void AListsStyle_ReachesItsRows_AndARowsOwnWins()
    {
        var theme = Photon.With(list: new ListTheme { ItemHeight = 53 });
        var boxes = Boxes(new List([new ListItem("Inbox"), new ListItem("Sent", style: new ListTheme { ItemHeight = 71 })],
            style: new ListTheme { ItemHeight = 61 }), theme);
        boxes.Should().Contain(r => Near(r.Height, 61), "the plain row takes the list's style");
        boxes.Should().Contain(r => Near(r.Height, 71), "the row with a style of its own keeps it");
        boxes.Should().NotContain(r => Near(r.Height, 53), "the slot's height is laid under both");
    }

    /// <summary>A list with no style builds no theme of its own: its tree is the plain column it always was.</summary>
    [Fact]
    public void AListWithNoStyle_BuildsNoThemeOfItsOwn()
    {
        var context = new ComponentContext(Photon);
        new List([new ListItem("Inbox")]).Build(context).Should().BeOfType<Column>();
        new List([new ListItem("Inbox")], style: new ListTheme { ItemHeight = 61 }).Build(context)
            .Should().BeOfType<Theme>("a style reaches the rows through a theme for the subtree");
    }

    /// <summary>A page that hands its data table a style it can change: the table is kept across its rebuilds, so the
    /// style reaches it only through its <c>AdoptConfig</c>.</summary>
    private sealed class Page : StatefulComponent
    {
        private TableTheme? _style;

        public void Taller() => SetState(() => _style = new TableTheme { DataRowHeight = 59 });

        public override VisualNode Build(ComponentContext context) => new Column(gap: 0) { Data(_style) };
    }

    [Fact]
    public void ARetainedDataTable_AdoptsTheStyleItsParentHandsIt()
    {
        var theme = Photon.With(table: new TableTheme { DataRowHeight = 55 });
        var page = new Page();
        var host = new PhotonHost(page, theme, ThemeMode.Light, 400, 400);
        host.RenderFrame(new DisplayListBuilder(), 0);
        Walk(host.LastFrame!.Root).Select(n => n.Bounds).Should().Contain(r => Near(r.Height, 55), "the slot's row height");

        page.Taller();
        host.RenderFrame(new DisplayListBuilder(), 16);
        var after = Walk(host.LastFrame!.Root).Select(n => n.Bounds).ToList();
        after.Should().Contain(r => Near(r.Height, 59), "the retained table adopts the style its parent hands it");
        after.Should().NotContain(r => Near(r.Height, 55), "and the slot's height is laid under it");
    }

    private static DisplayList Draw(VisualNode node, IAppTheme theme)
    {
        var builder = new DisplayListBuilder();
        PhotonRealizer.Realize(node, 400, 400, theme, ThemeMode.Light, ContrastLevel.Standard, builder,
            density: Density.Comfortable);
        return builder.Build();
    }

    private static bool Fills(DisplayList list, ColorToken token)
    {
        var color = token.Resolve(ThemeMode.Light, ContrastLevel.Standard);
        foreach (var command in list.Commands)
            if (command.Kind == DrawCommandKind.FillRRect && command.Paint.Color == color) return true;
        return false;
    }

    private static bool Near(float a, float b) => MathF.Abs(a - b) < 0.5f;

    /// <summary>Every box the layout placed, in the tree and in its overlays.</summary>
    private static List<Rect> Boxes(VisualNode node, IAppTheme theme)
    {
        var result = PhotonRealizer.Realize(node, 400, 400, theme, ThemeMode.Light, ContrastLevel.Standard,
            new DisplayListBuilder(), density: Density.Comfortable);
        return Walk(result.Root).Concat(result.OverlayRoots.SelectMany(Walk)).Select(n => n.Bounds).ToList();
    }

    private static IEnumerable<LayoutNode> Walk(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Walk(child))
                yield return below;
    }
}
