using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A null-conditional read answers null where C# does, not JavaScript's undefined, both sides executed
/// through the module graph an app's build writes. An optional chain was undefined in the browser,
/// which a parameter tested with <c>is null</c>, a dictionary looking for null, and a chain held in a
/// field told apart from null, and so was a chain behind a guard, whose inner link the guard handed out
/// as it was (#633).
/// </summary>
public class NullConditionalValueConformanceTests
{
    private const string Declarations = """
        public class Person { public string? Name; public Person? Boss; public int Age; }
        public static class Probe { public static string Kind(string? s) => s is null ? "null" : "value"; }
        public class Holder { public string? Kept; }
        public static class Ext { public static string? Pick(this string? s) => null; }
        """;

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("a read passed to a parameter", "Person? p = null; return Probe.Kind(p?.Name);"),
        ("a value read tested with is null", "Person? p = null; int? age = p?.Age; return age is null;"),
        ("a chain off a null member", "var p = new Person(); return Probe.Kind(p.Boss?.Name);"),
        ("a read that has a value", "var p = new Person { Name = \"ada\" }; return Probe.Kind(p?.Name) + p?.Name;"),
        ("a dictionary looking for null", "Person? p = null; var d = new System.Collections.Generic.Dictionary<string, string?> { [\"k\"] = p?.Name }; return d.ContainsValue(null);"),
        ("a field that holds a read", "Person? p = null; var h = new Holder { Kept = p?.Name }; return h.Kept is null;"),
        ("a chain behind a guard", "var p = new Person { Name = \"ada\" }; var d = new System.Collections.Generic.Dictionary<string, int?> { [\"k\"] = p?.Name.Pick()?.Length }; return d.ContainsValue(null);"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ANullConditionalAnswersNull_WhereItsValueIsUsed(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Declarations, typeAnnotations, Cases);

    private const string Written = """
        using System.Collections.Generic;
        public class Reading
        {
            public byte Level = 255;
            public int Total = int.MaxValue;
            public char Letter = 'a';
            public int Seven = 7;
            public float Single = 0.1f;
            public long Long = long.MaxValue;
            public decimal Money = 1.5m;
            public string[] Values = ["v"];
        }
        public class Friend { public string Nick = "n"; public Friend? Other; }
        """;

    /// <summary>A compound assignment behind <c>?.</c> settles on its type as an unguarded one does, whatever path reaches the
    /// place it writes (#2895).</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACompoundAssignmentBehindAGuard_SettlesOnItsType(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Written, typeAnnotations,
            ("a byte", "Reading? r = new(); r?.Level += 1; return r!.Level;"),
            ("an int", "Reading? r = new(); r?.Total += 1; return r!.Total;"),
            ("a char", "Reading? r = new(); r?.Letter += (char)1; return r!.Letter;"),
            ("an int divided", "Reading? r = new(); r?.Seven /= 2; return r!.Seven;"),
            ("a float", "Reading? r = new(); r?.Single += 0.2f; return r!.Single;"),
            ("a long", "Reading? r = new(); r?.Long += 1; return r!.Long.ToString();"),
            ("a decimal", "Reading? r = new(); r?.Money *= 2; return r!.Money.ToString();"),
            ("a flag", "bool[]? flags = [false]; flags?[0] |= true; return flags![0];"),
            ("an element from the end", "List<Friend>? list = [new()]; list?[^1].Nick += \"x\"; return list![0].Nick;"),
            ("an element of a member", "Reading? r = new(); r?.Values[0] += \"a\"; return r!.Values[0];"),
            ("an element of an element", "int[][]? a = [[1]]; a?[0][0] += 1; return a![0][0];"),
            ("a member past a null-forgiving one", "List<Friend>? list = [new() { Other = new() }]; list?[0].Other!.Nick += \"x\"; return list![0].Other!.Nick;"),
            ("one that is null", "Reading? r = null; r?.Total += 1; List<Friend>? list = null; list?[^1].Nick += \"x\"; return r is null && list is null;"));
}
