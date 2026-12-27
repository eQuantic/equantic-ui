using System.Linq;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.Strategies;

/// <summary>
/// What the build writes for an enum member and a float held as an interface or as <c>Enum</c> (#2499). What each
/// answers is proved on both sides in the conformance suite.
/// </summary>
public class BoxedThroughAnInterfaceTests
{
    [Theory]
    [InlineData("IFormattable f = DayOfWeek.Monday; var r = f;", "$eq.box('monday', 'System.DayOfWeek'")]
    [InlineData("Enum e = DayOfWeek.Monday; var r = e;", "$eq.box('monday', 'System.DayOfWeek'")]
    [InlineData("IComparable c = 0.5f; var r = c;", "$eq.box(0.5, 'System.Single')")]
    [InlineData("Enum e = DayOfWeek.Monday; var r = e.HasFlag(DayOfWeek.Friday);", "$eq.enums.hasFlag(e, $eq.box('friday', 'System.DayOfWeek'")]
    [InlineData("Enum e = DayOfWeek.Monday; var r = e.CompareTo(DayOfWeek.Friday);", "$eq.enums.compareTo(e, $eq.box('friday', 'System.DayOfWeek'")]
    public void AMemberAndAFloat_AreBoxedOnTheirWayIn(string code, string expected) =>
        TestHelper.ConvertCodeBlock(code).Should().Contain(expected);

    /// <summary>A number, a text and a member called by its own type cross as they did.</summary>
    [Theory]
    [InlineData("IComparable c = 5; IFormattable f = 1.5; IComparable t = \"text\"; var r = c;")]
    [InlineData("var day = DayOfWeek.Monday; var r = day.CompareTo(DayOfWeek.Friday); var s = day.HasFlag(DayOfWeek.Friday);")]
    public void WhatNeedsNoBox_TakesNone(string code) =>
        TestHelper.ConvertCodeBlock(code).Should().NotContain("$eq.box").And.NotContain("$eq.enums");

    /// <summary>A char and a string of one character are one text in the browser, and .NET orders <c>'a'</c> after
    /// <c>'B'</c> and <c>"a"</c> before <c>"B"</c>.</summary>
    [Fact]
    public void AnInterfacesCompareTo_IsRefused() =>
        TestHelper.DiagnosticsFor("var r = ((IComparable)a).CompareTo(b)")
            .Should().Contain(d => d.Code == "EQ2004" && d.Message.Contains("CompareTo"));
}
