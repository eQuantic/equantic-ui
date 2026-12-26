using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// One scroll view inside another, or inside or around a surface that is dragged. A finger moves the one that goes its way,
/// chosen once for the gesture, as in a browser and as Flutter's recognizers compete along their own axes (#2809). The
/// keyboard moves every scroll view that hides the control it reaches (#2810).
/// </summary>
public class NestedScrollViewsTests
{
    private const float Width = 300;
    private const float Height = 200;

    /// <summary>A page of 1200 with a strip of 900 by 160 at its top, on one of whose cells every press below begins.</summary>
    private static VisualNode PageWithAStrip(Action? pressed = null)
    {
        var strip = new Row(gap: 0);
        for (var i = 0; i < 9; i++) strip.Add(new Pressable(Sized(100, 160), pressed ?? (() => { })));
        var page = new Column(gap: 0);
        page.Add(new ScrollView(strip, ScrollAxis.Horizontal) { Width = SizeValue.Fill });
        page.Add(Sized(Width, 1040));
        return Filling(page);
    }

    /// <summary>A board of 900 across with a list of 1200 down in its first column.</summary>
    private static VisualNode BoardWithAList()
    {
        var board = new Row(gap: 0);
        board.Add(new ScrollView(Sized(250, 1200)) { Width = 250, Height = Height });
        board.Add(Sized(650, Height));
        return new ScrollView(board, ScrollAxis.Horizontal) { Width = SizeValue.Fill, Height = SizeValue.Fill };
    }

    private static ScrollView Filling(VisualNode content) =>
        new(content) { Width = SizeValue.Fill, Height = SizeValue.Fill };

    private static Box Sized(float width, float height) => new(new BoxStyle { Width = width, Height = height });

