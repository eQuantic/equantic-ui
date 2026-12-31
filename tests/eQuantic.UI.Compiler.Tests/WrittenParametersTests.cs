using System;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// What generic code may be closed over once it writes a value of its type parameter as text (#3365). Inside it nothing tells an enum's
/// member from a text, nor a float from a double, and nothing told a list, a delegate or a tuple of floats its text where a function
/// answers it, a sequence holds it or a variable is lent by reference. The code that names the type is refused, and nothing else is.
/// </summary>
public class WrittenParametersTests
{
    private const string Show = "static string Show<T>(T value) => $\"<{value}>\"; ";
    private const string Of = "static string Of<T>(Func<T> f) => \"\" + f(); ";
    private const string Every = "static string Every<T>(IEnumerable<T> all) { var text = \"\"; foreach (var one in all) text += one; return text; } ";
    private const string Lent = "static string Lent<T>(ref T value) => \"\" + value; ";

    [Theory]
    [InlineData(Show, "Show(Status.Active)", "an enum's member")]
    [InlineData(Show, "Show((Status?)null)", "an enum's member")]
    [InlineData(Show, "Show(0.1f)", "a float")]
    [InlineData(Of, "Of(() => Status.Active)", "an enum's member")]
    [InlineData(Of, "Of(() => new List<int> { 1 })", "that it is a 'System.Collections.Generic.List<int>'")]
    [InlineData(Of, "Of(() => (1, 0.1f))", "what each of its items is")]
    [InlineData(Of, "Of(() => new { A = 1 })", "that it is a")]
    [InlineData(Every, "Every(new[] { (1, 0.1f) })", "what each of its items is")]
    [InlineData(Every, "Every(new[] { 0.1f })", "a float")]
    [InlineData(Every, "Every(new List<List<int>>())", "that it is a")]
    [InlineData("static string Show<T>((T, int) pair) => \"\" + pair; ", "Show((new List<int> { 1 }, 1))", "that it is a")]
    public void AValueNothingTellsTheTextOf_IsRefusedWhereItsTypeIsNamed(string generic, string call, string why) =>
        TestHelper.DiagnosticsForBlock($"{generic} var text = {call};")
            .Should().ContainSingle(told => told.Code == "EQ2004").Which.Message.Should().Contain(why).And.Contain("Func<T, string>");

    /// <summary>Each way C# has of writing one.</summary>
    [Theory]
    [InlineData("value.ToString()")]
    [InlineData("value?.ToString()")]
    [InlineData("\"\" + value")]
    [InlineData("$\"{value,4}\"")]
    [InlineData("string.Concat(\"a\", value)")]
    [InlineData("string.Format(\"{0}\", value)")]
    [InlineData("string.Join(\", \", new[] { value })")]
    [InlineData("string.Join(\", \", value, value)")]
    [InlineData("new System.Text.StringBuilder().Append(value).ToString()")]
    [InlineData("new System.Text.StringBuilder().AppendFormat(\"{0}\", value).ToString()")]
    [InlineData("Convert.ToString(value)")]
    [InlineData("(value, 1).ToString()")]
    [InlineData("\"\" + new { value }")]
    [InlineData("\"\" + new KeyValuePair<int, T>(1, value)")]
    [InlineData("new[] { 1 }.Select(_ => value.ToString()).First()")]
    [InlineData("Again(value); static string Again<U>(U other) => \"\" + other")]
    [InlineData("Again((value, 1)); static string Again<U>(U other) => \"\" + other")]
    [InlineData("Again(new KeyValuePair<int, T>(1, value)); static string Again<U>(U other) => \"\" + other")]
    public void EachWayOfWritingOne_IsSeen(string written) =>
        TestHelper.DiagnosticsForBlock($"static string Show<T>(T value) {{ return {written}; }} var text = Show(Status.Active);")
            .Should().ContainSingle(told => told.Code == "EQ2004");

    [Fact]
    public void WhatADelegateWrites_IsSeenWhereItsTextIsTaken() =>
        TestHelper.DiagnosticsForBlock($"static Func<string> Show<T>(T value) where T : notnull => value.ToString; var text = Show(Status.Active)();")
            .Should().ContainSingle(told => told.Code == "EQ2004");

