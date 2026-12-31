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
    // Each value a call lists is told its text, and an array handed whole is told none of theirs.
    [InlineData("static string Listed<T>(params T[] all) => string.Join(\";\", all); ", "Listed(new[] { new List<int> { 1 } })", "that it is a")]
    [InlineData("static string Each<T>(IEnumerable<T> all) => string.Join(\";\", all.Select(one => \"\" + one)); ", "Each(new[] { (1, 0.1f) })", "what each of its items is")]
    [InlineData("static string Listed<T>(params T[] all) => \"\" + all[0]; static string Twice<T>(Func<T> f) => Listed(f()); ", "Twice(() => new List<int> { 1 })", "that it is a")]
    // A function of the app's that hands its value back hands back one nothing told.
    [InlineData("static T Required<T>(T? value) => value ?? throw new InvalidOperationException(); static string Of<T>(Func<T> f) => $\"{Required(f())}\"; ", "Of(() => new List<int> { 1 })", "that it is a")]
    [InlineData("static T Required<T>(T? value) => value ?? throw new InvalidOperationException(); static string Every<T>(IEnumerable<T> all) { var text = \"\"; foreach (var one in all) text += Required(one); return text; } ", "Every(new[] { (1, 0.1f) })", "what each of its items is")]
    [InlineData("static T Again<T>(T value, int times) => times == 0 ? value : Again(value, times - 1); static string Of<T>(Func<T> f) => $\"{Again(f(), 2)}\"; ", "Of(() => new List<int> { 1 })", "that it is a")]
    // Nor does a pattern tell what it matches.
    [InlineData("static string Of<T>(Func<T> f) => f() is { } some ? $\"{some}\" : \"none\"; ", "Of(() => new List<int> { 1 })", "that it is a")]
    // A method handed on by its name is called by whoever holds it, with a value nobody told.
    [InlineData(Show, "string.Join(\",\", new List<List<int>>().Select(Show))", "that it is a")]
    [InlineData(Show, "((Func<List<int>, string>)Show)(new List<int> { 1 })", "that it is a")]
    // In an object the same value is written, which nothing told.
    [InlineData("static string Held<T>(T value) => $\"{(object?)value}\"; ", "Held(Status.Active)", "an enum's member")]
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

    /// <summary>A format of digits is one a float answers here too. Any other writes as many digits as the type has, and a tuple and a member
    /// take none.</summary>
    [Theory]
    [InlineData("$\"{value:R}\"", "0.1f")]
    [InlineData("$\"{value:0.##########}\"", "0.1f")]
    [InlineData("value.ToString(value.GetHashCode() > 3 ? null : \"N2\", null)", "0.1f")]
    [InlineData("$\"{(value, 1):N2}\"", "0.1f")]
    [InlineData("$\"{value:N2}\"", "Status.Active")]
    [InlineData("string.Format(\"{0:N2} {0}\", value)", "0.1f")]
    [InlineData("string.Format(\"{1:N2} {{0:N2}}\", 1, value) + string.Format(\"{0:R}\", value)", "0.1f")]
    public void AFormatThatWritesByTheType_IsRefused(string written, string argument) =>
        TestHelper.DiagnosticsForBlock($"static string Show<T>(T value) where T : IFormattable => {written}; var text = Show({argument});")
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
    // Out of an object, where it went in with its text.
    [InlineData("static T Get<T>(object held) => (T)held; static string Read<T>(object held) => \"\" + Get<T>(held); ", "Read<(int, float)>((1, 0.1f))")]
    [InlineData("static string Lent<T>(T value, out T same) { same = value; return \"\" + same; } ", "Lent(new List<int> { 1 }, out _)")]
    [InlineData("static bool Try<T>(T value, out T same) { same = value; return true; } static string Show<T>(T value) => Try(value, out var same) ? $\"{same}\" : \"\"; ", "Show(new List<int> { 1 })")]
    [InlineData("static string Listed<T>(params T[] all) => string.Join(\";\", all); ", "Listed(new List<int> { 1 }, new List<int> { 2 })")]
    [InlineData("static string Listed<T>(params List<T> all) => string.Join(\";\", all.Select(one => \"\" + one)); ", "Listed((1, 0.1f), (2, 0.2f))")]
    [InlineData("static string Listed<T>(params T[] all) { var text = \"\"; foreach (var one in all) text += one; return text + all[0]; } static string Twice<T>(T one) => Listed(one, one); ", "Twice((1, 0.1f))")]
    // What answers no value at all, and what is read off one that may be none.
    [InlineData("static string Show<T>(T? value) { var held = value ?? throw new ArgumentNullException(nameof(value)); return $\"{held}\"; } ", "Show(new List<int> { 1 })")]
    [InlineData("static string Show<T>(T value, bool all) => $\"{(all ? value : throw new InvalidOperationException())}\"; ", "Show(new List<int> { 1 }, true)")]
    // A cast to a text writes that text, or nothing.
    [InlineData("static string Show<T>(T value) => $\"{value as string}\"; ", "Show(Status.Active)")]
    [InlineData("static string Show<T>(T value) where T : IFormattable => $\"{value:N2}{value:F0}\" + value.ToString(\"P1\", null); ", "Show(0.1f)")]
    [InlineData("static string Show<T>(T value) where T : IFormattable => string.Format(\"{0:N2} {0,8:F1} {{0}}\", value) + new System.Text.StringBuilder().AppendFormat(\"{1:N2}{0}\", 1, value); ", "Show(0.1f)")]
    // What a pattern names is what it matched.
    [InlineData("static string Show<T>(T value) => value is { } some ? $\"<{some}>\" : \"none\"; ", "Show(new List<int> { 1 }) + Show((1, 0.1f))")]
    [InlineData("static string Show<T>(T value) => value is not { } some ? \"none\" : $\"<{some}>\"; ", "Show(new List<int> { 1 })")]
    [InlineData("static string Show<T>(T value) => value switch { null => \"none\", { } some => $\"<{some}>\" }; ", "Show(new List<int> { 1 })")]
    [InlineData("static string Show<T>(T value) { switch (value) { case { } some: return $\"<{some}>\"; default: return \"none\"; } } ", "Show(new List<int> { 1 })")]
    // One that says its text writes it whoever calls the method.
    [InlineData(Show, "string.Join(\",\", new[] { 1, 2 }.Select(Show)) + ((Func<string, string>)Show)(\"a\")")]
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

    /// <summary>What a code writes only where it was handed no function to write by, in each way C# has of asking.</summary>
    [Theory]
    [InlineData("label is null ? $\"{value}\" : label(value)")]
    [InlineData("label == null ? $\"{value}\" : label(value)")]
    [InlineData("label is not null ? label(value) : $\"{value}\"")]
    [InlineData("!(label is null) ? label(value) : $\"{value}\"")]
    [InlineData("label is { } own ? own(value) : $\"{value}\"")]
    [InlineData("label?.Invoke(value) ?? $\"{value}\"")]
    [InlineData("(label ?? (one => $\"{one}\"))(value)")]
    [InlineData("Again(value, label)")]
    [InlineData("Inside()")]
    public void AFunctionHandedBesideTheValue_WritesIt(string written)
    {
        var show = $$"""
            static string Again<U>(U other, Func<U, string>? by) { if (by is not null) return by(other); return "" + other; }
            static string Show<T>(T value, Func<T, string>? label = null)
            {
                return {{written}};
                string Inside() => label is null ? $"{value}" : label(value);
            }
            """;
        TestHelper.DiagnosticsForBlock($"{show} var text = Show(Status.Active, one => one.ToString());").Should().BeEmpty();
        foreach (var none in new[] { "", ", null", ", label: default" })
            TestHelper.DiagnosticsForBlock($"{show} var text = Show(Status.Active{none});").Should().ContainSingle(told => told.Code == "EQ2004", none);
    }

    /// <summary>One that may answer none leaves the value to be written all the same.</summary>
    [Fact]
    public void AFunctionThatMayAnswerNone_LeavesTheValueToBeWritten() =>
        TestHelper.DiagnosticsForBlock("static string Show<T>(T value, Func<T, string?>? label = null) => label?.Invoke(value) ?? $\"{value}\"; var text = Show(Status.Active, one => null);")
            .Should().ContainSingle(told => told.Code == "EQ2004");

    /// <summary>A <c>dynamic</c> says no more of what it holds than a type parameter does.</summary>
    [Theory]
    [InlineData("dynamic d = Status.Active; var text = d + \"a\";", "an enum's member")]
    [InlineData("dynamic d = Status.Active; d += \"a\";", "an enum's member")]
    [InlineData("dynamic d = 0.1f; var text = d + \"a\";", "a float")]
    [InlineData("dynamic d = 1; d = 0.1f; var text = $\"{d}\";", "a float")]
    [InlineData("dynamic d = 0.1f; var text = d.ToString();", "a float")]
    [InlineData("dynamic d = Status.Active; Console.WriteLine(d);", "an enum's member")]
    [InlineData("dynamic d = 0.1f; var text = string.Format(\"{0}\", d);", "a float")]
    [InlineData("dynamic d = 1; var text = d.ToString(); Console.WriteLine(d);", null)]
    [InlineData("dynamic d = 0.1f; var text = Math.Max(d, 1);", null)]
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
