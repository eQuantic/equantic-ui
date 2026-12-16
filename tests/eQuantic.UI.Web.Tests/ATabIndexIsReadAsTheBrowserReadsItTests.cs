using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Whether a lowered child takes the focus of its own decides whether a <c>Focus</c> host around it is a stop
/// (#1897), and a <c>tabindex</c> decides it first. The browser reads that attribute by the HTML standard's rules
/// for parsing integers, and the client's lowering by <c>parseInt</c>, which agree: whitespace skipped, a sign, the
/// digits, and what follows them ignored. The server's lowering read it with <c>int.TryParse</c>, which refuses
/// <c>"-1x"</c>: the server took that child as a stop of its own and wrote no stop on the host, where the client and
/// the browser read -1, a child out of Tab, and wrote one.
/// </summary>
public class ATabIndexIsReadAsTheBrowserReadsItTests
{
    [Theory]
    [InlineData("0", 0L)]
    [InlineData("-1", -1L)]
    [InlineData("-1x", -1L)]
    [InlineData("1.5", 1L)]
    [InlineData("  7", 7L)]
    [InlineData("\t\n-2", -2L)]
    [InlineData("+3", 3L)]
    [InlineData("007", 7L)]
    public void ADigitAfterTheSign_IsTheValue_WhateverFollowsIt(string attribute, long expected) =>
        WebLoweringVisitor.HtmlInteger(attribute).Should().Be(expected,
            "the browser and parseInt read \"{0}\" as {1}", attribute, expected);

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-")]
    [InlineData("x1")]
    [InlineData("- 1")]
    public void NoDigitAfterTheSign_IsNoValue(string attribute) =>
        WebLoweringVisitor.HtmlInteger(attribute).Should().BeNull(
            "the browser falls back to the element's own focusability, as parseInt answers NaN");

    [Fact]
    public void AValuePastTheIntegerRange_KeepsItsSign() =>
        WebLoweringVisitor.HtmlInteger("-99999999999999999999").Should().BeNegative(
            "a value too long for an integer is still read as out of Tab, never wrapped into it");
}
