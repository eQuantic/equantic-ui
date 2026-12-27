using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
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
/// An item it carried and a surface it dragged go back, and a selection it was dragging stops (#2504): each was dropped
/// without a word, which left the item dimmed with its copy on the screen and the surface where the pointer had it.
/// </summary>
public class ASecondPressEndsWhatTheFirstArmedTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>A table's own scroll, telling <paramref name="heard"/> every phase of the pointer it is handed.</summary>
    private sealed class Recorded(List<string> heard) : ITableScrollModel
    {
        private readonly TableScroll _scroll = new();
        public TableOffset Offset => _scroll.Offset;
        public TableOffset Reach => _scroll.Reach;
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
        public void GoTo(TableOffset offset, bool animated) => _scroll.GoTo(offset, animated);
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
        var host = new PhotonHost(column, Theme, TestSettings.Light, 200, 400) { TextRasterizer = new FixedWidthRasterizer() };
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

    // ---- what the first press carried, dragged or selected (#2504) -------------------------------------------------

    /// <summary>Where the second press lands: a canvas, which takes a press before any other gesture is armed, and a place
    /// nothing is drawn at.</summary>
    private const float OnTheCanvas = 150, OnNothing = 350;

    /// <summary>What a frame at <paramref name="timeMs"/> draws.</summary>
    private static DrawCommand[] Shown(PhotonHost host, float timeMs)
    {
        var drawn = new DisplayListBuilder();
        host.RenderFrame(drawn, timeMs);
        return drawn.Build().Commands.ToArray();
    }

    /// <summary>A mouse presses at 25 from the top, travels far enough to pick up or drag what stands there, and is still
    /// down.</summary>
    private static void Carry(PhotonHost host)
    {
        host.PressDown(100, 25);
        host.PointerMove(100, 40);
        host.PointerMove(140, 60);
    }

    /// <summary>A second press at <paramref name="y"/>, moved and lifted.</summary>
    private static void PressAgain(PhotonHost host, float y)
    {
        host.PressDown(100, y);
        host.PointerMove(110, y + 4);
        host.PressUp(110, y + 4);
    }

    [Theory]
    [InlineData(OnTheCanvas)]
    [InlineData(OnNothing)]
    public void AnItemOfAList_CarriedByThePointer_GoesBackWhenAnotherPressGoesDown(float second)
    {
        var hovered = new List<SortDrop?>();
        var dropped = new List<SortDrop>();
        var items = new Column(gap: 0);
        items.Add(new SortableItem(Filled(200, 50), "first"));
        items.Add(new SortableItem(Filled(200, 50), "second"));
        var host = Open(new Sortable(items, "list", dropped.Add) { OnHovered = hovered.Add }, Drawn("A", []));
        var before = Shown(host, 16);

        Carry(host);
        Shown(host, 32).Should().NotEqual(before, "the item is dimmed in its place, and its copy follows the pointer");
        hovered.Should().NotBeEmpty().And.NotContainNulls();
        PressAgain(host, second);

        hovered[^1].Should().BeNull("the list the item was over is told it left");
        dropped.Should().BeEmpty("the press that carried it never lifted");
        Shown(host, 2000).Should().Equal(before, "the item is drawn in its place, dimmed no more, and its copy is gone");
    }

    [Theory]
    [InlineData(OnTheCanvas)]
    [InlineData(OnNothing)]
    public void AnItemOfADropZone_CarriedByThePointer_GoesBackWhenAnotherPressGoesDown(float second)
    {
        var hovered = new List<ZoneDrop?>();
        var dropped = new List<ZoneDrop>();
        var grid = new Stack { Width = 200, Height = 100 };
        grid.Add(new Positioned(new DragItem(Filled(200, 50), "event"), top: 0, start: 0));
        var host = Open(new DropZone(grid, "day", dropped.Add) { OnHovered = hovered.Add }, Drawn("A", []));
        var before = Shown(host, 16);

        Carry(host);
        Shown(host, 32).Should().NotEqual(before, "the item is dimmed in its place, and its copy follows the pointer");
        hovered.Should().NotBeEmpty().And.NotContainNulls();
        PressAgain(host, second);

        hovered[^1].Should().BeNull("the zone the item was over is told it left");
        dropped.Should().BeEmpty("the press that carried it never lifted");
        Shown(host, 2000).Should().Equal(before, "the item is drawn in its place, dimmed no more, and its copy is gone");
    }

    [Theory]
    [InlineData(OnTheCanvas)]
    [InlineData(OnNothing)]
    public void ASurfaceBeingDragged_GlidesBackWhenAnotherPressGoesDown_AndReportsNoRelease(float second)
    {
        var released = new List<float>();
        var host = Open(new Draggable(Filled(200, 100), released.Add, DragAxis.Horizontal, min: 0, max: 100),
            Drawn("A", []));
        var before = Shown(host, 16);

        Carry(host);
        Shown(host, 32).Should().NotEqual(before, "the surface follows the pointer");
        PressAgain(host, second);
        Shown(host, 48);

        Shown(host, 2000).Should().Equal(before, "the surface is back where its owner put it");
        released.Should().BeEmpty("a press that never lifted decided nothing");
    }

    /// <summary>A press whose up never came leaves nothing drawn pressed: the press that ends it asks for the frame that
    /// draws the control at rest, whatever it lands on itself, a control that takes no press included.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AControlHeldPressed_IsDrawnAtRest_WhenAnotherPressGoesDown(bool onAControlThatTakesNoPress)
    {
        var look = new BoxStyle
        {
            Width = 200, Height = 100, Background = Theme.Surface,
            Pressed = new StyleDiff { Background = Theme.Colors(Variant.Primary).Pressed },
        };
        var row = new Pressable(new Box(look), () => { }, canRequestFocus: false);
        var host = Open(row, new Pressable(Filled(200, 100), () => { }, disabled: true));
        var before = Shown(host, 16);
        host.PressDown(100, 50);
        Shown(host, 32).Should().NotEqual(before, "the row is drawn pressed");
        host.NeedsRender.Should().BeFalse("a held press draws one frame, and waits");

        host.PressDown(100, onAControlThatTakesNoPress ? 150 : OnNothing);

        host.NeedsRender.Should().BeTrue("the row is pressed no more, and a shell draws only the frames it is asked for");
        Shown(host, 48).Should().Equal(before);
    }

    /// <summary>A caret stands still while a drag draws a selection. The press that ends the drag asks for the frame that
    /// sets it blinking again, even where it lands on a control that takes no press and leaves the keyboard alone.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACaretHeldStillByADrag_BlinksAgain_WhenAnotherPressGoesDown(bool inCode)
    {
        VisualNode edited = inCode
            ? new CodeEditor("one two three", "csharp") { ShowLineNumbers = false, Height = SizeValue.Fixed(100) }
            : new Box(new BoxStyle { Width = 200, Height = 100 }, new TextInput("hello world", _ => { }));
        var host = Open(edited, new Pressable(Filled(200, 100), () => { }, disabled: true));
        var frame = host.RenderFrame(new DisplayListBuilder(), 16);
        var at = inCode ? frame.CodeRegions.Single().Bounds : frame.TextRegions.Single().Bounds;
        host.PressDown(at.X + 20, at.Y + 10);
        host.RenderFrame(new DisplayListBuilder(), 32);
        host.NeedsRender.Should().BeFalse();
        host.IsFrameDue(5000).Should().BeFalse("the caret stands still while the drag is on");

        host.PressDown(100, 150);

        host.NeedsRender.Should().BeTrue("the drag is over, and the caret blinks from the next frame on");
        host.RenderFrame(new DisplayListBuilder(), 48);
        host.IsFrameDue(5000).Should().BeTrue();
    }

    /// <summary>What ends the press that was selecting: another press, on a canvas, which leaves the keyboard where it
    /// was; or the shell's own cancel.</summary>
    private static void End(PhotonHost host, bool byAnotherPress)
    {
        if (byAnotherPress) PressAgain(host, OnTheCanvas);
        else host.PointerCancel();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ASelectionBeingDraggedInAField_StopsWhereItIs_WhenItsPressEndsWithNoUp(bool byAnotherPress)
    {
        var host = Open(new Box(new BoxStyle { Width = 200, Height = 100 }, new TextInput("hello world", _ => { })),
            Drawn("A", []));
        var field = host.RenderFrame(new DisplayListBuilder(), 16).TextRegions.Single().Bounds;
        host.PressDown(field.X + 1, field.Center.Y);
        host.PointerMove(field.X + 40, field.Center.Y);
        var selected = host.Selection;
        host.HasSelection.Should().BeTrue();

        End(host, byAnotherPress);
        host.PointerMove(field.Right - 1, field.Center.Y);

        host.Selection.Should().Be(selected, "the mouse moving over the field, no button down, selects nothing");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ASelectionBeingDraggedInCode_StopsWhereItIs_WhenItsPressEndsWithNoUp(bool byAnotherPress)
    {
        var editor = new CodeEditor("one two three", "csharp") { ShowLineNumbers = false, Height = SizeValue.Fixed(100) };
        var host = Open(editor, Drawn("A", []));
        var code = host.RenderFrame(new DisplayListBuilder(), 16).CodeRegions.Single().Bounds;
        Point At(int column)
        {
            var caret = editor.Editor.CaretRect(new CodePosition(0, column));
            return new(code.X + caret.X, code.Y + caret.Y + caret.Height / 2);
        }
        host.PressDown(At(0).X, At(0).Y);
        host.PointerMove(At(3).X, At(3).Y);
        var selected = new CodeRange(new CodePosition(0, 0), new CodePosition(0, 3));
        editor.Editor.Selection.Should().Be(selected);

        End(host, byAnotherPress);
        host.PointerMove(At(7).X, At(7).Y);

        editor.Editor.Selection.Should().Be(selected, "the mouse moving over the code, no button down, selects nothing");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ARangeBeingDraggedInASheet_StopsWhereItIs_WhenItsPressEndsWithNoUp(bool byAnotherPress)
    {
        var sheet = new SheetController(rows: 50, cols: 8);
        SheetScrolls.Place(sheet, down: 0);
        var host = Open(new SheetSurface(Filled(200, 100), sheet), Drawn("A", []));
        static Point Cell(int row) => new(SheetScrolls.HeaderWidth + 48, SheetScrolls.HeaderHeight + row * 28 + 14);
        host.PressDown(Cell(0).X, Cell(0).Y);
        host.PointerMove(Cell(1).X, Cell(1).Y);
        var selected = new SheetRange(new CellRef(0, 0), new CellRef(1, 0));
        sheet.Selection.Should().Be(selected);

        End(host, byAnotherPress);
        host.PointerMove(Cell(0).X, Cell(0).Y);

        sheet.Selection.Should().Be(selected, "the mouse moving over the cells, no button down, selects nothing");
    }
}
