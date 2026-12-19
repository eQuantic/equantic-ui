using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A press that goes down while another is still followed ends what that one armed (#2447), as it ends the listeners
/// that one went down on (#2427). Photon follows one press: one whose up never arrived, or a caller that drives
/// <see cref="PhotonHost.PressDown"/> itself, leaves it followed when the next goes down. Its canvas then heard the next
/// press's moves and took its up, wherever they landed, and its table's scroll was never told it ended. A canvas has no
/// cancel to hear, on the web either, where it hears nothing of a pointer the browser cancels: here it hears nothing
/// more of a press that ended without its up, and the table's scroll hears the cancel a shell's own cancel gives it.
/// </summary>
public class ASecondPressEndsWhatTheFirstArmedTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>A table's own scroll, telling <paramref name="heard"/> every phase of the pointer it is handed.</summary>
    private sealed class Recorded(List<string> heard) : ITableScrollModel
    {
        private readonly TableScroll _scroll = new();
        public TableOffset Offset => _scroll.Offset;
        public Size Viewport => _scroll.Viewport;
        public Size Arrange(Size window, double gridAcross, double gridDown, double pinnedAcross, double pinnedDown,
            bool reduceMotion) => _scroll.Arrange(window, gridAcross, gridDown, pinnedAcross, pinnedDown, reduceMotion);
        public TableOffset Wheel(double across, double down, bool stepped, KeyModifiers modifiers) =>
            _scroll.Wheel(across, down, stepped, modifiers);
        public bool Pointer(PointerPhase phase, Point position, PointerKind kind, double time)
        {
            heard.Add($"table {phase}");
            return _scroll.Pointer(phase, position, kind, time);
        }
        public bool Advance(double time) => _scroll.Advance(time);
        public Rect? TrackOf(ScrollAxis axis) => _scroll.TrackOf(axis);
        public Rect? ThumbOf(ScrollAxis axis) => _scroll.ThumbOf(axis);
        public bool Apply(TableScrollRequest? request, TableSpans rows, TableSpans columns, int pinnedRows,
            int pinnedColumns) => _scroll.Apply(request, rows, columns, pinnedRows, pinnedColumns);
        public bool Reveal(Rect area, bool across, bool down) => _scroll.Reveal(area, across, down);
        public bool Key(string key, KeyModifiers modifiers) => _scroll.Key(key, modifiers);
        public void AutoScroll(Point? pointer) => _scroll.AutoScroll(pointer);
    }

    private static Box Filled(float width, float height) =>
        new(new BoxStyle { Width = width, Height = height, Background = Theme.Surface });

    /// <summary>A 200 by 100 canvas that tells <paramref name="heard"/> what it hears, as <paramref name="who"/>.</summary>
    private static Canvas Drawn(string who, List<string> heard) =>
        new(_ => { }, width: SizeValue.Fixed(200), height: SizeValue.Fixed(100))
        {
            OnPointerDown = _ => heard.Add($"{who} down"),
            OnPointerMove = pointer => { if (pointer.Pressed) heard.Add($"{who} move"); },
            OnPointerUp = _ => heard.Add($"{who} up"),
        };

    /// <summary>A column of <paramref name="children"/>, each 100 tall, from the top of a 200 by 400 window.</summary>
    private static PhotonHost Open(params VisualNode[] children)
    {
        var column = new Column(gap: 0);
        foreach (var child in children) column.Add(child);
        var host = new PhotonHost(column, Theme, TestSettings.Light, 200, 400);
        host.RenderFrame(new DisplayListBuilder(), 0);
        return host;
    }

    /// <summary>A press at <paramref name="y"/>, moved down twice and lifted.</summary>
    private static void Press(PhotonHost host, float y, bool lift = true)
    {
        host.PressDown(100, y, kind: PointerKind.Touch);
        host.PointerMove(100, y + 4, PointerKind.Touch);
        host.PointerMove(100, y + 8, PointerKind.Touch);
        if (lift) host.PressUp(100, y + 8);
    }

    [Fact]
    public void ACanvasPress_ThenAPressOutsideIt_LeavesTheCanvasOutOfTheSecond()
    {
        var heard = new List<string>();
        var tapped = 0;
        var host = Open(Drawn("A", heard), new Pressable(Filled(200, 100), () => tapped++));

        Press(host, 40, lift: false);
        Press(host, 140);

        heard.Should().Equal(["A down", "A move", "A move"],
            "the canvas hears nothing of a press that went down outside it, its moves or its up");
        tapped.Should().Be(1, "the second press is the pressable's, and its up taps it");
    }

    [Fact]
    public void ACanvasPress_ThenAPressOnAnotherCanvas_IsTheSecondCanvasAlone()
    {
        var heard = new List<string>();
        var host = Open(Drawn("A", heard), Drawn("B", heard));

        Press(host, 40, lift: false);
        Press(host, 140);

        heard.Should().Equal(["A down", "A move", "A move", "B down", "B move", "B move", "B up"]);
    }

    [Fact]
    public void ATablePress_ThenAnotherPress_TellsTheTablesScrollItWasCancelled()
    {
        var heard = new List<string>();
        var table = new Box(new BoxStyle { Width = 200, Height = 100 },
            new TableViewport(new UniformTableSpans(100, 40), new UniformTableSpans(4, 100), new Recorded(heard))
            {
                Role = TableRole.Table,
                Cells = { new TableViewCell(0, 0, Filled(100, 40)) },
            });
        var tapped = 0;
        var host = Open(table, new Pressable(Filled(200, 100), () => tapped++));

        host.PressDown(100, 40, kind: PointerKind.Touch);
        Press(host, 140);

        heard.Should().Equal(["table Down", "table Cancel"],
            "the table's press ended when the next went down, and its scroll is told so");
        tapped.Should().Be(1);
    }

    [Fact]
    public void ACanvasPressTheShellCancels_LeavesTheCanvasOutOfTheNextPress()
    {
        var heard = new List<string>();
        var tapped = 0;
        var host = Open(Drawn("A", heard), new Pressable(Filled(200, 100), () => tapped++));

        Press(host, 40, lift: false);
        host.PointerCancel(PointerKind.Mouse);
        // A mouse moving over the canvas after the cancel presses nothing: it is no drag of the press that ended.
        host.PointerMove(100, 60, PointerKind.Mouse);
        Press(host, 140);

        heard.Should().Equal(["A down", "A move", "A move"],
            "the system took the canvas's press away, so a move after it drags nothing and the next press is not the "
            + "canvas's");
        tapped.Should().Be(1);
    }
}
