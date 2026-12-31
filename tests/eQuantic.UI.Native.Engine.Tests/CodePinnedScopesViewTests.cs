using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Engine.Reference;
using eQuantic.UI.Native.Engine.Tests.Golden;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The lines an editor pins over its code as Photon draws them (#1126), driven by the wheel, a press and the keyboard: where
/// each stands, that the code scrolls and shows under them, and that nothing it brings into view is behind them. The rules
/// are CodePinnedScopesTests'.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodePinnedScopesViewTests : IDisposable
{
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodePinnedScopesViewTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private const int Methods = 6;

    /// <summary>A class of six methods of ten lines each, the first from line 2: its name's, a brace, seven, a brace.</summary>
    private static readonly string Source = "class Ledger\n{\n" + string.Join("\n", Enumerable.Range(0, Methods).SelectMany(at =>
        Enumerable.Range(0, 10).Select(line => line switch
        {
            0 => $"    void Post{at}(int amount)", 1 => "    {", 9 => "    }", _ => $"        Add(amount, {at}{line});",
        }))) + "\n}\n" + string.Join("\n", Enumerable.Repeat("// after", 60));

    private sealed class Outline : ICodeSymbolProvider
    {
        /// <summary>When the answer comes, or null for at once.</summary>
        public Task? After { get; init; }

        /// <summary>Whether it says the methods too, or the class alone.</summary>
        public bool SaysMethods { get; init; } = true;

        public async Task<IReadOnlyList<CodeSymbol>> SymbolsAsync(CodeDocument document, CancellationToken cancellation)
        {
            if (After is { } after) await after;
            static CodeRange Span(int first, int last) => new(new CodePosition(first, 0), new CodePosition(last, 5));
            static CodeRange Name(int line, int column) => new(new CodePosition(line, column), new CodePosition(line, column + 5));
            IReadOnlyList<CodeSymbol> all =
            [
                new CodeSymbol("Ledger", CodeSymbolKind.Class, Span(0, 2 + Methods * 10), Name(0, 6))
                {
                    Children = [.. Enumerable.Range(0, SaysMethods ? Methods : 0).Select(at => new CodeSymbol($"Post{at}", CodeSymbolKind.Method,
                        Span(2 + at * 10, 11 + at * 10), Name(2 + at * 10, 9)))],
                },
            ];
            return all;
        }
    }

    private static CodeEditor Editor(string? text = null) => new(text ?? Source, "csharp")
    {
        ShowLineNumbers = false, Height = SizeValue.Fill, SymbolProviders = [new Outline()],
    };

    private static PhotonHost Host(VisualNode root) => new(root, Theme, TestSettings.Light, 700, 400)
    {
        TextRasterizer = new FixedWidthRasterizer(), SmoothScroll = false,
    };

    private static IEnumerable<LayoutNode> All(LayoutNode node) => node.Children.SelectMany(All).Prepend(node);

    private static LayoutNode Drawn(PhotonHost host)
    {
        for (var i = 0; i < 3; i++) host.RenderFrame(new DisplayListBuilder());
        return host.RenderFrame(new DisplayListBuilder()).Root;
    }

    private static IEnumerable<LayoutNode> PinnedIn(LayoutNode root) =>
        All(root).Where(node => node.Source is Pinned).SelectMany(All).Where(node => node.Source is Pressable);

    private static string TextOf(LayoutNode node) => string.Concat(All(node).Where(at => at.Source is Text)
        .OrderBy(at => at.Bounds.X).Select(at => ((Text)at.Source).Content)).Trim();

    /// <summary>What is pinned, from the top: each line's text, and how many lines down the view it stands.</summary>
    private static string Shown(LayoutNode root, CodeEditor editor) => string.Join(" ", PinnedIn(root).OrderBy(node => node.Bounds.Y)
        .Select(node => FormattableString.Invariant($"{Name(TextOf(node))}@{node.Bounds.Y / editor.Editor.Grid.Cell.Height:0.##}")));

    private static string Name(string line) => line[(line.IndexOf(line.Contains("class") ? "class " : "void ", StringComparison.Ordinal))..]
        .Split(' ', '(')[1];

    /// <summary>Scrolls the code until <paramref name="lines"/> of its lines are over the view.</summary>
    private static void ScrollTo(PhotonHost host, CodeEditor editor, float lines)
    {
        Drawn(host);
        var grid = editor.Editor.Grid;
        // At the left edge, which is the gutter's when there is one: over code wider than its view the wheel is the
        // sideways scroll's first.
        host.ScrollBy(5, 100, 0, grid.Origin.Y + lines * grid.Cell.Height - editor.Editor.View.Y);
        Drawn(host);
        ((editor.Editor.View.Y - grid.Origin.Y) / grid.Cell.Height).Should().BeApproximately(lines, 0.01f);
    }

    [Theory]
    [InlineData(0, "")]
    [InlineData(0.5f, "Ledger@0")]
    [InlineData(4, "Ledger@0 Post0@1")]
    [InlineData(10.5f, "Ledger@0 Post0@0.5")]
    [InlineData(11.5f, "Ledger@0 Post1@1")]
    [InlineData(61.5f, "Ledger@0")]
    [InlineData(62.5f, "Ledger@-0.5")]
    [InlineData(64, "")]
    public void AsTheCodeScrolls_TheLinesThatOpenItsScopesStayAtTheTop(float lines, string pinned)
    {
        var editor = Editor();
        var host = Host(editor);
        ScrollTo(host, editor, lines);

        var root = Drawn(host);
        Shown(root, editor).Should().Be(pinned);
        // The code under them is where the scroll left it: they take none of its room.
        var surface = All(root).Single(node => node.Source is CodeSurface).Bounds;
        surface.Y.Should().BeApproximately(-editor.Editor.View.Y, 0.01f);
    }

    [Fact]
    public void OnePushedUp_GoesBehindTheOneAroundIt()
    {
        var editor = Editor();
        var host = Host(editor);
        ScrollTo(host, editor, 10.5f);

        PinnedIn(Drawn(host)).Select(node => Name(TextOf(node))).Should().Equal("Post0", "Ledger");
    }

    [Fact]
    public void ThePinnedLines_AreNoStopsOfTheKeyboard_AndAreReadOnceByAScreenReader()
    {
        var editor = Editor();
        var host = Host(editor);
        Drawn(host);
        var stops = host.LastFrame!.FocusStops.Count;
        var said = host.Semantics().Count;

        ScrollTo(host, editor, 4);

        PinnedIn(Drawn(host)).Should().HaveCount(2);
        host.LastFrame!.FocusStops.Should().HaveCount(stops);
        host.Semantics().Should().HaveCount(said);
    }

    [Fact]
    public void AnAnswerThatComesLater_IsDrawn_AndOtherProvidersAreAskedAnew()
    {
        var answered = new TaskCompletionSource();
        var editor = Editor();
        editor.SymbolProviders = [new Outline { After = answered.Task }];
        var host = Host(editor);
        ScrollTo(host, editor, 4);
        PinnedIn(Drawn(host)).Should().BeEmpty();

        answered.SetResult();
        Shown(Drawn(host), editor).Should().Be("Ledger@0 Post0@1");

        editor.SymbolProviders = [];
        ScrollTo(host, editor, 5);
        PinnedIn(Drawn(host)).Should().BeEmpty();
    }

    [Fact]
    public void ThePinnedLines_AreDrawnOverTheCode_EachOnItsOwnSurface()
    {
        var editor = Editor();
        var host = Host(editor);
        ScrollTo(host, editor, 4);

        foreach (var line in PinnedIn(Drawn(host)))
        {
            line.Bounds.X.Should().Be(0);
            line.Bounds.Width.Should().Be(700);
            var slab = All(line).First(node => node.Source is Box);
            slab.Bounds.Should().Be(line.Bounds);
            ((Box)slab.Source).Style.Background.Should().Be(Brush.Solid(CodeBlock.SurfaceFor(false, Theme)));
        }
    }

    [Fact]
    public void APinnedLine_HasItsNumberAndItsColours_AndSlidesWithTheCode()
    {
        var editor = Editor();
        editor.ShowLineNumbers = true;
        editor.FirstLineNumber = 100;
        editor.GutterMarkers = [new CodeGutterMarker(2, CodeGutterKind.Breakpoint)];
        var wide = new PhotonHost(editor, Theme, TestSettings.Light, 200, 400) { TextRasterizer = new FixedWidthRasterizer(), SmoothScroll = false };
        ScrollTo(wide, editor, 4);

        // A line is one text laid out word by word (#3157).
        float XOf(IEnumerable<LayoutNode> drawn, string word) => drawn.Where(node => node.Source is Text { Mono: true })
            .SelectMany(line => line.TextRuns is { Count: > 0 } runs
                ? runs.Select(run => (run.Content, X: line.Bounds.X + run.X))
                : [(((Text)line.Source).Content, line.Bounds.X)])
            .First(run => run.Content == word).X;
        List<LayoutNode> InPinned() => [.. All(PinnedIn(Drawn(wide)).Single(node => TextOf(node).Contains("Post0")))];
        IEnumerable<LayoutNode> InCode() => All(All(Drawn(wide)).Single(node => node.Source is CodeSurface));
        var number = XOf(InPinned(), "102");
        var name = XOf(InPinned(), "Post0");
        InPinned().Select(node => node.Source).OfType<Text>().SelectMany(line => line.Spans ?? [])
            .Should().Contain(run => run.Content.Trim() == "void" && run.Color == Theme.Code(CodeTokenKind.Type));
        InPinned().Should().Contain(
            node => node.Source is Box && ((Box)node.Source).Style.Background == Brush.Solid(Theme.Colors(Variant.Destructive).Base), "it has its mark");
        name.Should().BeApproximately(XOf(InCode(), "Post1"), 0.01f, "the next method's line, drawn by the code, reads the same up to there");

        wide.ScrollBy(150, 200, 30, 0);
        Drawn(wide);
        editor.Editor.View.X.Should().Be(30);
        XOf(InPinned(), "102").Should().Be(number);
        XOf(InPinned(), "Post0").Should().BeApproximately(name - 30, 0.01f);
        XOf(InPinned(), "Post0").Should().BeApproximately(XOf(InCode(), "Post1"), 0.01f);
    }

    [Fact]
    public void TheWheel_ScrollsTheCodeUnderAPinnedLine()
    {
        var editor = Editor();
        var host = Host(editor);
        ScrollTo(host, editor, 4);
        var before = editor.Editor.View.Y;

        host.ScrollBy(300, 5, 0, 40);
        Drawn(host);

        editor.Editor.View.Y.Should().Be(before + 40);
    }

    [Fact]
    public void APressOnOne_GoesToItsLine_AndTheKeyboardStaysWithTheCode()
    {
        var editor = Editor();
        var host = Host(editor);
        ScrollTo(host, editor, 15);
        var line = PinnedIn(Drawn(host)).Single(node => TextOf(node).Contains("Post1")).Bounds;

        host.PressDown(300, line.Y + line.Height / 2);
        host.PressUp(300, line.Y + line.Height / 2);
        Drawn(host);

        editor.Editor.Selection.Should().Be(new CodeRange(new CodePosition(12, 9)));
        editor.Editor.View.Y.Should().BeApproximately(editor.Editor.Grid.Origin.Y + 11 * line.Height, 0.01f, "its line is under the class's");
        Shown(Drawn(host), editor).Should().Be("Ledger@0");
        host.TextInput("x").Should().BeTrue();
        editor.Editor.Document.Line(12).Should().Be("    void xPost1(int amount)");
    }

    [Fact]
    public void ThePointerOverOne_IsNotOverTheCodeBehindIt()
    {
        var editor = Editor();
        var asked = new Explaining();
        editor.HoverProviders = [asked];
        editor.Editor.Hover.Delay = TimeSpan.Zero;
        var host = Host(editor);
        ScrollTo(host, editor, 4);

        host.PointerMove(120, 5);
        Drawn(host);
        asked.At.Should().BeEmpty();

        host.PointerMove(120, 5 + 3 * editor.Editor.Grid.Cell.Height);
        Drawn(host);
        asked.At.Should().NotBeEmpty();
    }

    /// <summary>A list stands in the window (#1024), over what is pinned as over the code. Its line behind the pinned ones is
    /// out of sight, as one scrolled away is.</summary>
    [Fact]
    public void AListOfALineBehindThePinnedOnes_LeavesWithIt_AndComesBack()
    {
        var editor = Editor();
        editor.Completions = [new ListCompletionProvider([new CodeCompletionItem("Added")])];
        editor.Autofocus = true;
        var host = Host(editor);
        ScrollTo(host, editor, 4);
        // The third line of the view, the first under the class's and the method's.
        editor.Editor.Selection = new CodeRange(new CodePosition(6, 8));
        editor.Editor.Completion.Invoke();
        Drawn(host);
        editor.Editor.Completion.IsOpen.Should().BeTrue();
        host.LastFrame!.PanelLayers.Should().NotBeEmpty();

        ScrollTo(host, editor, 5);
        Shown(host.LastFrame!.Root, editor).Should().Be("Ledger@0 Post0@1", "the second covers the caret's line");
        editor.Editor.Completion.IsOpen.Should().BeTrue("a scroll moves no caret");
        host.LastFrame!.PanelLayers.Should().BeEmpty();

        ScrollTo(host, editor, 4);
        host.LastFrame!.PanelLayers.Should().NotBeEmpty();
    }

    [Fact]
    public void TheLightBulb_StandsUnderThePinnedLines()
    {
        // A line with no room before it, between two blank ones: the first is under the class's line.
        var editor = Editor("class Ledger\n{\n\nPost();\n\n" + string.Concat(Enumerable.Repeat("    Add();\n", 60)));
        editor.SymbolProviders = [new Outline { SaysMethods = false }];
        editor.ActionProviders = [new Acts()];
        editor.Editor.Actions.Delay = TimeSpan.Zero;
        editor.Autofocus = true;
        var host = Host(editor);
        Drawn(host);
        editor.Editor.Selection = new CodeRange(new CodePosition(3, 0));
        ScrollTo(host, editor, 2);
        Shown(Drawn(host), editor).Should().Be("Ledger@0");

        var bulb = host.Semantics().Single(node => node.Label == "Show code actions").Bounds;

        bulb.Y.Should().BeApproximately(2 * editor.Editor.Grid.Cell.Height, 0.5f, "the blank line under it");
    }

    private sealed class Acts : ICodeActionProvider
    {
        public Task<IReadOnlyList<CodeAction>> ActionsAsync(CodeActionRequest request, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<CodeAction>>([new CodeAction("Do it")
            {
                Kind = CodeActionKind.QuickFix,
                Edits = [new CodeDocumentEdit([new CodeTextEdit(new CodeRange(CodePosition.Start), "x")])],
            }]);
    }

    private sealed class Explaining : ICodeHoverProvider
    {
        public List<CodePosition> At { get; } = [];

        public Task<CodeHover?> HoverAsync(CodeDocument document, CodePosition position, CancellationToken cancellation)
        {
            At.Add(position);
            return Task.FromResult<CodeHover?>(null);
        }
    }

    [Fact]
    public void ACaretThatGoesUp_IsBroughtUnderThePinnedLines()
    {
        var editor = Editor();
        editor.Autofocus = true;
        var host = Host(editor);
        Drawn(host);
        editor.Editor.Selection = new CodeRange(new CodePosition(58, 8));
        Drawn(host);
        editor.Editor.View.Y.Should().BeGreaterThan(0);

        for (var line = 57; line >= 0; line--)
        {
            host.KeyDown("ArrowUp").Should().BeTrue();
            var root = Drawn(host);
            editor.Editor.Caret.Line.Should().Be(line);
            var caret = editor.Editor.CaretRect(editor.Editor.Caret).Y - editor.Editor.View.Y;
            var covered = PinnedIn(root).Select(node => node.Bounds.Bottom).DefaultIfEmpty(0).Max();
            caret.Should().BeGreaterThanOrEqualTo(covered - 0.01f, $"line {line} shows");
        }
        editor.Editor.View.Y.Should().BeLessThan(editor.Editor.Grid.Origin.Y, "all of the first line shows");
    }

    /// <summary>A view of two lines and a bit: the line pinned, the caret's and no room left for a margin.</summary>
    [Fact]
    public void InAViewOfTwoLines_TheCaretsLineShowsWhole_UnderTheOnePinned()
    {
        var editor = Editor();
        editor.Autofocus = true;
        Drawn(Host(editor));
        var host = new PhotonHost(editor, Theme, TestSettings.Light, 700, 2.1f * editor.Editor.Grid.Cell.Height)
        {
            TextRasterizer = new FixedWidthRasterizer(), SmoothScroll = false,
        };
        editor.Editor.Selection = new CodeRange(new CodePosition(50, 8));
        Drawn(host);

        foreach (var (key, line) in new[] { ("ArrowUp", 49), ("ArrowUp", 48), ("ArrowDown", 49), ("ArrowDown", 50), ("ArrowUp", 49) })
        {
            host.KeyDown(key).Should().BeTrue();
            editor.Editor.Caret.Line.Should().Be(line);
            var pinned = PinnedIn(Drawn(host)).ToList();
            var caret = editor.Editor.CaretRect(editor.Editor.Caret);
            var top = caret.Y - editor.Editor.View.Y;
            pinned.Should().ContainSingle();
            top.Should().BeGreaterThanOrEqualTo(pinned[0].Bounds.Bottom - 0.01f, $"line {line} is under the line pinned");
            (top + caret.Height).Should().BeLessThanOrEqualTo(editor.Editor.View.Height + 0.01f, $"line {line} shows whole");
        }
    }

    [Fact]
    public void MoreRoomThanTheViewHas_NeverTakesTheCaretOutOfIt()
    {
        var model = new CodeEditorController(Source, CodeLanguages.CSharp) { Grid = new CodeGrid(Point.Zero, new Size(10, 20)) };
        var surface = new CodeSurface(new Box(new BoxStyle { Width = 400, Height = 2000 }), model) { ScrollPadding = new EdgeInsets(0, 100, 0, 100) };
        var host = Host(new Column(gap: 0) { new ScrollView(surface) { Width = 400, Height = 80 } });
        Drawn(host);

        foreach (var line in new[] { 40, 39, 41, 10 })
        {
            model.Selection = new CodeRange(new CodePosition(line, 0));
            var top = All(Drawn(host)).Single(node => node.Source is CodeSurface).Bounds.Y + model.CaretRect(model.Caret).Y;
            top.Should().BeInRange(0, 80 - 20, $"the caret of line {line} shows whole");
        }
    }

    /// <summary>A step of the scale is the section's: 24 where the theme steps by six, and 16 in the app's own.</summary>
    [Fact]
    public void TheRoomAroundACaret_IsAStepOfTheThemeItStandsIn()
    {
        var model = new CodeEditorController(Source, CodeLanguages.CSharp) { Grid = new CodeGrid(Point.Zero, new Size(10, 20)) };
        var surface = new CodeSurface(new Box(new BoxStyle { Width = 400, Height = 2000 }), model) { ScrollPadding = new EdgeInsets { Top = new Space(SpaceStep.S4, 1) } };
        var section = new Theme(PhotonTheme.Instance.With(spacing: SpaceScale.OnGrid(6)), surface);
        var host = Host(new Column(gap: 0) { new ScrollView(section) { Width = 400, Height = 80 } });
        Drawn(host);

        foreach (var line in new[] { 40, 20 })
        {
            model.Selection = new CodeRange(new CodePosition(line, 0));
            Drawn(host);
        }

        var top = All(Drawn(host)).Single(node => node.Source is CodeSurface).Bounds.Y + model.CaretRect(model.Caret).Y;
        top.Should().BeApproximately(24, 0.01f);
    }

    /// <summary>The mark of a problem is worked out for the lines a build draws, and a pinned line is over them.</summary>
    [Fact]
    public void APinnedLine_HasTheMarkOfItsProblem_FarFromItsOwnRow()
    {
        var editor = Editor();
        editor.ShowLineNumbers = true;
        editor.Diagnostics = [new CodeDiagnostic(
            new CodeRange(new CodePosition(0, 6), new CodePosition(0, 12)), "no", CodeDiagnosticSeverity.Error)];
        var host = Host(editor);
        ScrollTo(host, editor, 50);

        // The mark is the one box of the gutter as small as it is.
        All(PinnedIn(Drawn(host)).Single(node => TextOf(node).Contains("Ledger")))
            .Count(node => node.Source is Box && node.Bounds.Width == 7).Should().Be(1);
    }

    [Fact]
    public void AShortFile_StillFillsTheRoom_AndPinsNothing()
    {
        var editor = Editor("class Ledger\n{\n    int a;\n}");
        var root = Drawn(Host(editor));

        All(root).Single(node => node.Source is CodeSurface).Bounds.Should().Be(new Rect(0, 0, 700, 400));
        PinnedIn(root).Should().BeEmpty();
    }

    [Fact]
    public void WithoutPinScopes_OrInAnEditorThatGrowsWithItsCode_NothingIsPinned()
    {
        var off = Editor();
        off.PinScopes = false;
        var host = Host(off);
        ScrollTo(host, off, 4);
        PinnedIn(Drawn(host)).Should().BeEmpty();

        var grows = Editor();
        grows.Height = SizeValue.Hug;
        var page = Host(new ScrollView(grows) { Width = SizeValue.Fill, Height = SizeValue.Fill });
        Drawn(page);
        page.ScrollBy(300, 200, 0, 90);
        PinnedIn(Drawn(page)).Should().BeEmpty();
    }

    /// <summary>The picture: a class and its method pinned over the method's own lines, with their numbers and a hairline
    /// under them.</summary>
    [Theory]
    [InlineData(ThemeMode.Light, "code-pinned-scopes-light")]
    [InlineData(ThemeMode.Dark, "code-pinned-scopes-dark")]
    public void TheScopesOverTheCode_RenderThePhotonPixels(ThemeMode mode, string golden)
    {
        var editor = Editor();
        editor.ShowLineNumbers = true;
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(360, 200);
        var host = new PhotonHost(editor, Theme, TestSettings.In(mode), 360, 200) { Density = Density.Compact, SmoothScroll = false };
        ScrollTo(host, editor, 4.5f);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, timeMs: 1000);
        backend.Render(builder.Build(), surface);

        Shown(host.LastFrame!.Root, editor).Should().Be("Ledger@0 Post0@1");
        GoldenImage.Match(surface, golden);
    }
}
