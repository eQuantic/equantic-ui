using eQuantic.UI.Code;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Server.Tests.CodeServer;

/// <summary>What is sent of an edit, and the text the server makes with it (#2937).</summary>
public class CodeLinesChangeTests
{
    /// <summary>Every text of up to five lines of these two: lines that repeat are where the shared start and the shared end meet.</summary>
    private static IEnumerable<string[]> Texts() =>
        from count in Enumerable.Range(1, 5)
        from bits in Enumerable.Range(0, 1 << count)
        select Enumerable.Range(0, count).Select(line => (bits >> line & 1) == 0 ? "" : "}").ToArray();

    [Fact]
    public void AChangeMadeOnTheTextBefore_IsTheTextAfter()
    {
        var texts = Texts().Select(lines => CodeDocument.FromLines(lines)).ToList();
        foreach (var before in texts)
        {
            foreach (var after in texts)
            {
                var change = CodeLinesChange.Between(before, after);

                var told = $"from {before.LineCount} lines to {after.LineCount}: {change}";
                change.On(before)!.Text.Should().Be(after.Text, told);
                change.Removed.Should().BePositive(told);
                change.Lines.Should().NotBeEmpty(told);
            }
        }
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, -1)]
    [InlineData(3, 1)]
    [InlineData(1, 2)]
    [InlineData(1, int.MaxValue)]
    public void AChangeOfAnotherText_IsNoChangeOfThisOne(int from, int removed) =>
        new CodeLinesChange(from, removed, ["one"]).On(CodeDocument.FromText("a\nb")).Should().BeNull();
}
