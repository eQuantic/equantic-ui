using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>Excel's wildcards over a text (#989): what a pattern matches whole, and where one stands.</summary>
public class FormulaPatternTests
{
    [Theory]
    [InlineData("a", "a", true)]
    [InlineData("a", "A", true)]
    [InlineData("a", "ab", false)]
    [InlineData("", "", true)]
    [InlineData("", "a", false)]
    [InlineData("*", "", true)]
    [InlineData("*", "abc", true)]
    [InlineData("?*", "", false)]
    [InlineData("?*", "a", true)]
    [InlineData("??", "ab", true)]
    [InlineData("??", "a", false)]
    [InlineData("??", "abc", false)]
    [InlineData("a*", "a", true)]
    [InlineData("a*", "abc", true)]
    [InlineData("a*", "bca", false)]
    [InlineData("*c", "abc", true)]
    [InlineData("*c", "cab", false)]
    [InlineData("*b*", "B", true)]
    [InlineData("a*c", "ac", true)]
    [InlineData("a*c", "abbbc", true)]
    [InlineData("a*c", "a*c", true)]
    [InlineData("a*c", "abd", false)]
    [InlineData("a?c", "aXc", true)]
    [InlineData("a?c", "ac", false)]
    [InlineData("a?c", "abbc", false)]
    // The ends and the middle of a pattern never share a character of the text.
    [InlineData("a*a", "a", false)]
    [InlineData("ab*ab", "ab", false)]
    [InlineData("ab*ab", "abab", true)]
    [InlineData("a*b*c", "aXbXc", true)]
    [InlineData("a*b*c", "acb", false)]
    [InlineData("*ab*ab*", "xabyab", true)]
    [InlineData("*ab*ab*", "xaby", false)]
    [InlineData("a**b", "ab", true)]
    // A ~ makes the character after it that character, whichever it is, and at the end it is nothing.
    [InlineData("a~*", "a*", true)]
    [InlineData("a~*", "ab", false)]
    [InlineData("a~?", "a?", true)]
    [InlineData("a~?", "ab", false)]
    [InlineData("a~~", "a~", true)]
    [InlineData("a~~", "a", false)]
    [InlineData("a~b", "ab", true)]
    [InlineData("a~b", "a~b", false)]
    [InlineData("a~", "a", true)]
    [InlineData("a~", "a~", false)]
    public void Matches_ReadsTheWholeText(string pattern, string text, bool expected) =>
        new FormulaPattern(pattern).Matches(text).Should().Be(expected);

    [Theory]
    [InlineData("b", "abcb", 0, 1)]
    [InlineData("b", "abcb", 2, 3)]
    [InlineData("B", "abc", 0, 1)]
    [InlineData("z", "abc", 0, -1)]
    [InlineData("a?c", "xxabcabc", 0, 2)]
    [InlineData("a?c", "xxabcabc", 3, 5)]
    [InlineData("a*z", "xaqzz", 0, 1)]
    [InlineData("a*z", "azaa", 1, -1)]
    [InlineData("*b", "ab", 0, 0)]
    [InlineData("a*", "xa", 0, 1)]
    [InlineData("", "abc", 1, 1)]
    [InlineData("c", "abc", 3, -1)]
    [InlineData("c", "abc", 4, -1)]
    [InlineData("~*", "a*b", 0, 1)]
    public void IndexIn_FindsTheFirstPlaceFromWhereItIsAsked(string pattern, string text, int start, int expected) =>
        new FormulaPattern(pattern).IndexIn(text, start).Should().Be(expected);

    [Theory]
    [InlineData("abc", false)]
    [InlineData("~a", false)]
    [InlineData("a*", true)]
    [InlineData("a?", true)]
    [InlineData("a~*", true)]
    public void IsWritten_SaysWhetherAStarOrAQuestionMarkIsInTheText(string text, bool expected) =>
        FormulaPattern.IsWritten(text).Should().Be(expected);

    [Fact]
    public void APatternOfManyStarsOverALongText_AnswersWithoutTryingEveryWay()
    {
        var text = new string('a', 30_000);

        new FormulaPattern("*a*a*a*a*a*a*a*a*b").Matches(text).Should().BeFalse();
        new FormulaPattern("a*a*a*a*a*a*a*a*b").IndexIn(text, 0).Should().Be(-1);
    }
}
