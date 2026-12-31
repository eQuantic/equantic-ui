using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A vertical wheel goes to what scrolls vertically under the pointer, and to a horizontal view only where nothing around
/// it or inside it does (#2761). The host asked the topmost view first, and a horizontal one took the vertical movement, so
/// code wider than its view went sideways to its end before it moved down.
/// </summary>
public class VerticalWheelTests
{
    private static PhotonHost Host(VisualNode root, float width, float height)
    {
        // Where the wheel goes, not how it glides there.
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, width, height)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            SmoothScroll = false,
        };
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    private static Box Sized(float width, float height, VisualNode? child = null) =>
        new(new BoxStyle { Width = width, Height = height }, child);

    /// <summary>A page 300 by 200 of a strip 100 tall at its top, over what a test puts below it, and where each stands.</summary>
    private sealed class Page
    {
        public float Down, Across;

        public PhotonHost Host(float below, bool built = false)
        {
            var content = new Column(gap: 0, width: SizeValue.Fill);
            content.Add(new ScrollView(Sized(900, 100), ScrollAxis.Horizontal,
                width: SizeValue.Fill,
                height: 100,
                onScrolled: offset => Across = offset));
            content.Add(Sized(100, below));
            return VerticalWheelTests.Host(new ScrollView(built ? new LayoutBuilder(_ => content) : content,
                width: SizeValue.Fill,
                height: 200,
                onScrolled: offset => Down = offset), 300, 200);
        }
    }

    private static void Wheel(PhotonHost host, float across, float down, float x = 150, float y = 50)
    {
        host.ScrollBy(x, y, across, down);
        host.RenderFrame(new DisplayListBuilder());
    }

    [Theory]
    [InlineData(40)]
    [InlineData(200)]
    public void CodeScrollsDown_HoweverWideItsLinesAre(int columns)
    {
        var line = new string('x', columns);
        var host = Host(new CodeEditor(string.Join("\n", Enumerable.Repeat(line, 200)), "text") { Height = SizeValue.Fill }, 700, 400);

        for (var i = 0; i < 8; i++) Wheel(host, 0, 100, 300, 200);

        var views = host.RenderFrame(new DisplayListBuilder()).ScrollRegions;
        ScrollClock.OffsetOf(views.Single(v => v.Axis == ScrollAxis.Vertical).Element).Should().Be(800);
        (ScrollClock.OffsetOf(views.Single(v => v.Axis == ScrollAxis.Horizontal).Element) ?? 0).Should().Be(0,
            "the reader asked for the lines below");

        Wheel(host, 0, 100_000, 300, 200);
        Wheel(host, 0, 100, 300, 200);
        views = host.RenderFrame(new DisplayListBuilder()).ScrollRegions;
        (ScrollClock.OffsetOf(views.Single(v => v.Axis == ScrollAxis.Horizontal).Element) ?? 0).Should().Be(0,
            "the end of the file is where a wheel stops, not where it turns");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AStripInAPageThatScrolls_LeavesTheWheelToThePage(bool built)
    {
        var page = new Page();
        var host = page.Host(below: 300, built);

        Wheel(host, 0, 60);
        (page.Down, page.Across).Should().Be((60, 0));

        Wheel(host, 0, 1000, y: 20);
        Wheel(host, 0, 60, y: 20);
        (page.Down, page.Across).Should().Be((200, 0), "the page's end takes the wheel as well");
    }

    [Fact]
    public void AStripWithNothingToScrollAroundIt_StillMovesWithAWheelOfOneAxis()
    {
        var page = new Page();
        Wheel(page.Host(below: 50), 0, 60);
        (page.Down, page.Across).Should().Be((0, 60), "the page fits its window, and has nowhere to go");
    }

    [Fact]
    public void ATrackpadMovesEachOnItsOwnAxis()
    {
        var page = new Page();
        var host = page.Host(below: 300);
        Wheel(host, 30, 0);
        (page.Down, page.Across).Should().Be((0, 30));
        Wheel(host, 10, 40);
        (page.Down, page.Across).Should().Be((40, 40));
    }

    /// <summary>A diagonal movement is for each axis's own view: what goes down turns into no second one sideways.</summary>
    [Fact]
    public void ADiagonalMovement_LeavesNothingForAStripAroundTheStrip()
    {
        float inner = 0, outer = 0;
        var strip = new ScrollView(Sized(900, 100), ScrollAxis.Horizontal,
            width: 200,
            height: 100,
            onScrolled: offset => inner = offset);
        var host = Host(new ScrollView(Sized(900, 100, strip), ScrollAxis.Horizontal,
            width: SizeValue.Fill,
            height: 100,
            onScrolled: offset => outer = offset), 300, 100);

        Wheel(host, 30, 40, x: 100);
        (inner, outer).Should().Be((30, 0));
    }

    [Fact]
    public void AColumnInABoard_KeepsTheWheelAtItsEnd()
    {
        var (host, column, board) = Board(columnHeight: 500);
        Wheel(host, 0, 1000, x: 50);
        Wheel(host, 0, 60, x: 50);
        (column(), board()).Should().Be((400, 0), "a board that slid away there took the column from under the pointer");

        Wheel(host, 0, 60, x: 250);
        board().Should().Be(60, "beside the column nothing scrolls down");
    }

    [Fact]
    public void AColumnThatFits_LeavesTheWheelToTheBoard()
    {
        var (host, column, board) = Board(columnHeight: 80);
        Wheel(host, 0, 60, x: 50);
        (column(), board()).Should().Be((0, 60));
    }

    [Fact]
    public void ATableInABoard_KeepsTheWheelAtItsLastRow_AndHandsOnWhatShiftTurned()
    {
        float board = 0;
        var table = new TableView(new UniformTableSpans(20, 28), new UniformTableSpans(4, 96),
            (row, column) => new Text($"{row}:{column}", TypeRole.BodyM),
            height: SizeValue.Fixed(200));
        var host = Host(new ScrollView(Sized(900, 200, Sized(250, 200, table)), ScrollAxis.Horizontal,
            width: SizeValue.Fill,
            height: 200,
            onScrolled: offset => board = offset), 300, 200);
        for (var i = 0; i < 4; i++) host.RenderFrame(new DisplayListBuilder());

        host.ScrollBy(100, 100, 0, 1000, stepped: false).Should().BeTrue();
        host.ScrollBy(100, 100, 0, 60, stepped: false).Should().BeFalse("the table is at its last row");
        host.RenderFrame(new DisplayListBuilder());
        board.Should().Be(0);

        host.ScrollBy(100, 100, 0, 1000, stepped: false, KeyModifiers.Shift).Should().BeTrue();
        host.RenderFrame(new DisplayListBuilder());
        board.Should().BeGreaterThan(0, "Shift asked for sideways, and the table's columns ran out");
    }

    /// <summary>A dialog's strip stands over the page, not in it: the page behind the dialog has no say in its wheel.</summary>
    [Fact]
    public void AStripInADialog_MovesOverAPageThatScrolls()
    {
        float down = 0, across = 0;
        var content = new Column(gap: 0);
        content.Add(Sized(300, 900));
        content.Add(new Overlay(new ScrollView(Sized(900, 200), ScrollAxis.Horizontal,
            width: 300,
            height: 200,
            onScrolled: offset => across = offset)));
        var host = Host(new ScrollView(content,
            width: SizeValue.Fill,
            height: 200,
            onScrolled: offset => down = offset), 300, 200);

        Wheel(host, 0, 60, y: 100);
        (down, across).Should().Be((0, 60));
    }

    /// <summary>A board 900 wide in a window of 300 by 100, with a column 100 wide of <paramref name="columnHeight"/> at its start.</summary>
    private static (PhotonHost Host, Func<float> Column, Func<float> Board) Board(float columnHeight)
    {
        float column = 0, board = 0;
        var cards = new ScrollView(Sized(100, columnHeight),
            width: 100,
            height: 100,
            onScrolled: offset => column = offset);
        var host = Host(new ScrollView(Sized(900, 100, cards), ScrollAxis.Horizontal,
            width: SizeValue.Fill,
            height: 100,
            onScrolled: offset => board = offset), 300, 100);
        return (host, () => column, () => board);
    }
}
