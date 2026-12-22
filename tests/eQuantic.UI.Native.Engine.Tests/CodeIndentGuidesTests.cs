using eQuantic.UI.Code;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The indentation guides of a run of lines (#1125): how many stand on each line, on an empty one too, and which block a
/// line is in. What a target draws of them is CodeStructureViewTests'.
/// </summary>
public class CodeIndentGuidesTests
{
    private static readonly CodeLanguageRules Braces = CodeLanguages.CSharp.Rules;

    /// <summary>The guides of every line of <paramref name="text"/>, one digit each.</summary>
    private static string Levels(string text, CodeLanguageRules rules, int first = 0, int last = int.MaxValue)
    {
        var document = CodeDocument.FromText(text);
        var guides = new CodeIndentGuides(document, rules, first, last);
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

    /// <summary>The lines asked about have what they have in the whole document, wherever the run starts and ends.</summary>
    [Fact]
    public void AnyRunOfLines_HasTheGuidesOfTheWholeDocument()
    {
        const string text = "{\n    a\n\n\n        b\n\n        c\n\n    d\n\n}\n\n    e\n\n";
        var whole = Levels(text, Braces);
        for (var first = 0; first < whole.Length; first++)
            for (var last = first; last < whole.Length; last++)
                Levels(text, Braces, first, last).Should().Be(whole[first..(last + 1)], $"lines {first} to {last}");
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
        var around = new CodeIndentGuides(document, Braces, 0, document.LineCount - 1).Around(line);
        (around is { } at ? $"{at.Level}:{at.FirstLine}-{at.LastLine}" : "").Should().Be(guide);
    }

    /// <summary>An argument on a line of its own often goes two steps in: the block is still the one that opens there.</summary>
    [Fact]
    public void ALineThatOpensTwoStepsDeeper_HasTheFirstOfThem()
    {
        var guides = new CodeIndentGuides(CodeDocument.FromText("f(\n        a,\n        b)\ng"), Braces, 0, 3);
        guides.Around(0).Should().Be(new CodeIndentGuide(1, 1, 2));
        guides.Around(1).Should().Be(new CodeIndentGuide(2, 1, 2));
        guides.Around(3).Should().BeNull("it follows the block and closes nothing");
    }
}
