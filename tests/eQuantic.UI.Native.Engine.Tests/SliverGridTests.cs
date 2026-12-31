using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A grid is a sliver of a scroll view (#2066): <see cref="SliverGrid"/> lays its tiles out in rows by the
/// <see cref="SliverGridLayout"/> its delegate answers for the width the view hands it, and builds only the whole rows
/// the viewport and its overscan reach. Drawn on Photon here, scrolled as a wheel scrolls it; the browser runs the same
/// transpiled components in <c>sliver-grid.spec.ts</c>, and the delegates' arithmetic is asserted below on its own.
/// </summary>
public class SliverGridTests
{
    private const float Viewport = 400f;

    private static readonly SliverContext Context = new(PhotonTheme.Instance);

    /// <summary>A tile: its words, which the walk below finds it by, and nothing that sizes it.</summary>
    private static VisualNode Tile(string grid, int index) =>
        new Text($"{grid} {index}", TypeRole.BodyM, PhotonTheme.Instance.TextPrimary, maxLines: 1);

    private static VisualNode Item(string list, int index, float extent) =>
        new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(extent) },
            new Text($"{list} {index}", TypeRole.BodyM, PhotonTheme.Instance.TextPrimary, maxLines: 1));

    /// <summary>A host <paramref name="width"/> wide and the viewport tall, holding a view that fills its width, rendered
    /// until the windows have built against the reported viewport.</summary>
    private static PhotonHost Open(float width, params Sliver[] slivers) => Open(width, view => view, slivers);

    private static PhotonHost Open(float width, Func<VisualNode, VisualNode> around, params Sliver[] slivers)
    {
        var view = new CustomScrollView(slivers, height: SizeValue.Fixed(Viewport));
        var host = new PhotonHost(around(view), PhotonTheme.Instance, TestSettings.Light, width, Viewport)
        {
            // A wheel glides over many frames; direct offsets make each frame a pure function of the input.
            SmoothScroll = false,
        };
        host.RenderFrame(new DisplayListBuilder());
        // The realized frame reported the true viewport; the windows build against it.
        host.RenderFrame(new DisplayListBuilder(), 16);
        return host;
    }

    private static void ScrollTo(PhotonHost host, float offset)
    {
        host.ScrollBy(100, 200, 0, offset);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.RenderFrame(new DisplayListBuilder(), 48);
    }

    /// <summary>The laid-out node of every tile or item a sliver built, by its name, in order of index: the box that holds
    /// the words, which is the tile itself.</summary>
    private static List<(int Index, LayoutNode Node)> Laid(PhotonHost host, string name)
    {
        var laid = new List<(int, LayoutNode)>();
        void Walk(LayoutNode node)
        {
            if (node.Source is Text text && text.PlainContent.StartsWith(name + " ", StringComparison.Ordinal))
                laid.Add((int.Parse(text.PlainContent[(name.Length + 1)..], System.Globalization.CultureInfo.InvariantCulture),
                    node.Parent!));
            foreach (var child in node.Children) Walk(child);
        }
        Walk(host.LastFrame!.Root);
        return laid;
    }

    private static IReadOnlyList<int> Built(PhotonHost host, string name) => Laid(host, name).Select(tile => tile.Index).ToList();

    private static float MaxOffset(PhotonHost host) => host.LastFrame!.ScrollRegions.Single().MaxOffset;

    // ---- the window, on Photon -----------------------------------------------------------------

    [Fact]
    public void AGridOfFourColumns_BuildsTheWholeRowsInReach()
    {
        var host = Open(400, new SliverGrid(1000, new SliverGridDelegateWithFixedCrossAxisCount(4, mainAxisExtent: 100),
            i => Tile("Tile", i)));

        ScrollTo(host, 2000);

        // In view, 2000 to 2400: rows 20 to 23. The cache of 250 points widens it to 1750 to 2650: row 17, from 1700,
        // holds 1750, and row 26, from 2600 to 2700, holds the last point before 2650. Whole rows: tiles 68 to 107.
        Built(host, "Tile").Should().Equal(Enumerable.Range(68, 40));
        foreach (var (_, tile) in Laid(host, "Tile"))
        {
            tile.Bounds.Width.Should().BeApproximately(100, 0.01f, "four columns share 400 points");
            tile.Bounds.Height.Should().BeApproximately(100, 0.01f, "the main-axis extent wins over the aspect ratio");
        }
        MaxOffset(host).Should().BeApproximately(25_000 - Viewport, 1f, "250 rows of 100 points, built or not");
    }

    [Fact]
    public void AListFollowedByAGrid_BuildsTheGridsRowsInReach_AtTheMaximumsColumns()
    {
        var host = Open(630,
            new SliverList(100, i => Item("Item", i, 40), itemExtent: 40),
            new SliverGrid(200, new SliverGridDelegateWithMaxCrossAxisExtent(200, mainAxisSpacing: 10, crossAxisSpacing: 10),
                i => Tile("Tile", i)));

        ScrollTo(host, 5600);

        // The list's 4000 points lie above the cache. The grid starts at 4000: four columns of 150 and rows of 160, so
        // its 1600 to 2000 in view and 1350 to 2250 with the cache, rows 8 to 14.
        Built(host, "Item").Should().BeEmpty("the list lies wholly above the cache");
        Built(host, "Tile").Should().Equal(Enumerable.Range(32, 28));
        var tiles = Laid(host, "Tile");
        foreach (var (_, tile) in tiles)
        {
            tile.Bounds.Width.Should().BeApproximately(150, 0.01f, "four tiles and three spacings of 10 fill 630 points");
            tile.Bounds.Height.Should().BeApproximately(150, 0.01f, "a square tile, by the aspect ratio of 1");
        }
        tiles.Select(tile => tile.Node.Bounds.X).Take(4).Should().Equal([0f, 160f, 320f, 480f],
            "the columns stand a stride of 160 apart");
        (tiles[4].Node.Bounds.Y - tiles[0].Node.Bounds.Y).Should().BeApproximately(160, 0.01f, "a row's stride");
        MaxOffset(host).Should().BeApproximately(11_990 - Viewport, 1f, "the list's 4000 and the grid's 50 rows of 160, less the last spacing");
    }

    [Fact]
    public void AGridBelowTheView_BuildsOnlyTheRowTheCacheReaches()
    {
        var host = Open(630,
            new SliverList(10, i => Item("Item", i, 50), itemExtent: 50),
            new SliverGrid(200, new SliverGridDelegateWithMaxCrossAxisExtent(200, mainAxisSpacing: 10, crossAxisSpacing: 10),
                i => Tile("Tile", i)));

        // The cache reaches 650 points: the grid, from 500, has 150 of them, all in its first row.
        Built(host, "Tile").Should().Equal(0, 1, 2, 3);
    }

    [Fact]
    public void TheLastRowIsPartial_AndNoTileIsBuiltPastTheCount()
    {
        var host = Open(400, new SliverGrid(202, new SliverGridDelegateWithFixedCrossAxisCount(4, mainAxisExtent: 100),
            i => Tile("Tile", i)));

        ScrollTo(host, 5100 - Viewport);

        // 51 rows, the last holding tiles 200 and 201.
        Built(host, "Tile").Should().EndWith([200, 201]).And.NotContain(i => i > 201);
        MaxOffset(host).Should().BeApproximately(5100 - Viewport, 1f, "51 rows of 100 points");
    }

    [Fact]
    public void AScrollInsideTheWindow_BuildsNothing()
    {
        var host = Open(400, new SliverGrid(1000, new SliverGridDelegateWithFixedCrossAxisCount(4, mainAxisExtent: 100),
            i => Tile("Tile", i)));
        ScrollTo(host, 2000);
        host.NeedsRender.Should().BeFalse("the grid at rest schedules nothing");

        // The cache spans 1750 to 2650, rows 17 (from 1700) to 26 (to 2700). Ten points keep both edges inside them.
        host.ScrollBy(100, 200, 0, 10);
        host.RenderFrame(new DisplayListBuilder(), 64);

        host.NeedsRender.Should().BeFalse("ten points move pixels, and no row crosses the cache's edge");
    }

    /// <summary>What a server renders: the view's build before any frame has reported its viewport. Across, both build against
    /// the guess of 800 points: four columns of 192.5 and rows of 202.5. Along, a view of a fixed height builds against that
    /// height (#2690), and any other against the guess, each with 250 points of cache.</summary>
    [Theory]
    [InlineData(true, 16)]     // 400 and 250 reach row 3, from 607.5
    [InlineData(false, 24)]    // 800 and 250 reach row 5, from 1012.5
    public void BeforeTheWidthIsReported_TheGridBuildsItsFirstWindowAgainstTheGuess(bool statesItsHeight, int tiles)
    {
        var view = new CustomScrollView(
        [
            new SliverGrid(200, new SliverGridDelegateWithMaxCrossAxisExtent(200, mainAxisSpacing: 10, crossAxisSpacing: 10),
                i => Tile("Tile", i)),
        ],
            height: statesItsHeight ? SizeValue.Fixed(Viewport) : SizeValue.Fill);

        var served = (ScrollView)view.Build(new ComponentContext(PhotonTheme.Instance));
        var grid = Grids(served).Should().ContainSingle().Subject;
        grid.Columns.Should().HaveCount(4);
        grid.Children.Should().HaveCount(tiles, "the served page holds the grid's first window");

        var host = new PhotonHost(view, PhotonTheme.Instance, TestSettings.Light, 630, Viewport) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder(), 16);

        // Reported 630 by 400 at offset 0: rows of 160 to 650 points, rows 0 to 4.
        Built(host, "Tile").Should().Equal(Enumerable.Range(0, 20));
    }

    [Fact]
    public void AFixedCount_ServesItsColumnsWhateverTheWidth()
    {
        var view = new CustomScrollView(
        [
            new SliverGrid(30, new SliverGridDelegateWithFixedCrossAxisCount(3), i => Tile("Tile", i)),
        ],
            height: SizeValue.Fixed(Viewport));

        var served = (ScrollView)view.Build(new ComponentContext(PhotonTheme.Instance));
        Grids(served).Single().Columns.Should().HaveCount(3);

        var host = new PhotonHost(view, PhotonTheme.Instance, TestSettings.Light, 630, Viewport) { SmoothScroll = false };
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder(), 16);
        var tiles = Laid(host, "Tile");
        tiles.Select(tile => tile.Node.Bounds.X).Take(4).Should().Equal([0f, 210f, 420f, 0f], "three columns of 210");
    }

    /// <summary>A tile is exactly the layout's two extents, whatever its builder returns: a child wider and taller than
    /// its tile neither widens its column nor grows its row.</summary>
    [Fact]
    public void ATileIsTheLayoutsExtents_WhateverItsChildAsksFor()
    {
        var host = Open(400, new SliverGrid(8, new SliverGridDelegateWithFixedCrossAxisCount(4, mainAxisExtent: 100),
            i => new Box(new BoxStyle { Width = SizeValue.Fixed(i == 0 ? 300 : 10), Height = SizeValue.Fixed(i == 0 ? 300 : 10) },
                Tile("Tile", i))));

        var boxes = Laid(host, "Tile").Select(tile => tile.Node.Parent!).ToList();

        boxes.Select(tile => tile.Bounds.X).Take(4).Should().Equal([0f, 100f, 200f, 300f], "the wide child moves no column");
        boxes[4].Bounds.Y.Should().BeApproximately(boxes[0].Bounds.Y + 100, 0.01f, "the tall child grows no row");
    }

    /// <summary>A grid made wider at its end draws more columns and fewer rows, so the offset is past the new end until the
    /// scroller brings it back. The rows built are those of the farthest offset there is, in the frame the width is known
    /// in: laid out at the old offset the view stood empty for that frame (found by the review of #2617).</summary>
    [Fact]
    public void AGridMadeWiderAtItsEnd_BuildsTheRowsOfItsNewEnd_InTheSameFrame()
    {
        var host = Open(590, new SliverGrid(600, new SliverGridDelegateWithMaxCrossAxisExtent(150, 10, 10, 4f / 3),
            i => Tile("Tile", i)));
        // Four columns of 105 tall: 150 rows, 17240 points, and the farthest offset is 16840.
        ScrollTo(host, 16_840);
        Built(host, "Tile")[^1].Should().Be(599);

        host.Resize(680, Viewport);
        host.RenderFrame(new DisplayListBuilder(), 80); // draws the old rows at the new width, and reports it
        host.RenderFrame(new DisplayListBuilder(), 96); // builds against it

        // Five columns of 96 tall: 120 rows, 12710 points. The farthest offset is 12310, and its cache starts at 12060, in
        // row 113.
        Built(host, "Tile").Should().Equal(Enumerable.Range(565, 35));
    }

    /// <summary>A delegate that answers whatever it was given, as one an app writes may.</summary>
    private sealed class Answers(SliverGridLayout layout) : SliverGridDelegate
    {
        public override SliverGridLayout GetLayout(SliverConstraints constraints, SliverContext context) => layout;
    }

    /// <summary>A count by division answers no column in a view narrower than a tile, and that was a division by zero in
    /// the arithmetic of the rows, naming nothing.</summary>
    [Theory]
    [InlineData(0, 100f, 100f, "*answered 0 columns*")]
    [InlineData(2, 90f, 100f, "*stride shorter than its tile*")]
    [InlineData(2, 100f, 90f, "*stride shorter than its tile*")]
    public void ALayoutNoGridCanDraw_IsRefused_SayingWhatTheDelegateAnswered(int columns, float mainStride, float crossStride, string said)
    {
        var grid = new SliverGrid(9, new Answers(new SliverGridLayout(columns, mainStride, crossStride, 100, 100)), i => Tile("Tile", i));
        var constraints = new SliverConstraints(0, 0, 400, 650, 400, 250, 150);

        grid.Invoking(sliver => sliver.Layout(constraints, Context)).Should().Throw<InvalidOperationException>().WithMessage(said);
        grid.Invoking(sliver => sliver.Build(constraints, Context)).Should().Throw<InvalidOperationException>().WithMessage(said);
    }

    /// <summary>Right to left, Photon draws the grid's rows as it draws them left to right: tile 0 at the left. The web's
    /// grid starts a row at its reading start, on the right, and Photon will when its layout follows the text direction
    /// (#197, whose "done when" this pin is the test of). No Photon layout mirrors yet, <c>Grid</c>'s included
    /// (<c>MeasureVisitor.MeasureGrid</c> places its columns from the left), as <c>TextDirectionPhotonTests</c> states;
    /// the sliver adds no direction of its own. Measured on 2026-12-19: tile 0 at x 0.</summary>
    [Fact]
    public void RightToLeft_PhotonDrawsTheRowsAsItDoesLeftToRight_Until197()
    {
        var host = Open(400, view => new Directionality(TextDirection.RightToLeft, view),
            new SliverGrid(8, new SliverGridDelegateWithFixedCrossAxisCount(4, mainAxisExtent: 100), i => Tile("Tile", i)));

        var tiles = Laid(host, "Tile");

        tiles[0].Node.Bounds.X.Should().BeApproximately(0, 0.01f, "Photon lays no row out right to left before #197");
        tiles[3].Node.Bounds.X.Should().BeApproximately(300, 0.01f);
    }

    private static List<Grid> Grids(VisualNode node)
    {
        var found = new List<Grid>();
        void Walk(VisualNode at)
        {
            switch (at)
            {
                case Grid grid: found.Add(grid); break;
                case ScrollView scroll: Walk(scroll.Child); break;
                case Column column: foreach (var child in column.Children) Walk(child); break;
            }
        }
        Walk(node);
        return found;
    }

    // ---- the arithmetic on its own -------------------------------------------------------------

    private static SliverConstraints Across(float width, float offset = 0) =>
        new(offset, 0, Viewport, Viewport + 250, Viewport, 250, width);

    [Theory]
    // The maximum is a maximum, spacing included: four of 150, where ceil(630 / 210) draws three of 203.33 and a
    // minimum of 200 three.
    [InlineData(630f, 200f, 10f, 4, 150f)]
    // A width the maximum divides exactly, and one narrower than a tile.
    [InlineData(620f, 200f, 10f, 3, 200f)]
    [InlineData(150f, 200f, 10f, 1, 150f)]
    // A single quotient a hair above 3 would add a column: in single precision it is 3.
    [InlineData(300.3f, 100.1f, 0f, 3, 100.1f)]
    [InlineData(1000f, 180f, 16f, 6, 153.33333f)]
    [InlineData(0f, 200f, 0f, 1, 0f)]
    public void TheMaximumExtentDelegate_CountsTheFewestColumnsNoWiderThanTheMaximum(
        float width, float maximum, float spacing, int columns, float tile)
    {
        var layout = new SliverGridDelegateWithMaxCrossAxisExtent(maximum, crossAxisSpacing: spacing)
            .GetLayout(Across(width), Context);

        layout.CrossAxisCount.Should().Be(columns);
        layout.ChildCrossAxisExtent.Should().Be(tile);
        layout.CrossAxisStride.Should().Be(tile + spacing);
    }

    [Fact]
    public void AMainAxisExtent_WinsOverTheAspectRatio()
    {
        var byRatio = new SliverGridDelegateWithFixedCrossAxisCount(3, crossAxisSpacing: 12, childAspectRatio: 0.75f)
            .GetLayout(Across(600), Context);
        var stated = new SliverGridDelegateWithFixedCrossAxisCount(3, crossAxisSpacing: 12, childAspectRatio: 0.75f,
            mainAxisExtent: 120).GetLayout(Across(600), Context);

        (byRatio.ChildCrossAxisExtent, byRatio.ChildMainAxisExtent).Should().Be((192f, 256f));
        (stated.ChildCrossAxisExtent, stated.ChildMainAxisExtent).Should().Be((192f, 120f));
    }

    [Fact]
    public void TheDelegates_TakeFlutterDefaults()
    {
        var layout = new SliverGridDelegateWithFixedCrossAxisCount(4).GetLayout(Across(400), Context);

        layout.Should().Be(new SliverGridLayout(4, 100, 100, 100, 100), "no spacing and square tiles");
    }

    [Fact]
    public void AGridsGeometry_IsItsRows_ByArithmetic()
    {
        var grid = new SliverGrid(1000, new SliverGridDelegateWithFixedCrossAxisCount(4, mainAxisExtent: 100), _ => new Text("tile"));

        grid.Layout(Across(400, 2000), Context).Should().Be(new SliverGeometry(25_000, 400, 68, 107));
        grid.Layout(Across(400, 30_000), Context).Should().Be(new SliverGeometry(25_000, 0),
            "a grid scrolled past builds nothing and shows nothing");
        new SliverGrid(0, new SliverGridDelegateWithFixedCrossAxisCount(4), _ => new Text("tile"))
            .Layout(Across(400), Context).Should().Be(new SliverGeometry(0, 0), "no tile, no extent");
    }

    [Fact]
    public void AGridWithNoWidth_OrNoStride_BuildsNothing()
    {
        var byRatio = new SliverGrid(100, new SliverGridDelegateWithMaxCrossAxisExtent(200), _ => new Text("tile"));
        var stated = new SliverGrid(100, new SliverGridDelegateWithFixedCrossAxisCount(4, mainAxisExtent: 100), _ => new Text("tile"));

        // No width: a tile of no width has no height by its ratio, so no stride.
        byRatio.Layout(Across(0), Context).Should().Be(new SliverGeometry(0, 0));
        // A stated height keeps the extent whole, and no column has the width to be built in.
        stated.Layout(Across(0), Context).Should().Be(new SliverGeometry(2500, 400));
        ((Column)stated.Build(Across(0), Context)).Children.Should().ContainSingle().Which.Should().BeOfType<Spacer>();
    }

    [Fact]
    public void TheBuiltRows_AndTheSpacersAroundThem_SumToTheScrollExtent()
    {
        var grid = new SliverGrid(200, new SliverGridDelegateWithMaxCrossAxisExtent(200, mainAxisSpacing: 10, crossAxisSpacing: 10),
            _ => new Text("tile"));

        var built = (Column)grid.Build(Across(630, 1600), Context);

        // Rows 8 to 14: 1280 before them, seven rows of 150 with six spacings of 10 between them, 35 rows after, each a
        // stride of 160, the spacing after the seventh row included.
        built.Children.Should().HaveCount(3);
        built.Children[0].Should().BeOfType<Spacer>().Which.FixedLength.Should().Be((Space)1280);
        var tiles = built.Children[1].Should().BeOfType<Grid>().Subject;
        built.Children[2].Should().BeOfType<Spacer>().Which.FixedLength.Should().Be((Space)(35 * 160));
        tiles.Columns.Should().Equal(GridTrack.Repeat(4, GridTrack.Flex()), "equal flexible tracks the target divides");
        (tiles.Gap, tiles.RowGap).Should().Be(((Space)10, (Space?)10));
        tiles.Children.Should().HaveCount(28);
        tiles.Children.Should().AllSatisfy(tile => tile.Should().BeOfType<Box>().Which.Style.Height.Should().Be(SizeValue.Fixed(150)));
        (1280 + 7 * 150 + 6 * 10 + 35 * 160).Should().Be((int)grid.Layout(Across(630, 1600), Context).ScrollExtent,
            "the spacers and the built rows are the grid's whole extent");
    }

    [Fact]
    public void ADelegateThatCannotLayOut_IsRefusedWhereItIsWritten()
    {
        FluentActions.Invoking(() => new SliverGridDelegateWithFixedCrossAxisCount(0))
            .Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("crossAxisCount");
        FluentActions.Invoking(() => new SliverGridDelegateWithFixedCrossAxisCount(3, childAspectRatio: 0))
            .Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("childAspectRatio");
        FluentActions.Invoking(() => new SliverGridDelegateWithMaxCrossAxisExtent(0))
            .Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("maxCrossAxisExtent");
        FluentActions.Invoking(() => new SliverGridDelegateWithMaxCrossAxisExtent(200, mainAxisSpacing: -1))
            .Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("mainAxisSpacing");
        FluentActions.Invoking(() => new SliverGridDelegateWithMaxCrossAxisExtent(200, crossAxisSpacing: float.NaN))
            .Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("crossAxisSpacing");
        FluentActions.Invoking(() => new SliverGridDelegateWithFixedCrossAxisCount(3, childAspectRatio: float.PositiveInfinity))
            .Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("childAspectRatio");
        FluentActions.Invoking(() => new SliverGridDelegateWithFixedCrossAxisCount(3, mainAxisExtent: -1))
            .Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("mainAxisExtent");
        FluentActions.Invoking(() => new SliverGridDelegateWithFixedCrossAxisCount(3, mainAxisExtent: float.NaN))
            .Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("mainAxisExtent");
        FluentActions.Invoking(() => new SliverGrid(-1, new SliverGridDelegateWithFixedCrossAxisCount(3), _ => new Text("tile")))
            .Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("count");
    }
}
