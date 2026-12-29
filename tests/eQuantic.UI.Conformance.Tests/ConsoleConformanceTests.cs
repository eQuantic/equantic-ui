using System.Reflection;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What <c>Console.Write</c> and <c>Console.WriteLine</c> print, .NET's console beside the browser's (#3280). The browser was handed the
/// arguments one by one, so <c>"{0} of {1}"</c> was printed with its holes, a <c>true</c> in lower case and a date as an object.
/// </summary>
public class ConsoleConformanceTests
{
    // As an app has it: with nullable off no text says it is never null, and each is written with a `?? ''` it needs or not.
    private const string Source = """
        #nullable enable
        using System;
        using System.Collections.Generic;
        using static System.Console;
        public enum Level { Low, High }
        public sealed class Named(string given) { public string Name => given; public override string ToString() => $"<{Name}>"; }
        public sealed record Point(int X, float Y);
        public sealed class Told(string? given) { public string? Text => given; public static implicit operator string?(Told told) => told.Text; }
        public class Flagged(bool given) { public bool On => given; public static implicit operator bool(Flagged one) => one.On; }
        public sealed class FlaggedTwice(bool given) : Flagged(given) { }
        public readonly struct Email(string given) { public string Text => given; public static implicit operator string(Email one) => one.Text; }
        public readonly struct Ranked(Level given) { public Level Level => given; public static implicit operator Level(Ranked one) => one.Level; }
        public sealed class Failed(bool given) : Exception { public bool On => given; public static implicit operator bool(Failed one) => one.On; }
        public sealed class Coded(int code) : Exception("no") { public override string ToString() => $"E{code}"; }
        public sealed class Mute : Exception { public override string? ToString() => null; }
        public static class Shown
        {
            public static void Of<T>(T value) => Console.WriteLine(value);
            public static void Error<T>(T value) where T : Exception => Console.WriteLine(value);
        }
        """;

    /// <summary>One call of each overload, by the types it takes. <c>#</c> is the method.</summary>
    private static readonly (string Takes, string Call)[] Overloads =
    [
        ("", "Console.#();"),
        ("Boolean", "Console.#(true);"),
        ("Char", "Console.#('a');"),
        ("Char[]", "Console.#(new[] { 'a', 'b' });"),
        ("Char[], Int32, Int32", "Console.#(new[] { 'a', 'b', 'c' }, 1, 2);"),
        ("Decimal", "Console.#(1.50m);"),
        ("Double", "Console.#(1e21);"),
        ("Int32", "Console.#(-5);"),
        ("UInt32", "Console.#(5u);"),
        ("Int64", "Console.#(9007199254740993L);"),
        ("UInt64", "Console.#(18446744073709551615UL);"),
        ("Object", "object held = 0.1f; Console.#(held);"),
        ("Single", "Console.#(0.1f);"),
        ("String", "Console.#(\"a {0} %s %c b\");"),
        ("ReadOnlySpan`1", "ReadOnlySpan<char> given = \"ab\"; Console.#(given);"),
        ("String, Object", "Console.#(\"{0,5}|{{}}|{0:N2}\", 7.5);"),
        ("String, Object, Object", "Console.#(\"{0} of {1}\", 3, 7);"),
        ("String, Object, Object, Object", "Console.#(\"{2}{1}{0,-3}|\", 0.1f, 'b', Level.High);"),
        ("String, Object[]", "object[] given = [1, true, null!]; Console.#(\"{0} {1} [{2}]\", given);"),
        ("String, ReadOnlySpan`1", "Console.#(\"{0} {1} {2} {3}\", 1, 1.5m, true, (1, 'c'));"),
    ];

    [Theory]
    [InlineData("WriteLine")]
    [InlineData("Write")]
    public void EachOverload_PrintsWhatDotNetPrints(string method)
    {
        var mine = Of(method).ToHashSet();
        Overloads.Select(row => row.Takes).Where(takes => takes.Length > 0 || method == "WriteLine")
            .Should().BeEquivalentTo(mine, $"a row calls each overload of Console.{method}");

        var calls = Overloads.Where(row => mine.Contains(row.Takes)).Select(row => (row.Takes, Call: row.Call.Replace("#", method))).ToArray();
        calls.Where(row => Bound(row.Call, method) != row.Takes).Select(row => $"{row.Call} binds ({Bound(row.Call, method)})")
            .Should().BeEmpty("a row's call binds the overload it is the row of");
        AssertPrintsAlike([.. calls.Select(row => row.Call)]);
    }

    /// <summary>The overload C# binds the one call of <paramref name="method"/> to, by the types it takes.</summary>
    private static string Bound(string statements, string method)
    {
        var tree = CSharpSyntaxTree.ParseText($"{Source}\npublic static class One {{ public static void Run() {{ {statements} }} }}", ParseDefaults.Options);
        var call = tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().Last(one => one.Expression.ToString() == $"Console.{method}");
        return ModuleGraph.ModelOf(tree).GetSymbolInfo(call).Symbol is not IMethodSymbol bound ? "nothing" : string.Join(", ",
            bound.Parameters.Select(parameter => parameter.Type is IArrayTypeSymbol array ? $"{array.ElementType.MetadataName}[]" : parameter.Type.MetadataName));
    }

    /// <summary>The overloads .NET has, each by the types it takes.</summary>
    private static IEnumerable<string> Of(string method) =>
        typeof(Console).GetMethods(BindingFlags.Public | BindingFlags.Static).Where(one => one.Name == method)
            .Select(one => string.Join(", ", one.GetParameters().Select(parameter => parameter.ParameterType.Name)));

    [Fact]
    public void AValue_IsPrintedAsItsText() => AssertPrintsAlike(
        "Console.WriteLine(new DateTime(2026, 1, 2, 3, 4, 5));",
        "Console.WriteLine(Level.High);",
        "Console.WriteLine((Level)7);",
        "Console.WriteLine(new Named(\"a\"));",
        "Console.WriteLine(new Point(1, 0.1f));",
        "Console.WriteLine((1, \"a\", 0.1f));",
        "Console.WriteLine(new KeyValuePair<string, char>(\"k\", 'x'));",
        "Console.WriteLine(new List<int> { 1 });",
        "Console.WriteLine(new[] { 1, 2 });",
        "int? none = null; Console.WriteLine(none);",
        "bool? one = true; Console.WriteLine(one);",
        "string? none = null; Console.WriteLine(none);",
        "object? none = null; Console.WriteLine(none);",
        "char[]? none = null; Console.WriteLine(none);",
        "object held = 'a'; Console.WriteLine(held);",
        "object held = Level.High; Console.WriteLine(held);",
        "IFormattable held = 1.5m; Console.WriteLine(held);",
        "Console.WriteLine($\"{1:N2} {Level.High}\");",
        "Console.WriteLine(new Told(\"t\"));",
        "Console.WriteLine(new Told(null));",
        "var told = new Told(null); Console.WriteLine((told)); Console.WriteLine(told!);",
        "Console.WriteLine(new FlaggedTwice(true));",
        "var one = new Flagged(true); Console.WriteLine((one)); Console.WriteLine(one!);",
        "Console.WriteLine(new Email(\"a@b\"));",
        "Email? none = null; Console.WriteLine(none);",
        "Email? one = new Email(\"a@b\"); Console.WriteLine(one);",
        "Console.WriteLine(new Ranked(Level.High));",
        "Ranked? none = null; Console.WriteLine(none);",
        "Ranked? one = new Ranked(Level.High); Console.WriteLine(one);",
        "ReadOnlySpan<char> given = new[] { 'a', 'b' }; Console.WriteLine(given);",
        "ReadOnlySpan<char> none = default; Console.WriteLine(none);",
        "var given = new char[] { 'a', 'b', 'c' }; Console.WriteLine(count: 1, buffer: given, index: 2);",
        // What C#'s flow says is never null, and is: an array starts with none.
        "Console.WriteLine((new Named[1])[0]);",
        "Console.WriteLine(new { A = 1, B = 0.1f });",
        "Shown.Of(1.5f); Shown.Of(true); Shown.Of(new Named(\"a\")); Shown.Of<string?>(null);",
        "dynamic held = true; Console.WriteLine(held);",
        // A conversion the app writes is asked before what the value is.
        "Console.WriteLine(new Failed(true));",
        "Console.WriteLine(new Coded(7));",
        "Exception held = new Coded(7); Console.WriteLine(held);",
        "Shown.Error(new Coded(7)); Shown.Error<Coded?>(null!);",
        "Console.WriteLine(new Mute()); Exception held = new Mute(); Console.WriteLine(held);",
        // A tuple and a pair handed as an object are their text there too.
        "object held = (1, \"a\"); Console.WriteLine(held); Console.WriteLine(\"{0}|{1}\", held, new KeyValuePair<int, bool>(1, true));",
        "Exception? none = null; Console.WriteLine(none);");

    /// <summary>A part of an array that leaves it is refused as .NET refuses it: by its type, the name it says and its words.</summary>
    [Theory]
    [InlineData("1, 2")]
    [InlineData("-1, 1")]
    [InlineData("0, -1")]
    [InlineData("2, 0")]
    [InlineData("0, 1", "null!")]
    public void APartOfAnArray_IsRefusedAsDotNetRefusesIt(string range, string buffer = "new[] { 'a' }") => AssertPrintsAlike(
        $"char[] given = {buffer}; try {{ Console.WriteLine(given, {range}); }} catch (ArgumentNullException e) {{ Write(\"null \" + e.Message); }} "
        + "catch (ArgumentOutOfRangeException e) { Write(\"range \" + e.ParamName + e.Message); } catch (ArgumentException e) { Write(\"argument \" + e.Message); }");

    /// <summary>A conditional or a switch whose arms share no type has the one of the parameter it is handed to.</summary>
    [Fact]
    public void AValueWithNoTypeOfItsOwn_IsPrintedAsItsText() => AssertPrintsAlike(
        "var ok = true; Console.WriteLine(ok ? true : \"n/a\");",
        "var ok = false; Console.WriteLine(ok ? true : \"n/a\");",
        "var ok = false; Console.WriteLine(ok ? 1 : null);",
        "var ok = true; Console.WriteLine((ok ? 1.5 : null));",
        "var x = 1; Console.WriteLine(x switch { 1 => true, _ => \"other\" });",
        "var x = 1; Console.WriteLine(x switch { 1 => Level.High, _ => \"other\" });",
        "var x = 2; Console.WriteLine(x switch { 1 => new DateTime(2026, 1, 2), 2 => 0.1f, _ => null });",
        "var x = 1; Console.WriteLine(x switch { 1 => (1, \"a\"), _ => \"none\" });");

    [Fact]
    public void AFormat_IsWrittenAsStringFormatWritesIt() => AssertPrintsAlike(
        "Console.WriteLine(\"{0:D3} {1:yyyy-MM-dd} {2,-6}|\", 5, new DateTime(2026, 1, 2), \"ab\");",
        "Console.WriteLine(arg0: 1, format: \"{0}\");",
        "Console.WriteLine(\"{0} {1}\", new object[] { 1, 0.5f });",
        "Console.WriteLine(\"{0} {1}\", new string[] { \"a\", \"b\" });",
        "Console.WriteLine(\"{0}\", new Named(\"a\"));",
        "Console.WriteLine(\"{0}\", new Point(1, 0.1f));",
        "Console.WriteLine(\"{0}\", new int[] { 1 });",
        "string template = \"{0}!\"; Console.WriteLine(template, true);",
        "Console.WriteLine(\"{0} {1}\", 1);",
        "string? none = null; Console.WriteLine(none!, 1);");

    /// <summary>A format is read by .NET's grammar (#3312): the spaces it allows, and what it says, and where, of one it cannot read.</summary>
    [Fact]
    public void AFormat_IsReadAsDotNetReadsIt()
    {
        string[] formats =
        [
            "[{0, -5}]", "[{0,5 }]", "[{0 }]", "[{0 ,5}]", "[{0  ,  -7  :F2}]", "[{0:}]", "[{0,3:}]", "[{0,0}]", "{{{0}}}", "}}{{", "{{0}}",
            "{0:0 }|", "{0: 0}|",
            "{", "}", "{0", "{0 ", "{0,", "{0,-", "{0,5", "{0,5 ", "{0:", "{0:F2", "a}", "}a", "{0}}", "{{0}", "{}", "{a}", "{ 0}", "{-1}", "{0,}",
            "{0, }", "{0,a}", "{0,-}", "{0,- 5}", "{0,+5}", "{0 a}", "{0,5 5}", "{0:{1}}", "{0:F2{{", "{2}", "{0}{2}{", "{0}{x}", "{12345678}", "{0,12345678}",
        ];
        const string Calls = """string text; try { text = string.Format(given, 7.5, "b"); } catch (FormatException e) { text = e.Message; } Console.WriteLine(text); """
            + "try { Console.WriteLine(given, 7.5, \"b\"); } catch (FormatException e) { Console.WriteLine(e.Message); }";
        AssertPrintsAlike([.. formats.Select(format => $"var given = \"{format}\"; {Calls}")]);
        AssertPrintsAlike([.. formats.Select(format => $"const string given = \"{format}\"; {Calls}")]);
    }

    /// <summary>A null array of values is two nulls to the console, where <c>string.Format</c> refuses it.</summary>
    [Fact]
    public void ANullArrayOfValues_WritesTheHolesAsNothing() => AssertPrintsAlike(
        "Console.WriteLine(\"[{0}]\", null);",
        "object[]? none = null; Console.WriteLine(\"[{0}{1}]\", none);",
        "object[]? none = null; Console.WriteLine(\"[{2}]\", none);",
        "object[]? none = null; Console.WriteLine(arg: none, format: \"[{0}]\");",
        "object[]? none = null; object[] one = [1]; var first = false; Console.WriteLine(\"[{0}]\", first ? one : none);",
        "object[]? none = null; object[] one = [1]; var first = true; Console.WriteLine(\"[{0}]\", first ? one : none);");

    [Fact]
    public void TheConsole_IsReachedByEachWayOfWritingIt() => AssertPrintsAlike(
        "WriteLine(\"{0}\", 1); Write(true);",
        "new List<bool> { true, false }.ForEach(Console.WriteLine);",
        "Action<object?> log = Console.WriteLine; log(1.5m); log(null);",
        "Action<string?> log = Console.WriteLine; log(\"a\"); log(null);",
        "new List<string?> { \"a\", null }.ForEach(Console.WriteLine);",
        "Action<string, object?> log = Console.WriteLine; log(\"{0}!\", 1.5m);",
        "System.Console.WriteLine(\"{0}\", 'c');");

    private static void AssertPrintsAlike(params string[] statements)
    {
        foreach (var typed in new[] { true, false })
            ModuleGraph.AssertPrintsSameAsDotNet(Source, typed, [.. statements.Select(one => (one, one))]);
    }
}
