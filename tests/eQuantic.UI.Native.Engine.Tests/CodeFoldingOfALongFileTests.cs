using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a key asks of the folds of a long file (#3115): nothing while it moves no line, and of the view only the
/// regions it draws. A key carried every region of the file through every edit, and handed the block every one again,
/// so it cost more the longer the file was, and that a hundred times over at a hundred carets.
/// </summary>
[Collection(ProcessDispatcherCollection.Name)]
public class CodeFoldingOfALongFileTests : IDisposable
{
    private readonly IUiDispatcher? _outer = UiDispatcher.Current;

    public CodeFoldingOfALongFileTests() => UiDispatcher.Current = null;

    public void Dispose() => UiDispatcher.Current = _outer;

    /// <summary>A thousand functions of three lines each, a region for every one.</summary>
    private static readonly string LongFile =
        string.Join('\n', Enumerable.Range(0, 1_000).Select(i => $"def f{i}():\n    a = {i}\n    return a"));

    /// <summary>An editor whose regions stay the ones of its document: no edit is answered while a test runs.</summary>
    private static CodeEditorController Quiet(string text, ICodeLanguage language) =>
        Quiet(new CodeEditorController(text, language));

    private static CodeEditorController Quiet(CodeEditorController editor)
    {
        editor.Folding.Delay = TimeSpan.FromHours(1);
        return editor;
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public void AKeyThatMovesNoLine_LeavesEveryRegionAsItIs(int carets)
    {
        var editor = Quiet(LongFile, CodeLanguages.Python);
        editor.Selections = [.. Enumerable.Range(0, carets).Select(i => new CodeRange(new CodePosition(i * 3 + 1, 4)))];
        var regions = editor.Folding.Regions;
        regions.Should().HaveCount(1_000);
        var told = 0;
        editor.Folding.Changed += () => told++;

        editor.Insert("x").Should().BeTrue();

        editor.Document.Line(1).Should().Be("    xa = 0");
        editor.Selections.Should().HaveCount(carets);
        editor.Folding.Regions.Should().BeSameAs(regions, "no line moved, so no region is made again");
        told.Should().Be(0, "nothing folded, and nothing unfolded");
    }

    [Fact]
    public void AnEditOnAHiddenLineAwayFromTheCaret_ShowsIt_ThoughItMovesNoLine()
    {
        var editor = Quiet(LongFile, CodeLanguages.Python);
        editor.Folding.Fold(0).Should().BeTrue();
        editor.Folding.Fold(3).Should().BeTrue();

        editor.Find.Search = new CodeSearch("a = 0");
        editor.Find.Replacement = "b = 0";
        editor.Find.ReplaceAll().Should().BeTrue();

        editor.Document.Line(1).Should().Be("    b = 0");
        editor.Caret.Line.Should().Be(0, "the caret stayed where it was");
        editor.Folding.IsFolded(0).Should().BeFalse();
        editor.Folding.IsFolded(3).Should().BeTrue();
        editor.Folding.FoldedRegions.Should().Equal(new CodeFold(3, 5));
    }

    [Fact]
    public void RegionsIn_AreTheOnesWhoseHeaderIsOnThoseLines()
    {
        var folding = Quiet(LongFile, CodeLanguages.Python).Folding;

        folding.RegionsIn(3, 8).Should().Equal(new CodeFold(3, 5), new CodeFold(6, 8));
        folding.RegionsIn(4, 6).Should().Equal(new CodeFold(6, 8));
        folding.RegionsIn(4, 5).Should().BeEmpty("no header is there");
        folding.RegionsIn(2_997, 9_000).Should().Equal(new CodeFold(2_997, 2_999));
        folding.RegionsIn(0, 2_999).Should().Equal(folding.Regions);
        folding.RegionsIn(0, int.MaxValue).Should().Equal(folding.Regions, "a last line past the document is its last one");
        folding.RegionsIn(9_000, int.MaxValue).Should().BeEmpty();
    }

    [Fact]
    public void FoldedRegions_LeaveOutTheOneFoldedInsideAnother()
    {
        var folding = Quiet("class A\n{\n    void B()\n    {\n        x();\n    }\n}", CodeLanguages.CSharp).Folding;
        folding.Fold(3).Should().BeTrue();
        folding.FoldedRegions.Should().Equal(new CodeFold(3, 4));

        folding.Fold(1).Should().BeTrue();

        folding.IsFolded(3).Should().BeTrue();
        folding.FoldedRegions.Should().Equal(new CodeFold(1, 5));
        folding.Collapses.Should().HaveCount(1);
    }

    [Fact]
    public void AView_IsHandedTheRegionsOfItsLines_AndTheFoldedOnes()
    {
        var context = new ComponentContext(PhotonTheme.Instance);
        var editor = new CodeEditor(LongFile, "python") { Height = SizeValue.Fixed(300) };
        Quiet(editor.Editor).Folding.Fold(2_400).Should().BeTrue();

        var block = Block(editor.Build(context))!;

        block.Folds.Should().StartWith(new CodeFold(0, 2)).And.EndWith(new CodeFold(2_400, 2_402));
        block.Folds.Should().HaveCountLessThan(40, "three hundred pixels show under twenty lines, of a thousand regions");
        block.FoldedLines.Should().Equal(2_400);
    }

    /// <summary>An app edits and moves the caret with no key the surface hears (an undo in its toolbar, a formatter), and
    /// what it did is drawn at once. It was the folds that asked for that frame, saying they changed at every edit.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatAnAppDoesToTheText_IsDrawnAtOnce_WhateverTheFoldsSay(bool folds)
    {
        var editor = new CodeEditor("def f():\n    a = 1", "python");
        Quiet(editor.Editor).Folding.Enabled = folds;
        editor.Editor.Occurrences.Delay = TimeSpan.FromHours(1);
        var host = new PhotonHost(editor, PhotonTheme.Instance, TestSettings.Light, 640, 400) { SmoothScroll = false };
        Drawn(host, "opened", () => { }, owed: false);

        Drawn(host, "written", () => editor.Editor.Insert("x"));
        Drawn(host, "undone", () => editor.Editor.Undo());
        Drawn(host, "a caret put elsewhere", () => editor.Editor.Selection = new CodeRange(new CodePosition(1, 4)));
        editor.Editor.Document.Text.Should().Be("def f():\n    a = 1");
    }

    /// <summary>Whether <paramref name="does"/> leaves <paramref name="host"/> a frame to draw, the ones before it drawn.</summary>
    private static void Drawn(PhotonHost host, string what, Action does, bool owed = true)
    {
        for (var frame = 0; frame < 3; frame++) host.RenderFrame(new DisplayListBuilder());
        host.NeedsRender.Should().BeFalse("nothing is owed before it is {0}", what);
        does();
        host.NeedsRender.Should().Be(owed, "it is {0}", what);
    }

    /// <summary>
    /// The regions after an edit are the ones that carrying each through every edit in turn makes, which is what a key
    /// did for all of them: over seeded documents, folds and carets, typing, breaking lines and deleting across them,
    /// and a replacement of what was found, which leaves the caret where it is.
    /// </summary>
    [Fact]
    public void AfterAnyEdit_TheRegionsAreWhereCarryingEachThroughEveryEditPutsThem()
    {
        string[] typed = ["x", "", "\n", "a\n    b", "\r\n\r\n", "    "];
        var random = new Random(3115);
        var (moved, dropped, unfolded, stayedFolded) = (0, 0, 0, 0);
        for (var trial = 0; trial < 1_500; trial++)
        {
            var text = string.Join('\n', Enumerable.Range(0, 40).Select(i => new string(' ', 4 * random.Next(4)) + $"line {i}"));
            var editor = Quiet(text, CodeLanguages.For(null));
            foreach (var region in editor.Folding.Regions.ToList())
                if (random.Next(4) == 0) editor.Folding.Fold(region.StartLine);
            editor.Selections = [.. Enumerable.Range(0, random.Next(1, 5)).Select(_ => Somewhere(editor.Document, random))];
            var before = editor.Folding.Regions.Select(region => (Region: region, Folded: editor.Folding.IsFolded(region.StartLine))).ToList();
            var expected = before;
            editor.Changed += change => expected = [.. expected.SelectMany(one => Carried(one.Region, one.Folded, change.Edits))];

            var written = typed[random.Next(typed.Length)];
            if (random.Next(3) == 0)
            {
                editor.Find.Search = new CodeSearch($"line {random.Next(40)}");
                editor.Find.Replacement = written;
                editor.Find.ReplaceAll();
            }
            else editor.Insert(written);

            // The carets may have come to rest on a hidden line, which shows it.
            var ends = editor.Selections.SelectMany(range => new[] { range.Start.Line, range.End.Line }).ToList();
            expected = [.. expected.Select(one =>
                (one.Region, one.Folded && !ends.Any(line => one.Region.StartLine < line && line <= one.Region.EndLine)))];
            var after = editor.Folding.Regions.Select(region => (Region: region, Folded: editor.Folding.IsFolded(region.StartLine))).ToList();
            after.Should().Equal(expected, "trial {0}", trial);

            if (after.Count < before.Count) dropped++;
            else if (!after.Select(one => one.Region).SequenceEqual(before.Select(one => one.Region))) moved++;
            if (after.Count(one => one.Folded) < before.Count(one => one.Folded)) unfolded++;
            if (after.Any(one => one.Folded)) stayedFolded++;
        }
        new[] { moved, dropped, unfolded, stayedFolded }.Should().OnlyContain(met => met > 50, "each of them is met many times");
    }

    private static CodeRange Somewhere(CodeDocument document, Random random)
    {
        var line = random.Next(document.LineCount);
        var start = new CodePosition(line, random.Next(3) == 0 ? 0 : random.Next(document.Line(line).Length + 1));
        if (random.Next(2) == 0) return new CodeRange(start);
        var last = Math.Min(line + random.Next(4), document.LineCount - 1);
        return new CodeRange(start, new CodePosition(last, random.Next(document.Line(last).Length + 1)));
    }

    /// <summary>One region through every edit in turn, by <see cref="CodeEdit.Carry"/> alone: none once an edit takes
    /// its header line away, or leaves it no line to hide.</summary>
    private static IEnumerable<(CodeFold Region, bool Folded)> Carried(CodeFold region, bool folded, IReadOnlyList<CodeEdit> edits)
    {
        foreach (var edit in edits)
        {
            var (from, to) = (edit.Range.Start.Line, edit.Range.End.Line);
            if (from <= region.EndLine && to > region.StartLine) folded = false;
            var header = new CodePosition(region.StartLine, 0);
            var carried = edit.Carry(new CodeRange(header, new CodePosition(region.EndLine, 1 << 20)));
            var joined = from < region.StartLine && to >= region.StartLine && (edit.Range.End > header || carried.Start.Column != 0);
            if (joined || (edit.Range.Start == header && to > region.StartLine)) yield break;
            region = region with { StartLine = carried.Start.Line, EndLine = carried.End.Line };
        }
        if (region.EndLine > region.StartLine) yield return (region, folded);
    }

    private static CodeBlock? Block(VisualNode node) => node as CodeBlock ?? Children(node).Select(Block).FirstOrDefault(found => found is not null);

    private static IEnumerable<VisualNode> Children(VisualNode node) => node switch
    {
        FlexNode flex => flex.Children,
        Stack stack => stack.Children,
        Box box => box.Child is { } child ? [child] : [],
        Anchored anchored => [anchored.Anchor, anchored.Panel],
        CodeSurface surface => [surface.Child],
        SingleChildNode single => [single.Child],
        InheritedComponent inherited => [inherited.Child],
        _ => [],
    };
}
