using FluentAssertions;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Code.CSharp.Tests;

/// <summary>An edit of the editor, as the one change Roslyn is given.</summary>
public class DocumentChangeTests
{
    [Theory]
    [InlineData("", "")]
    [InlineData("", "a")]
    [InlineData("a", "")]
    [InlineData("a\nb\nc", "a\nB\nc")]
    [InlineData("a\nb\nc", "a\nc")]
    [InlineData("a\nc", "a\nb\nc")]
    [InlineData("a\na\na", "a\na")]
    [InlineData("a\na", "a\na\na\na")]
    [InlineData("a\nb", "a\nb\n")]
    [InlineData("a\nb\n", "a\nb")]
    [InlineData("a\nb\nc", "c")]
    [InlineData("a\nb\nc", "a")]
    [InlineData("\n\n\n", "\n")]
    [InlineData("x", "a\nx\nb")]
    public void TheTextIsTheDocuments_WhateverChanged(string before, string after) => Check(before, after).Should().Be(after);

    [Fact]
    public void AnyEditOfAny_Agrees()
    {
        var random = new Random(2933);
        string Some() => string.Join("\n", Enumerable.Range(0, random.Next(1, 7)).Select(_ => new string((char)('a' + random.Next(2)), random.Next(3))));
        for (var i = 0; i < 4000; i++)
        {
            var (before, after) = (Some(), Some());
            Check(before, after).Should().Be(after, "{0} became it", before.ReplaceLineEndings("/"));
        }
    }

    [Fact]
    public void OnlyTheLinesThatDiffer_AreGiven()
    {
        var before = CodeDocument.FromText("one\ntwo\nthree\nfour");
        var after = CodeDocument.FromText("one\ntwo\n3\nthree\nfour");
        var text = SourceText.From(before.Text);

        var change = DocumentChange.Apply(text, before, after).GetTextChanges(text).Should().ContainSingle().Which;

        change.Span.Length.Should().BeLessThan("three\nfour".Length);
        DocumentChange.Apply(text, before, before).Should().BeSameAs(text);
    }

    private static string Check(string before, string after)
    {
        var document = CodeDocument.FromText(before);
        return DocumentChange.Apply(SourceText.From(document.Text), document, CodeDocument.FromText(after)).ToString();
    }
}
