using eQuantic.UI.Compiler.CodeGen.Strategies;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What each operator and conversion on <see cref="TranslatedOperators"/> answers, on both sides (#3257). The list says the
/// browser answers as .NET does, so a signature with no row here is a claim nothing holds:
/// <see cref="EverySignature_HasARow"/> binds the rows and compares the operators they apply with the list.
/// </summary>
public class TranslatedOperatorsConformanceTests
{
    private const string Usings = """
        #nullable enable
        using System; using System.Collections.Generic; using System.Linq; using System.Text.Json.Nodes; using System.Threading;
        """;

    private const string Compared = "string.Join(\",\", new[] { a == b, a != b, a < b, a <= b, a > b, a >= b, b < a, b <= a, a == c, a <= c, a >= c, a < c })";

    private static readonly (string Name, string Statements)[] Values =
    [
        ("dates", $"DateTime a = new(2026, 12, 31, 10, 20, 30), b = new(2027, 1, 1), c = new(2026, 12, 31, 10, 20, 30); return {Compared};"),
        ("the time between two dates", "DateTime a = new(2026, 12, 31, 10, 20, 30), b = new(2027, 1, 1); return (b - a) + \"|\" + (a - b);"),
        ("a date and a span", "var a = new DateTime(2026, 12, 31, 10, 20, 30); var by = new TimeSpan(1, 2, 3, 4, 5); return (a + by).ToString(\"O\") + \"|\" + (a - by).ToString(\"O\");"),
        ("instants", $"DateTimeOffset a = new(2026, 12, 31, 10, 0, 0, TimeSpan.Zero), b = new(2026, 12, 31, 10, 0, 1, TimeSpan.Zero), c = new(2026, 12, 31, 12, 0, 0, TimeSpan.FromHours(2)); return {Compared};"),
        ("the time between two instants", "DateTimeOffset a = new(2026, 12, 31, 10, 0, 0, TimeSpan.Zero), b = new(2026, 12, 31, 10, 0, 1, TimeSpan.FromHours(2)); return (b - a) + \"|\" + (a - b);"),
        ("an instant and a span", "var a = new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.FromHours(2)); var by = new TimeSpan(1, 2, 3); return (a + by).ToString(\"O\") + \"|\" + (a - by).ToString(\"O\");"),
        ("a date that becomes an instant", "DateTimeOffset a = new DateTime(2026, 12, 31, 10, 0, 0, DateTimeKind.Utc); return a.ToString(\"O\");"),
        ("days", $"DateOnly a = new(2026, 12, 31), b = new(2027, 1, 1), c = new(2026, 12, 31); return {Compared};"),
        ("times of day", $"TimeOnly a = new(10, 20), b = new(10, 20, 1), c = new(10, 20); return {Compared};"),
        ("the time between two times of day", "TimeOnly a = new(9, 0), b = new(10, 30, 15, 250); return (b - a) + \"|\" + (a - b) + \"|\" + (a - a) + \"|\" + (new TimeOnly(1, 0) - new TimeOnly(23, 0)).TotalMinutes;"),
        ("spans", $"TimeSpan a = new(1, 2, 3), b = new(1, 2, 4), c = new(0, 62, 3); return {Compared};"),
        ("spans, computed with", "TimeSpan a = new(1, 2, 3), b = new(0, 0, 40); return string.Join(\"|\", a + b, a - b, a / b, a / 2.5, a * 1.5, 1.5 * a, -a, +a);"),
        ("Guids", $"Guid a = new(\"0f8fad5b-d9cb-469f-a165-70867728950e\"), b = new(\"f0000000-0000-0000-0000-000000000000\"), c = new(\"0F8FAD5B-D9CB-469F-A165-70867728950E\"); return {Compared};"),
        ("Guids that may be none", "Guid? a = null, b = null, c = new Guid(\"0f8fad5b-d9cb-469f-a165-70867728950e\"); return string.Join(\",\", new[] { a >= b, a <= b, a < b, a > b, a == b, a != b, a < c, c > a, c >= a, c >= c, c <= c, a == c, c != a });"),
        ("types", "Type a = typeof(int), b = typeof(string); return (a == typeof(int)) + \"|\" + (a != b) + \"|\" + (a == b);"),
        ("cancellation tokens", "using var one = new CancellationTokenSource(); using var two = new CancellationTokenSource(); CancellationToken a = one.Token, b = two.Token, c = one.Token; return (a == b) + \"|\" + (a != b) + \"|\" + (a == c) + \"|\" + (a != c) + \"|\" + (a == CancellationToken.None) + \"|\" + (default(CancellationToken) == CancellationToken.None);"),
        ("an index", "var all = new[] { 1, 2, 3 }; Index at = 1; return all[at];"),
    ];

    /// <summary>An array and a text on the way into a face of it, which reads the same items.</summary>
    private static readonly (string Name, string Statements)[] Faces =
    [
        ("an array's segment", "ArraySegment<int> s = new[] { 1, 2, 3 }; return s.Count;"),
        ("an array's span", "Span<int> s = new[] { 1, 2, 3 }; return s.Length + s[1];"),
        ("a segment's span", "ArraySegment<int> all = new[] { 1, 2, 3 }; Span<int> s = all; return s.Length + s[1];"),
        ("a span read only", "Span<int> all = new[] { 1, 2, 3 }; ReadOnlySpan<int> s = all; return s.Length + s[1];"),
        ("an array read only", "ReadOnlySpan<int> s = new[] { 1, 2, 3 }; return s.Length + s[1];"),
        ("a segment read only", "ArraySegment<int> all = new[] { 1, 2, 3 }; ReadOnlySpan<int> s = all; return s.Length + s[1];"),
        ("a text read only", "ReadOnlySpan<char> s = \"tea\"; return s.Length + \"|\" + s[1];"),
        ("a segment of no array", "int[]? none = null; ArraySegment<int> s = none; return s.Count;"),
        ("a span of no array", "int[]? none = null; Span<int> s = none; ReadOnlySpan<int> r = none; return s.Length + r.Length;"),
        ("what an array that may be none holds", "int[]? some = DateTime.UtcNow.Year > 1 ? new[] { 1 } : null, none = null; return some.Contains(1) + \"|\" + some.Contains(2) + \"|\" + none.Contains(1);"),
        ("a span of one of two arrays", "int[]? none = null; var flag = DateTime.UtcNow.Year > 1; Span<int> s = flag ? none : new[] { 1 }, t = flag ? new[] { 1 } : none; return s.Length + \"|\" + t.Length + \"|\" + (flag ? none : new[] { 1 }).Contains(1);"),
        ("a span of what an assignment keeps", "int[]? kept = new[] { 9 }, none = null; Span<int> s = kept = none; return (kept == null) + \"|\" + s.Length;"),
        ("a text or none, read only", "string? title = \"tea\"; var hide = DateTime.UtcNow.Year > 1; ReadOnlySpan<char> r = hide ? null : title, t = hide ? title : null; return r.Length + \"|\" + t.Length;"),
        ("a span of no text", "string? none = null; ReadOnlySpan<char> s = none; return s.Length;"),
    ];

    /// <summary>A JSON value made from one of C#'s, held as a <c>Nullable</c> or not, and what a cast reads back out of it, as .NET reads
    /// it or refuses it. One read out of what a server sent is <c>HydrationCrossingTests</c>', a <c>char</c> among them.</summary>
    private static readonly (string Name, string Statements)[] Json =
    [
        .. new[]
        {
            ("bool", "true"), ("byte", "200"), ("sbyte", "-100"), ("short", "-30000"), ("ushort", "60000"), ("int", "-2000000000"), ("uint", "4000000000"), ("double", "0.1"),
            ("long", "9007199254740993"), ("ulong", "18446744073709551615"), ("decimal", "2.50m"),
        }.Select(one => ($"a JSON value of a {one.Item1}", Whole(one.Item1, one.Item2) + "return $\"{n}|{o}|\" + n + \"|\" + o.ToString();")),
        ("a JSON value of a string", "JsonNode n = \"tea \\\"x\\\"\"!; return $\"{n}|\" + n;"),
        ("a JSON value inside a tuple, and none", "JsonNode? n = true, none = null; return $\"{(n, none)}|{none}|\" + none + \"|\" + string.Concat(n, none) + \"|\" + string.Join(\",\", new[] { n, none });"),
        .. new[]
        {
            ("bool", "true"), ("byte", "(byte)200"), ("sbyte", "(sbyte)-100"), ("short", "(short)-30000"), ("ushort", "(ushort)60000"), ("int", "-2000000000"), ("uint", "4000000000u"), ("double", "0.1"),
        }.Select(one => ($"a {one.Item1} read out of a JSON value", $"JsonNode n = {one.Item2}; JsonNode? none = null; var kept = {one.Item2}; return ((({one.Item1})n) == kept) + \"|\" + (({one.Item1})n) + \"|\" + (({one.Item1}?)n) + \"|\" + ((({one.Item1}?)none) == null);")),
        ("a text and a char read out of a JSON value", "JsonNode n = \"k\"!; JsonNode? none = null; return ((string)n)!.Length + (string?)n + (((string?)none) == null) + (((char?)none) == null);"),
        .. new[] { ("a text read as an int", "\"3\"!", "int"), ("an int read as a text", "3", "string"), ("a bool read as a double", "true", "double"), ("a text read as a char", "\"tea\"!", "char"), ("a double read as a byte", "0.5", "byte?"),
            // .NET's node keeps the C# type it was made from, and is read as that one alone (#3330).
            ("an int read as a double", "3", "double"), ("an int read as a byte", "200", "byte"), ("an int read as a double that may be none", "3", "double?"),
            ("a text of one letter read as a char", "\"k\"!", "char"), ("a long read as an int", "3L", "int"), ("a decimal read as a double", "2.5m", "double"),
            ("a byte read as an int", "(byte)3", "int"), ("an int that may be none read as an int", "(int?)3", "int") }
            .Select(one => (one.Item1, $"JsonNode n = {one.Item2}; try {{ return \"\" + ({one.Item3})n; }} catch (InvalidOperationException e) {{ return e.Message; }}")),
        ("a node made from another's value", "JsonNode a = 3, b = (int)a + 1; JsonNode? c = b; return (int)c + (int?)c + \"|\" + c;"),
        ("the text of a JSON value's number", "JsonNode a = 1e21, b = -0.0, c = 0.00001, d = 1e16, e = 0.5; return $\"{a}|{b}|{c}|{d}|{e}\";"),
        ("a JSON value in a hole with a format and a width", "JsonNode a = 1234.5, b = true; return $\"{a:N2}|{b,6}|{a,-8}|\" + string.Format(\"{0:N0}|{1,6}\", a, b);"),
        ("a JSON value held as an object", "JsonNode a = true, b = 0.5, c = \"tea\"!; object x = a, y = b, z = c; return x + \"|\" + y + \"|\" + z + $\"|{x}|{(x, 1)}|\" + string.Concat(x, y);"),
        ("a JSON value held as an object, and back", "JsonNode a = 3; object x = a; return (int)(JsonNode)x + 1;"),
        ("a member asked of a JSON value", "JsonNode n = 3; try { return n[\"k\"]; } catch (InvalidOperationException e) { return e.Message; }"),
        ("an item asked of a JSON value", "JsonNode n = \"tea\"!; try { return n[0]; } catch (InvalidOperationException e) { return e.Message; }"),
        ("a member asked of a null", "JsonNode? n = null; try { return n![\"k\"]; } catch (NullReferenceException e) { return e.Message; }"),
        ("a member asked of what may be a null", "JsonNode? n = null; return (n?[\"k\"] == null) + \"|\" + (n?[0]?[\"k\"] is null);"),
        ("a JSON value that is none, in a text", "JsonNode? none = (int?)null, other = null; return $\"{none}|\" + none + \"|\" + other + $\"|{other}\";"),
        ("a null read as an int", "JsonNode? none = null; try { return \"\" + (int)none!; } catch (NullReferenceException e) { return e.Message; }"),
    ];

    private static string Whole(string type, string value) => $"{type} given = {value}; {type}? may = given; JsonNode n = given; JsonNode o = may!; ";

    /// <summary>Two tuples compare by their items' own operators, a null item asking whether there is one.</summary>
    private static readonly (string Name, string Statements)[] Tuples =
    [
        ("a null item", "(Version?, int) a = (null, 1); return (a == ((Version?)null, 1)) + \"|\" + (a != (default(Version), 1)) + \"|\" + (a == (null, 1)) + \"|\" + ((null, 2) == a);"),
        ("an item that is there, beside a null", "(string?, int) a = (\"x\", 1); return (a == (null, 1)) + \"|\" + (a != (null, 1)) + \"|\" + (a == (\"x\", 1));"),
        ("a NaN beside a null", "(double, string?) a = (double.NaN, null), b = (1, null); return (a == (double.NaN, null)) + \"|\" + (a != (double.NaN, null)) + \"|\" + (b == (1, null));"),
        ("a NaN beside a null number", "(double, int?) a = (double.NaN, null), b = (1, null), c = (1, 2); return (a == (double.NaN, null)) + \"|\" + (a != (double.NaN, null)) + \"|\" + (b == (1, null)) + \"|\" + ((1, null) == c) + \"|\" + (c != (1, null));"),
        ("an array beside a null number", "var one = new[] { 1 }; (int[], int?) a = (one, null); return (a == (new[] { 1 }, null)) + \"|\" + (a == (one, null));"),
        ("nothing but nulls", "(string?, int?) a = (null, null), b = (\"x\", null); return (a == (null, null)) + \"|\" + (b == (null, null)) + \"|\" + (b != (null, null)) + \"|\" + ((null, 1) == (null, 1));"),
        ("a null inside another", "(int, (double, int?)) a = (1, (double.NaN, null)), b = (1, (2, null)); return (a == (1, (double.NaN, null))) + \"|\" + (b == (1, (2, null))) + \"|\" + ((1, (2, null)) != b);"),
        ("a tuple that may be none beside a null number", "((int, int)?, int?) a = (null, null), b = ((1, 2), null); return (a == (null, null)) + \"|\" + (b == (null, null)) + \"|\" + (b == ((1, 2), null));"),
        ("items of two types", "(int, int) a = (1, 2); (decimal, long) b = (1m, 2); return (a == b) + \"|\" + (b == a) + \"|\" + (a != b) + \"|\" + (a == (1.5m, 2L));"),
        ("a null array among a list's", "int[]? none = null; List<ArraySegment<int>> all = [none!, new[] { 1 }]; return all[0].Count + all[1].Count;"),
        ("dates and Guids", "var id = new Guid(\"0f8fad5b-d9cb-469f-a165-70867728950e\"); var a = (new DateTime(2026, 12, 31), (Guid?)id); return (a == (new DateTime(2026, 12, 31), id)) + \"|\" + (a != (new DateTime(2026, 12, 31), (Guid?)null));"),
    ];

    private static IEnumerable<(string Name, string Statements)> All => [.. Values, .. Faces, .. Json, .. Tuples];

    public static TheoryData<string> Names => [.. All.Select(row => row.Name)];

    [SkippableTheory]
    [MemberData(nameof(Names))]
    public void WhatTheBrowserAnswers_IsWhatDotNetAnswers(string name) =>
        ModuleGraph.AssertSameAsDotNet(Usings, typeAnnotations: false, All.Single(row => row.Name == name));

    /// <summary>The rows, bound: an operator on the list that none applies fails here, and so does one a row applies that is not on it,
    /// which the build would have refused.</summary>
    [Fact]
    public void EverySignature_HasARow()
    {
        var tree = CSharpSyntaxTree.ParseText(Usings + "\npublic static class Rows\n{\n"
            + string.Join("\n", All.Select((row, index) => $"public static object Row{index}() {{ {row.Statements} }}")) + "\n}");
        var compilation = CSharpCompilation.Create("Rows", [tree],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
                .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).Select(path => TestReferences.Of(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).Should().BeEmpty();
        var model = compilation.GetSemanticModel(tree);

        // An implicit conversion has no syntax of its own, so the bound tree is walked and not the syntax.
        tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().SelectMany(row => model.GetOperation(row)!.Descendants())
            .Select(OperatorOf).OfType<IMethodSymbol>()
            .Select(applied => applied.OriginalDefinition.GetDocumentationCommentId()!).Distinct()
            .Should().BeEquivalentTo(TranslatedOperators.Signatures);
    }

    private static IMethodSymbol? OperatorOf(IOperation operation) => operation switch
    {
        IBinaryOperation binary => binary.OperatorMethod,
        IUnaryOperation unary => unary.OperatorMethod,
        IConversionOperation conversion => conversion.OperatorMethod,
        _ => null,
    };
}