    /// <summary>The function a call answers is called by another name than the call's, which is asked too.</summary>
    [Fact]
    public void AFunctionACallAnswers_IsAskedWhereItIsCalled() =>
        TestHelper.DiagnosticsForBlock("static Func<T, string> Of<T>() => value => $\"{value}\"; var text = Of<Status>()(Status.Active);")
            .Should().ContainSingle(told => told.Code == "EQ2004");

    [Fact]
    public void AVariableLentByReference_IsToldByNothing() =>
        TestHelper.DiagnosticsForBlock($"{Lent} var t = (1, 0.1f); var text = Lent(ref t);")
            .Should().ContainSingle(told => told.Code == "EQ2004").Which.Message.Should().Contain("what each of its items is");

    /// <summary>A list, a delegate and a tuple handed as a value are told their text there, whatever carries them on to where it is written.</summary>
    [Theory]
    [InlineData(Show, "Show(new List<int> { 1 })")]
    [InlineData(Show, "Show((1, 0.1f))")]
    [InlineData(Show, "Show((Action)(() => { }))")]
    [InlineData("static string Show<T>(T value) { var held = value; return \"\" + held; } ", "Show(new List<int> { 1 })")]
    [InlineData("static string Show<T>(T value, T other, bool first) => \"\" + (first ? value : other); ", "Show((1, 0.1f), (2, 0.2f), true)")]
    [InlineData("static string Show<T>(T value) { return Again(value); static string Again<U>(U other) => \"\" + other; } ", "Show(new List<int> { 1 })")]
    [InlineData("static T Same<T>(T value) => value; static string Show<T>(T value) => \"\" + Same(value); ", "Show(new List<int> { 1 })")]
    [InlineData("static string Show<T>(T value) { var pair = (value, 1); return \"\" + pair; } ", "Show(new List<int> { 1 })")]
    // What is written says its own text, however it came.
    [InlineData(Of, "Of(() => 1)")]
    [InlineData(Of, "Of(() => \"a\")")]
    [InlineData(Of, "Of(() => new DateOnly(2026, 1, 2))")]
    [InlineData(Of, "Of(() => new TestClass())")]
    [InlineData(Every, "Every(new[] { (1, \"a\") })")]
    [InlineData(Every, "Every(new[] { 0.1 })")]
    [InlineData(Every, "Every(new object[] { Status.Active })")]
    // And what is not written is asked nothing.
    [InlineData("static T Same<T>(T value) => value; ", "Same(Status.Active).ToString()")]
    [InlineData("static int Count<T>(IEnumerable<T> all) => all.Count(); ", "Count(new[] { 0.1f })")]
    [InlineData("static string Named<T>(T value, Func<T, string> text) => \"\" + text(value); ", "Named(Status.Active, one => one.ToString())")]
    [InlineData("static bool Same<T>(T a, T b) => EqualityComparer<T>.Default.Equals(a, b); ", "Same(0.1f, 0.2f)")]
    public void AnyOther_Builds(string generic, string call) =>
        TestHelper.DiagnosticsForBlock($"{generic} var text = {call};").Should().BeEmpty();

    /// <summary>A <c>dynamic</c> says no more of what it holds than a type parameter does.</summary>
    [Theory]
    [InlineData("dynamic d = Status.Active; var text = d + \"a\";", "an enum's member")]
    [InlineData("dynamic d = 0.1f; var text = d + \"a\";", "a float")]
    [InlineData("dynamic d = 1; d = 0.1f; var text = $\"{d}\";", "a float")]
    [InlineData("dynamic d = \"a\" == \"b\" ? 1 : (object)0.1f; var text = $\"{d}\";", null)]
    [InlineData("dynamic d = 1; var text = d + \"a\";", null)]
    [InlineData("dynamic d = (1, 0.1f); var text = d + \"a\";", null)]
    [InlineData("dynamic d = 0.1f; var same = d;", null)]
    public void ADynamicThatHoldsOne_IsRefusedWhereItIsWritten(string body, string? why)
    {
        var told = TestHelper.DiagnosticsForBlock(body);
        if (why is null) told.Should().BeEmpty();
        else told.Should().ContainSingle(each => each.Code == "EQ2004").Which.Message.Should().Contain(why);
    }
}
