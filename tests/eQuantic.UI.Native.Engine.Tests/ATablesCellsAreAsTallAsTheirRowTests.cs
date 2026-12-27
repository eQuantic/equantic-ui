using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A table's row states its least height, and its cells are that tall on Photon, so what they draw stands in the row's
/// middle (#2824), as <c>tests/e2e/tests/table-cells.spec.ts</c> proves it in a browser. The cells were as tall as the
/// tallest of them and stood at the row's top. In a row whose tallest cell is taller than that least height the grid
/// stretches the others (#2829).
/// </summary>
public class ATablesCellsAreAsTallAsTheirRowTests
{
    private static readonly DataColumn[] Columns =
    [
        new("Customer", GridTrack.Flex()),
        new("Paid", GridTrack.Fixed(120), TextAlignment.Center),
        new("Amount", GridTrack.Fixed(140), TextAlignment.End),
    ];

    private static DataTable Table(TableTheme? style = null) => new(Columns,
    [
        new DataRow("words", [new Text("Ana"), new Text("Yes"), new Text("$80.00")]),
        new DataRow("controls", [new Text("Ana"), new Checkbox(true, () => { }, label: "Paid"), new Text("$80.00")]),
        new DataRow("short", [new Text("Ana")]),
    ])
    {
        Selection = new HashSet<string> { "words" },
        OnToggleRow = _ => { },
        OnToggleAll = () => { },
        PendingRows = 1,
        Style = style,
    };

    private static IEnumerable<LayoutNode> Walk(LayoutNode node) => node.Children.SelectMany(Walk).Prepend(node);

    private static RealizeResult Draw(VisualNode root) =>
        new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, 600, 600).RenderFrame(new DisplayListBuilder(), 0);

    /// <summary>The rows under the headings, each the box that draws it and the grid of its cells.</summary>
    private static List<(LayoutNode Box, LayoutNode Grid)> RowsOf(LayoutNode root) => Walk(root)
        .Where(node => node.Source is Box { Style.MinHeight: > 0, Child: Grid })
        .Select(box => (box, box.Children.Single())).ToList();

    /// <summary>The theme's 52 and its border of 1, a taller row with no border, and a border that takes more of the row.</summary>
    [Theory]
    [InlineData(null, null, 52, 1)]
    [InlineData(72f, 0f, 72, 0)]
    [InlineData(60f, 3f, 60, 3)]
    public void EveryCell_IsAsTallAsItsRow_AndWhatItDrawsStandsInItsMiddle(float? rowHeight, float? border, float height, float drawn)
    {
        var style = rowHeight is null && border is null ? null : new TableTheme { DataRowHeight = rowHeight, BorderWidth = border };

        var rows = RowsOf(Draw(Table(style)).Root);

        rows.Should().HaveCount(4, "three rows of data and the pending one");
        foreach (var (box, grid) in rows)
        {
            box.Bounds.Height.Should().BeApproximately(height, 0.01f, "the row is as tall as its theme says");
            grid.Children.Should().HaveCount(4, "the selection column's cell and one for each column");
            foreach (var cell in grid.Children)
            {
                cell.Bounds.Top.Should().BeApproximately(box.Bounds.Top + drawn, 0.01f, "a cell starts at its row's border");
                cell.Bounds.Bottom.Should().BeApproximately(box.Bounds.Bottom - drawn, 0.01f, "and ends at it");
                var content = cell.Children.Single().Children.Single();
                content.Bounds.Center.Y.Should().BeApproximately(box.Bounds.Center.Y, 0.01f, "what it draws stands in the middle");
            }
        }
    }

    /// <summary>A cell cuts what it draws (#2681), a control's touch target with it: 40 tall, it left a checkbox 40 of its 48.</summary>
    [Fact]
    public void ACheckboxInACell_KeepsItsWholeTouchTarget()
    {
        var frame = Draw(Table());
        var cell = RowsOf(frame.Root)[1].Grid.Children[2].Bounds;

        var target = frame.HitRegions.First(region => region.Bounds.Contains(cell.Center)).Bounds;

        target.Height.Should().Be(Touch.MinTarget);
        target.Center.Y.Should().BeApproximately(cell.Center.Y, 0.01f);
    }

    /// <summary>A control taller than what the row leaves makes its row taller, the least height being a floor, and the row's
    /// other cells as tall as it, with what they draw in their middle (#2829).</summary>
    [Fact]
    public void ACellTallerThanTheRowsLeastHeight_MakesItsRowTaller()
    {
        var tall = new Box(new BoxStyle { Width = SizeValue.Fixed(20), Height = SizeValue.Fixed(80) });
        var table = new DataTable(Columns, [new DataRow("tall", [new Text("Ana"), tall, new Text("$80.00")])]);

        var (box, grid) = RowsOf(Draw(table).Root).Single();

        // 80, the cell's inset of 8 on each side and the row's border of 1.
        box.Bounds.Height.Should().BeApproximately(98, 0.01f);
        foreach (var cell in grid.Children)
        {
            cell.Bounds.Height.Should().BeApproximately(96, 0.01f);
            cell.Children.Single().Children.Single().Bounds.Center.Y.Should().BeApproximately(box.Bounds.Center.Y, 0.01f);
        }
    }
}
