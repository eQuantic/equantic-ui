using eQuantic.UI.Native.Components;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The edit a reader is told a field's text went through (#2180): where it starts, how much went and how much came,
/// found from the text before and after, never splitting a surrogate pair.
/// </summary>
public class FieldEditsTests
{
    [Theory]
    [InlineData("Ada", "Adam", 3, 0, 1)]         // typed at the end
    [InlineData("Ada", "Aa", 1, 1, 0)]           // the d deleted
    [InlineData("Ada", "Ida", 0, 1, 1)]          // the first letter replaced
    [InlineData("", "abc", 0, 0, 3)]             // pasted into an empty field
    [InlineData("abc", "", 0, 3, 0)]             // cleared
    [InlineData("aa", "aaa", 2, 0, 1)]           // a repeated letter: the shared start is taken whole first
    [InlineData("hello world", "hello, world", 5, 0, 1)]
    public void TheEdit_IsWhatLiesBetweenWhatBothShare(string before, string after, int from, int removed, int added) =>
        FieldEdits.Between(before, after).Should().Be((from, removed, added));

    [Fact]
    public void TheSameText_IsNoEdit() => FieldEdits.Between("Ada", "Ada").Should().BeNull();

    [Fact]
    public void AnEmojiWhoseSecondHalfChanged_IsReplacedWhole()
    {
        // 😀 and 😁 share their first code unit (D83D) and differ in the second.
        FieldEdits.Between("a\U0001F600b", "a\U0001F601b").Should().Be((1, 2, 2),
            "a reader is told the whole emoji, never half of it");
    }

    [Fact]
    public void AnEmojiWhoseFirstHalfChanged_IsReplacedWhole()
    {
        // 😀 (D83D DE00) and 🨀 (D83E DE00) share their second code unit and differ in the first.
        FieldEdits.Between("a\U0001F600b", "a\U0001FA00b").Should().Be((1, 2, 2));
    }
}
