using System;
using System.Linq;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A sorted collection generic code makes over its own type parameter, executed on both sides (#3314): it ordered a text by its code
/// units and a decimal by its text.
/// </summary>
public class GenericSortedCollectionConformanceTests
{
    private const string Types = """
        #nullable enable
        using System;
        using System.Collections.Generic;
        using System.Linq;

        [Flags] public enum Marks { None = 0, Read = 1, Write = 2, All = 3 }

        public sealed record Told(int N) : IComparable<Told> { int IComparable<Told>.CompareTo(Told? other) => other is null ? 1 : N - other.N; }
        public readonly record struct Step(int N) : IComparable<Step> { public int CompareTo(Step other) => N.CompareTo(other.N); }
        public sealed class Loose(int given) { public int N => given; }

        public static class Keep
        {
            public static string Set<T>(IEnumerable<T> xs) => string.Join(",", new SortedSet<T>(xs));
            public static string OneByOne<T>(IEnumerable<T> xs) { var kept = new SortedSet<T>(); foreach (var x in xs) kept.Add(x); return string.Join(",", kept); }
            public static string Written<T>(T a, T b, T c) { SortedSet<T> kept = [a, b, c]; return string.Join(",", kept); }
            public static string ByDefault<T>(IEnumerable<T> xs) => string.Join(",", new SortedSet<T>(xs, Comparer<T>.Default));
            public static string Keys<T>(IEnumerable<T> xs) where T : notnull { var kept = new SortedDictionary<T, int>(); foreach (var x in xs) kept[x] = 1; return string.Join(",", kept.Keys); }
            public static string List<T>(IEnumerable<T> xs) where T : notnull { var kept = new SortedList<T, int>(); foreach (var x in xs) kept[x] = 1; return string.Join(",", kept.Keys); }
            public static string Paired<T>(IEnumerable<T> xs) => string.Join(",", new SortedSet<(T, int)>(xs.Select((x, at) => (x, at))).Select(pair => pair.Item2));
            public static string Through<T>(IEnumerable<T> xs) => Set(xs);
        }

        public sealed class Shelf<T> where T : notnull
        {
            private readonly SortedSet<T> _held = new();
            private readonly SortedDictionary<T, int> _counts = [];
            public void Add(T item) { _held.Add(item); _counts[item] = _counts.GetValueOrDefault(item) + 1; }
            public string Text => $"{string.Join(",", _held)}|{string.Join(",", _counts.Select(entry => entry.Key + ":" + entry.Value))}|{_held.Min}|{_held.Max}";
        }
        """;

    private static void SameAsDotNet(params (string Name, string Statements)[] cases) => ModuleGraph.AssertSameAsDotNet(Types, false, cases);

    /// <summary>Each type whose value says what it is, in each collection and by each way of making it.</summary>
    [SkippableFact]
    public void EachType_OrdersAsItsOwnDoes() => SameAsDotNet([.. new[]
    {
        ("a text", "\"b\", \"B\", \"a\""), ("a decimal", "10m, 9m, 1.5m"), ("a decimal twice", "1.0m, 1.00m, 1m"), ("an int", "10, 9, 100"), ("a long", "10L, 9L, -1L"),
        ("a double", "1.5, double.NaN, -2.5"), ("a bool", "true, false, true"), ("a date", "new DateOnly(2026, 1, 2), new DateOnly(2025, 12, 31), new DateOnly(2026, 1, 2)"),
        ("a span of time", "TimeSpan.FromHours(10), TimeSpan.FromHours(9), TimeSpan.FromMinutes(1)"), ("a struct", "new Step(11), new Step(4), new Step(4)"),
        ("an explicit member", "new Told(20), new Told(3), new Told(3)"), 
    }.SelectMany(row => new[]
    {
        (row.Item1 + ", a set", $"var xs = new[] {{ {row.Item2} }}; return Keep.Set(xs) + \"|\" + Keep.OneByOne(xs) + \"|\" + Keep.ByDefault(xs) + \"|\" + Keep.Through(xs);"),
        (row.Item1 + ", by its keys", $"var xs = new[] {{ {row.Item2} }}; return Keep.Keys(xs) + \"|\" + Keep.List(xs);"),
        (row.Item1 + ", written out", $"return Keep.Written({row.Item2});"),
        (row.Item1 + ", in a tuple", $"return Keep.Paired(new[] {{ {row.Item2} }});"),
        (row.Item1 + ", in a class", $"var shelf = new Shelf<{Named(row.Item1)}>(); foreach (var x in new[] {{ {row.Item2} }}) shelf.Add(x); return shelf.Text;"),
    })]);

    private static string Named(string row) => row switch
    {
        "a text" => "string", "a decimal" or "a decimal twice" => "decimal", "an int" => "int", "a long" => "long", "a double" => "double", "a bool" => "bool",
        "a date" => "DateOnly", "a span of time" => "TimeSpan", "a struct" => "Step", "an explicit member" => "Told", _ => throw new ArgumentOutOfRangeException(nameof(row), row, "no type is named for the row"),
    };

    [SkippableFact]
    public void ANullAndWhatDoesNotCompare_AnswerAsTheyDo() => SameAsDotNet(
        ("a null among them", "return Keep.Set(new string?[] { \"b\", null, \"a\", null });"),
        ("a flags enum", "return Keep.Paired(new[] { Marks.All, Marks.Read, Marks.Write });"),
        ("a null of a value", "return Keep.Set(new int?[] { 10, null, 9 });"),
        ("held as an object, each of one type", "return Keep.Set(new object[] { \"b\", \"B\", \"a\" }) + \"|\" + Keep.Set(new object[] { 'b', 'B', 'a' });"),
        ("a type that does not compare", "try { return Keep.Set(new[] { new Loose(1), new Loose(2) }); } catch (InvalidOperationException e) { return e.Message; }"),
        ("one of a type that does not compare", "return Keep.Set(new[] { new Loose(1) });"));

    /// <summary>A tuple orders item by item. Its text is read where its type is known: a type parameter's prints no type of its own.</summary>
    [SkippableFact]
    public void ATuple_OrdersItemByItem() => SameAsDotNet(
        ("in a set", "static List<T> Set<T>(IEnumerable<T> xs) => new SortedSet<T>(xs).ToList(); return string.Join(\",\", Set(new[] { (1, \"b\"), (1, \"B\"), (0, \"z\") }).Select(x => x.Item1 + x.Item2));"),
        ("by its keys", "static List<T> Keys<T>(IEnumerable<T> xs) where T : notnull { var kept = new SortedDictionary<T, int>(); foreach (var x in xs) kept[x] = 1; return kept.Keys.ToList(); } return string.Join(\",\", Keys(new[] { (10m, \"b\"), (9m, \"a\"), (10.0m, \"B\") }).Select(x => x.Item1 + x.Item2));"),
        ("in a tuple", "return Keep.Paired(new[] { (1, \"b\"), (1, \"B\"), (0, \"z\") });"));

    /// <summary>What the collection does next follows the same order: a search, a range and a view.</summary>
    [SkippableFact]
    public void WhatIsAskedOfOne_FollowsTheOrder() => SameAsDotNet(
        ("a range", "static string Between<T>(IEnumerable<T> xs, T from, T to) => string.Join(\",\", new SortedSet<T>(xs).GetViewBetween(from, to)); return Between(new[] { \"d\", \"B\", \"a\", \"C\" }, \"a\", \"C\");"),
        ("a search", "static bool Has<T>(IEnumerable<T> xs, T one) => new SortedSet<T>(xs).Contains(one); return Has(new[] { 1.0m, 2m }, 1.00m) + \"|\" + Has(new[] { \"a\" }, \"A\");"),
        ("a union", "static string Both<T>(IEnumerable<T> xs, IEnumerable<T> ys) { var kept = new SortedSet<T>(xs); kept.UnionWith(ys); return string.Join(\",\", kept); } return Both(new[] { \"b\", \"D\" }, new[] { \"C\", \"a\" });"));
}
