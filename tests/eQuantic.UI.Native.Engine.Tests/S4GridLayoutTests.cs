using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Spec S4 — the grid track-sizing pass: fixed/flex/auto tracks, auto-flow with span clamping,
/// rows sized to their tallest cell.
/// </summary>
public class S4GridLayoutTests
{
    private static Box Cell(float h = 24, float? w = null) => new(new BoxStyle
    {
        Width = w is { } fixedW ? fixedW : SizeValue.Fill,
        Height = h,
        Background = new ColorToken(Color.FromRgb(0x88, 0x88, 0x88)),
    });

    private static LayoutNode Layout(Grid grid, float w = 320, float h = 400) =>
        LayoutEngine.Layout(grid, w, h, new LayoutContext(PhotonTheme.Instance, new ApproximateTextMeasurer()));

    [Fact]
    public void FlexTracks_ShareTheLeftover_ByWeight()
    {
        // 320 avail: fixed 100 + gap 2×10 = 120 used → 200 leftover; flex 1:3 → 50 / 150.
        var grid = new Grid([GridTrack.Flex(1), GridTrack.Flex(3), GridTrack.Fixed(100)], gap: 10)
        {
            Width = SizeValue.Fill,
        };
        grid.Add(Cell()); grid.Add(Cell()); grid.Add(Cell());

        var node = Layout(grid);

        node.Children[0].Bounds.Width.Should().Be(50);
        node.Children[1].Bounds.Width.Should().Be(150);
        node.Children[1].Bounds.X.Should().Be(60, "50 + 10 gap");
        node.Children[2].Bounds.Width.Should().Be(100);
    }

    /// <summary>An item shorter than its row stands where <see cref="Grid.Cross"/> says, in each row by that row's own height: 24
    /// in a row of 80 and in a row of 40, 10 apart (#3172). What is as tall as its row, or a row of one height, does not
    /// move.</summary>
    [Theory]
    [InlineData(CrossAlign.Stretch, 0, 90)]
    [InlineData(CrossAlign.Start, 0, 90)]
    [InlineData(CrossAlign.Center, 28, 98)]
    [InlineData(CrossAlign.End, 56, 106)]
    public void Cross_PlacesAnItemShorterThanItsRow(CrossAlign cross, float first, float second)
    {
        var grid = new Grid([GridTrack.Flex(), GridTrack.Flex()], gap: 0, rowGap: 10, cross: cross) { Width = SizeValue.Fill };
        grid.Add(Cell(80)); grid.Add(Cell()); grid.Add(Cell()); grid.Add(Cell(40)); grid.Add(Cell()); grid.Add(Cell());

        var node = Layout(grid);

        node.Children.Select(cell => cell.Bounds.Y).Should().Equal(0, first, second, 90, 140, 140);
        node.Children.Select(cell => cell.Bounds.Height).Should().Equal(80, 24, 24, 40, 24, 24);
        node.Bounds.Height.Should().Be(164);
    }

    /// <summary>A grid taller than its rows shares the rest equally among them, as CSS does, so an item stands where the web puts
    /// it (#3172): stated, filled or a line's, the height is known before its rows. The browser's numbers are
    /// <c>least-height.spec.ts</c>'s.</summary>
    [Theory]
    [InlineData(CrossAlign.Stretch, 0, 105)]
    [InlineData(CrossAlign.Center, 35.5f, 140.5f)]
    [InlineData(CrossAlign.End, 71, 176)]
    public void AGridTallerThanItsRows_SharesTheRestAmongThem(CrossAlign cross, float first, float second)
    {
        Grid Tall(SizeValue height)
        {
            var grid = new Grid([GridTrack.Flex()], gap: 10, cross: cross) { Width = 100, Height = height };
            grid.Add(Cell()); grid.Add(Cell());
            return grid;
        }
        var line = new Row(gap: 0) { Width = SizeValue.Fill, Height = 200, Cross = CrossAlign.Stretch };
        line.Add(Tall(default));

        foreach (var grid in new[]
                 {
                     Layout(Tall(200)), Layout(Tall(SizeValue.Fill), h: 200),
                     LayoutEngine.Layout(line, 320, 400, new LayoutContext(PhotonTheme.Instance, new ApproximateTextMeasurer())).Children[0],
                 })
        {
            grid.Children.Select(cell => cell.Bounds.Y - grid.Bounds.Y).Should().Equal(first, second);
            grid.Bounds.Height.Should().Be(200);
        }
    }

