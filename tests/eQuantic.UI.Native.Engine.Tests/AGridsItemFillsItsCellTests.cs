using System.Runtime.CompilerServices;
using System.Text.Json;
using eQuantic.Console;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A <c>Grid</c>'s item is as wide as the columns it spans and as tall as its row unless it states a size, and what a grid
/// of a known size has left is shared by its automatic columns and by its rows (#2829). Photon left an item with no size at
/// its content in a corner of its cell, and a grid's own spare room empty after its tracks, where CSS stretches all of them.
/// <para>
/// The cases are the dashboard's own <see cref="CellsScreen"/>, compiled in, and what each measures is written ONCE, in
/// <c>tests/e2e/fixtures/grid-cells.json</c>, which the browser is held to over the same page in
/// <c>tests/e2e/tests/grid-cells.spec.ts</c>.
/// </para>
/// </summary>
public class AGridsItemFillsItsCellTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static readonly JsonElement Table = Load();

    private static JsonElement Load([CallerFilePath] string sourcePath = "")
    {
        var path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "e2e", "fixtures", "grid-cells.json"));
        return JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("cases").Clone();
    }

    public static TheoryData<string> Cases() => [.. CellsScreen.Cases];

    /// <summary>The painted boxes of a case, each as left, top, width and height from the frame's corner.</summary>
    private static string[] Painted(string name)
    {
        var host = new PhotonHost(new CellsScreen(), Theme, TestSettings.Light, 900, 4000);
        host.RenderFrame(new DisplayListBuilder());
        var root = host.RenderFrame(new DisplayListBuilder(), 16).Root;
        var frames = Descendants(root).Where(node => node.Source is Box box
            && box.Style.Width == (SizeValue)CellsScreen.FrameWidth && box.Style.Height == (SizeValue)CellsScreen.FrameHeight).ToList();
        frames.Should().HaveCount(CellsScreen.Cases.Length, "each case is one frame");

        var frame = frames[Array.IndexOf(CellsScreen.Cases, name)];
        return [.. Outermost(frame).Select(node => FormattableString.Invariant(
            $"{node.Bounds.X - frame.Bounds.X:0.#} {node.Bounds.Y - frame.Bounds.Y:0.#} {node.Bounds.Width:0.#} {node.Bounds.Height:0.#}"))];
    }

    private static bool IsPainted(LayoutNode node) => node.Source is Box box && box.Style.Background == Theme.TextPrimary;

    private static IEnumerable<LayoutNode> Outermost(LayoutNode node) =>
        node.Children.SelectMany(child => IsPainted(child) ? [child] : Outermost(child));

    private static IEnumerable<LayoutNode> Descendants(LayoutNode node) =>
        node.Children.SelectMany(child => Descendants(child).Prepend(child));

    [Theory]
    [MemberData(nameof(Cases))]
    public void AnItem_IsWhereTheTableSaysItIs(string name)
    {
        var expected = Table.GetProperty(name).EnumerateArray().Select(box => box.GetString()!).ToArray();

        Painted(name).Should().Equal(expected, $"{name}: left, top, width and height in a frame of 240 by 160");
    }

    [Fact]
    public void TheTable_HoldsEachCaseOnce() =>
        Table.EnumerateObject().Select(entry => entry.Name).Should().Equal(CellsScreen.Cases);

    /// <summary>
    /// A control or a hoverable in a row taller than it takes the row's height with what it holds, as Photon's own row gives
    /// it to it. The web gives the box inside it the width alone (#2714), so this half is asked of Photon only.
    /// </summary>
    [Theory]
    [InlineData("a pressable", 100f)]
    [InlineData("a link", 100f)]
    [InlineData("a hoverable", 100f)]
    [InlineData("a pressable around a fixed box", 24f)]
    public void AControl_TakesItsRowWithWhatItHolds(string what, float height)
    {
        var content = new Box(new BoxStyle { Width = 60, Height = 24 });
        var box = what.EndsWith("fixed box", StringComparison.Ordinal) ? content : new Box(new BoxStyle(), content);
        VisualNode control = what switch
        {
            "a link" => new Link("/", box),
            "a hoverable" => new Hoverable(box, _ => { }),
            _ => new Pressable(box, () => { }),
        };
        var grid = Cells(new Box(new BoxStyle { Width = 40, Height = 100 }), control);

        var laid = Lay(grid, ApproximateTextMeasurer.Instance).Children[1];

        laid.Children[0].Bounds.Height.Should().Be(height);
        laid.Children[0].Bounds.Width.Should().Be(height == 100f ? 120f : 60f);
    }

    /// <summary>
    /// A control around a text is as tall as its row however many components and wrappers are around it: a text sizes itself
    /// to its lines, and the control under a component kept them, so a press under the words reached nothing.
    /// </summary>
    [Theory]
    [InlineData("alone")]
    [InlineData("in a component")]
    [InlineData("in a component in a hoverable")]
    public void AControlAroundAText_AnswersOverItsWholeRow(string where)
    {
        var press = new Pressable(new Text("Ana", TypeRole.BodyM), () => { });
        VisualNode item = where switch
        {
            "in a component" => new Held(press),
            "in a component in a hoverable" => new Hoverable(new Held(press), _ => { }),
            _ => press,
        };
        var grid = Cells(new Box(new BoxStyle { Width = 40, Height = 100 }), item);

        var laid = Lay(grid, ApproximateTextMeasurer.Instance);

        Descendants(laid).Single(node => node.Source is Pressable).Bounds.Height.Should().Be(100f);
    }

    private sealed class Held(VisualNode child) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => child;
    }

    /// <summary>
    /// A box of an aspect that states no size is as wide as it is given and derives its height, in a column and in a box as in
    /// a cell, and it makes its row as tall as it comes out.
    /// </summary>
    [Theory]
    [InlineData("a column", 240f, 120f)]
    [InlineData("a box", 240f, 120f)]
    [InlineData("a cell beside a shorter item", 120f, 60f)]
    public void ABoxOfAnAspectAlone_DerivesItsHeightFromTheWidthItIsGiven(string where, float width, float height)
    {
        var ratio = new Box(new BoxStyle { AspectRatio = 2 }, new Box(new BoxStyle { Width = 60, Height = 24 }));
        var column = new Column { Width = SizeValue.Fill };
        if (where == "a column") column.Add(ratio);
        VisualNode root = where switch
        {
            "a column" => column,
            "a box" => new Box(new BoxStyle { Width = SizeValue.Fill }, ratio),
            _ => Cells(new Box(new BoxStyle { Width = 40, Height = 40 }), ratio),
        };

        var laid = Lay(root, ApproximateTextMeasurer.Instance);

        var box = Descendants(laid).Single(node => node.Source == ratio);
        (box.Bounds.Width, box.Bounds.Height).Should().Be((width, height));
        laid.Bounds.Height.Should().Be(height);
    }

    /// <summary>
    /// The rows of a <see cref="Navigable"/>, a calendar's weeks, are as tall as they come out in a cell taller than they
    /// are: the height is the group's, and each of them would take the whole of it.
    /// </summary>
    [Fact]
    public void TheRowsOfANavigable_KeepTheirHeights()
    {
        static VisualNode Week()
        {
            var week = new Row();
            week.Add(new Box(new BoxStyle { Width = 60, Height = 24 }));
            return week;
        }
        var grid = Cells(new Box(new BoxStyle { Width = 40, Height = 100 }), new Navigable(_ => { }, [Week(), Week()], "days"));

        var laid = Lay(grid, ApproximateTextMeasurer.Instance).Children[1];

        laid.Bounds.Height.Should().Be(100f);
        laid.Children.Select(week => week.Bounds.Height).Should().Equal(24f, 24f);
        laid.Children.Select(week => week.Bounds.Y - laid.Bounds.Y).Should().Equal(0f, 24f);
    }

    /// <summary>
    /// The row's height is known once every item of it is, and an item that would come out the same is not measured again:
    /// where all of them are as tall as their rows, and where the ones that are shorter are text, each is measured once.
    /// </summary>
    [Theory]
    [InlineData("cards of one height", 200)]
    [InlineData("text of one line and of two", 200)]
    [InlineData("one short card in every row of four", 250)]
    public void AnItem_IsMeasuredAgainOnlyWhereItsRowChangesIt(string what, int measures)
    {
        const int Items = 200;
        var measurer = new CountingMeasurer();
        VisualNode Item(int i) => what switch
        {
            "text of one line and of two" => new Text(i % 2 == 0 ? "one" : "one two three four five six seven eight nine ten", TypeRole.BodyM),
            "one short card in every row of four" => new Box(new BoxStyle { Padding = EdgeInsets.All(i % 4 == 0 ? 0 : 8) }, new Text("card", TypeRole.BodyM)),
            _ => new Box(new BoxStyle { Padding = EdgeInsets.All(8) }, new Text("card", TypeRole.BodyM)),
        };
        var grid = new Grid(GridTrack.Repeat(4, GridTrack.Flex()), gap: 0) { Width = SizeValue.Fill };
        for (var i = 0; i < Items; i++) grid.Add(Item(i));

        Lay(grid, measurer);

        measurer.Count.Should().Be(measures);
    }

    private static Grid Cells(params VisualNode[] items)
    {
        var grid = new Grid(GridTrack.Repeat(2, GridTrack.Flex()), gap: 0) { Width = SizeValue.Fill };
        foreach (var item in items) grid.Add(item);
        return grid;
    }

    private static LayoutNode Lay(VisualNode node, ITextMeasurer measurer) =>
        LayoutEngine.Layout(node, 240, 4000, new LayoutContext(Theme, measurer));

    private sealed class CountingMeasurer : ITextMeasurer
    {
        public int Count { get; private set; }

        public TextMeasurement Measure(string text, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines)
        {
            Count++;
            return ApproximateTextMeasurer.Instance.Measure(text, style, typeScale, maxWidth, maxLines);
        }
    }
}
