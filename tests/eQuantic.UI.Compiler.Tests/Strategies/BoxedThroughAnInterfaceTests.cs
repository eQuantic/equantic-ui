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
    [InlineData("IComparable c = 'x'; var r = c;", "$eq.box('x', 'System.Char')")]
    [InlineData("Enum e = DayOfWeek.Monday; var r = e.HasFlag(DayOfWeek.Friday);", "$eq.enums.hasFlag(e, $eq.box('friday', 'System.DayOfWeek'")]
    [InlineData("Enum e = DayOfWeek.Monday; var r = e.CompareTo(DayOfWeek.Friday);", "$eq.enums.compareTo(e, $eq.box('friday', 'System.DayOfWeek'")]
    public void AMemberAFloatAndAChar_AreBoxedOnTheirWayIn(string code, string expected) =>
        TestHelper.ConvertCodeBlock(code).Should().Contain(expected);

    /// <summary>The console shows a value as it is, and the text of one held as an <c>object</c>, which may be in a box (#3169).</summary>
    [Theory]
    [InlineData("object o = 'a'; Console.WriteLine(o);", "console.log(o)", false)]
    [InlineData("IFormattable f = 0.5f; Console.WriteLine(f);", "console.log(f)", false)]
    [InlineData("var all = new List<int> { 1 }; Console.WriteLine(all);", "console.log($eq.reference(all, 'System.Collections.Generic.List`1[System.Int32]'))", true)]
    [InlineData("var c = 'a'; Console.WriteLine(c);", "console.log(c)", true)]
    [InlineData("var d = DayOfWeek.Monday; Console.WriteLine(d);", "$eq.box(", false)]
    [InlineData("var d = DayOfWeek.Monday; Console.WriteLine(d);", "console.log(d)", false)]
    [InlineData("float? f = 0.5f; Console.WriteLine(f);", "console.log(f)", true)]
    [InlineData("var p = new KeyValuePair<string, char>(\"k\", 'x'); Console.WriteLine(p);", "console.log(p)", true)]
    [InlineData("Console.WriteLine(DayOfWeek.Monday);", "$eq.box(", false)]
    public void TheConsole_IsHandedATextAndNoBox(string code, string asItIs, bool written)
    {
        var js = TestHelper.ConvertCodeBlock(code);
        js.Should().Contain("console.log(");
        js.Contains(asItIs).Should().Be(written, js);
    }

    /// <summary>A <c>dynamic</c> boxes nothing in the browser, so a loop over one hands each element as it is held (#3169).</summary>
    [Fact]
    public void ALoopOverADynamic_BoxesNoElement() =>
        TestHelper.ConvertCodeBlock("dynamic d = \"ab\"; foreach (var c in d) { var r = c; }")
            .Should().Contain("$eq.linq.enumerable(d)");

    /// <summary>A number, a text and a member called by its own type cross as they did.</summary>
    [Theory]
    [InlineData("IComparable c = 5; IFormattable f = 1.5; IComparable t = \"text\"; var r = c;")]
    [InlineData("var day = DayOfWeek.Monday; var r = day.CompareTo(DayOfWeek.Friday); var s = day.HasFlag(DayOfWeek.Friday);")]
    public void WhatNeedsNoBox_TakesNone(string code) =>
        TestHelper.ConvertCodeBlock(code).Should().NotContain("$eq.box").And.NotContain("$eq.enums");

    /// <summary>An int and a double are one number in the browser, and .NET orders two ints and refuses an int beside a
    /// double.</summary>
    [Fact]
    public void AnInterfacesCompareTo_IsRefused() =>
        TestHelper.DiagnosticsFor("var r = ((IComparable)a).CompareTo(b)")
            .Should().Contain(d => d.Code == "EQ2004" && d.Message.Contains("CompareTo"));
}