    /// <summary>A flexible column whose share is under its minimum is its minimum, and the others share what is then left, until
    /// every share holds: 300 among three is 100 each, 50 each once the first took 200, and 40 for the second once the third
    /// took 60. Minimums that do not fit overflow (#2722).</summary>
    [Theory]
    [InlineData(300, 200, 0, 60, 200, 40, 60)]
    [InlineData(300, 60, 60, 60, 100, 100, 100)]
    [InlineData(100, 64, 64, 0, 64, 64, 0)]
    public void AFlexTrack_IsItsMinimumAtLeast(float width, float first, float second, float third,
        float expectedFirst, float expectedSecond, float expectedThird)
    {
        var grid = new Grid([GridTrack.Flex(1, first), GridTrack.Flex(1, second), GridTrack.Flex(1, third)], gap: 0)
        {
            Width = SizeValue.Fill,
        };
        grid.Add(Cell()); grid.Add(Cell()); grid.Add(Cell());

        var node = Layout(grid, width);

        node.Children.Select(cell => cell.Bounds.Width).Should().Equal(expectedFirst, expectedSecond, expectedThird);
        node.Children[2].Bounds.X.Should().Be(expectedFirst + expectedSecond);
    }

    /// <summary>Weights under 1 share the whole of what a held column leaves: 236 by 0.5 and 0.3. A browser is given the same
    /// proportions in weights of 1 and more (<c>wide-table.spec.ts</c>), since it would leave a fifth of it to no column (#2722).</summary>
    [Fact]
    public void FlexTracks_OfWeightsUnderOne_ShareAllThatAHeldOneLeaves()
    {
        var grid = new Grid([GridTrack.Flex(0.5f, 64), GridTrack.Flex(0.3f, 64), GridTrack.Flex(0.2f, 64)], gap: 0) { Width = SizeValue.Fill };
        grid.Add(Cell()); grid.Add(Cell()); grid.Add(Cell());

        var widths = Layout(grid, 300).Children.Select(cell => cell.Bounds.Width).ToArray();

        widths[0].Should().BeApproximately(147.5f, 0.01f);
        widths[1].Should().BeApproximately(88.5f, 0.01f);
        widths[2].Should().Be(64);
    }

