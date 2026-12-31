using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a language service says inside a line, as Photon lays it out (#1124): each run of the code where the engine says
/// its characters are, and each hint on the cells it was counted. The rules of the cells are CodeInlayHintsTests'.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeInlayHintsViewTests : IDisposable
{
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeInlayHintsViewTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    private const string Source = "var total = Add(1);";

    /// <summary>A monospaced face whose advance goes with its size, as a font's does, and which cuts a line to its
    /// room.</summary>
    private sealed class Scaled : ITextMeasurer
    {
        public TextMeasurement Measure(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines)
        {
            var natural = content.Length * style.Size * 0.6f;
            var cut = natural > maxWidth;
            return new TextMeasurement(MathF.Min(natural, maxWidth), style.LineHeight, style.LineHeight, [new MeasuredLine(MathF.Min(natural, maxWidth), cut, 0, content.Length)]);
        }
    }

    private sealed class Service(params CodeInlayHint[] hints) : ICodeInlayHintProvider
    {
        public Task<IReadOnlyList<CodeInlayHint>?> HintsAsync(CodeDocument document, CodeRange range, CancellationToken cancellation) =>
            Task.FromResult<IReadOnlyList<CodeInlayHint>?>(hints);
    }

    private static readonly CodeInlayHint Total = new(new CodePosition(0, 9), ": int");
    private static readonly CodeInlayHint Amount =
        new(new CodePosition(0, 16), "amount:", CodeInlayHintKind.Parameter) { SpaceAfter = true };

    private static CodeEditor Editor(string text, params CodeInlayHint[] hints)
    {
        var editor = new CodeEditor(text, "csharp") { ShowLineNumbers = false, Height = SizeValue.Fill, InlayHintProviders = [new Service(hints)] };
        editor.Editor.InlayHints.Delay = TimeSpan.Zero;
        editor.Editor.InlayHints.ViewDelay = TimeSpan.Zero;
        return editor;
    }

    private static PhotonHost Host(VisualNode root, IAppTheme? theme = null) =>
        new(root, theme ?? PhotonTheme.Instance, TestSettings.Light, 700, 300, new Scaled())
        {
            TextRasterizer = new FixedWidthRasterizer(), SmoothScroll = false,
        };

    private static LayoutNode Drawn(PhotonHost host)
    {
        for (var i = 0; i < 3; i++) host.RenderFrame(new DisplayListBuilder());
        return host.RenderFrame(new DisplayListBuilder()).Root;
    }

    private static IEnumerable<LayoutNode> All(LayoutNode node) => node.Children.SelectMany(All).Prepend(node);

    private static LayoutNode RunOf(LayoutNode root, string text) =>
        All(root).Single(node => node.Source is Text { Mono: true } run && run.Content == text);

    /// <summary>Where a word of the code is drawn: the line is one text between two hints, laid out word by word (#3157).</summary>
    private static float XOf(LayoutNode root, string word) =>
        All(root).Where(node => node.Source is Text { Mono: true })
            .SelectMany(line => (line.TextRuns ?? []).Select(run => (run.Content, X: line.Bounds.X + run.X)))
            .First(run => run.Content == word).X;

    /// <summary>Every run of the line is where the engine says its first character is, in the surface's own space.</summary>
    [Fact]
    public void TheCodeAfterAHint_IsDrawnWhereTheEngineSaysItIs_AndTheHintOnItsOwnCells()
    {
        var editor = Editor(Source, Total, Amount);
        var root = Drawn(Host(editor));
        var cells = editor.Editor.CellsOf(0);
        var cell = editor.Editor.Grid.Cell.Width;
        var left = XOf(root, "var");

        cells.Hints.Should().HaveCount(2);
        // The number and the bracket after it are of one colour, so one word is drawn for both (#1125).
        XOf(root, "1)").Should().BeApproximately(left + cells.StartOf(16) * cell, 0.01f);
        XOf(root, "Add").Should().BeApproximately(left + cells.StartOf(12) * cell, 0.01f);
        foreach (var (hint, column) in new[] { (Total, 9), (Amount, 16) })
        {
            var label = RunOf(root, hint.Label);
            label.Bounds.X.Should().BeGreaterThan(left + cells.EndOf(column) * cell);
            (label.Bounds.X + label.Bounds.Width).Should().BeLessThan(left + cells.StartOf(column) * cell);
            label.Text!.Lines.Should().NotContain(line => line.Ellipsized, "its cells hold it whole");
            ((Text)label.Source).StyleOverride!.Value.Size.Should().BeLessThan(((Text)RunOf(root, "1);").Source).StyleOverride!.Value.Size);
        }
        editor.Editor.CaretRect(new CodePosition(0, 16)).X.Should().BeApproximately(editor.Editor.Grid.Origin.X + cells.StartOf(16) * cell, 0.01f);
    }

    [Fact]
    public void ALineThatIsWideForItsHintAlone_ScrollsToItsEnd()
    {
        var hint = new CodeInlayHint(new CodePosition(0, 95), new string('t', 43));
        var root = Drawn(Host(Editor("//" + new string('x', 93), hint)));

        var view = All(root).Single(node => node.Source is ScrollView { Axis: ScrollAxis.Horizontal });
        var label = RunOf(root, hint.Label);
        label.Text!.Lines.Should().NotContain(line => line.Ellipsized);
        view.ScrollRange.Should().BeGreaterThanOrEqualTo(label.Bounds.X + label.Bounds.Width - (view.Bounds.X + view.Bounds.Width));
    }

    /// <summary>
    /// A line longer than any view is drawn in part (#3144), and what is said before the part in view takes the room it takes
    /// when the line is drawn whole, wherever the part begins: in a word, or right at a hint.
    /// </summary>
    [Fact]
    public void AVeryLongLine_DrawsTheHintsInView_OnTheirCells()
    {
        const int word = 8;
        var text = string.Concat(Enumerable.Range(0, 400).Select(i => $"w{i:D6} "));
        var hints = Enumerable.Range(0, 400).Select(i => new CodeInlayHint(new CodePosition(0, i * word), $"n{i}:")).ToArray();
        var editor = new CodeEditor(text) { ShowLineNumbers = false, Height = SizeValue.Fill, InlayHintProviders = [new Service(hints)] };
        editor.Editor.InlayHints.Delay = editor.Editor.InlayHints.ViewDelay = TimeSpan.Zero;
        var host = Host(editor);
        Drawn(host);
        var cells = editor.Editor.CellsOf(0);
        var cell = editor.Editor.Grid.Cell.Width;
        cells.Hints.Should().HaveCount(400);

        var beganAtAHint = 0;
        for (var slid = 0; slid < 24; slid++)
        {
            var root = Drawn(host);
            var origin = Space.S3 - All(root).Single(node => node.Source is ScrollView { Axis: ScrollAxis.Horizontal }).ScrollOffset;
            var drawn = All(root).Where(node => node.Source is Text { Mono: true }).Select(node => (((Text)node.Source).Content, node.Bounds)).ToList();
            drawn.Count.Should().BeInRange(10, 80, "a view and its margins, and not the 800 parts of the line");
            if (slid > 0 && drawn[0].Content.StartsWith('n')) beganAtAHint++;

            foreach (var (content, bounds) in drawn.Where(part => part.Content.StartsWith('w') && part.Content.TrimEnd().Length == word - 1))
                bounds.X.Should().BeApproximately(origin + cells.StartOf(word * int.Parse(content.AsSpan(1))) * cell, 0.1f, "{0} stands on its cell", content);
            foreach (var (content, bounds) in drawn.Where(part => part.Content.StartsWith('n')))
            {
                var column = word * int.Parse(content.AsSpan(1, content.Length - 2));
                bounds.X.Should().BeGreaterThan(origin + cells.EndOf(column) * cell - 0.1f, "{0} is after the word before it", content);
                (bounds.X + bounds.Width).Should().BeLessThan(origin + cells.StartOf(column) * cell + 0.1f, "{0} is before its own", content);
            }
            host.ScrollBy(100, 100, 64 * cell, 0).Should().BeTrue();
        }
        beganAtAHint.Should().BePositive("a part that begins at a hint is the case a count of the cells before it gets wrong");
    }

    /// <summary>An editor of an app's own hands the lines' cells, and the block is as wide as they are.</summary>
    [Fact]
    public void ABlockGivenTheLinesCells_IsAsWideAsThem()
    {
        var text = new string('x', 95);
        var hint = new CodeInlayHint(new CodePosition(0, 95), new string('t', 43));
        // As wide as the block told how wide its widest line is.
        float Range(int? widest) => All(Drawn(Host(new CodeBlock(text, "csharp")
        {
            LineCells = _ => new CodeLineCells(text, 4, [hint]),
            WidestLine = widest,
        }))).Single(node => node.Source is ScrollView { Axis: ScrollAxis.Horizontal }).ScrollRange;

        Range(null).Should().BeGreaterThan(Range(95));
        Range(null).Should().BeApproximately(Range(95 + hint.Cells), 0.01f);
    }

    /// <summary>A folded header draws its marker after its text and what is said at its end, so the code is as wide as the
    /// three.</summary>
    [Fact]
    public void AFoldedHeader_KeepsItsHintAndItsMarkerWhole()
    {
        const string header = "class Ledger // a header long enough to run past the view with what is said after it, and its marker";
        const string placeholder = "{ every member of the class, folded }";
        var hint = new CodeInlayHint(new CodePosition(0, header.Length), "4 references");
        LayoutNode Block(IReadOnlyList<CodeInlayHint> hints) => Drawn(Host(new CodeBlock(header + "\n{\n    x();\n}", "csharp")
        {
            LineCells = line => new CodeLineCells(line == 0 ? header : "    x();", 4, line == 0 ? hints : null),
            Folds = [new CodeFold(0, 3) { Placeholder = placeholder }],
            FoldedLines = [0],
            Rows = new CodeRows(4, [], [new CodeCollapse(1, 3, Placeholder: false)]),
        }));
        static float Range(LayoutNode block) => All(block).Single(node => node.Source is ScrollView { Axis: ScrollAxis.Horizontal }).ScrollRange;
        var (plain, hinted) = (Block([]), Block([hint]));

        var moved = RunOf(hinted, placeholder).Bounds.X - RunOf(plain, placeholder).Bounds.X;
        moved.Should().BeGreaterThan(RunOf(hinted, hint.Label).Bounds.Width);
        (Range(hinted) - Range(plain)).Should().BeApproximately(moved, 0.01f, "the view scrolls that much further to the marker");
    }

    [Fact]
    public void AHintOnALineWithNoText_IsDrawnAtItsStart()
    {
        var editor = Editor("var x = 1;\n", new CodeInlayHint(new CodePosition(1, 0), "the end"));
        var root = Drawn(Host(editor));

        var label = RunOf(root, "the end");
        label.Bounds.X.Should().BeInRange(XOf(root, "var"), XOf(root, "var") + editor.Editor.Grid.Cell.Width);
        label.Bounds.Y.Should().BeGreaterThan(RunOf(root, "var x = 1;").Bounds.Y);
    }

    [Fact]
    public void AMarkBesideAHint_IsAsWideAsItsText()
    {
        var editor = Editor(Source, Total, Amount, new CodeInlayHint(new CodePosition(0, 19), "// done"));
        editor.Decorations = [new CodeDecoration(new CodeRange(new CodePosition(0, 19)), CodeDecorationKind.Dots),
            new CodeDecoration(new CodeRange(new CodePosition(0, 15)), CodeDecorationKind.Squiggle),
            new CodeDecoration(new CodeRange(new CodePosition(0, 9), new CodePosition(0, 10)), CodeDecorationKind.Squiggle)];
        editor.Editor.Selection = new CodeRange(new CodePosition(0, 15));
        var root = Drawn(Host(editor));
        var cells = editor.Editor.CellsOf(0);
        var cell = editor.Editor.Grid.Cell.Width;
        var left = XOf(root, "var");

        // The brackets the caret stands by, each boxed, and a hint right after the first.
        var boxes = All(root).Where(node => node.Source is Box { Style.Border.Start.Width: 1 }).OrderBy(node => node.Bounds.X).ToList();
        boxes.Select(box => box.Bounds.X - left).Should().BeEquivalentTo([cells.StartOf(15) * cell, cells.StartOf(17) * cell],
            options => options.Using<float>(pair => pair.Subject.Should().BeApproximately(pair.Expectation, 0.01f)).WhenTypeIs<float>());
        boxes.Should().OnlyContain(box => MathF.Abs(box.Bounds.Width - cell) < 0.01f);

        // A problem over the space the type stands before, one at the bracket the name stands after, and one past the end.
        var problems = All(root).Where(node => node.Source is Drawing).OrderBy(node => node.Bounds.X).ToList();
        problems.Should().HaveCount(3);
        problems[0].Bounds.X.Should().BeApproximately(left + cells.StartOf(9) * cell, 0.01f, "past the type, where its character is");
        problems[1].Bounds.X.Should().BeApproximately(left + cells.StartOf(15) * cell, 0.01f);
        problems[1].Bounds.Width.Should().BeApproximately(cell, 0.01f, "and as wide as the bracket");
        problems[2].Bounds.X.Should().BeApproximately(left + cells.EndOf(19) * cell, 0.01f, "by the last character");
    }

    [Fact]
    public void AHintInsideTheSelection_IsWrittenAsTheSelectedTextIs()
    {
        var on = new ColorToken(Color.FromRgb(1, 2, 3));
        var theme = new DocumentSlotsTests.SlottedTheme(PhotonTheme.Instance) { SelectedText = on };
        var editor = Editor(Source, Total, Amount);
        editor.Editor.Selection = new CodeRange(new CodePosition(0, 10), new CodePosition(0, 17));
        var root = Drawn(Host(editor, theme));

        ((Text)RunOf(root, "amount:").Source).Color.Should().Be(on);
        ((Text)RunOf(root, ": int").Source).Color.Should().Be(theme.TextSecondary);

        editor.Editor.Selection = new CodeRange(new CodePosition(0, 16), new CodePosition(0, 17));
        ((Text)RunOf(Drawn(Host(editor, theme)), "amount:").Source).Color.Should().Be(theme.TextSecondary, "it is before what is selected");
    }

    /// <summary>A selection that goes on to the next line has its band under what is said at the end of this one, and one
    /// that ends with the line, or begins there, has not.</summary>
    [Theory]
    [InlineData(4, 1, 0, true)]
    [InlineData(0, 1, 1, true)]
    [InlineData(4, 0, 19, false)]
    [InlineData(19, 1, 1, false)]
    public void AHintAtTheEndOfALine_IsWrittenAsTheSelectedTextIs_WhenTheSelectionGoesOn(int from, int line, int to, bool covered)
    {
        var on = new ColorToken(Color.FromRgb(1, 2, 3));
        var theme = new DocumentSlotsTests.SlottedTheme(PhotonTheme.Instance) { SelectedText = on };
        var editor = Editor(Source + "\nx", new CodeInlayHint(new CodePosition(0, 19), "// done"));
        editor.Editor.Selection = new CodeRange(new CodePosition(0, from), new CodePosition(line, to));

        var label = RunOf(Drawn(Host(editor, theme)), "// done");
        ((Text)label.Source).Color.Should().Be(covered ? on : theme.TextSecondary);
        var band = editor.Editor.SelectionBandsIn(0, 0).Single();
        (band.Right > editor.Editor.CaretRect(new CodePosition(0, 19)).X + editor.Editor.Grid.Cell.Width * 2 && band.X < editor.Editor.CaretRect(new CodePosition(0, 19)).X)
            .Should().Be(covered, "the ink follows the band");
    }

    [Fact]
    public void TurnedOff_NoneIsDrawn_AndTurnedOnTheyAreAskedAgain()
    {
        var editor = Editor(Source, Amount);
        int Labels() => All(Drawn(Host(editor))).Count(node => node.Source is Text { Content: "amount:" });
        Labels().Should().Be(1);

        editor.ShowInlayHints = false;
        Labels().Should().Be(0);
        editor.ShowInlayHints = true;
        Labels().Should().Be(1);
    }

    /// <summary>A hint is read over its own wash, on the code's surface, in every theme.</summary>
    [Theory]
    [MemberData(nameof(AChangedWordReadsInEveryThemeTests.Themes), MemberType = typeof(AChangedWordReadsInEveryThemeTests))]
    public void AHint_ReadsOverItsWash(string name)
    {
        var theme = AChangedWordReadsInEveryThemeTests.ThemeNamed(name);
        var drawn = Drawn(Host(Editor(Source, Total), theme));
        var ground = ((SolidBrush)All(drawn).Select(node => node.Source).OfType<Box>().Last(box => box.Style.Background is not null
            && All(drawn).First(node => node.Source == box).Children.SelectMany(All).Any(node => node.Source is Text { Content: ": int" })).Style.Background!).Color;
        var written = ((Text)RunOf(drawn, ": int").Source).Color!.Value;
        var failing = new List<string>();
        foreach (var mode in new[] { ThemeMode.Light, ThemeMode.Dark })
        foreach (var level in new[] { ContrastLevel.Standard, ContrastLevel.More })
        {
            var ink = written.Resolve(mode, level);
            var over = ground.Resolve(mode, level);
            var wash = AChangedWordReadsInEveryThemeTests.Over(over, over.A / 255f, CodeBlock.SurfaceFor(inverse: false, theme).Resolve(mode, level));
            over.A.Should().BeInRange(1, 254, "it is a wash");
            var ratio = AChangedWordReadsInEveryThemeTests.Contrast(ink, wash);
            if (ratio < AChangedWordReadsInEveryThemeTests.TextFloor) failing.Add($"{mode}, {level}: {ratio:0.00}:1");
        }
        failing.Should().BeEmpty($"a hint reads on its wash in {name}");
    }
}
