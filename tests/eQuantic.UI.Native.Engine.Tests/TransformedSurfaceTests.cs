using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a press MEANS on a surface drawn under a scale or a rotation: the caret, the code position,
/// the cell and the canvas's coordinates land under the press, and what the host places by a caret
/// stands where the caret is drawn (#658). Since #513 such a surface takes the pointer where it is
/// drawn, and the host still turned the point into a caret, a position or a cell by subtracting the
/// corner of the box it is drawn in: exact for a translation, and twice the column the press was on
/// for a field drawn twice as large.
/// <para>
/// Each surface is laid out at 200, 200 and drawn twice as large about its centre, so a point
/// <c>(x, y)</c> from its corner is drawn <c>(2x, 2y)</c> from the corner of its box on screen.
/// </para>
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class TransformedSurfaceTests
{
    /// <summary>8dp per character, so a column is a number a test can name.</summary>
    private sealed class FixedWidthMeasurer : Framework.ITextMeasurer
    {
        public Framework.TextMeasurement Measure(string text, TypeStyle style, TypeScale typeScale,
            float maxWidth, int maxLines) =>
            new(text.Length * 8f, style.LineHeight, style.LineHeight,
                [new Framework.MeasuredLine(text.Length * 8f, false, 0, text.Length)]);
    }

    /// <summary><paramref name="surface"/> in a box of <paramref name="width"/> by
    /// <paramref name="height"/> at 200, 200, drawn under <paramref name="transform"/>.</summary>
    private static PhotonHost Mount(VisualNode surface, Transform2D transform, float width = 200, float height = 100)
    {
        var turned = new Box(new BoxStyle { Width = width, Height = height, Transform = transform }, surface);
        var page = new Box(new BoxStyle { Padding = EdgeInsets.All(200) }, turned);
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 800, 700, new FixedWidthMeasurer())
        {
            TextRasterizer = new FixedWidthRasterizer(),
        };
        // Two frames: a code surface learns how wide its viewport is from the frame before.
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    private static void Click(PhotonHost host, float x, float y)
    {
        host.PressDown(x, y);
        host.PressUp(x, y);
        host.RenderFrame(new DisplayListBuilder());
    }

    private static void Drag(PhotonHost host, float fromX, float fromY, float toX, float toY)
    {
        host.PressDown(fromX, fromY);
        host.PointerMove(toX, toY);
        host.RenderFrame(new DisplayListBuilder());
        host.PressUp(toX, toY);
        host.RenderFrame(new DisplayListBuilder());
    }

    // ---- a field --------------------------------------------------------------------------------

    /// <summary>The caret a press <paramref name="localX"/> into the field puts it at, with the field
    /// drawn under <paramref name="transform"/>, read beside the box the field is drawn in.</summary>
    private static int CaretAfterAPressAt(Transform2D transform, float localX, float scale)
    {
        var host = Mount(new TextEntry("abcdefghij", _ => { }), transform);
        var field = host.LastFrame!.TextRegions.Single().Bounds;
        Click(host, field.X + scale * localX, field.Y + field.Height / 2);
        return host.CaretIndex;
    }

    [Fact]
    public void AFieldDrawnTwiceAsLarge_PutsTheCaretUnderThePress()
    {
        var plain = CaretAfterAPressAt(Transform2D.Translate(0, 0), localX: 25, scale: 1);
        plain.Should().BeInRange(1, 9, "25dp in, the press is between two characters of the field");

        CaretAfterAPressAt(Transform2D.Scale(2), localX: 25, scale: 2)
            .Should().Be(plain, "the press is on the same character, drawn twice as large");
    }

    [Fact]
    public void ADragAcrossAFieldDrawnTwiceAsLarge_SelectsTheCharactersItCrossed()
    {
        (int, int) SelectionAfterADrag(Transform2D transform, float scale)
        {
            var host = Mount(new TextEntry("abcdefghij", _ => { }), transform);
            var field = host.LastFrame!.TextRegions.Single().Bounds;
            var y = field.Y + field.Height / 2;
            Drag(host, field.X + scale * 25, y, field.X + scale * 49, y);
            return host.Selection;
        }

        var plain = SelectionAfterADrag(Transform2D.Translate(0, 0), scale: 1);
        plain.Item2.Should().BeGreaterThan(plain.Item1, "the drag crossed three characters");

        SelectionAfterADrag(Transform2D.Scale(2), scale: 2).Should().Be(plain);
    }

    [Fact]
    public void TheCandidateWindowsAnchor_IsAFieldsCaretAsDrawn()
    {
        var host = Mount(new TextEntry("abcdefghij", _ => { }), Transform2D.Scale(2));
        var field = host.LastFrame!.TextRegions.Single().Bounds;
        Click(host, field.X + 2 * 25, field.Y + field.Height / 2);
        var caret = host.CaretIndex;

        var anchor = host.CaretRect()!.Value;

        anchor.X.Should().BeApproximately(field.X + 2 * caret * 8, 0.01f,
            "the caret is drawn after its characters, each 8dp wide and drawn 16");
        anchor.Width.Should().BeApproximately(4, 0.01f, "the 2dp caret is drawn 4 wide");
    }

    // ---- a code surface -------------------------------------------------------------------------

    private static (PhotonHost Host, CodeSurface Surface, Rect Bounds) OpenCode(string code)
    {
        var host = Mount(new CodeEditor(code, "csharp") { ShowLineNumbers = false }, Transform2D.Scale(2));
        var region = host.LastFrame!.CodeRegions.Single();
        return (host, region.Surface, region.Bounds);
    }

    [Fact]
    public void ACodeSurfaceDrawnTwiceAsLarge_PutsTheCaretOnTheLineAndColumnPressed()
    {
        var (host, surface, bounds) = OpenCode("var a = 1;\nvar b = 2;\nvar c = 3;");
        var grid = surface.Grid();

        // Line 1, column 4, dead centre of a character, so no rounding argument.
        Click(host, bounds.X + 2 * (grid.Origin.X + 4 * grid.Cell.Width),
            bounds.Y + 2 * (grid.Origin.Y + 1.5f * grid.Cell.Height));

        surface.Engine().Caret.Should().Be(new CodePosition(1, 4));
    }

    [Fact]
    public void ADragAcrossACodeSurfaceDrawnTwiceAsLarge_SelectsWhatItCrossed()
    {
        var (host, surface, bounds) = OpenCode("one two three");
        var grid = surface.Grid();
        var y = bounds.Y + 2 * (grid.Origin.Y + grid.Cell.Height / 2);

        Drag(host, bounds.X + 2 * grid.Origin.X, y, bounds.X + 2 * (grid.Origin.X + 7 * grid.Cell.Width), y);

        surface.Engine().Document.TextIn(surface.Engine().Selection).Should().Be("one two");
    }

    [Fact]
    public void TheCandidateWindowsAnchor_IsACodeSurfacesCaretAsDrawn()
    {
        var (host, surface, bounds) = OpenCode("var a = 1;\nvar b = 2;");
        var grid = surface.Grid();
        Click(host, bounds.X + 2 * (grid.Origin.X + 4 * grid.Cell.Width),
            bounds.Y + 2 * (grid.Origin.Y + 1.5f * grid.Cell.Height));
        var caret = surface.Model.Carets[0];

        host.CaretRect().Should().Be(new Rect(bounds.X + 2 * caret.X, bounds.Y + 2 * caret.Y,
            2 * caret.Width, 2 * caret.Height));
    }

    // ---- what a code surface offers ---------------------------------------------------------------

    /// <summary>A code editor in a box of 300 by 200 at 200, 200, turned <paramref name="degrees"/>
    /// about its centre, under a pointer, whose rows are no taller than the list.</summary>
    private static PhotonHost MountList(float degrees)
    {
        var host = Mount(new CodeEditor("var Column = 1;\n        \n\n\n\n\n\n", "csharp")
        {
            ShowLineNumbers = false,
            Completions = [new ListCompletionProvider(new CodeCompletionItem("Column"), new CodeCompletionItem("ColorToken"))],
        }, Transform2D.Rotate(degrees), width: 300, height: 200);
        host.Density = Density.Compact;
        return host;
    }

    /// <summary>Where <paramref name="point"/>, laid out in the box of <see cref="MountList"/>, is
    /// drawn with the box turned <paramref name="degrees"/> about its centre, (350, 300).</summary>
    private static Point Turned(Point point, float degrees)
    {
        var drawn = Matrix2D.Rotation(degrees * MathF.PI / 180).Transform(new Point(point.X - 350, point.Y - 300));
        return new Point(350 + drawn.X, 300 + drawn.Y);
    }

    /// <summary>Types <paramref name="text"/> and settles the frames its list needs.</summary>
    private static RealizeResult Type(PhotonHost host, string text)
    {
        foreach (var c in text) host.TextInput(c.ToString());
        host.RenderFrame(new DisplayListBuilder());
        return host.RenderFrame(new DisplayListBuilder());
    }

    /// <summary>
    /// What a code surface offers at its caret takes the pointer in its own shape, as the surface does
    /// (Copilot on #690): the box around a turned list holds corners no row is drawn in, and the code
    /// drawn there lost its beam and its presses to the list.
    /// </summary>
    [Fact]
    public void AListOnATurnedCodeSurface_TakesThePointerInItsOwnShape()
    {
        // Laid out unturned first, to read where the code and its list stand in the space they keep.
        var plain = MountList(0);
        var region = plain.LastFrame!.CodeRegions.Single();
        var code = region.Bounds;
        var grid = region.Surface.Grid();
        var word = new Point(code.X + grid.Origin.X + 9.5f * grid.Cell.Width,
            code.Y + grid.Origin.Y + 1.5f * grid.Cell.Height);   // past the end of line 1
        Click(plain, word.X, word.Y);
        var list = Type(plain, "Co").Offered()!.Value;

        const float degrees = 30;
        var host = MountList(degrees);
        var surface = host.LastFrame!.CodeRegions.Single().Surface;
        var at = Turned(word, degrees);
        Click(host, at.X, at.Y);
        var box = Type(host, "Co").Offered()!.Value;
        surface.Engine().Caret.Should().Be(new CodePosition(1, 10), "the press put the caret after line 1 and the word followed");

        // The corner of the box around the turned list that lies farthest from the list, once taken
        // back into the surface's space, and inside the code: no row reaches it, even with a target's
        // margin.
        float Outside(Point local) =>
            MathF.Max(MathF.Max(list.Left - local.X, local.X - list.Right), MathF.Max(list.Top - local.Y, local.Y - list.Bottom));
        var corner = new Point[]
            {
                new(box.Left + 2, box.Top + 2), new(box.Right - 2, box.Top + 2),
                new(box.Left + 2, box.Bottom - 2), new(box.Right - 2, box.Bottom - 2),
            }
            .Where(p => code.Contains(Turned(p, -degrees)))
            .MaxBy(p => Outside(Turned(p, -degrees)));
        Outside(Turned(corner, -degrees)).Should().BeGreaterThan(8, "the corner is well outside the list, in its own space");

        host.CursorAt(corner.X, corner.Y).Should().Be(CursorShape.Text, "the code is drawn there, and no row of the list");
        Click(host, corner.X, corner.Y);
        surface.Engine().Caret.Should().NotBe(new CodePosition(1, 10), "the press landed on the code and moved its caret");
    }

    // ---- a spreadsheet --------------------------------------------------------------------------

    private const float Col = SheetDocument.DefaultColWidth;
    private const float Row = SheetDocument.DefaultRowHeight;

    private static (PhotonHost Host, SheetController Sheet, Rect Bounds) OpenSheet(Transform2D transform)
    {
        var sheet = new SheetController(rows: 10, cols: 4);
        var host = Mount(new SheetSurface(new Box(new BoxStyle { Width = 200, Height = 200 }), sheet),
            transform, height: 200);
        return (host, sheet, host.LastFrame!.SheetRegions.Single().Bounds);
    }

    [Fact]
    public void ASheetDrawnTwiceAsLarge_SelectsTheCellPressed()
    {
        var (host, sheet, bounds) = OpenSheet(Transform2D.Scale(2));

        // The middle of row 2, column 1.
        Click(host, bounds.X + 2 * 1.5f * Col, bounds.Y + 2 * 2.5f * Row);

        sheet.Selection.Focus.Should().Be(new CellRef(2, 1));
    }

    [Fact]
    public void ADragAcrossASheetDrawnTwiceAsLarge_StretchesTheRangeToTheCellUnderThePointer()
    {
        var (host, sheet, bounds) = OpenSheet(Transform2D.Scale(2));

        Drag(host, bounds.X + 2 * 1.5f * Col, bounds.Y + 2 * 2.5f * Row,
            bounds.X + 2 * 0.5f * Col, bounds.Y + 2 * 3.5f * Row);

        sheet.Selection.Should().Be(new SheetRange(new CellRef(2, 1), new CellRef(3, 0)));
    }

    [Fact]
    public void ASheetDrawnTwiceAsLarge_GivesItsFillHandleWhereTheHandleIsDrawn()
    {
        var (host, sheet, bounds) = OpenSheet(Transform2D.Scale(2));

        // The bottom-right corner of the selected cell, A1, as drawn.
        host.PressDown(bounds.X + 2 * Col, bounds.Y + 2 * Row);

        sheet.Filling.Should().BeTrue("the press grabbed the handle drawn at the cell's corner");
    }

    [Fact]
    public void AFillDraggedOnASheetDrawnTwiceAsLarge_ReachesTheCellUnderThePointer()
    {
        var (host, sheet, bounds) = OpenSheet(Transform2D.Scale(2));

        host.PressDown(bounds.X + 2 * Col, bounds.Y + 2 * Row);
        host.PointerMove(bounds.X + 2 * 0.5f * Col, bounds.Y + 2 * 2.5f * Row);

        sheet.FillTarget.Should().Be(new SheetRange(new CellRef(1, 0), new CellRef(2, 0)),
            "the pointer is over row 2 of the first column, as drawn");
    }

    [Fact]
    public void ASheetTurnedAQuarter_SelectsTheCellPressed_AlongItsOwnAxes()
    {
        // A square sheet turned about its centre covers the same square, its rows now running down
        // the screen's columns: a press is tested along the sheet's own axes, not the screen's.
        var (host, sheet, bounds) = OpenSheet(Transform2D.Rotate(90));
        var local = new Point(1.5f * Col, 2.5f * Row);   // the middle of row 2, column 1
        var fromCentre = new Point(local.X - 100, local.Y - 100);
        var drawn = Matrix2D.Rotation(MathF.PI / 2).Transform(fromCentre);

        Click(host, bounds.Center.X + drawn.X, bounds.Center.Y + drawn.Y);

        sheet.Selection.Focus.Should().Be(new CellRef(2, 1));
    }

    // ---- a reveal -------------------------------------------------------------------------------

    /// <summary>
    /// How far a scroll view scrolled to reveal the sixth of ten controls Tab reached, drawn under
    /// <paramref name="transform"/>. A scroll offset is a distance in the space the scroll view was
    /// laid out in, so a scroll view drawn twice as large scrolls exactly as far: measured on screen,
    /// it scrolled twice as far as it had to.
    /// </summary>
    private static float ScrolledToTheSixthControl(Transform2D transform)
    {
        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        for (var i = 0; i < 10; i++)
            column.Add(new Pressable(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 40 }), () => { }));
        var host = Mount(new ScrollView(column) { Width = SizeValue.Fill, Height = SizeValue.Fixed(100) }, transform);

        for (var i = 0; i < 6; i++)
        {
            host.KeyDown("Tab");
            host.RenderFrame(new DisplayListBuilder());
        }
        return host.ScrollOffsetOf(host.LastFrame!.ScrollRegions.Single(r => r.MaxOffset > 0).Element);
    }

    [Fact]
    public void AScrollViewDrawnTwiceAsLarge_RevealsAFocusedControlAsFarAsItWouldUnscaled()
    {
        var plain = ScrolledToTheSixthControl(Transform2D.Translate(0, 0));
        plain.Should().BeGreaterThan(0, "the sixth control is below the view");

        ScrolledToTheSixthControl(Transform2D.Scale(2)).Should().BeApproximately(plain, 0.01f);
    }

    /// <summary>
    /// ...and turned (Copilot's second round on #690). The control crossed into the scroll view's
    /// space as the box around it on screen, taken back through the inverse: under a turn that box grew
    /// a control at the foot of the view into one reaching above its top, and the view scrolled up.
    /// </summary>
    [Fact]
    public void AScrollViewTurned_RevealsAFocusedControlAsFarAsItWouldUnturned()
    {
        var plain = ScrolledToTheSixthControl(Transform2D.Translate(0, 0));

        ScrolledToTheSixthControl(Transform2D.Rotate(45)).Should().BeApproximately(plain, 0.01f);
    }

    /// <summary>How far a code editor's own view scrolled to follow a caret twenty lines down,
    /// with the editor drawn under <paramref name="transform"/>, <paramref name="scale"/> times as
    /// large.</summary>
    private static float ScrolledToFollowTheCaret(Transform2D transform, float scale)
    {
        var code = string.Join("\n", Enumerable.Range(0, 80).Select(i => $"line {i}"));
        var host = Mount(new CodeEditor(code, "csharp") { ShowLineNumbers = false, MaxHeight = 100 }, transform,
            width: 300);
        var region = host.LastFrame!.CodeRegions.Single();
        var grid = region.Surface.Grid();
        Click(host, region.Bounds.X + scale * (grid.Origin.X + grid.Cell.Width),
            region.Bounds.Y + scale * (grid.Origin.Y + grid.Cell.Height / 2));

        for (var i = 0; i < 20; i++)
        {
            host.KeyDown("ArrowDown");
            host.RenderFrame(new DisplayListBuilder());
        }
        host.RenderFrame(new DisplayListBuilder());
        var viewport = host.LastFrame!.ScrollRegions.First(r => r.Axis == ScrollAxis.Vertical
            && Positions.IsUnder(region.Element, r.Element) && r.MaxOffset > 0);
        return host.ScrollOffsetOf(viewport.Element);
    }

    [Fact]
    public void ACodeEditorDrawnTwiceAsLarge_FollowsItsCaretAsFarAsItWouldUnscaled()
    {
        var plain = ScrolledToFollowTheCaret(Transform2D.Translate(0, 0), scale: 1);
        plain.Should().BeGreaterThan(0, "the caret went twenty lines down a view of five");

        ScrolledToFollowTheCaret(Transform2D.Scale(2), scale: 2).Should().BeApproximately(plain, 0.01f);
    }

    /// <summary>How far a code editor's own view scrolled to follow its caret twenty lines down, with
    /// the editor drawn under <paramref name="transform"/> and handed the keyboard by its controller,
    /// so no press has to be aimed through a turn.</summary>
    private static float ScrolledToFollowTheCaretOnRequest(Transform2D transform)
    {
        var code = string.Join("\n", Enumerable.Range(0, 80).Select(i => $"line {i}"));
        var editor = new CodeEditor(code, "csharp") { ShowLineNumbers = false, MaxHeight = 100 };
        var host = Mount(editor, transform, width: 300);
        editor.Editor.FocusNode.RequestFocus();
        host.RenderFrame(new DisplayListBuilder());

        for (var i = 0; i < 20; i++)
        {
            host.KeyDown("ArrowDown");
            host.RenderFrame(new DisplayListBuilder());
        }
        host.RenderFrame(new DisplayListBuilder());
        var region = host.LastFrame!.CodeRegions.Single();
        var viewport = host.LastFrame!.ScrollRegions.First(r => r.Axis == ScrollAxis.Vertical
            && Positions.IsUnder(region.Element, r.Element) && r.MaxOffset > 0);
        return host.ScrollOffsetOf(viewport.Element);
    }

    /// <summary>...and turned (Copilot's second round on #690): the caret crossed as the box around
    /// it on screen, which a turn grows, and the view did not follow it as far as it would unturned.</summary>
    [Fact]
    public void ACodeEditorTurned_FollowsItsCaretAsFarAsItWouldUnturned()
    {
        var plain = ScrolledToFollowTheCaretOnRequest(Transform2D.Translate(0, 0));
        plain.Should().BeGreaterThan(0, "the caret went twenty lines down a view of five");

        ScrolledToFollowTheCaretOnRequest(Transform2D.Rotate(45)).Should().BeApproximately(plain, 0.01f);
    }

    // ---- a canvas -------------------------------------------------------------------------------

    [Fact]
    public void ACanvasDrawnTwiceAsLarge_HearsThePointerInItsOwnCoordinates()
    {
        var seen = new List<CanvasPointer>();
        var host = Mount(new Canvas(_ => { },
            onPointerDown: seen.Add,
            onPointerMove: seen.Add,
            onPointerUp: seen.Add),
            Transform2D.Scale(2), width: 100, height: 100);
        var bounds = host.LastFrame!.CanvasRegions.Single().Bounds;

        // A drag that spans frames: the canvas it began on is found again in each one.
        Drag(host, bounds.X + 2 * 30, bounds.Y + 2 * 40, bounds.X + 2 * 45, bounds.Y + 2 * 20);

        seen.Select(p => (p.X, p.Y)).Should().Equal([(30f, 40f), (45f, 20f), (45f, 20f)],
            "the press is 30 and 40 into the canvas as drawn, twice as large, and the drag and the "
            + "release 45 and 20");
    }

    // ---- a captured gesture ---------------------------------------------------------------------

    private static Framework.LayoutNode? FindDraggable(Framework.LayoutNode node) => node.Source is Draggable
        ? node
        : node.Children.Select(FindDraggable).FirstOrDefault(found => found is not null);

    /// <summary>A surface 200 wide that fills its turned box, and where its drag ended.</summary>
    private static (PhotonHost Host, Func<float> Released) MountDrag(Transform2D transform, bool normalized = false)
    {
        var released = float.NaN;
        var drag = new Draggable(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }), value => released = value,
            axis: DragAxis.Horizontal,
            min: -1000,
            max: 1000,
            normalized: normalized);
        return (Mount(drag, transform), () => released);
    }

    private static float DragOffsetAfter(PhotonHost host, float fromX, float fromY, float toX, float toY)
    {
        host.PressDown(fromX, fromY);
        host.PointerMove(toX, toY);
        host.RenderFrame(new DisplayListBuilder());
        return FindDraggable(host.LastFrame!.Root)!.DragOffset;
    }

    /// <summary>
    /// A drag under a scale travels in the surface's own space: 40 on the screen is 20 of a surface
    /// drawn twice as large, which is what it reports and what it stores, so its drawing follows the
    /// finger by 40. Read on the screen it stored 40 and was drawn 80 away (#734).
    /// </summary>
    [Fact]
    public void ADragDrawnTwiceAsLarge_TravelsInItsOwnSpace()
    {
        var (host, released) = MountDrag(Transform2D.Scale(2));

        DragOffsetAfter(host, 300, 250, 340, 250).Should().BeApproximately(20, 0.01f);

        host.PressUp(340, 250);
        released().Should().BeApproximately(20, 0.01f);
    }

    /// <summary>Normalized, it divides by its own extent: 40 on the screen of a surface 200 wide
    /// drawn at 400 is 0.1 of it, and 20 of its own dp painted.</summary>
    [Fact]
    public void ANormalizedDragDrawnTwiceAsLarge_DividesByItsOwnExtent()
    {
        var (host, released) = MountDrag(Transform2D.Scale(2), normalized: true);

        DragOffsetAfter(host, 300, 250, 340, 250).Should().BeApproximately(20, 0.01f);

        host.PressUp(340, 250);
        released().Should().BeApproximately(0.1f, 0.001f);
    }

    /// <summary>Turned a quarter, a horizontal drag runs down the screen, where its track is drawn.
    /// It heard no travel there, and a sideways move, across its track, drove it instead.</summary>
    [Fact]
    public void ADragTurnedAQuarter_TravelsAlongItsDrawnTrack()
    {
        var (host, released) = MountDrag(Transform2D.Rotate(90));

        DragOffsetAfter(host, 300, 250, 300, 290).Should().BeApproximately(40, 0.01f);

        host.PressUp(300, 290);
        released().Should().BeApproximately(40, 0.01f);
    }

    /// <summary>
    /// A surface turned by its OWN transform turns what it draws, not the line its offset moves along:
    /// the offset is painted outside the surface's transform, so the drag is read along the axis
    /// around it, and a normalized one divides by the surface's own extent. The web reads it the same
    /// way, since its `translate` is applied outside the box's own `transform` (#1204).
    /// </summary>
    [Fact]
    public void ADragWhoseSurfaceIsTurnedByItsOwnTransform_TravelsAlongTheAxisItsOffsetMovesOn()
    {
        var released = float.NaN;
        var turned = new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill, Transform = Transform2D.Rotate(90) });
        var drag = new Draggable(turned, value => released = value,
            axis: DragAxis.Horizontal,
            min: 0,
            max: 1,
            normalized: true);
        var host = Mount(drag, Transform2D.Translate(0, 0));

        DragOffsetAfter(host, 300, 250, 340, 250).Should().BeApproximately(40, 0.01f);

        host.PressUp(340, 250);
        released.Should().BeApproximately(0.2f, 0.001f, "40 of its own 200, as the web reports it");
    }

    /// <summary>A slop is the finger's: the same 16 on the screen arms a drag past a slop of 12 at any
    /// size it is drawn, and 8 arms none, as the web measures it. In the surface's own space 16 was
    /// only 8 at twice the size, and a surface drawn at a quarter armed on a tremor of 4.</summary>
    [Theory]
    [InlineData(2f, 8f)]
    [InlineData(0.25f, 64f)]
    public void ADragArms_ByTheDistanceOnTheScreen(float scale, float local)
    {
        var (past, _) = MountDrag(Transform2D.Scale(scale));
        DragOffsetAfter(past, 300, 250, 316, 250).Should().BeApproximately(local, 0.01f, "past the slop it arms");

        var (inside, _) = MountDrag(Transform2D.Scale(scale));
        DragOffsetAfter(inside, 300, 250, 308, 250).Should().Be(0, "inside it, nothing has moved");
    }

    /// <summary>A transform's result moves under a surface that follows the finger, so the gesture
    /// measures against the transform it pressed: a second move lands where the first ended.</summary>
    [Fact]
    public void ADragDrawnTwiceAsLarge_KeepsMeasuringFromWhereItStarted()
    {
        var (host, _) = MountDrag(Transform2D.Scale(2));

        DragOffsetAfter(host, 300, 250, 340, 250);
        host.PointerMove(380, 250);
        host.RenderFrame(new DisplayListBuilder());

        FindDraggable(host.LastFrame!.Root)!.DragOffset.Should().BeApproximately(40, 0.01f);
    }

    /// <summary>A dismiss counts its threshold in its own space too: the same distance on the screen
    /// is half of it at twice the size, short of the threshold.</summary>
    [Fact]
    public void ADismissDrawnTwiceAsLarge_CountsItsThresholdInItsOwnSpace()
    {
        var dismissed = false;
        var sheet = new DragDismiss(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }), () => dismissed = true);
        var host = Mount(sheet, Transform2D.Scale(2));

        host.PressDown(300, 250);
        host.PointerMove(300, 250 + DragDismiss.ThresholdDp + 1);
        host.RenderFrame(new DisplayListBuilder());
        host.PressUp(300, 250 + DragDismiss.ThresholdDp + 1);

        dismissed.Should().BeFalse("that is half the threshold of a sheet drawn twice as large");
    }

    /// <summary>A list the finger pans, as tall as its transform lets it be.</summary>
    private static PhotonHost MountPannableList(Transform2D transform)
    {
        var column = new Column(gap: 0) { Width = SizeValue.Fill };
        for (var i = 0; i < 12; i++) column.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 40 }));
        return Mount(new ScrollView(column) { Width = SizeValue.Fill, Height = SizeValue.Fixed(100) }, transform);
    }

    private static float OffsetOfTheList(PhotonHost host) =>
        host.ScrollOffsetOf(host.LastFrame!.ScrollRegions.Single(r => r.MaxOffset > 0).Element);

    private static float OffsetAfterAPan(PhotonHost host, float fromX, float fromY, float toX, float toY)
    {
        host.PressDown(fromX, fromY, kind: PointerKind.Touch);
        host.PointerMove(toX, toY, PointerKind.Touch);
        host.RenderFrame(new DisplayListBuilder());
        return OffsetOfTheList(host);
    }

    /// <summary>A pan moves content under the finger: 40 on the screen of a list drawn twice as large
    /// is 20 of its own offset. Written as 40, the content ran 80 away from the finger (#734).</summary>
    [Fact]
    public void APanDrawnTwiceAsLarge_ScrollsByItsOwnDistance()
    {
        var host = MountPannableList(Transform2D.Scale(2));

        OffsetAfterAPan(host, 300, 250, 300, 210).Should().BeApproximately(20, 0.01f);
    }

    /// <summary>Turned a quarter, a vertical list runs sideways on the screen, and pans that way:
    /// its own space's down is the screen's left.</summary>
    [Fact]
    public void APanTurnedAQuarter_ScrollsAlongItsDrawnAxis()
    {
        var host = MountPannableList(Transform2D.Rotate(90));

        OffsetAfterAPan(host, 300, 250, 340, 250).Should().BeApproximately(40, 0.01f);
    }

    /// <summary>A flick's speed is in the list's own space as well: the same gesture in that space
    /// lands the same fling, whatever size it is drawn at.</summary>
    [Fact]
    public void AFlickDrawnTwiceAsLarge_FlingsAsFarAsItsOwnDistanceAsks()
    {
        static float FlungTo(Transform2D transform, float scale)
        {
            var host = MountPannableList(transform);
            host.RenderFrame(new DisplayListBuilder(), 1000);
            host.PressDown(300, 250, kind: PointerKind.Touch);
            host.PointerMove(300, 250 - 30 * scale, PointerKind.Touch);
            host.RenderFrame(new DisplayListBuilder(), 1016);
            host.PointerMove(300, 250 - 60 * scale, PointerKind.Touch);
            host.RenderFrame(new DisplayListBuilder(), 1032);
            host.PressUp(300, 250 - 60 * scale, PointerKind.Touch);
            for (var t = 1048; t < 2600; t += 16) host.RenderFrame(new DisplayListBuilder(), t);
            return OffsetOfTheList(host);
        }

        FlungTo(Transform2D.Scale(2), 2).Should().BeApproximately(FlungTo(Transform2D.Scale(1), 1), 0.5f);
    }
}