    /// <summary>In a width with no bound there is nothing to share, and a flexible column is its minimum.</summary>
    [Fact]
    public void AFlexTrack_IsItsMinimum_WhereTheWidthHasNoBound()
    {
        var grid = new Grid([GridTrack.Fixed(80), GridTrack.Flex(1, 64), GridTrack.Flex()], gap: 0);
        grid.Add(Cell()); grid.Add(Cell()); grid.Add(Cell());

        var node = LayoutEngine.Layout(new ScrollView(grid, ScrollAxis.Horizontal), 100, 400,
            new LayoutContext(PhotonTheme.Instance, new ApproximateTextMeasurer())).Children[0];

        node.Children.Select(cell => cell.Bounds.Width).Should().Equal(80, 64, 0);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NaN)]
    public void AFlexTrack_RefusesAMinimumThatIsNoWidth(float min)
    {
        var act = () => GridTrack.Flex(1, min);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("min");
    }

    /// <summary>An auto-fill track repeats as often as fits: 820dp with a 10dp gap holds three
    /// tracks of at least 210 ((820 + 10) / 220 = 3.77), each 266.67 — the web's auto-fill.</summary>
    [Fact]
    public void AutoFill_RepeatsAsOftenAsFits_AndSharesTheRest()
    {
        var grid = new Grid([GridTrack.AutoFill(210)], gap: 10) { Width = SizeValue.Fill };
        for (var i = 0; i < 4; i++) grid.Add(Cell());

        var node = Layout(grid, w: 820);

        node.Children[0].Bounds.Width.Should().BeApproximately(266.67f, 0.01f);
        node.Children[2].Bounds.X.Should().BeApproximately(553.33f, 0.01f, "two tracks and two gaps in");
        node.Children[3].Bounds.Y.Should().BeGreaterThan(node.Children[0].Bounds.Y, "the fourth wraps to a second row");
    }

    /// <summary>Narrower than one track is still one track, as wide as the grid.</summary>
    [Fact]
    public void AutoFill_NarrowerThanOneTrack_IsOneColumn()
    {
        var grid = new Grid([GridTrack.AutoFill(210)], gap: 10) { Width = SizeValue.Fill };
        grid.Add(Cell()); grid.Add(Cell());

        var node = Layout(grid, w: 150);

        node.Children[0].Bounds.Width.Should().Be(150);
        node.Children[1].Bounds.Y.Should().BeGreaterThan(0, "one column: the second cell is on the next row");
    }

    /// <summary>A weight of 0 or less has no meaning both targets share, so the track refuses it.</summary>
    [Theory]
    [InlineData(0f)]
    [InlineData(0.5f)]
    [InlineData(-1f)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NaN)]
    public void AutoFill_RefusesAWeightThatIsNotPositive(float weight)
    {
        var act = () => GridTrack.AutoFill(210, weight);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("weight");
    }

    /// <summary>
    /// An infinite minimum is `Infinitypx` on the web and NaN tracks on Photon, and one under a dp a
    /// track count no layout means: refused.
    /// </summary>
    [Theory]
    [InlineData(float.PositiveInfinity)]
    [InlineData(0.000001f)]
    [InlineData(0.5f)]
    public void AutoFill_RefusesAMinimumUnderADpOrInfinite(float min)
    {
        var act = () => GridTrack.AutoFill(min);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("min");
    }

    [Fact]
    public void AutoFlow_WrapsRows_AndSpansClamp()
    {
        var grid = new Grid(GridTrack.Repeat(2, GridTrack.Flex()), gap: 8) { Width = SizeValue.Fill };
        grid.Add(Cell(h: 30));
        grid.Add(Cell(h: 50));
        grid.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 20 }) { GridSpan = 2 });

        var node = Layout(grid, 208);

        node.Children[0].Bounds.Y.Should().Be(0);
        node.Children[1].Bounds.Y.Should().Be(0);
        node.Children[2].Bounds.Y.Should().Be(50 + 8, "row 1 is its tallest cell (50) + rowGap");
        node.Children[2].Bounds.Width.Should().Be(208, "the span covers both 100dp tracks + the 8 gap");
        node.Bounds.Height.Should().Be(50 + 8 + 20);
    }

    [Fact]
    public void AutoTrack_SizesToItsWidestItem()
    {
        var grid = new Grid([GridTrack.Auto, GridTrack.Flex()], gap: 0) { Width = SizeValue.Fill };
        grid.Add(Cell(w: 72));
        grid.Add(Cell());

        var node = Layout(grid, 300);

        node.Children[0].Bounds.Width.Should().Be(72);
        node.Children[1].Bounds.X.Should().Be(72);
        node.Children[1].Bounds.Width.Should().Be(228);
    }

    [Theory]
    [InlineData(ThemeMode.Light, "s4-grid-light")]
    [InlineData(ThemeMode.Dark, "s4-grid-dark")]
    public void GridGallery_RendersThePhotonPixels(ThemeMode mode, string golden)
    {
        var grid = new Grid(GridTrack.Repeat(3, GridTrack.Flex()), gap: Space.S2)
        {
            Width = SizeValue.Fill,
            Padding = EdgeInsets.All(Space.S3),
        };
        grid.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 40, Background = new ColorToken(Color.FromRgb(0x3A, 0x6E, 0xA5)), CornerRadius = new CornerRadii(Radius.Md) }) { GridSpan = 2 });
        grid.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 40, Background = new ColorToken(Color.FromRgb(0xB0, 0x5A, 0x2B)), CornerRadius = new CornerRadii(Radius.Md) }));
        for (var i = 0; i < 3; i++)
            grid.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 28, Background = new ColorToken(Color.FromRgb(0x4E, 0x7A, 0x52)), CornerRadius = new CornerRadii(Radius.Sm) }));

        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(280, 140);
        var host = new PhotonHost(grid, PhotonTheme.Instance, TestSettings.In(mode), 280, 140);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        backend.Render(builder.Build(), surface);

        GoldenImage.Match(surface, golden);
    }
}