    private static PhotonHost Mount(VisualNode page, bool smooth = false)
    {
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, Width, Height) { SmoothScroll = smooth };
        host.RenderFrame(new DisplayListBuilder(), 0);
        return host;
    }

    /// <summary>A finger that goes down at the first point, through the others and up at the last.</summary>
    private static void Swipe(PhotonHost host, params (float X, float Y)[] through) =>
        Drag(host, PointerKind.Touch, through);

    private static void Drag(PhotonHost host, PointerKind kind, params (float X, float Y)[] through)
    {
        host.PressDown(through[0].X, through[0].Y, kind: kind);
        foreach (var (x, y) in through[1..]) host.PointerMove(x, y, kind);
        host.PressUp(through[^1].X, through[^1].Y, kind);
    }

    /// <summary>How far each scroll view stands from its start, by the axis it moves along.</summary>
    private static (float Across, float Down) Offsets(PhotonHost host)
    {
        host.RenderFrame(new DisplayListBuilder(), 16);
        var regions = host.LastFrame!.ScrollRegions;
        return (regions.Single(region => region.Axis == ScrollAxis.Horizontal).Drawn,
            regions.Single(region => region.Axis == ScrollAxis.Vertical).Drawn);
    }

    /// <summary>How far the page stands from its start, whatever of it the window shows.</summary>
    private static float Down(PhotonHost host)
    {
        host.RenderFrame(new DisplayListBuilder(), 16);
        return host.LastFrame!.ScrollRegions.Single(region => region.Axis == ScrollAxis.Vertical).Drawn;
    }

    [Fact]
    public void AFingerGoingUp_OverAStrip_ScrollsThePage()
    {
        var host = Mount(PageWithAStrip());

        Swipe(host, (150, 150), (150, 100), (150, 50));

        Offsets(host).Should().Be((0, 100), "the strip has nowhere to go up, and the page has");
    }

    [Fact]
    public void AFingerGoingSideways_OverAStrip_ScrollsTheStrip()
    {
        var host = Mount(PageWithAStrip());

        Swipe(host, (250, 100), (200, 100), (150, 100));

        Offsets(host).Should().Be((100, 0));
    }

    [Fact]
    public void AFinger_OverAListInABoard_MovesTheOneThatGoesItsWay()
    {
        var down = Mount(BoardWithAList());
        Swipe(down, (150, 150), (150, 100), (150, 50));
        Offsets(down).Should().Be((0, 100), "the list goes up under the finger");

        var across = Mount(BoardWithAList());
        Swipe(across, (200, 100), (150, 100), (100, 100));
        Offsets(across).Should().Be((100, 0), "and the board goes sideways");
    }

    [Theory]
    [InlineData(150, 90, 0, 60, "it had gone further up when it became a drag")]
    [InlineData(90, 130, 60, 0, "it had gone further sideways when it became a drag")]
    public void TheAxisIsChosenOnce_WhereTheFingerBecomesADrag(float x, float y, float across, float down, string because)
    {
        // The finger goes on past that point the other way: what it had chosen keeps it to the end, and the other stays.
        var host = Mount(PageWithAStrip());
        var (lastX, lastY) = across > 0 ? (x, y - 90) : (x - 90, y);

        Swipe(host, (150, 150), (x, y), (lastX, lastY));

        Offsets(host).Should().Be((across, down), because);
    }

    [Fact]
    public void ASlantedDrag_GoesToTheAxisItWentFurtherAlong_WhicheverViewIsInside()
    {
        var host = Mount(PageWithAStrip());
        Swipe(host, (150, 150), (130, 110));
        Offsets(host).Should().Be((0, 40), "40 up and 20 across, both past the slop, is a drag up");

        var board = Mount(BoardWithAList());
        Swipe(board, (150, 150), (110, 130));
        Offsets(board).Should().Be((40, 0), "40 across and 20 up is a drag sideways");

        var released = new List<float>();
        var list = Mount(SwipeableRows(released));
        Swipe(list, (150, 150), (130, 110));
        Down(list).Should().Be(40, "and a row that swipes is no exception");
        released.Should().BeEmpty();
    }

    [Fact]
    public void ADragOfThePage_PressesNothingOfTheStrip()
    {
        var pressed = 0;
        var host = Mount(PageWithAStrip(() => pressed++));

        Swipe(host, (150, 150), (150, 50));
        pressed.Should().Be(0, "a scroll is not a tap, whichever view took it");

        Swipe(host, (150, 20), (150, 18));
        pressed.Should().Be(1, "and a tap in a strip in a page is still a tap");
    }

    [Fact]
    public void AFlickUp_OverAStrip_CarriesThePageOn()
    {
        var host = Mount(PageWithAStrip(), smooth: true);

        host.PressDown(150, 150, kind: PointerKind.Touch);
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.PointerMove(150, 70, PointerKind.Touch);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.PressUp(150, 70, PointerKind.Touch);
        for (var time = 48f; time < 1500; time += 16) host.RenderFrame(new DisplayListBuilder(), time);

        host.LastFrame!.ScrollRegions.Single(region => region.Axis == ScrollAxis.Vertical).Drawn
            .Should().BeGreaterThan(80, "the page carries on after the finger lifts");
    }

    [Fact]
    public void AStripInADialog_LeavesThePageBehindItWhereItIs()
    {
        // The page behind a dialog scrolls down and is under the finger too, but the strip is not inside it.
        var strip = new ScrollView(Sized(900, 100), ScrollAxis.Horizontal) { Width = 280, Height = 100 };
        var page = new Column(gap: 0);
        page.Add(Sized(Width, 1200));
        page.Add(new Overlay(strip));
        var host = Mount(Filling(page));
        var at = host.LastFrame!.ScrollRegions.Single(region => region.Axis == ScrollAxis.Horizontal).Bounds.Center;

        Swipe(host, (at.X, at.Y), (at.X, at.Y - 50), (at.X, at.Y - 100));

        Offsets(host).Should().Be((0, 0), "what is behind a dialog takes no part");
    }

    /// <summary>A list of twenty rows of 60 that open to the left, and what each was let go at.</summary>
    private static ScrollView SwipeableRows(List<float> released)
    {
        var rows = new Column(gap: 0);
        for (var i = 0; i < 20; i++)
            rows.Add(new Draggable(Sized(Width, 60), released.Add, DragAxis.Horizontal, min: -80));
        return Filling(rows);
    }

    [Fact]
    public void AFingerGoingUp_OverARowThatSwipes_ScrollsTheList()
    {
        var released = new List<float>();
        var host = Mount(SwipeableRows(released));

        Swipe(host, (150, 150), (150, 100), (150, 50));

        Down(host).Should().Be(100, "a row that goes sideways leaves the list its own way");
        released.Should().BeEmpty("the list took the finger, and the row heard nothing");
    }

    [Fact]
    public void AFingerGoingSideways_OverARowThatSwipes_OpensTheRow()
    {
        var released = new List<float>();
        var host = Mount(SwipeableRows(released));

        Swipe(host, (150, 150), (110, 130), (90, 60));

        released.Should().Equal([-60], "it had gone further sideways when it became a drag");
        Down(host).Should().Be(0, "and the list stays, however far up it goes after that");
    }

    [Fact]
    public void AMouse_KeepsTheSurfaceItPressed_HoweverItStarts()
    {
        // A mouse drags a thumb that slides sideways after going down first, and the page under it is the wheel's.
        var released = new List<float>();
        var host = Mount(SwipeableRows(released));

        Drag(host, PointerKind.Mouse, (150, 150), (147, 110), (90, 110));

        released.Should().Equal(-60);
        Down(host).Should().Be(0);
    }

    [Fact]
    public void APen_ScrollsAsAFingerDoes()
    {
        var released = new List<float>();
        var host = Mount(SwipeableRows(released));

        Drag(host, PointerKind.Stylus, (150, 150), (150, 100), (150, 50));

        Down(host).Should().Be(100);
        released.Should().BeEmpty();
    }

    [Fact]
    public void ASurfaceDraggedDown_KeepsItsAxis_AndLeavesAStripInsideItItsOwn()
    {
        // The surface's own axis is still the surface's: a sheet that is dragged down is not a page that scrolls.
        var released = new List<float>();
        VisualNode Surface() => Filling(new Draggable(Tall(), released.Add, DragAxis.Vertical, min: 0, max: 200));

        var down = Mount(Surface());
        Swipe(down, (150, 50), (150, 100), (150, 130));
        released.Should().Equal(80);
        Offsets(down).Should().Be((0, 0));

        var across = Mount(Surface());
        Swipe(across, (250, 100), (200, 100), (150, 100));
        released.Should().Equal([80], "the surface heard nothing of a drag across it");
        Offsets(across).Should().Be((100, 0));

        static Column Tall()
        {
            var content = new Column(gap: 0);
            content.Add(new ScrollView(Sized(900, 160), ScrollAxis.Horizontal) { Width = SizeValue.Fill });
            content.Add(Sized(Width, 1040));
            return content;
        }
    }

    [Fact]
    public void ASheet_KeepsItsOwnAxisBothWays()
    {
        // A sheet goes down and no other way, and a list inside it is on its axis: which of them a finger moves is the
        // hand-over #349 is about, and until then neither goes up.
        var dismissed = 0;
        var host = Mount(new DragDismiss(Filling(Sized(Width, 1200)), () => dismissed++));

        Swipe(host, (150, 150), (150, 100), (150, 50));
        Down(host).Should().Be(0);
        dismissed.Should().Be(0);

        Swipe(host, (150, 50), (150, 100), (150, 51 + DragDismiss.ThresholdDp));
        Down(host).Should().Be(0);
        dismissed.Should().Be(1);
    }

    [Fact]
    public void ARowThatSwipesInADialog_LeavesThePageBehindItWhereItIs()
    {
        var row = new Draggable(Sized(280, 100), axis: DragAxis.Horizontal, min: -80);
        var page = new Column(gap: 0);
        page.Add(Sized(Width, 1200));
        page.Add(new Overlay(row));
        var host = Mount(Filling(page));
        var at = host.LastFrame!.DragRegions.Single().Bounds.Center;

        Swipe(host, (at.X, at.Y), (at.X, at.Y - 50), (at.X, at.Y - 100));

        Down(host).Should().Be(0);
    }

    /// <summary>Twenty rows of two buttons, each row 48 high and <paramref name="width"/> wide.</summary>
    private static Column Rows(float width)
    {
        var rows = new Column(gap: 0);
        for (var i = 0; i < 20; i++)
        {
            var row = new Row(gap: 0, main: MainAlign.SpaceBetween) { Width = width, Height = 48 };
            row.Add(new Pressable(Sized(80, 48), () => { }) { Label = $"{i} first" });
            row.Add(new Pressable(Sized(80, 48), () => { }) { Label = $"{i} last" });
            rows.Add(row);
        }
        return rows;
    }

    private static void ShouldShowTheFocus(PhotonHost host, string label)
    {
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.Focused!.Label.Should().Be(label);
        var button = host.LastFrame!.FocusStops.Single(stop => stop.Pressable?.Label == label).Bounds;
        button.X.Should().BeInRange(0, Width - button.Width, "the control the keyboard is on is in the window, across");
        button.Y.Should().BeInRange(0, Height - button.Height, "and down");
    }

    [Fact]
    public void Tab_ToAControlInAStripInAPage_BringsItIntoTheWindowOnBothAxes_AndBack()
    {
        var host = Mount(Filling(new ScrollView(Rows(900), ScrollAxis.Horizontal) { Width = SizeValue.Fill }));

        for (var i = 0; i < 20; i++) host.KeyDown("Tab");
        ShouldShowTheFocus(host, "9 last");

        for (var i = 0; i < 19; i++) host.KeyDown("Tab", KeyModifiers.Shift);
        ShouldShowTheFocus(host, "0 first");
    }

    [Fact]
    public void Tab_ToAControlBothOfTwoVerticalViewsHide_MovesBoth()
    {
        // The inner view stands 300 down the page and shows 160 of its 960.
        var page = new Column(gap: 0);
        page.Add(Sized(Width, 300));
        page.Add(new ScrollView(Rows(Width)) { Width = SizeValue.Fill, Height = 160 });
        page.Add(Sized(Width, 300));
        var host = Mount(Filling(page));

        for (var i = 0; i < 20; i++) host.KeyDown("Tab");
        ShouldShowTheFocus(host, "9 last");
        host.LastFrame!.ScrollRegions.Should().HaveCount(2).And.OnlyContain(region => region.Drawn > 0);
    }
}
