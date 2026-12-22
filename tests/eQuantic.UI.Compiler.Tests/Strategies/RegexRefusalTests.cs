using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// What no page can have of <c>System.Text.RegularExpressions</c> is refused where it is written, with its own reason
/// (#1131). A member the strategy did not name was written as a property of the twin that is not there, and the page
/// read <c>undefined</c> with nothing said at build time.
/// </summary>
public class RegexRefusalTests
{
    private const string Regex = "System.Text.RegularExpressions.Regex";

    [Theory]
    [InlineData(Regex + ".Match(\"ab\", \"a\").ValueSpan.Length", "a span")]
    [InlineData(Regex + ".Match(\"ab\", \"(a)\").Groups[1].ValueSpan.Length", "a span")]
    [InlineData(Regex + ".IsMatch(\"ab\".AsSpan(), \"a\")", "a span")]
    [InlineData(Regex + ".Match(\"ab\", \"a\").Captures.Count", "the captures of a repeated group")]
    [InlineData(Regex + ".InfiniteMatchTimeout", "the match timeout")]
    [InlineData("new " + Regex + "(\"a\").MatchTimeout", "the match timeout")]
    public void AMemberThatDoesNotCross_IsRefusedWithItsReason(string code, string why) =>
        TestHelper.DiagnosticsFor(code).Should().Contain(d => d.Code == "EQ1004" && d.Message.Contains(why));

    [Theory]
    [InlineData(Regex + ".Match(\"ab\", \"a\").Value.Length")]
    [InlineData(Regex + ".Match(\"ab\", \"(a)\").Groups[1].Index")]
    public void AMemberTheTwinCarries_IsNot(string code) =>
        TestHelper.DiagnosticsFor(code).Should().NotContain(d => d.Code == "EQ1004");
}
