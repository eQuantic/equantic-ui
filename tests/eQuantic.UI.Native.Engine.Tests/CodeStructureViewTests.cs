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
/// The indentation guides and the colours of the brackets as Photon draws them (#1125): each guide down the rows of its
/// block, on the column of its step, and each bracket in its depth's ink. The rules are CodeIndentGuidesTests' and
/// CodeBracketColoursTests'.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeStructureViewTests : IDisposable
{
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeStructureViewTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    private const string Source = "class A\n{\n    void F()\n    {\n        G(1);\n\n        H();\n    }\n}";

    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private static PhotonHost Host(VisualNode root) => new(root, Theme, TestSettings.Light, 700, 400)
    {
        TextRasterizer = new FixedWidthRasterizer(), SmoothScroll = false,
    };

    private static CodeEditor Editor(string text = Source, string language = "csharp") =>
        new(text, language) { ShowLineNumbers = false, Height = SizeValue.Fill };

    private static IEnumerable<LayoutNode> All(LayoutNode node) => node.Children.SelectMany(All).Prepend(node);

    private static LayoutNode Drawn(PhotonHost host)
    {
        for (var i = 0; i < 3; i++) host.RenderFrame(new DisplayListBuilder());
        return host.RenderFrame(new DisplayListBuilder()).Root;
    }

    /// <summary>The guides drawn, as the column each stands on and the rows it goes down, the strong one marked.</summary>
    private static List<string> Guides(LayoutNode root, CodeEditor editor, bool inverse = false)
    {
        var grid = editor.Editor.Grid;
        var strong = inverse ? new ColorToken(Theme.TextMuted.Dark, Theme.TextMuted.Dark) : Theme.TextMuted;
        var surface = All(root).Single(node => node.Source is CodeSurface).Bounds;
        var (left, top) = (surface.X + grid.Origin.X, surface.Y + grid.Origin.Y);
        var boxes = All(root).Where(node => node.Source is Box { Style: { Background: not null, Width.Value: 1 } });
        return [.. boxes.Select(node =>
        {
            var column = (node.Bounds.X - left) / grid.Cell.Width;
            column.Should().BeApproximately(MathF.Round(column), 0.5f / grid.Cell.Width + 0.001f);
            (node.Bounds.X % 1).Should().Be(0, "a line one dp wide stands on a whole one");
            var from = (int)MathF.Round((node.Bounds.Y - top) / grid.Cell.Height);
            var to = from + (int)MathF.Round(node.Bounds.Height / grid.Cell.Height) - 1;
            return $"{(int)MathF.Round(column)}:{from}-{to}{(((Box)node.Source).Style.Background == Brush.Solid(strong) ? "*" : "")}";
        })];
    }

    [Fact]
    public void AGuide_GoesDownEachBlock_AndTheOneOfTheCaretsBlockIsStronger()
    {
        var editor = Editor();
        editor.Autofocus = true;
        var host = Host(editor);
        void Down(int times)
        {
            for (var i = 0; i < times; i++) host.KeyDown("ArrowDown").Should().BeTrue();
        }
        Guides(Drawn(host), editor).Should().BeEquivalentTo("0:2-7", "4:4-6");

        Down(1);
        Guides(Drawn(host), editor).Should().BeEquivalentTo("0:2-7*", "4:4-6");
        Down(4);
        editor.Editor.Caret.Line.Should().Be(5);
        Guides(Drawn(host), editor).Should().BeEquivalentTo("0:2-7", "4:4-6*");
        Down(3);
        Guides(Drawn(host), editor).Should().BeEquivalentTo("0:2-7*", "4:4-6");
    }

    [Fact]
    public void AFoldedBlock_LeavesTheGuideAroundItWhole()
    {
        var editor = Editor();
        var host = Host(editor);
        Drawn(host);
        editor.Editor.Folding.Toggle(3);

        // Lines 4 to 6 have no row, and the brace that closes them is on the next one.
        Guides(Drawn(host), editor).Should().BeEquivalentTo("0:2-4");
    }

    [Fact]
    public void TheEditor_DrawsNoneWhenToldNotTo_AndNorDoesABlockByItself()
    {
        var editor = Editor();
        editor.ShowIndentGuides = false;
        Guides(Drawn(Host(editor)), editor).Should().BeEmpty();

        var root = Drawn(Host(new CodeBlock(Source, "csharp")));
        All(root).Should().NotContain(node => node.Source is Box && ((Box)node.Source).Style.Width.Value == 1);
        InksOf(root, "(").Should().AllBeEquivalentTo(Theme.Code(CodeTokenKind.Punctuation));
    }

    /// <summary>A row is kept while what it draws is the same (#2288), and its brackets are part of that: a key builds the row it
    /// was typed in, and one that opens a bracket the rows whose brackets it moves.</summary>
    [Fact]
    public void AKey_DrawsItsOwnRow_AndThoseWhoseBracketsItMoves()
    {
        var editor = Editor("f(a);\ng(b);\nh(c);");
        var host = Host(editor);
        List<Text> Rows() => [.. All(Drawn(host)).Select(node => node.Source).OfType<Text>().Where(line => line.Mono && line.Spans is not null)];
        void Typed(string text, params bool[] drawn)
        {
            var before = Rows();
            before.Should().HaveCount(3);
            editor.Editor.HandleText(text);
            Rows().Zip(before, (now, then) => !ReferenceEquals(now, then)).Should().Equal(drawn);
        }

        editor.Editor.Selection = new CodeRange(new CodePosition(0, 1));
        Typed("x", true, false, false);
        editor.Editor.Selection = new CodeRange(new CodePosition(1, 1));
        Typed("(", false, true, true);
    }

    /// <summary>A block by itself has no caret, no selection and nothing marked, and draws the guides when it is told to.</summary>
    [Fact]
    public void ABlockByItself_DrawsThemWhenToldTo()
    {
        var root = Drawn(Host(new CodeBlock(Source, "csharp") { ShowIndentGuides = true, ColorBrackets = true }));

        var guides = All(root).Where(node => node.Source is Box { Style: { Background: not null, Width.Value: 1 } }).ToList();
        guides.Should().HaveCount(2);
        guides[1].Bounds.X.Should().BeGreaterThan(guides[0].Bounds.X);
        (guides[0].Bounds.Height / guides[1].Bounds.Height).Should().BeApproximately(2, 0.01f, "six rows, and three");
        InksOf(root, "()").Should().Equal(Theme.Code(CodeTokenKind.BracketSecond), Theme.Code(CodeTokenKind.BracketThird));
    }

    [Fact]
    public void ALongFile_DrawsTheGuidesOfTheRowsInView_WhereverTheCaretIs()
    {
        var text = "{\n" + string.Concat(Enumerable.Repeat("    a();\n", 2_000)) + "}";
        var editor = Editor(text);
        var guide = Guides(Drawn(Host(editor)), editor).Should().ContainSingle().Subject;
        guide.Should().StartWith("0:1-").And.EndWith("*", "the caret stands on the brace that opens it");
        int.Parse(guide[4..^1]).Should().BeLessThan(100);
    }

    /// <summary>The block of a caret scrolled out of view is still the strong one, whichever way the view went from it.</summary>
    [Fact]
    public void AViewAwayFromTheCaret_KeepsItsBlockStrong()
    {
        var editor = Editor("{\n" + string.Concat(Enumerable.Repeat("    a();\n", 500)) + "}\n" + string.Concat(Enumerable.Repeat("    b();\n", 500)) + "c");
        editor.Autofocus = true;
        var host = Host(editor);
        Drawn(host);
        host.ScrollBy(300, 200, 0, 4_000);
        var guide = Guides(Drawn(host), editor).Should().ContainSingle().Subject;
        guide.Should().EndWith("*", "the caret is on the brace that opens it, over the view");

        host.KeyDown("End", KeyModifiers.Command);
        for (var i = 0; i < 3; i++) host.KeyDown("ArrowUp");
        Drawn(host);
        editor.Editor.Caret.Line.Should().BeGreaterThan(900);
        host.ScrollBy(300, 200, 0, -5_000);
        Guides(Drawn(host), editor).Should().ContainSingle().Which.Should().EndWith("*", "it is in this block, under the view");
        host.ScrollBy(300, 200, 0, -9_000);
        Guides(Drawn(host), editor).Should().ContainSingle().Which.Should().NotEndWith("*", "and not in the first one");
    }

    /// <summary>A drawing in a comment is no block: what is past the most guides there are is drawn with that many.</summary>
    [Fact]
    public void AVeryDeepLine_HasSoManyGuidesAndNoMore()
    {
        var editor = Editor(new string(' ', 4_000) + "a");
        Guides(Drawn(Host(editor)), editor).Should().HaveCount(32);
    }

    /// <summary>What <paramref name="text"/> is written in, wherever it is a stretch of a line by itself.</summary>
    private static IEnumerable<ColorToken?> InksOf(LayoutNode root, string text) =>
        All(root).Select(node => node.Source).OfType<Text>().Where(line => line.Mono)
            .SelectMany(line => (line.Spans ?? [new TextRun(line.Content)]).Select(run => (run.Content, Ink: run.Color ?? line.Color)))
            .Where(run => run.Content == text).Select(run => run.Ink);

    [Fact]
    public void EachBracket_IsWrittenInItsDepthsInk()
    {
        var editor = Editor("f(a[(b)]))");
        var root = Drawn(Host(editor));
        InksOf(root, "(").Should().Equal(Theme.Code(CodeTokenKind.BracketFirst), Theme.Code(CodeTokenKind.BracketThird));
        InksOf(root, "[").Should().Equal(Theme.Code(CodeTokenKind.BracketSecond));
        InksOf(root, ")").Should().Equal(Theme.Code(CodeTokenKind.BracketThird), Theme.Code(CodeTokenKind.BracketFirst),
            Theme.Code(CodeTokenKind.BracketUnpaired));

        var plain = Editor("f(a)");
        plain.ColorBrackets = false;
        InksOf(Drawn(Host(plain)), "(").Should().Equal(Theme.Code(CodeTokenKind.Punctuation));
    }

    /// <summary>On the dark slab a guide takes the dark ink in both modes, as the code on it does.</summary>
    [Fact]
    public void OnTheInverseSlab_AGuideIsTheDarkOne()
    {
        var editor = Editor();
        editor.Inverse = true;
        editor.Editor.Selection = new CodeRange(new CodePosition(4, 8));
        Guides(Drawn(Host(editor)), editor, inverse: true).Should().BeEquivalentTo("0:2-7", "4:4-6*");
    }

    /// <summary>The picture of both: guides at three depths with the caret's block stronger, an empty line in a block, the
    /// three inks of the brackets and one that closes nothing.</summary>
    [Theory]
    [InlineData(ThemeMode.Light, "code-structure-light")]
    [InlineData(ThemeMode.Dark, "code-structure-dark")]
    public void ABlockInABlock_RendersThePhotonPixels(ThemeMode mode, string golden)
    {
        var editor = new CodeEditor("class Ledger\n{\n    int Sum(int[] all)\n    {\n        foreach (var one in all)\n        {\n"
            + "            Add(all[Next(one)]);\n\n            Save();\n        }\n        return (1));\n    }\n}", "csharp")
        {
            Height = SizeValue.Fill, Autofocus = true,
        };
        using var backend = new ReferenceBackend();
        using var surface = backend.CreateSurface(360, 260);
        var host = new PhotonHost(editor, Theme, TestSettings.In(mode), 360, 260) { Density = Density.Compact };
        Drawn(host);
        for (var i = 0; i < 8; i++) host.KeyDown("ArrowDown");
        host.RenderFrame(new DisplayListBuilder(), timeMs: 500);
        var builder = new DisplayListBuilder();
        host.RenderFrame(builder, timeMs: 1000);
        backend.Render(builder.Build(), surface);

        Guides(host.LastFrame!.Root, editor).Should().BeEquivalentTo("0:2-11", "4:4-10", "8:6-8*");
        GoldenImage.Match(surface, golden);
    }
}
