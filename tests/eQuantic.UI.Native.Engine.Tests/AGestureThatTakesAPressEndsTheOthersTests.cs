using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// One press arms several of the host's gestures at once, and the one that takes it ends the others (#2755). An item to
/// carry went on waiting for its hold under a table's pan and lifted in the middle of it, a table went on hearing the
/// moves of an item it holds or of a menu it was asked for, and what no release reached went on under a mouse that moved
/// next with no button down.
/// </summary>
public class AGestureThatTakesAPressEndsTheOthersTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    /// <summary>A table's scroll that writes down each pointer event it is handed.</summary>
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

    private static PhotonHost Open(VisualNode root)
    {
        var host = new PhotonHost(root, Theme, TestSettings.Light, 200, 400) { TextRasterizer = new FixedWidthRasterizer() };
        host.RenderFrame(new DisplayListBuilder(), 0);
        return host;
    }

    /// <summary>A table whose first cell, 200 by 200, holds <paramref name="cell"/>.</summary>
    private static Box Table(List<string> heard, VisualNode cell) =>
        new(new BoxStyle { Width = 200, Height = 300 },
            new TableViewport(new UniformTableSpans(100, 200), new UniformTableSpans(1, 200), new Recorded(heard))
            {
                Role = TableRole.Table,
                Cells = { new TableViewCell(0, 0, new Box(new BoxStyle { Width = 200, Height = 200 }, cell)) },
            });

    /// <summary>What an item is carried in: a sortable list, or a drop zone. Each says when the item is over a place of
    /// its own, and when it is dropped there.</summary>
    private static VisualNode Items(List<string> heard, bool zone)
    {
        if (zone)
        {
            var grid = new Stack { Width = 200, Height = 200 };
            grid.Add(new Positioned(new DragItem(Filled(200, 80), "event"), top: 0, start: 0));
            return new DropZone(grid, "day", _ => heard.Add("dropped")) { OnHovered = over => heard.Add(over is null ? "left" : "over") };
        }
        var column = new Column(gap: 0);
        for (var i = 0; i < 2; i++) column.Add(new SortableItem(Filled(200, 80), $"item {i}"));
        return new Sortable(new Box(new BoxStyle { Width = 200, MinHeight = 200 }, column), "list", _ => heard.Add("dropped"))
        {
            OnHovered = over => heard.Add(over is null ? "left" : "over"),
        };
    }

    /// <summary>A finger that presses at the first item and pans up by 25, then rests there until
    /// <paramref name="until"/>, long past an item's hold.</summary>
    private static void Pan(PhotonHost host, float until = 600)
    {
        host.PressDown(100, 40, kind: PointerKind.Touch);
        for (var at = 16f; at < until; at += 16)
        {
            host.PointerMove(100, 15, PointerKind.Touch);
            host.RenderFrame(new DisplayListBuilder(), at);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnItemInATablesCell_IsNotPickedUp_OnceTheTablePans(bool zone)
    {
        var heard = new List<string>();
        var host = Open(Table(heard, Items(heard, zone)));

        Pan(host);
        heard.Should().Contain("table Move").And.NotContain("over", "the table has the finger, and the item's hold ended with it");
        host.PressUp(100, 15, PointerKind.Touch);

        heard[^1].Should().Be("table Up", "the release is the pan's");
        heard.Clear();
        host.PointerMove(100, 60);
        heard.Should().BeEmpty("a mouse that moves with no button down pans nothing");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnItemInATablesCell_HeldUntilItIsPickedUp_IsCarried_AndTheTableStays(bool zone)
    {
        var heard = new List<string>();
        var host = Open(Table(heard, Items(heard, zone)));

        host.PressDown(100, 40, kind: PointerKind.Touch);
        host.RenderFrame(new DisplayListBuilder(), 100);
        host.RenderFrame(new DisplayListBuilder(), 100 + SortPlacement.HoldMs);
        heard.Should().Contain("over", "the hold picked the item up");
        host.PointerMove(100, 130, PointerKind.Touch);
        host.PressUp(100, 130, PointerKind.Touch);

        heard.Should().Contain("dropped", "the moves and the release are the item's")
            .And.NotContain("table Move").And.NotContain("table Up");
        heard.Count(said => said == "table Cancel").Should().Be(1, "the table is told once that it lost the press");
    }

    [Fact]
    public void ASurfaceAroundATable_IsNotDragged_OnceTheTablePans()
    {
        var heard = new List<string>();
        var host = Open(new Draggable(Table(heard, Filled(200, 200)), _ => heard.Add("released"), DragAxis.Horizontal,
            min: 0, max: 100, onMoved: _ => heard.Add("dragged")));

        Pan(host, until: 32);
        host.PressUp(100, 15, PointerKind.Touch);
        heard[^1].Should().Be("table Up", "the pan had the finger");
        heard.Clear();
        host.PointerMove(140, 60);
        host.PointerMove(160, 60);

        heard.Should().BeEmpty("a mouse that moves with no button down drags nothing");
    }

    [Fact]
    public void AMenuAskedForInATablesCell_LeavesTheTableWhereItIs()
    {
        var heard = new List<string>();
        var host = Open(Table(heard, new ContextTarget(Filled(200, 200), _ => heard.Add("menu"))));

        host.PressDown(100, 40, kind: PointerKind.Touch);
        for (var at = 16f; at < 700; at += 16) host.RenderFrame(new DisplayListBuilder(), at);
        heard.Should().Contain("menu", "the finger held still");
        host.PointerMove(100, 100, PointerKind.Touch);
        host.PressUp(100, 100, PointerKind.Touch);

        heard.Should().NotContain("table Move").And.NotContain("table Up", "the menu took the press");
        heard.Count(said => said == "table Cancel").Should().Be(1);
    }

    [Theory]
    [InlineData(PointerKind.Touch)]
    [InlineData(PointerKind.Stylus)]
    public void ASheetsCell_IsTheOneSelected_WhenAHoldOnItAsksForItsMenu(PointerKind kind)
    {
        var heard = new List<string>();
        var sheet = new SheetController(rows: 6, cols: 2);
        SheetScrolls.Place(sheet);
        var host = Open(new ContextTarget(new SheetSurface(Filled(200, 200), sheet), _ => heard.Add("menu")));
        var held = new Point(SheetScrolls.HeaderWidth + 48, SheetScrolls.HeaderHeight + 2 * 28 + 14);

        host.PressDown(held.X, held.Y, kind: kind);
        for (var at = 16f; at < 700; at += 16) host.RenderFrame(new DisplayListBuilder(), at);
        heard.Should().Equal("menu");
        host.PointerMove(held.X, held.Y + 2 * 28, kind);
        host.PressUp(held.X, held.Y + 2 * 28, kind);

        sheet.Selection.Should().Be(new SheetRange(new CellRef(2, 0)), "what the menu does, it does to the cell it was asked of");
    }

    /// <summary>A mouse holds an item of a drop zone when the keyboard picks up an item of a list beside it.</summary>
    [Fact]
    public void AnItemTheKeyboardPicksUp_IsTheOnlyOneCarried()
    {
        var heard = new List<string>();
        var grid = new Stack { Width = 200, Height = 100 };
        grid.Add(new Positioned(new DragItem(Filled(200, 80), "event"), top: 0, start: 0));
        var list = new Column(gap: 0);
        list.Add(new SortableItem(new Pressable(Filled(200, 80), () => { }, label: "item"), "item"));
        var page = new Column(gap: 0);
        page.Add(new DropZone(grid, "day", _ => { }) { OnHovered = _ => heard.Add("zone") });
        page.Add(new Sortable(list, "list", _ => { }) { OnHovered = _ => heard.Add("list") });
        var host = Open(page);

        host.PressDown(100, 40);
        host.KeyDown("Tab");
        (host.Focused?.Label).Should().Be("item");
        host.KeyDown(" ").Should().BeTrue("Space picks the focused item up");
        host.PointerMove(100, 60);
        host.RenderFrame(new DisplayListBuilder(), 16);

        heard.Should().NotContain("zone", "the item the mouse was holding is let go of");
    }

    [Fact]
    public void ASheetsFillInAScrollView_LeavesNoPanBehind_WhenItsReleaseIsTheSheets()
    {
        var sheet = new SheetController(rows: 6, cols: 2);
        SheetScrolls.Place(sheet, down: 0);
        sheet.Document.SetCell(new CellRef(0, 0), "7");
        sheet.Selection = new SheetRange(new CellRef(0, 0));
        var page = new Column(gap: 0);
        page.Add(new SheetSurface(Filled(200, 200), sheet));
        page.Add(Filled(200, 600));
        var host = Open(new ScrollView(page) { Height = SizeValue.Fixed(400) });
        var view = host.LastFrame!.ScrollRegions.Single(r => r.MaxOffset > 0).Element;
        // A1's bottom-right corner, where the fill's handle is drawn.
        var corner = new Point(SheetScrolls.HeaderWidth + 91, SheetScrolls.HeaderHeight + 27);

        host.PressDown(corner.X, corner.Y);
        host.PointerMove(corner.X, corner.Y + 60);
        host.PressUp(corner.X, corner.Y + 60);
        sheet.Document.GetCell(new CellRef(1, 0)).Should().Be("7", "the release poured the fill, which is the sheet's");
        // Up from where the press was, the way a view at its top scrolls.
        host.PointerMove(corner.X, corner.Y - 45);
        host.RenderFrame(new DisplayListBuilder(), 100);

        host.ScrollOffsetOf(view).Should().Be(0, "a mouse that moves with no button down scrolls nothing");
    }
}
