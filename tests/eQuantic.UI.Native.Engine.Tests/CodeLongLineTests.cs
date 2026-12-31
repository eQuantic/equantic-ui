using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A code line wider than the view keeps every run whole and scrolls sideways (#2589). A line stands inside the
/// padding its row gives it on either side, and the code was sized to its widest line without that padding, so
/// the widest line was 17 dp short of room and each of its runs gave some of it back as an ellipsis:
/// <c>priva… readon… Li…</c>.
/// </summary>
public class CodeLongLineTests
{
    private const string ManyRuns =
        "    private readonly List<string> _tasks = [\"Write the brief\", \"Review the layout\", \"Ship the release\"];";

    private const string OneRun =
        "// One comment, which is one run, long enough to run a good way past the right edge of the view it is read in.";

    /// <summary>A monospaced face: every character 8 dp wide, and a line cut to the room it is given, mark
    /// included, as a shell's measurer cuts it.</summary>
    private sealed class Monospaced : ITextMeasurer
    {
        public const float Advance = 8;

        public TextMeasurement Measure(string content, TypeStyle style, TypeScale typeScale, float maxWidth, int maxLines)
        {
            var natural = content.Length * Advance;
            var cut = natural > maxWidth;
            var width = cut ? MathF.Max(Advance, MathF.Floor(maxWidth / Advance) * Advance) : natural;
            return new TextMeasurement(width, style.LineHeight, style.LineHeight, [new MeasuredLine(width, cut, 0, content.Length)]);
        }
    }

    private static LayoutNode Settled(VisualNode root, ITextMeasurer measurer, float width = 700, float height = 300)
    {
        var host = new PhotonHost(root, PhotonTheme.Instance, TestSettings.Light, width, height, measurer)
        {
            TextRasterizer = new FixedWidthRasterizer(),
            Density = Density.Compact,
        };
        // The first frame says how wide the view is, and the second is drawn knowing it.
        host.RenderFrame(new DisplayListBuilder());
        return host.RenderFrame(new DisplayListBuilder()).Root;
    }

    private static IEnumerable<LayoutNode> All(LayoutNode node) => node.Children.SelectMany(All).Prepend(node);

    /// <summary>The runs of code the tree drew: its monospaced texts, without the line numbers.</summary>
    private static List<LayoutNode> Runs(LayoutNode root) =>
        [.. All(root).Where(node => node.Source is Text { Mono: true, Content: var text } && !int.TryParse(text, out _))];

    private static void EveryRunIsWhole(LayoutNode root, string line, int times = 1)
    {
        var runs = Runs(root);
        string.Concat(runs.Select(run => ((Text)run.Source).Content)).Should().Contain(line, "the line was drawn");
        runs.Where(run => run.Text!.Lines.Any(shown => shown.Ellipsized))
            .Select(run => ((Text)run.Source).Content).Should().BeEmpty("a run is cut by nothing: its line scrolls");

        var sideways = All(root).Where(node => node.Source is ScrollView { Axis: ScrollAxis.Horizontal }).ToList();
        sideways.Should().HaveCount(times);
        foreach (var view in sideways)
        {
            // Every box is where the finished layout put it, in the surface's own space, and the view stands at its start.
            var end = Runs(view).Max(run => run.Bounds.X + run.Bounds.Width);
            view.ScrollRange.Should().BeGreaterThanOrEqualTo(end - (view.Bounds.X + view.Bounds.Width),
                "the view scrolls as far as its line's last character");
        }
    }

    [Theory]
    [InlineData(ManyRuns)]
    [InlineData(OneRun)]
    public void AnEditorsLine_KeepsEveryRunWhole(string line) =>
        EveryRunIsWhole(Settled(new CodeEditor("var x = 1;\n" + line, "csharp") { Height = SizeValue.Fill },
            new Monospaced()), line);

    [Theory]
    [InlineData(ManyRuns)]
    [InlineData(OneRun)]
    public void ABlocksLine_KeepsEveryRunWhole(string line) =>
        EveryRunIsWhole(Settled(new CodeBlock("var x = 1;\n" + line, "csharp"), new Monospaced()), line);

    [Fact]
    public void BothSidesOfADiff_KeepEveryRunWhole() =>
        EveryRunIsWhole(Settled(new CodeDiff(ManyRuns, ManyRuns + " // changed", "csharp"), new Monospaced()),
            ManyRuns, times: 2);

    /// <summary>A folded header draws its marker after its text, so the code is as wide as both.</summary>
    [Fact]
    public void AFoldedHeader_KeepsItsTextAndItsMarkerWhole()
    {
        const string placeholder = "{ every member of the class, folded }";
        var root = Settled(new CodeBlock(ManyRuns + "\n{\n    x();\n}", "csharp")
        {
            Folds = [new CodeFold(0, 3) { Placeholder = placeholder }],
            FoldedLines = [0],
            Rows = new CodeRows(4, [], [new CodeCollapse(1, 3, Placeholder: false)]),
        }, new Monospaced());

        EveryRunIsWhole(root, ManyRuns);
        Runs(root).Should().Contain(run => ((Text)run.Source).Content == placeholder);
    }

    /// <summary>A line of 9,000 characters whose words say where they stand, with a tab in every thirty of them.</summary>
    private static readonly string VeryLong = string.Concat(Enumerable.Range(0, 300).Select(i => $"value{i:D4} = compute({i:D4});\t\t\t"));

    /// <summary>
    /// Of a line longer than any view the editor draws the columns in view, with a margin on either side, as it draws the
    /// rows (#3144): a key in a line of 10,000 characters built every run of it. Each stands on its cell, and the view
    /// scrolls as far as it did.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1_000)]
    [InlineData(20_000)]
    [InlineData(1_000_000)]
    public void AVeryLongLine_DrawsTheColumnsInView_OnTheirCells(float across)
    {
        const float width = 700;
        var host = new PhotonHost(new CodeEditor("var x = 1;\n" + VeryLong, "csharp") { Height = SizeValue.Fill, ShowLineNumbers = false },
            PhotonTheme.Instance, TestSettings.Light, width, 300, new Monospaced())
        {
            TextRasterizer = new FixedWidthRasterizer(),
            Density = Density.Compact,
            SmoothScroll = false,
        };
        LayoutNode Frame() => host.RenderFrame(new DisplayListBuilder()).Root;
        LayoutNode View(LayoutNode root) => All(root).Single(node => node.Source is ScrollView { Axis: ScrollAxis.Horizontal });
        Frame();
        var range = View(Frame()).ScrollRange;
        var cells = new CodeLineCells(VeryLong, CodeLanguages.CSharp.Rules.IndentWidth);
        range.Should().BeGreaterThanOrEqualTo(cells.Width * Monospaced.Advance - width, "the code is as wide as its line");

        if (across > 0) host.ScrollBy(100, 100, across, 0).Should().BeTrue();
        Frame();
        var root = Frame();
        View(root).ScrollOffset.Should().Be(MathF.Min(across, range), "the view is where it was slid to");

        // Where the line's first cell stands on the surface: before it, once the view has slid.
        var origin = Space.S3 - View(root).ScrollOffset;
        // The line is one text, drawn word by word.
        var line = Runs(root).Where(run => run.Bounds.Y > Runs(root).Min(first => first.Bounds.Y)).Should().ContainSingle().Subject;
        var words = line.TextRuns!.Where(word => word.Content != " ")
            .Select(word => (word.Content, X: line.Bounds.X + word.X, Right: line.Bounds.X + word.X + word.Width)).ToList();
        words.Count.Should().BeInRange(20, 160, "a view of 87 columns and its margins, and not the 2,100 words of the line");
        // A view cuts a word in two where it starts, and a piece of one stands in many places of the line.
        foreach (var word in words.Skip(1).Where(word => word.Content.StartsWith("value", StringComparison.Ordinal)))
        {
            var column = VeryLong.IndexOf(word.Content, StringComparison.Ordinal);
            word.X.Should().BeApproximately(origin + cells.CellOf(column) * Monospaced.Advance, 0.5f, "a word stands on its cell");
        }

        words.Min(word => word.X).Should().BeLessThanOrEqualTo(MathF.Max(0, origin) + 0.5f, "nothing in view is missing at its start");
        words.Max(word => word.Right).Should().BeGreaterThanOrEqualTo(
            MathF.Min(width, origin + cells.Width * Monospaced.Advance) - 3 * 4 * Monospaced.Advance, "nor at its end, tabs aside");
        View(root).ScrollRange.Should().Be(range, "the code is as wide as it was");
    }

    /// <summary>A pane an app closes to no width at all, and opens again.</summary>
    private sealed class Pane(CodeEditor code) : StatefulComponent
    {
        private float _width = 700;

        public void To(float width) => SetState(() => _width = width);

        public override VisualNode Build(ComponentContext context) =>
            new Box(new BoxStyle { Width = _width, Height = 300, Clip = true }, code);
    }

    /// <summary>
    /// The place an editor was asked to go to is where its view opens, and no place of a view that was slid on from there:
    /// in a pane closed to no width each build went back to it, each frame said where the view stands, and the host drew one
    /// frame after another for as long as the pane was closed.
    /// </summary>
    [Fact]
    public void AVeryLongLine_InAPaneClosedToNoWidth_ComesToRest()
    {
        var editor = new CodeEditor(VeryLong, "csharp") { Height = SizeValue.Fill, ShowLineNumbers = false };
        var pane = new Pane(editor);
        var host = new PhotonHost(pane, PhotonTheme.Instance, TestSettings.Light, 700, 300, new Monospaced())
        {
            TextRasterizer = new FixedWidthRasterizer(),
            Density = Density.Compact,
            SmoothScroll = false,
        };
        void Settle(string when)
        {
            var frames = 0;
            do host.RenderFrame(new DisplayListBuilder());
            while (host.NeedsRender && ++frames < 20);
            frames.Should().BeLessThan(20, "the host rests {0}", when);
        }
        float Slid() => All(host.LastFrame!.Root).Single(node => node.Source is ScrollView { Axis: ScrollAxis.Horizontal }).ScrollOffset;
        Settle("once it is open");
        editor.Editor.RevealInCenter(new CodePosition(0, 3_000));
        Settle("where it was asked to go");
        editor.Editor.HorizontalScroll.Should().NotBeNull("the position was out of view, across");
        host.ScrollBy(100, 100, 6_000, 0).Should().BeTrue();
        Settle("where it was slid on to");
        var stood = Slid();
        stood.Should().BeGreaterThan(editor.Editor.HorizontalScroll!.Offset);

        pane.To(0);
        Settle("while the pane is closed");
        pane.To(700);
        Settle("once it is open again");

        Slid().Should().Be(stood, "a pane that opens again shows what it showed");
        Runs(host.LastFrame!.Root).Should().NotBeEmpty();
    }

    /// <summary>A line of many characters on few cells is no long line: a slide builds the code again by the cells it is
    /// wide, so one cut by its characters never showed its end.</summary>
    [Fact]
    public void ALineOfCombiningMarks_IsDrawnWhole()
    {
        var accented = string.Concat(Enumerable.Repeat("e\u0301", 500));
        var editor = new CodeEditor(accented, "plaintext") { Height = SizeValue.Fill, ShowLineNumbers = false };

        ((Text)Runs(Settled(editor, new Monospaced())).Should().ContainSingle().Subject.Source).Content.Should().Be(accented);
    }

    /// <summary>A block an app draws by itself keeps its lines whole: the browser's selection and its find read the page.</summary>
    [Fact]
    public void AVeryLongLine_OfABlockByItself_IsDrawnWhole() =>
        ((Text)Runs(Settled(new CodeBlock(VeryLong, "csharp") { ShowLineNumbers = false }, new Monospaced())).Should().ContainSingle()
            .Subject.Source).Content.Should().StartWith("value0000 = ").And.Contain("value0299 = compute(0299);");

    /// <summary>The same with the face a Mac sets code in, whose runs do not add up to a whole count of cells to
    /// the last bit.</summary>
    [MacFact]
    public void InTheMacsOwnFace_KeepsEveryRunWhole()
    {
        foreach (var line in new[] { ManyRuns, OneRun })
            EveryRunIsWhole(Settled(new CodeEditor("var x = 1;\n" + line, "csharp") { Height = SizeValue.Fill },
                new CoreTextService()), line);
    }
}
