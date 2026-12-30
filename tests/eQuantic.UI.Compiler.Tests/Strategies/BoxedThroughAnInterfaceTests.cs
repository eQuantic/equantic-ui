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

    /// <summary>The console prints the text of a value, so nothing is put in a box on its way there (#3169, #3280).</summary>
    [Theory]
    [InlineData("object o = 'a'; Console.WriteLine(o);", "console.log($eq.text.format(o, null))")]
    [InlineData("var c = 'a'; Console.WriteLine(c);", "console.log(String(c))")]
    [InlineData("var s = \"a\"; Console.WriteLine(s);", "console.log(s ?? '')")]
    [InlineData("var b = true; Console.WriteLine(b);", "console.log($eq.text.format(b, null))")]
    [InlineData("var u = 5u; Console.WriteLine(u);", "console.log(String(u))")]
    [InlineData("Console.WriteLine();", "console.log('')")]
    [InlineData("var c = 'a'; Console.WriteLine(\"{0}\", c);", "console.log($eq.text.stringFormat('{0}', c))")]
    [InlineData("var d = DayOfWeek.Monday; Console.WriteLine(d);", "console.log($eq.enums.text(d, { names: ['Sunday', 'Monday'")]
    [InlineData("Console.WriteLine(DayOfWeek.Monday);", "console.log('Monday')")]
    [InlineData("var p = new KeyValuePair<string, char>(\"k\", 'x'); Console.WriteLine(p);", "console.log($eq.text.pair(p")]
    public void TheConsole_IsHandedATextAndNoBox(string code, string expected)
    {
        var js = TestHelper.ConvertCodeBlock(code);
        js.Should().Contain(expected);
        js[js.IndexOf("console.log(", StringComparison.Ordinal)..].Should().NotContain("$eq.box(");
    }

    /// <summary>An exception goes as it is, or as the text its class writes, which the runtime tells (<c>exceptions.shown</c>): the browser's
    /// tools show its stack, as .NET prints it, and no text of it holds one.</summary>
    [Fact]
    public void TheConsole_IsHandedAnExceptionAsItIs()
    {
        var js = TestHelper.ConvertCodeBlock("try { } catch (InvalidOperationException e) { Console.WriteLine(e); Console.WriteLine($\"{e}\"); }");
        js.Should().Contain("console.log($eq.exceptions.shown(e))").And.Contain("console.log(`${$eq.text.format(e, null)}`)");
    }

    /// <summary>A format reads its values by the types they had, so an enum's member is boxed for it, as it is for <c>string.Format</c>.</summary>
    [Fact]
    public void AFormatOfTheConsoles_IsHandedAMemberInItsBox() =>
        TestHelper.ConvertCodeBlock("var d = DayOfWeek.Monday; Console.WriteLine(\"{0}\", d);")
            .Should().Contain("console.log($eq.text.stringFormat('{0}', $eq.box(d, 'System.DayOfWeek'");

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
