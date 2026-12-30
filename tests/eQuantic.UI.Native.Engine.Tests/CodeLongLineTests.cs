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
