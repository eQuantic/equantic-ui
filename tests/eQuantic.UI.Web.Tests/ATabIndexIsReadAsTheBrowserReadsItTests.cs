using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Whether a lowered child takes the focus of its own decides whether a <c>Focus</c> host around it is a stop
/// (#1897), and a <c>tabindex</c> decides it first. The browser reads that attribute by the HTML standard's rules
/// for parsing integers, and so does the client's lowering: ASCII whitespace skipped, a sign, the digits, and what
/// follows them ignored. The server's lowering read it with <c>int.TryParse</c>, which refuses
/// <c>"-1x"</c>: the server took that child as a stop of its own and wrote no stop on the host, where the client and
/// the browser read -1, a child out of Tab, and wrote one.
/// </summary>
public class ATabIndexIsReadAsTheBrowserReadsItTests
{
    [Theory]
    [InlineData("0", 0)]
    [InlineData("-1", -1)]
    [InlineData("-1x", -1)]
    [InlineData("1.5", 1)]
    [InlineData("  7", 7)]
    [InlineData("\t\n-2", -2)]
    [InlineData("+3", 3)]
    [InlineData("007", 7)]
    public void ADigitAfterTheSign_IsTheValue_WhateverFollowsIt(string attribute, int expected) =>
        Focusables.HtmlInteger(attribute).Should().Be(expected,
            "the browser reads \"{0}\" as {1}", attribute, expected);

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-")]
    [InlineData("x1")]
    [InlineData("- 1")]
    public void NoDigitAfterTheSign_IsNoValue(string attribute) =>
        Focusables.HtmlInteger(attribute).Should().BeNull(
            "the browser falls back to the element's own focusability");

    [Theory]
    [InlineData("2147483647", 2147483647)]
    [InlineData("-2147483648", -2147483648)]
    [InlineData("2147483648", null)]
    [InlineData("-2147483649", null)]
    [InlineData("-99999999999999999999", null)]
    public void AValuePastTheIntegerRange_IsNoValue(string attribute, int? expected) =>
        Focusables.HtmlInteger(attribute).Should().Be(expected,
            "a browser reads no value past an integer's range, so the element is what it is without a tabindex (#2124)");
}
