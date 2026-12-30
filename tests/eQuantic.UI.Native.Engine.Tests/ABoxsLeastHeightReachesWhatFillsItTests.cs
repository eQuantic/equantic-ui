using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A box states a least height, or a greatest one, and what fills it is as tall as the box (#3108). Photon always laid it
/// out so, and these are the numbers <c>tests/e2e/tests/least-height.spec.ts</c> holds a browser to, where neither is a
/// height a percentage can be of. A list's row and a table's fill theirs with what they draw, which stood at the top.
/// </summary>
public class ABoxsLeastHeightReachesWhatFillsItTests
{
    private static VisualNode Drawn(float height) =>
        new Box(new BoxStyle { Width = SizeValue.Fixed(60), Height = SizeValue.Fixed(height) });

    private static Row Line(float height = 24, bool fills = true)
    {
        var row = new Row(gap: 0) { Width = SizeValue.Fill, Height = fills ? SizeValue.Fill : SizeValue.Hug, Cross = CrossAlign.Center };
        row.Add(Drawn(height));
        return row;
    }

    private static Column Shared(VisualNode child)
    {
        var column = new Column(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fill };
        column.Add(new Flexible(child));
        return column;
    }

    /// <summary>The cases by name: the box, how tall it is, where its child stands and where what it draws does, each from the
    /// box's own corner as "x y width height".</summary>
    private static readonly Dictionary<string, (VisualNode Box, float Height, string Child, string Drawn)> Cases = new()
    {
        ["a row that fills"] = (new Box(new BoxStyle { MinHeight = 60 }, Line()), 60, "0 0 240 60", "0 18 60 24"),
        ["inside a padding"] = (new Box(new BoxStyle { MinHeight = 60, Padding = EdgeInsets.All(8) }, Line()), 60, "8 8 224 44", "8 18 60 24"),
        ["inside a border"] = (new Box(new BoxStyle { MinHeight = 60, Border = new Border(2, PhotonTheme.Instance.Border) }, Line()), 60, "2 2 236 56", "2 18 60 24"),
        ["a box that fills, and a row that fills it"] =
            (new Box(new BoxStyle { MinHeight = 60 }, new Box(new BoxStyle { Height = SizeValue.Fill }, Line())), 60, "0 0 240 60", "0 18 60 24"),
        ["a box that fills what states no height"] =
            (new Box(new BoxStyle { Height = SizeValue.Fill, MinHeight = 60 }, Line()), 60, "0 0 240 60", "0 18 60 24"),
        ["a ConstrainedBox"] = (new ConstrainedBox(new BoxConstraints(minHeight: 60), Line()), 60, "0 0 240 60", "0 18 60 24"),
        ["under a cap"] = (new Box(new BoxStyle { MinHeight = 60, MaxHeight = 100 }, Line()), 60, "0 0 240 60", "0 18 60 24"),
        ["taller than the least height"] = (new Box(new BoxStyle { MinHeight = 60 }, Line(90)), 90, "0 0 240 90", "0 0 60 90"),
        ["a row that hugs"] = (new Box(new BoxStyle { MinHeight = 60 }, Line(fills: false)), 60, "0 0 240 24", "0 0 60 24"),
        ["a pressable as wide as what it holds"] = (new Box(new BoxStyle { MinHeight = 60 },
            new Pressable(new Box(new BoxStyle { Width = SizeValue.Fixed(60), Height = SizeValue.Fill }, Line()), () => { }, "Press")),
            60, "0 0 60 60", "0 18 60 24"),
        ["a scroller in a box that fills a capped one"] = (new Box(new BoxStyle { MaxHeight = 100 },
            new Box(new BoxStyle { Height = SizeValue.Fill }, new ScrollView(Drawn(300)))), 100, "0 0 240 100", "0 0 60 300"),
        ["the share of a column that fills"] = (new Box(new BoxStyle { MinHeight = 60 }, Shared(Line())), 60, "0 0 240 60", "0 18 60 24"),
        ["a scroller in the share of a column that fills a capped box"] =
            (new Box(new BoxStyle { MaxHeight = 100 }, Shared(new ScrollView(Drawn(300)))), 100, "0 0 240 100", "0 0 60 300"),
    };

    public static TheoryData<string> Names => [.. Cases.Keys];

    private static LayoutNode Draw(VisualNode root, float width) =>
        new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, width, 900).RenderFrame(new DisplayListBuilder(), 0).Root;

    private static IEnumerable<LayoutNode> Walk(LayoutNode node) => node.Children.SelectMany(Walk).Prepend(node);

    private static string Place(LayoutNode node, LayoutNode box) => FormattableString.Invariant(
        $"{MathF.Round(node.Bounds.X - box.Bounds.X)} {MathF.Round(node.Bounds.Y - box.Bounds.Y)} {MathF.Round(node.Bounds.Width)} {MathF.Round(node.Bounds.Height)}");

    [Theory]
    [MemberData(nameof(Names))]
    public void WhatFillsABox_IsAsTallAsTheBox(string name)
    {
        var (node, height, child, drawn) = Cases[name];
        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        column.Add(node);

        var box = Walk(Draw(column, 240)).First(at => at.Source is Box { Style: { MinHeight: > 0 } or { MaxHeight.Kind: SizeKind.Fixed } });

        box.Bounds.Height.Should().BeApproximately(height, 0.01f);
        Place(box.Children.Single(), box).Should().Be(child);
        Place(Walk(box).Last(), box).Should().Be(drawn);
    }

    /// <summary>The rows the issue measured: one, two and three lines, pressed and not, and a row between an avatar and a
    /// switch, which are taller than its line.</summary>
    [Fact]
    public void AListsRows_DrawInTheirMiddle()
    {
        var list = new List(
        [
            new ListItem("One line"),
            new ListItem("Pressed", onPressed: () => { }),
            new ListItem("Two lines", "And its second"),
            new ListItem("Three lines", "A sentence of context that needs more than the one line it has here", subtitleLines: 2),
            new ListItem("Between two", leading: new Avatar("AB", SizeVariant.Large), trailing: new Switch(true, () => { })),
        ]);

        Rows(Draw(list, 320)).Should().Equal((52, true), (52, true), (68, true), (88, true), (56, true));
    }

    /// <summary>A row of words, and one as tall as its tallest cell, 80, and its padding.</summary>
    [Fact]
    public void ATablesRows_DrawInTheirMiddle()
    {
        Rows(Draw(new Table(["Name", "Size"], [["a", "1"], ["b", "2"]]), 320)).Should().Equal((44, true), (44, true));

        Rows(Draw(new Table(["Name", "Size"], [["a", "1"]], cellBuilder: (_, column) => column == 0 ? Drawn(80) : new Text("1")), 320))
            .Should().Equal((96, true));
    }

    /// <summary>A cell shorter than the tallest one of its row, in its middle, in a row of a builder's cells and in the headings
    /// a builder draws (#3172).</summary>
    [Fact]
    public void ATablesShorterCell_StandsInTheMiddleOfItsRow()
    {
        var table = new Table(["Photo", "Name"], [["", "Ana"]],
            headerBuilder: column => Drawn(column == 0 ? 40 : 20), cellBuilder: (_, column) => Drawn(column == 0 ? 80 : 20));

        var grids = Walk(Draw(table, 320)).Where(node => node.Source is Grid).ToList();

        grids.Select(grid => grid.Children.Select(cell => cell.Bounds.Y - grid.Bounds.Y)).Should()
            .BeEquivalentTo(new float[][] { [0, 10], [0, 30] }, options => options.WithStrictOrdering());
    }

    /// <summary>What fills a cell is as tall as its row and a stack of a badge stays in the middle (#2829), the numbers the
    /// last case of <c>least-height.spec.ts</c> holds a browser to.</summary>
    [Fact]
    public void WhatFillsATablesCell_IsAsTallAsItsRow()
    {
        static VisualNode Cell(int column, float tall)
        {
            var layered = new Stack();
            layered.Add(Drawn(24));
            return column switch
            {
                0 => Drawn(tall),
                1 => new Box(new BoxStyle { Width = SizeValue.Fixed(20), Height = SizeValue.Fill }),
                _ => layered,
            };
        }
        var table = new Table(["Photo", "State", "Badge"], [["", "", ""]],
            headerBuilder: column => Cell(column, 40), cellBuilder: (_, column) => Cell(column, 80));

        var grids = Walk(Draw(table, 360)).Where(node => node.Source is Grid).ToList();

        grids.Select(grid => string.Join(", ", grid.Children.Select(cell => FormattableString.Invariant(
            $"{cell.Bounds.Y - grid.Bounds.Y} {cell.Bounds.Height}")))).Should().Equal("0 40, 0 40, 8 24", "0 80, 0 80, 28 24");
    }

    /// <summary>A line of words beside words that wrap in their cell, in the middle of what they take (#3172).</summary>
    [Fact]
    public void ALineBesideWordsThatWrap_StandsInTheMiddleOfThem()
    {
        var table = new Table(["Note", "Size"], [["", ""]], cellBuilder: (_, column) => column == 0
            ? new Text("A sentence that needs more than the one line its column has", maxLines: 3)
            : new Text("1"));

        var cells = Walk(Draw(table, 240)).Where(node => node.Source is Grid).ToList()[1].Children;

        cells[0].Bounds.Height.Should().BeGreaterThan(cells[1].Bounds.Height, "the words wrap");
        (cells[1].Bounds.Top + cells[1].Bounds.Bottom).Should().BeApproximately(cells[0].Bounds.Top + cells[0].Bounds.Bottom, 0.01f);
    }

    /// <summary>Each row that states a least height: how tall it is, and whether as much is over what it draws as under.</summary>
    private static List<(float Height, bool Middle)> Rows(LayoutNode root) => Walk(root)
        .Where(node => node.Source is Box { Style.MinHeight: >= 40 })
        .Select(row =>
        {
            var drawn = Walk(row).Where(node => node.Children.Count == 0 && node.Bounds.Height > 0).ToList();
            var over = drawn.Min(node => node.Bounds.Top) - row.Bounds.Top;
            var under = row.Bounds.Bottom - drawn.Max(node => node.Bounds.Bottom);
            return (MathF.Round(row.Bounds.Height), MathF.Abs(over - under) <= 1);
        }).ToList();
}
