using eQuantic.UI.Code;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The indentation guides of a document (#1125): how many stand on each line, on an empty one too, and which block a
/// line is in. What a target draws of them is CodeStructureViewTests'.
/// </summary>
public class CodeIndentGuidesTests
{
    private static readonly CodeLanguageRules Braces = CodeLanguages.CSharp.Rules;

    /// <summary>The guides of the lines of <paramref name="text"/> from <paramref name="first"/> to <paramref name="last"/>, one
    /// digit each, with no other line asked about before them.</summary>
    private static string Levels(string text, CodeLanguageRules rules, int first = 0, int last = int.MaxValue)
    {
        var document = CodeDocument.FromText(text);
        var guides = new CodeIndentGuides(document, rules);
        return string.Concat(Enumerable.Range(first, Math.Min(last, document.LineCount - 1) - first + 1).Select(guides.LevelOf));
    }

    [Theory]
    [InlineData("a\n    b\n        c\n    d\ne", "01210")]
    // A step is counted once the indentation reaches into it.
    [InlineData(" a\n  b\n    c\n     d", "1112")]
    // A tab is as wide as a step, wherever it starts.
    [InlineData("\ta\n  \tb\n\t\tc\n\t  d", "1122")]
    // An empty line is as deep as the block it is in, whatever white space it holds.
    [InlineData("a\n\n    b\n\n    c\n                \nd", "0111110")]
    [InlineData("{\n    {\n        a\n\n    }\n}", "012210")]
    // Outside every block, and past either end of the code, there is none.
    [InlineData("a\n\nb", "000")]
    [InlineData("\n    a\n\n", "0100")]
    [InlineData("", "0")]
    [InlineData("\n\n", "000")]
    public void ALine_HasAGuideForEachStepItsIndentationReaches(string text, string levels) =>
        Levels(text, Braces).Should().Be(levels);

    /// <summary>A block that nothing closes ends at its last line, so an empty line after it is as deep as what follows.</summary>
    [Fact]
    public void WhereTheIndentationEndsABlock_AnEmptyLineAfterItIsOutOfIt()
    {
        const string text = "class A:\n    def f():\n        a\n\n        b\n\n    def g():\n        c\n\nd";
        Levels(text, CodeLanguages.Python.Rules).Should().Be("0122211200");
        Levels(text, Braces).Should().Be("0122221210", "a brace would come after it");
    }

    [Fact]
    public void TheStep_IsTheLanguages() =>
        Levels("<a>\n  <b>\n    c\n  </b>\n</a>", CodeLanguages.Xml.Rules).Should().Be("01210");

    /// <summary>A line has the guides it has, whichever is asked about first and wherever the asking stops.</summary>
    [Fact]
    public void AnyRunOfLines_HasTheGuidesOfTheWholeDocument()
    {
        const string text = "{\n    a\n\n\n        b\n\n        c\n\n    d\n\n}\n\n    e\n\n";
        var whole = Levels(text, Braces);
        for (var first = 0; first < whole.Length; first++)
        {
            for (var last = first; last < whole.Length; last++)
                Levels(text, Braces, first, last).Should().Be(whole[first..(last + 1)], $"lines {first} to {last}");
            var kept = new CodeIndentGuides(CodeDocument.FromText(text), Braces);
            kept.LevelOf(first);
            string.Concat(Enumerable.Range(0, whole.Length).Select(kept.LevelOf)).Should().Be(whole, $"line {first} was asked about before");
        }
    }

    private const string Blocks = "class\n{\n    f\n    {\n        a\n\n        b\n    }\n\n    g\n}\nend";

    [Theory]
    // On the line that opens a block, the block; on the line that closes it too.
    [InlineData(1, "1:2-9")]
    [InlineData(10, "1:2-9")]
    [InlineData(3, "2:4-6")]
    [InlineData(7, "2:4-6")]
    // In a block, that block, on its empty lines as well.
    [InlineData(4, "2:4-6")]
    [InlineData(5, "2:4-6")]
    [InlineData(2, "1:2-9")]
    [InlineData(8, "1:2-9")]
    // In none.
    [InlineData(0, "")]
    [InlineData(11, "")]
    public void TheGuideAroundALine_IsTheOneOfItsBlock(int line, string guide)
    {
        var document = CodeDocument.FromText(Blocks);
        Said(new CodeIndentGuides(document, Braces).Around(line, 0, document.LineCount - 1)).Should().Be(guide);
    }

    private static string Said(CodeIndentGuide? guide) => guide is { } at ? $"{at.Level}:{at.FirstLine}-{at.LastLine}" : "";

    /// <summary>
    /// The guide of a block is said over the lines asked about, and one followed so far goes on from there: a view that
    /// scrolls over it and back, and past either end, has what a view that came there first has.
    /// </summary>
    [Fact]
    public void TheGuideAroundALine_IsTheSameWhateverViewAskedBefore()
    {
        var document = CodeDocument.FromText(Blocks);
        for (var line = 0; line < document.LineCount; line++)
        {
            var kept = new CodeIndentGuides(document, Braces);
            var whole = new CodeIndentGuides(document, Braces).Around(line, 0, document.LineCount - 1);
            foreach (var height in new[] { 3, 1, 5 })
                for (var top = document.LineCount - 1; top > -height; top--)
                {
                    var bottom = top + height - 1;
                    var inView = whole is { } all && all.FirstLine <= bottom && all.LastLine >= top
                        ? $"{all.Level}:{Math.Max(all.FirstLine, top)}-{Math.Min(all.LastLine, bottom)}" : "";
                    Said(kept.Around(line, top, bottom)).Should().Be(inView, $"line {line} seen from {top} to {bottom}");
                }
        }
    }

    /// <summary>
    /// A view scrolled away from the caret asks for the caret's block at every step, and in one long block every line between
    /// the two is in it. They are read once: read again by each step, a scroll cost the distance and not the view (#1125).
    /// </summary>
    [Fact]
    public void AStepFarFromTheLineAskedBy_ReadsNoLineBetweenAgain()
    {
        const int lines = 20_000, view = 60;
        var editor = new CodeEditorController("{\n" + string.Concat(Enumerable.Repeat("    a\n", lines)) + "}", CodeLanguages.CSharp);
        long Step(int top)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            var guides = editor.IndentGuides;
            var levels = 0;
            for (var line = top; line < top + view; line++) levels += guides.LevelOf(line);
            var around = guides.Around(lines, top, top + view - 1);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            levels.Should().Be(view);
            around.Should().Be(new CodeIndentGuide(1, top, top + view - 1));
            return allocated;
        }

        var read = Step(100);
        var step = Step(103);
        read.Should().BeGreaterThan(lines, "the first one reads every line between, or what a step allocates says nothing");
        step.Should().BeLessThan(lines / 10, "the lines between were read already");
    }

    /// <summary>They are the guides of the text there is, in the language it is in.</summary>
    [Fact]
    public void TheEditorsGuides_FollowTheTextAndTheLanguage()
    {
        var editor = new CodeEditorController("a\n  b", CodeLanguages.CSharp);
        editor.IndentGuides.LevelOf(1).Should().Be(1);
        editor.Apply(new CodeRange(new CodePosition(1, 0)), "    ");
        editor.IndentGuides.LevelOf(1).Should().Be(2);
        editor.Highlighter.UseLanguage(CodeLanguages.Xml);
        editor.IndentGuides.LevelOf(1).Should().Be(3, "a step of XML is two columns");
        editor.Undo();
        editor.IndentGuides.LevelOf(1).Should().Be(1);
    }

    /// <summary>An argument on a line of its own often goes two steps in: the block is still the one that opens there.</summary>
    [Fact]
    public void ALineThatOpensTwoStepsDeeper_HasTheFirstOfThem()
    {
        var guides = new CodeIndentGuides(CodeDocument.FromText("f(\n        a,\n        b)\ng"), Braces);
        guides.Around(0, 0, 3).Should().Be(new CodeIndentGuide(1, 1, 2));
        guides.Around(1, 0, 3).Should().Be(new CodeIndentGuide(2, 1, 2));
        guides.Around(3, 0, 3).Should().BeNull("it follows the block and closes nothing");
        guides.Around(4, 0, 3).Should().BeNull("the document has no such line");
    }
}
