using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What an editor offers and explains stands whole past its own edge (#1024), on Photon: an editor one line tall shows its
/// list, its card and the panel of its call whole, in a page, in a dialog, in a scroller and under a scale, over whatever
/// the page has there, which then takes no press. Each stands inside the window, and none is drawn while its line is out of
/// sight, when the keys it would take are the code's.
/// <para>
/// The window is 600 by 400, and what stands in it keeps <see cref="Anchored.ViewportInset"/> from its edges, as an
/// anchored panel does. The providers answer at once, which needs the process's dispatcher unarmed.
/// </para>
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class OffersPastTheEdgeTests : IDisposable
{
    private const float WindowWidth = 600;
    private const float WindowHeight = 400;

    /// <summary>A box a line of code fits in and no more.</summary>
    private const float OneLine = 28;

    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public OffersPastTheEdgeTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    // ---- the fixtures ---------------------------------------------------------------------------

    private sealed class Explainer : ICodeHoverProvider
    {
        public Task<CodeHover?> HoverAsync(CodeDocument document, CodePosition position, CancellationToken cancellation)
        {
            var word = document.WordAt(position);
            return Task.FromResult<CodeHover?>(word.IsEmpty ? null
                : new CodeHover(word, "What the word is for, said in one line.") { Signature = $"int {document.TextIn(word)}" });
        }
    }

    private static CodeEditor Editor(string code = "", float height = OneLine)
    {
        var editor = new CodeEditor(code, "csharp")
        {
            ShowLineNumbers = false,
            Height = SizeValue.Fixed(height),
            Completions = [new ListCompletionProvider([.. Enumerable.Range(0, 12).Select(i => new CodeCompletionItem($"Item{i:00}"))])],
            HoverProviders = [new Explainer()],
            SignatureProviders = [CallSignatures.ColumnOnly()],
        };
        editor.Editor.Hover.Delay = TimeSpan.Zero;
        editor.Editor.SignatureHelp.Delay = TimeSpan.Zero;
        return editor;
    }

    private static Box Tall(float height) => new(new BoxStyle { Width = SizeValue.Fill, Height = height });

    /// <summary><paramref name="parts"/> stacked from the window's top, with nothing between them.</summary>
    private static Column Page(params VisualNode[] parts)
    {
        var page = new Column(gap: 0) { Width = SizeValue.Fill };
        foreach (var part in parts) page.Add(part);
        return page;
    }

    private static PhotonHost Host(VisualNode root) =>
        new(root, PhotonTheme.Instance, TestSettings.Light, WindowWidth, WindowHeight)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            Density = Density.Compact,
            SmoothScroll = false,
        };

    /// <summary>The frames a change needs: one to build it, and one that knows the room the first one told.</summary>
    private static RealizeResult Settle(PhotonHost host)
    {
        host.RenderFrame(new DisplayListBuilder());
        return host.RenderFrame(new DisplayListBuilder());
    }

    private static void Click(PhotonHost host, float x, float y)
    {
        host.PressDown(x, y);
        host.PressUp(x, y);
        Settle(host);
    }

    private static CodeRegion RegionOf(RealizeResult frame, CodeEditor editor) =>
        frame.CodeRegions.Single(region => ReferenceEquals(region.Surface.Model, editor.Editor));

    /// <summary>Where the line at <paramref name="position"/> stands on screen, in an editor nothing transforms.</summary>
    private static Rect OnScreen(RealizeResult frame, CodeEditor editor, CodePosition position)
    {
        var at = editor.Editor.CaretRect(position);
        var bounds = RegionOf(frame, editor).Bounds;
        return at with { X = bounds.X + at.X, Y = bounds.Y + at.Y };
    }

    /// <summary>Puts the keyboard in <paramref name="editor"/> with a press on its first line, and types.</summary>
    private static RealizeResult TypeIn(PhotonHost host, CodeEditor editor, string text)
    {
        var line = OnScreen(Settle(host), editor, new CodePosition(0, 0));
        Click(host, line.X + 1, line.Y + line.Height / 2);
        host.KeyDown("End");
        foreach (var c in text) host.TextInput(c.ToString());
        return Settle(host);
    }

    private static RealizeResult RestOn(PhotonHost host, CodeEditor editor, int column, int line = 0)
    {
        var at = OnScreen(Settle(host), editor, new CodePosition(line, column));
        host.PointerMove(at.X + editor.Editor.Grid.Cell.Width / 2, at.Y + at.Height / 2);
        return Settle(host);
    }

    private static List<SemanticNode> Options(PhotonHost host) =>
        [.. host.Semantics().Where(node => node.Role == SemanticRole.Option)];

    private static void StandsInTheWindow(Rect note)
    {
        note.Top.Should().BeGreaterThanOrEqualTo(Anchored.ViewportInset - 0.01f, "it keeps its distance from the window's top");
        note.Bottom.Should().BeLessThanOrEqualTo(WindowHeight - Anchored.ViewportInset + 0.01f, "and from its foot");
        note.Left.Should().BeGreaterThanOrEqualTo(Anchored.ViewportInset - 0.01f, "and from its sides");
        note.Right.Should().BeLessThanOrEqualTo(WindowWidth - Anchored.ViewportInset + 0.01f);
    }

    /// <summary>What is painted in the box <paramref name="note"/> is cut by nothing smaller than the box: read from the
    /// commands of the frame, since a region registered whole says nothing of the pixels.</summary>
    private static void IsPaintedWhole(PhotonHost host, Rect note)
    {
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder);
        var drawn = new List<DrawCommand>();
        foreach (var command in builder.Build().Commands)
        {
            var at = command.Transform.TransformBounds(command.Shape.Rect);
            if (MathF.Abs(at.X - note.X) < 1.5f && MathF.Abs(at.Y - note.Y) < 1.5f
                && MathF.Abs(at.Right - note.Right) < 1.5f && MathF.Abs(at.Bottom - note.Bottom) < 1.5f) drawn.Add(command);
        }
        drawn.Should().NotBeEmpty("the note's own box is painted, its surface and its frame");
        drawn.Should().OnlyContain(command => command.Clip == null
            || (command.Clip.Value.Rect.Top <= note.Top + 0.5f && command.Clip.Value.Rect.Bottom >= note.Bottom - 0.5f),
            "and no box around the editor cuts it");
    }

    // ---- one line tall --------------------------------------------------------------------------

    [Fact]
    public void AListOfAnEditorOneLineTall_StandsWholeUnderIt_AndItsLastRowIsPressed()
    {
        var editor = Editor();
        var host = Host(Page(Tall(100), editor));

        var frame = TypeIn(host, editor, "Item");

        var region = RegionOf(frame, editor);
        region.Visible!.Value.Height.Should().BeLessThanOrEqualTo(OneLine, "the editor shows one line");
        var list = frame.OfferedBy(region)!.Value;
        var rows = Options(host);
        rows.Should().HaveCount(12, "every row, as in an editor with room for them");
        var line = OnScreen(frame, editor, editor.Editor.Completion.Start);
        list.Top.Should().BeApproximately(line.Bottom, 0.5f, "under the line it completes");
        list.Bottom.Should().BeGreaterThan(region.Visible!.Value.Bottom + 100, "and far past the editor's own edge");
        StandsInTheWindow(list);
        IsPaintedWhole(host, list);

        var last = rows[^1].Bounds;
        list.Contains(last.Center).Should().BeTrue();
        host.CursorAt(last.Center.X, last.Bottom - 2).Should().Be(CursorShape.Pointer, "a row is a press all the way down");
        Click(host, last.Center.X, last.Bottom - 2);
        editor.Editor.Document.Text.Should().Be("Item11", "the last row shown is the one pressed");
    }

    [Fact]
    public void AListOfAnEditorAtTheWindowsFoot_StandsOverTheLine()
    {
        var editor = Editor();
        var host = Host(Page(Tall(WindowHeight - 2 * OneLine), editor));

        var frame = TypeIn(host, editor, "Item");

        var list = frame.OfferedBy(RegionOf(frame, editor))!.Value;
        Options(host).Should().HaveCount(12);
        list.Bottom.Should().BeApproximately(OnScreen(frame, editor, editor.Editor.Completion.Start).Top, 0.5f,
            "the window has no room under the line, and the page above it does");
        StandsInTheWindow(list);
        IsPaintedWhole(host, list);
    }

    [Fact]
    public void ACardOfAnEditorOneLineTall_StandsWholeOverIt()
    {
        var editor = Editor("var name = 1;");
        var host = Host(Page(Tall(100), editor));

        var frame = RestOn(host, editor, 5);

        var card = frame.NotesOf(RegionOf(frame, editor)).Should().ContainSingle("the word is explained").Subject;
        card.Bottom.Should().BeApproximately(OnScreen(frame, editor, new CodePosition(0, 4)).Top, 0.5f, "over the line, on the page above");
        card.Height.Should().BeGreaterThan(OneLine, "a signature and a sentence are taller than the editor");
        IsPaintedWhole(host, card);
    }

    [Fact]
    public void ThePanelOfACall_InAnEditorOneLineTall_StandsWholeOverIt()
    {
        var editor = Editor();
        var host = Host(Page(Tall(100), editor));

        var frame = TypeIn(host, editor, "Column(");

        var panel = frame.NotesOf(RegionOf(frame, editor)).Should().ContainSingle("the call is explained").Subject;
        panel.Bottom.Should().BeApproximately(OnScreen(frame, editor, editor.Editor.Caret).Top, 0.5f);
        IsPaintedWhole(host, panel);
    }

    /// <summary>An editor in a window with no room for the panel whole draws none, and ↑ and ↓ are the caret's: a panel a
    /// person can't see used to take them.</summary>
    [Fact]
    public void APanelWithNoRoomOnEitherSide_IsNotDrawn_AndTakesNoKey()
    {
        var editor = Editor("\n");
        editor.SignatureProviders = [CallSignatures.Overloaded()];
        var host = new PhotonHost(Page(Tall(20), editor), PhotonTheme.Instance, TestSettings.Light, WindowWidth, 60)
        {
            TextRasterizer = new FixedWidthRasterizer(), Density = Density.Compact, SmoothScroll = false,
        };

        var frame = TypeIn(host, editor, "Add(");

        editor.Editor.SignatureHelp.IsOpen.Should().BeTrue("the call is still being explained");
        frame.NotesOf(RegionOf(frame, editor)).Should().BeNull("a panel cut says nothing whole");
        var overload = editor.Editor.SignatureHelp.ActiveSignature;
        host.KeyDown("ArrowDown");
        Settle(host);
        editor.Editor.Caret.Line.Should().Be(1, "the arrow moved the caret");
        editor.Editor.SignatureHelp.ActiveSignature.Should().Be(overload, "and turned no overload");
    }

    /// <summary>A card taller than both sides of its line is cut at the window's edge wherever the line stands: measured one
    /// way and compared another, the room it was cut to was a rounding step short of it at some of these heights, and no card
    /// was drawn while Escape was still the card's.</summary>
    [Fact]
    public void ACardTallerThanBothSidesOfItsLine_IsDrawnCut_WhereverTheLineStands()
    {
        for (var step = 0; step < 40; step++)
        {
            var editor = Editor(string.Join('\n', Enumerable.Repeat("var name = 1;", 20)), height: 60);
            editor.HoverProviders = [new LongExplainer()];
            var host = new PhotonHost(Page(Tall(50.3f), editor), PhotonTheme.Instance, TestSettings.Light, WindowWidth, 160)
            {
                TextRasterizer = new FixedWidthRasterizer(), Density = Density.Compact, SmoothScroll = false,
            };

            Settle(host);
            host.ScrollBy(100, 80, 0, 40 + step * 0.137f).Should().BeTrue();

            var frame = RestOn(host, editor, 5, line: 4);

            editor.Editor.Hover.IsOpen.Should().BeTrue();
            var card = frame.NotesOf(RegionOf(frame, editor)).Should().ContainSingle($"a card shows at step {step}").Subject;
            card.Height.Should().BeLessThan(100, "neither side has room for the eight lines");
        }
    }

    // ---- where the editor stands ----------------------------------------------------------------

    [Fact]
    public void InADialog_TheListStandsPastTheDialogsEdge_AndOverIt()
    {
        var editor = Editor();
        var card = new Box(new BoxStyle { Width = 300, Height = 60, Clip = true, Background = PhotonTheme.Instance.Surface }, editor);
        var host = Host(Page(Tall(100), new Overlay(new Box(new BoxStyle { Padding = new EdgeInsets(100, 100, 0, 0) }, card))));

        var frame = TypeIn(host, editor, "Item");

        var list = frame.OfferedBy(RegionOf(frame, editor))!.Value;
        list.Bottom.Should().BeGreaterThan(160 + 100, "the list runs far past the dialog, which clips what it holds");
        StandsInTheWindow(list);
        IsPaintedWhole(host, list);
        var last = Options(host)[^1].Bounds;
        Click(host, last.Center.X, last.Center.Y);
        editor.Editor.Document.Text.Should().Be("Item11");
    }

    [Fact]
    public void InAScroller_TheListFollowsItsLine_AndLeavesWithIt()
    {
        var editor = Editor("\n");
        var scroller = new ScrollView(Page(Tall(40), editor, Tall(400))) { Width = SizeValue.Fill, Height = 120 };
        var host = Host(Page(Tall(50), scroller));

        var before = TypeIn(host, editor, "Item");
        var list = before.OfferedBy(RegionOf(before, editor))!.Value;
        list.Bottom.Should().BeGreaterThan(170 + 50, "the list runs past the scroller's foot");
        IsPaintedWhole(host, list);

        host.ScrollBy(300, 160, 0, 30).Should().BeTrue("the page scrolls under the pointer, beside the list");
        var moved = Settle(host);
        moved.OfferedBy(RegionOf(moved, editor))!.Value.Top.Should().BeApproximately(list.Top - 30, 0.5f, "the list goes with its line");

        host.ScrollBy(300, 60, 0, 100).Should().BeTrue();
        var gone = Settle(host);
        editor.Editor.Completion.IsOpen.Should().BeTrue("a scroll moves no caret");
        gone.PanelLayers.Should().BeEmpty("the line is out of sight, and nothing stands for it over the page");
        host.KeyDown("ArrowDown");
        Settle(host);
        editor.Editor.Caret.Line.Should().Be(1, "a list nobody sees takes no key");
    }

    [Fact]
    public void ALineBackInSight_BringsItsListBack()
    {
        var editor = Editor();
        var scroller = new ScrollView(Page(Tall(40), editor, Tall(400))) { Width = SizeValue.Fill, Height = 120 };
        var host = Host(Page(Tall(50), scroller));
        TypeIn(host, editor, "Item");

        host.ScrollBy(300, 60, 0, 130).Should().BeTrue();
        Settle(host).PanelLayers.Should().BeEmpty();
        host.ScrollBy(300, 60, 0, -130).Should().BeTrue();

        var frame = Settle(host);
        frame.OfferedBy(RegionOf(frame, editor)).Should().NotBeNull("the word is still being completed");
        host.KeyDown("ArrowDown");
        Settle(host);
        editor.Editor.Completion.Selected.Should().Be(1, "and its arrows are the list's again");
    }

    /// <summary>Code slid away from the caret leaves its list at the editor's edge, on the side the word left by: slid out to
    /// the right it went as far as the window's edge, over what stands beside the editor.</summary>
    [Fact]
    public void AWordSlidOutToTheRight_KeepsItsListInTheEditor()
    {
        var editor = Editor(new string('x', 120) + " ");
        var host = Host(Page(Tall(100), new Box(new BoxStyle { Width = 260 }, editor)));
        TypeIn(host, editor, "Item").OfferedBy(RegionOf(host.LastFrame!, editor)).Should().NotBeNull();

        var at = RegionOf(host.LastFrame!, editor).Visible!.Value;
        host.ScrollBy(at.X + 10, at.Center.Y, -5000, 0).Should().BeTrue("the code slides back to its start");
        var frame = Settle(host);

        var region = RegionOf(frame, editor);
        var shown = region.Visible!.Value;
        OnScreen(frame, editor, editor.Editor.Completion.Start).X.Should().BeGreaterThan(shown.Right, "the word is far to the right");
        var list = frame.OfferedBy(region)!.Value;
        list.Left.Should().BeGreaterThanOrEqualTo(shown.Left - 0.5f);
        list.Right.Should().BeLessThanOrEqualTo(shown.Right + 0.5f, "beside the code it belongs to, and over nothing else");
    }

    /// <summary>The room is told in the surface's own coordinates, so an editor drawn at half its size still has its list
    /// inside the window it is drawn in, and under one drawn twice as large it is turned before it runs off the foot.</summary>
    [Theory]
    [InlineData(0.5f)]
    [InlineData(2f)]
    public void UnderAScale_TheListStandsInTheWindowItIsDrawnIn(float scale)
    {
        var editor = Editor();
        var scaled = new Box(new BoxStyle { Width = 200, Height = OneLine, Transform = Transform2D.Scale(scale) }, editor);
        var host = Host(new Box(new BoxStyle { Padding = new EdgeInsets(200, 60, 0, 0) }, scaled));
        Settle(host);
        Click(host, 300 - 90 * scale, 60 + OneLine / 2);
        foreach (var c in "Item") host.TextInput(c.ToString());

        var frame = Settle(host);

        var region = RegionOf(frame, editor);
        var list = frame.OfferedBy(region)!.Value;
        list.Top.Should().BeGreaterThan(region.Bounds.Top);
        list.Bottom.Should().BeGreaterThan(region.Bounds.Bottom + 20, "past the editor's edge");
        StandsInTheWindow(list);
        list.Height.Should().BeApproximately(scale * (Options(host).Count * editor.Editor.Grid.Cell.Height + 2 * (Space.S1 + 1)), 1f,
            "drawn at the size of the code it completes");
    }

    // ---- pixels ---------------------------------------------------------------------------------

    /// <summary>A form with an editor one line tall, its list open over the field and the button under it, light and dark, on
    /// the reference backend. What the picture is of is asserted beside it.</summary>
    [Theory]
    [InlineData(ThemeMode.Light, "code-list-past-the-edge-light")]
    [InlineData(ThemeMode.Dark, "code-list-past-the-edge-dark")]
    public void AListPastTheEdge_RendersThePhotonPixels(ThemeMode mode, string golden)
    {
        var editor = Editor();
        var form = new Column(gap: Space.S3) { Width = SizeValue.Fill };
        form.Add(new Text("Filter", TypeRole.Label));
        form.Add(editor);
        form.Add(new TextInput("", title: "Name"));
        form.Add(new Button("Apply"));
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(360, 320);
        var host = new PhotonHost(new Box(new BoxStyle { Padding = EdgeInsets.All(Space.S4), Width = SizeValue.Fill,
            Height = SizeValue.Fill, Background = PhotonTheme.Instance.Background }, form),
            PhotonTheme.Instance, TestSettings.In(mode), 360, 320) { Density = Density.Compact };
        TypeIn(host, editor, "Item0");
        host.RenderFrame(new DisplayListBuilder(), timeMs: 500);
        var builder = new DisplayListBuilder();
        var frame = host.RenderFrame(builder, timeMs: 1000);
        backend.Render(builder.Build(), surface);

        Options(host).Should().HaveCount(11, "Item00 to Item09, and Item10, which holds the letters in their order");
        frame.OfferedBy(RegionOf(frame, editor))!.Value.Bottom.Should().BeGreaterThan(frame.TextRegions.Single().Bounds.Bottom,
            "the list stands over the field");
        GoldenImage.Match(surface, golden);
    }

    // ---- what a note stands over ----------------------------------------------------------------

    private sealed class Fields(CodeEditor editor, CodeEditor other, List<string> heard) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => Page(editor,
            new TextEntry("", heard.Add, placeholder: "Under the card"),
            new Pressable(new Box(new BoxStyle { Width = SizeValue.Fill, Height = 30 }), () => heard.Add("pressed")),
            other);
    }

    /// <summary>A card runs over a field, a press and another editor of the page: a press there is the card's, the pointer
    /// over it is the arrow, and it stays open while it is read.</summary>
    [Fact]
    public void OverAField_APress_AndAnotherEditor_ACardTakesThePointerAndThePress()
    {
        var editor = Editor("var name = 1;");
        editor.HoverProviders = [new LongExplainer()];
        var other = Editor("other", height: 120);
        var heard = new List<string>();
        var host = Host(new Fields(editor, other, heard));

        var frame = RestOn(host, editor, 5);

        var card = frame.NotesOf(RegionOf(frame, editor))!.Single();
        var under = new[] { frame.TextRegions.Single().Bounds, frame.HitRegions.Last(hit => hit.Node.OnPressed is not null).Bounds, RegionOf(frame, other).Bounds };
        foreach (var region in under)
        {
            var at = new Point(card.X + 20, MathF.Max(card.Y, region.Y) + 2);
            card.Contains(at).Should().BeTrue("the card stands over it");
            region.Contains(at).Should().BeTrue();
            host.PointerMove(at.X, at.Y);
            Settle(host).NotesOf(RegionOf(host.LastFrame!, editor)).Should().NotBeNull("a card being read stays open");
            host.CursorAt(at.X, at.Y).Should().Be(CursorShape.Default);
            Click(host, at.X, at.Y);
        }
        host.TextInput("x");
        Settle(host);
        heard.Should().BeEmpty("no press reached what the card stands over");
        other.Editor.Document.Text.Should().Be("other");
    }

    private sealed class LongExplainer : ICodeHoverProvider
    {
        public Task<CodeHover?> HoverAsync(CodeDocument document, CodePosition position, CancellationToken cancellation) =>
            Task.FromResult<CodeHover?>(new CodeHover(document.WordAt(position),
                string.Join("\n", Enumerable.Range(0, 8).Select(i => $"Line {i} of the answer."))));
    }

    private static Pressable Press(string label) =>
        new(new Box(new BoxStyle { Width = 60, Height = 30 }), () => { }, label: label);

    /// <summary>A surface whose one note is a button of its name.</summary>
    private static CodeSurface Noting(string label) =>
        new(new Box(new BoxStyle { Width = 200, Height = 40 }), new CodeEditorController(label))
        {
            Notes = [new Positioned(Press(label), top: 40, start: 0)],
        };

    private static IEnumerable<string> StopsOf(PhotonHost host) =>
        Settle(host).FocusStops.Select(stop => stop.Pressable?.Label ?? (stop.Table is null ? "surface" : "table"));

    /// <summary>What a note holds stands where its surface does for the keyboard, though it is painted last: Tab reaches a
    /// button in it before the field after the editor.</summary>
    [Fact]
    public void AButtonInANote_IsReachedRightAfterItsSurface() =>
        StopsOf(Host(Page(Noting("first"), Press("between"), Noting("second"), Press("after"))))
            .Should().Equal("surface", "first", "between", "surface", "second", "after");

    /// <summary>A pinned header is painted after what follows it and goes back to its place, and what is pinned to the window
    /// after the whole page: the surface after it moves with everything else there.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AButtonInANote_IsReachedRightAfterItsSurface_UnderAPinnedHeader(bool floating) =>
        StopsOf(Host(Page(Noting("before"), new Pinned(Press("header")) { Float = floating }, Noting("after"), Press("last"))))
            .Should().Equal("surface", "before", "header", "surface", "after", "last");

    /// <summary>And a surface in the header goes back with it.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AButtonInANote_OfASurfaceInAPinnedHeader_IsReachedRightAfterIt(bool floating) =>
        StopsOf(Host(Page(Press("start"), new Pinned(Noting("header")) { Float = floating }, Noting("after"), Press("last"))))
            .Should().Equal("start", "surface", "header", "surface", "after", "last");

    /// <summary>A table paints the cells that scroll before the pinned ones, and is read row by row: a surface in a cell
    /// goes where its row does, and so does what its note holds.</summary>
    [Fact]
    public void AButtonInANote_IsReachedRightAfterItsSurface_InATableWithAPinnedColumn()
    {
        TableViewCell Cell(int row, int column, VisualNode child) => new(row, column, child);
        var table = new TableViewport(new UniformTableSpans(2, 80), new UniformTableSpans(2, 210), new TableScroll())
        {
            PinnedColumns = 1,
            Cells =
            {
                Cell(0, 0, Press("one")), Cell(0, 1, Noting("first")),
                Cell(1, 0, Press("two")), Cell(1, 1, Noting("second")),
            },
        };

        StopsOf(Host(Page(new Box(new BoxStyle { Width = 420, Height = 160 }, table), Noting("after"), Press("last"))))
            .Where(stop => stop != "table")
            .Should().Equal("one", "surface", "first", "two", "surface", "second", "surface", "after", "last");
    }

    /// <summary>What a transform drew is brought into view by the box it was laid out in, which the frame keeps beside its
    /// stop: a stop put before it, by a note or by a pinned header, leaves each box with its own stop.</summary>
    [Fact]
    public void AStopUnderATransform_KeepsItsOwnBox_AfterAButtonInANoteAndAPinnedHeader()
    {
        VisualNode Turned(string label) => new Box(new BoxStyle { Width = 90, Transform = Transform2D.Rotate(20) }, Press(label));
        var frame = Settle(Host(Page(Noting("noted"), new Pinned(Press("header")), Turned("turned"), Press("last"))));

        frame.FocusStops.Select(stop => stop.Pressable?.Label ?? "surface")
            .Should().Equal("surface", "noted", "header", "turned", "last");
        frame.TransformedRegions.Where(region => ReferenceEquals(region.Regions, frame.FocusStops))
            .Select(region => frame.FocusStops[region.Index].Pressable?.Label)
            .Should().Equal("turned");
    }

    // ---- the room -------------------------------------------------------------------------------

    [Fact]
    public void TheRoomTold_IsTheWindowAndWhatIsInSight_InTheSurfacesOwnCoordinates()
    {
        var told = new List<SurfaceRoom>();
        var surface = new CodeSurface(new Box(new BoxStyle { Width = 200, Height = 300 }), new CodeEditorController("code"))
        {
            OnRoomChanged = told.Add,
        };
        var scroller = new ScrollView(Page(Tall(10), surface, Tall(400))) { Width = SizeValue.Fill, Height = 120 };
        var host = Host(Page(Tall(50), scroller));

        Settle(host);
        host.ScrollBy(300, 60, 0, 30).Should().BeTrue();
        Settle(host);

        var inset = Anchored.ViewportInset;
        told[0].Should().Be(new SurfaceRoom(new Rect(inset, inset - 60, WindowWidth - 2 * inset, WindowHeight - 2 * inset),
            new Rect(0, 0, 200, 110)), "60 down the window, the scroller ends 110 into it");
        told[^1].Should().Be(new SurfaceRoom(new Rect(inset, inset - 30, WindowWidth - 2 * inset, WindowHeight - 2 * inset),
            new Rect(0, 20, 200, 120)), "scrolled 30, its first 20 are over the scroller's top");
    }

    /// <summary>A phone's keyboard lifts a form that has nothing to scroll until its field shows, and the window a surface is
    /// told of is then the one it is drawn in: what is left of it over the keyboard, from where the lift starts.</summary>
    [Fact]
    public void InAFormLiftedOverAPhonesKeyboard_TheRoomToldIsTheWindowItIsDrawnIn()
    {
        var told = new List<SurfaceRoom>();
        var surface = new CodeSurface(new Box(new BoxStyle { Width = 200, Height = 60 }), new CodeEditorController("code"))
        {
            OnRoomChanged = told.Add,
        };
        var host = Host(Page(Tall(150), surface, Tall(100), new TextEntry("", _ => { }, placeholder: "Name")));
        var field = Settle(host).TextRegions.Single().Bounds;
        Click(host, field.X + 4, field.Center.Y);
        var laid = host.CaretRect()!.Value;

        host.ViewInsets = new EdgeInsets(0, 0, 0, 200);
        Settle(host);
        Settle(host);

        var lift = laid.Y - host.CaretRect()!.Value.Y;
        lift.Should().BeGreaterThan(0, "the field ends under the keyboard, and nothing scrolls it up");
        var inset = Anchored.ViewportInset;
        var room = told[^1];
        room.Window.Y.Should().BeApproximately(inset - (150 - lift), 0.01f, "the surface is drawn as far up as the form was lifted");
        room.Window.Height.Should().BeApproximately(WindowHeight - 200 - 2 * inset, 0.01f, "and the keyboard has the rest");
        room.Shown.Top.Should().BeApproximately(MathF.Max(0, lift - 150), 0.01f, "what the lift took off the window's top is out of sight");
    }
}
