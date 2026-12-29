using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// <c>Contains</c> with a comparer, and in its static form, executed on both sides (#3282). The browser left the comparer out and
/// sought the value by the element type's own equality.
/// </summary>
public class ContainsWithAComparerConformanceTests
{
    private const string Types = """
        #nullable enable
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public enum Rank { Low, High }

        public sealed record Row(int Id, string Name);

        public sealed class Loose : IEqualityComparer<string>
        {
            public static string Asked = "";
            public bool Equals(string? a, string? b) { Asked += a + b + ";"; return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
            public int GetHashCode(string text) => text.ToUpperInvariant().GetHashCode();
        }

        public sealed class ById : IEqualityComparer<Row>
        {
            bool IEqualityComparer<Row>.Equals(Row? a, Row? b) => a?.Id == b?.Id;
            int IEqualityComparer<Row>.GetHashCode(Row row) => row.Id;
        }

        public abstract class ByKey<T> : IEqualityComparer<T>
        {
            protected abstract int KeyOf(T item);
            public virtual bool Equals(T? a, T? b) => a is null ? b is null : b is not null && KeyOf(a) == KeyOf(b);
            public int GetHashCode(T item) => KeyOf(item);
        }

        // A value of its own too: what it compares and what it equals are two questions.
        public sealed class ByLength : ByKey<string>
        {
            private readonly int _most;
            public ByLength(int most) => _most = most;
            protected override int KeyOf(string item) => Math.Min(item.Length, _most);
            public override bool Equals(object? other) => other is ByLength same && same._most == _most;
            public override int GetHashCode() => _most;
        }

        // The comparer's members written as an interface's defaults, and as a class whose two contracts share an answer.
        public interface ILoose : IEqualityComparer<string>
        {
            bool IEqualityComparer<string>.Equals(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
            int IEqualityComparer<string>.GetHashCode(string text) => text.Length;
        }

        public sealed class Quiet : ILoose { }

        // Hands the older contract to the one it writes.
        public sealed class Twice : IEqualityComparer<string>, System.Collections.IEqualityComparer
        {
            public bool Equals(string? a, string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
            public int GetHashCode(string text) => text.Length;
            bool System.Collections.IEqualityComparer.Equals(object? a, object? b) => Equals((string?)a, (string?)b);
            int System.Collections.IEqualityComparer.GetHashCode(object value) => GetHashCode((string)value);
        }

        public readonly struct Nearly(int by) : IEqualityComparer<int>
        {
            public bool Equals(int a, int b) => Math.Abs(a - b) <= by;
            public int GetHashCode(int value) => 0;
        }

        public sealed record Within(int By) : IEqualityComparer<int>
        {
            public bool Equals(int a, int b) => Math.Abs(a - b) <= By;
            public int GetHashCode(int value) => 0;
        }

        // Ordered by its priority alone, and equal by all it holds.
        public sealed record Job(int Priority, string Name) : IComparable<Job> { public int CompareTo(Job? other) => Priority.CompareTo(other?.Priority); }

        public sealed class Numbered(int id) : IEquatable<Numbered> { public int Id => id; public bool Equals(Numbered? other) => other?.Id == id; }

        public sealed record Moved { public int Id { get; set; } }

        public static class Search
        {
            public static bool Has<T>(IEnumerable<T> source, T value, IEqualityComparer<T>? comparer = null) => source.Contains(value, comparer);
        }
        """;

    private static void SameAsDotNet(params (string Name, string Statements)[] cases) => ModuleGraph.AssertSameAsDotNet(Types, false, cases);

    /// <summary>In a source of their own: beside a <c>Contains</c> of generic code, whose comparer may be null, the elements would be
    /// asked an <c>Equals</c> the browser has not, which the build refuses (#3188).</summary>
    private const string EqualOnTheServer = """
        #nullable enable
        using System; using System.Collections.Generic; using System.Linq;

        // Equal on the server alone, which a comparer in the browser never asks.
        public sealed class Kept
        {
            public int Id { get; init; }
            [eQuantic.UI.Primitives.ServerOnly] public override bool Equals(object? other) => other is Kept kept && kept.Id == Id;
            [eQuantic.UI.Primitives.ServerOnly] public override int GetHashCode() => Id;
        }

        public sealed class ByKept : IEqualityComparer<Kept>
        {
            public bool Equals(Kept? a, Kept? b) => a?.Id == b?.Id;
            public int GetHashCode(Kept kept) => kept.Id;
        }
        """;

    /// <summary>A comparer handed is the one that is asked, so elements equal on the server alone are found by it.</summary>
    [SkippableFact]
    public void ElementsEqualOnTheServerAlone_AreFoundByTheComparer() => ModuleGraph.AssertSameAsDotNet(EqualOnTheServer, false,
        ("over elements equal on the server alone", "return new List<Kept> { new() { Id = 1 } }.Contains(new Kept { Id = 1 }, new ByKept()).ToString();"),
        ("either of two, over those", "var any = true; ByKept? held = null; return new List<Kept> { new() { Id = 1 } }.Contains(new Kept { Id = 1 }, any ? new ByKept() : held ?? new ByKept()).ToString();"));

    /// <summary>A text by each of the six comparisons, over an array, a list, a set and a query.</summary>
    [SkippableTheory]
    [InlineData("Ordinal")]
    [InlineData("OrdinalIgnoreCase")]
    [InlineData("InvariantCulture")]
    [InlineData("InvariantCultureIgnoreCase")]
    [InlineData("CurrentCulture")]
    [InlineData("CurrentCultureIgnoreCase")]
    public void AText_IsFoundByTheComparisonNamed(string comparer) => SameAsDotNet([.. new[]
    {
        "new[] { \"a\", \"b\" }", "new List<string> { \"a\", \"b\" }", "new HashSet<string> { \"a\", \"b\" }", "new[] { \"a\", \"b\" }.Where(w => w != \"b\")",
        "new Queue<string>(new[] { \"a\", \"b\" })",
    }.Select(source => (source, $"var words = {source}; return words.Contains(\"A\", StringComparer.{comparer}) + \"|\" + words.Contains(\"a\", StringComparer.{comparer}) "
        + $"+ \"|\" + words.Contains(\"\\u00e4\", StringComparer.{comparer}) + \"|\" + words.Contains(null!, StringComparer.{comparer});"))]);

    [SkippableFact]
    public void AComparerOfTheAppsOwn_IsAsked() => SameAsDotNet(
        ("a class", "return new[] { \"a\", \"b\" }.Contains(\"B\", new Loose()) + \"|\" + new List<string> { \"a\" }.Contains(\"z\", new Loose());"),
        ("each element first, until one is found", "Loose.Asked = \"\"; new[] { \"a\", \"b\", \"c\" }.Contains(\"B\", new Loose()); return Loose.Asked;"),
        ("over a set, which is walked", "Loose.Asked = \"\"; var found = new HashSet<string> { \"a\", \"b\" }.Contains(\"B\", new Loose()); return found + Loose.Asked;"),
        ("written as explicit members", "var rows = new List<Row> { new(1, \"a\") }; return rows.Contains(new Row(1, \"b\"), new ById()) + \"|\" + rows.Contains(new Row(2, \"a\"), new ById());"),
        ("held as the interface", "IEqualityComparer<string> how = new Loose(); return new[] { \"a\" }.Contains(\"A\", how).ToString();"),
        ("null where it may be", "IEqualityComparer<string>? how = null; return new[] { \"a\" }.Contains(\"A\", how) + \"|\" + new[] { \"a\" }.Contains(\"a\", how);"),
        ("one of two", "var loose = true; return new[] { \"a\" }.Contains(\"A\", loose ? new Loose() : null).ToString();"),
        ("the defaults of an interface", "return new[] { \"a\" }.Contains(\"A\", new Quiet()).ToString();"),
        ("both contracts of a comparer", "return new[] { \"a\" }.Contains(\"A\", new Twice()).ToString();"),
        ("a struct and a record", "return new[] { 1, 5 }.Contains(6, new Nearly(1)) + \"|\" + new[] { 1, 5 }.Contains(7, new Nearly(1)) + \"|\" + new[] { 1, 5 }.Contains(3, new Within(2)) + \"|\" + new Within(2).Equals(new Within(2));"),
        ("its members handed on as functions", "var how = new Loose(); Func<string?, string?, bool> same = how.Equals; Loose? none = null; return same(\"a\", \"A\") + \"|\" + (none?.Equals(\"a\", \"a\") == null);"),
        ("its arguments named", "return new List<string> { \"a\" }.Contains(comparer: new Loose(), value: \"A\").ToString();"),
        ("handed on", "return Search.Has(new[] { \"a\" }, \"A\", new Loose()) + \"|\" + Search.Has(new[] { \"a\" }, \"A\") + \"|\" + Search.Has(new[] { new Row(1, \"a\") }, new Row(1, \"a\"));"));

    /// <summary>What a comparer compares and what it equals are two questions, which one name on its twin answered as one.</summary>
    [SkippableFact]
    public void AComparer_IsAValueOfItsOwn() => SameAsDotNet(
        ("one a base writes", "return new[] { \"aa\", \"bbb\" }.Contains(\"cccc\", new ByLength(3)) + \"|\" + new[] { \"aa\" }.Contains(\"c\", new ByLength(3));"),
        ("equal by its own Equals", "object a = new ByLength(3), b = new ByLength(3), c = new ByLength(4); return a.Equals(b) + \"|\" + a.Equals(c) + \"|\" + object.Equals(a, b) + \"|\" + new List<object> { a }.Contains(b);"),
        ("a key by its own hash", "var kept = new Dictionary<ByLength, string> { [new ByLength(3)] = \"three\" }; return kept[new ByLength(3)] + \"|\" + kept.ContainsKey(new ByLength(4)) + \"|\" + new ByLength(7).GetHashCode();"),
        ("equal to itself alone where it writes none", "var one = new Loose(); return one.Equals((object)one) + \"|\" + one.Equals((object)new Loose()) + \"|\" + new HashSet<Loose> { one, new Loose(), one }.Count + \"|\" + new List<ById> { new ById() }.Contains(new ById());"),
        ("asked by the app itself", "return new Loose().Equals(\"a\", \"A\") + \"|\" + new ByLength(2).Equals(\"abc\", \"ab\") + \"|\" + new ByLength(2).GetHashCode(\"abc\");"));

    [SkippableFact]
    public void AComparerMadeInPlace_IsAsked() => SameAsDotNet(
        ("from a test", "return new[] { 1, 2 }.Contains(12, EqualityComparer<int>.Create((a, b) => a % 10 == b % 10)) + \"|\" + new[] { 1, 2 }.Contains(13, EqualityComparer<int>.Create((a, b) => a % 10 == b % 10));"),
        ("from a test and a hash", "return new List<int> { 1 }.Contains(-1, EqualityComparer<int>.Create((a, b) => Math.Abs(a) == Math.Abs(b), n => Math.Abs(n))).ToString();"),
        ("its arguments named", "return new List<int> { 1 }.Contains(-1, EqualityComparer<int>.Create(getHashCode: n => 0, equals: (a, b) => a == -b)).ToString();"),
        ("from none", "try { return new List<int> { 1 }.Contains(1, EqualityComparer<int>.Create(null!)).ToString(); } catch (ArgumentNullException e) { return e.Message; }"));

    /// <summary>A comparer that asks for the default finds as the overload with none does.</summary>
    [SkippableFact]
    public void TheDefault_IsTheElementTypes() => SameAsDotNet(
        ("a null", "return new[] { \"a\" }.Contains(\"A\", null) + \"|\" + new[] { new Row(1, \"a\") }.Contains(new Row(1, \"a\"), null);"),
        ("named", "return new[] { 1.0m }.Contains(1.00m, EqualityComparer<decimal>.Default) + \"|\" + new List<double> { double.NaN }.Contains(double.NaN, EqualityComparer<double>.Default);"),
        // C# infers the comparer's type for the element's, whose default asks no IEquatable<T> of a class below it.
        ("a base's, over a class that answers IEquatable alone", "var kept = new Numbered(1); var all = new List<Numbered> { kept }; return all.Contains(new Numbered(1), EqualityComparer<object>.Default) + \"|\" "
            + "+ all.Contains(kept, EqualityComparer<object>.Default) + \"|\" + all.Contains(new Numbered(1), null) + \"|\" + all.Append(new Numbered(1)).Distinct(EqualityComparer<object>.Default).Count();"),
        ("an enum", "return new List<Rank> { Rank.High }.Contains(Rank.High, null) + \"|\" + new List<Rank> { Rank.High }.Contains(Rank.Low, null);"),
        ("a tuple", "return new List<(int, string)> { (1, \"a\") }.Contains((1, \"a\"), null).ToString();"));

    [SkippableFact]
    public void TheStaticForm_IsTheExtension() => SameAsDotNet(
        ("with a comparer", "return Enumerable.Contains(new[] { \"a\" }, \"A\", StringComparer.OrdinalIgnoreCase) + \"|\" + Enumerable.Contains(new List<string> { \"a\" }, \"A\", new Loose());"),
        ("with none", "return Enumerable.Contains(new[] { new Row(1, \"a\") }, new Row(1, \"a\")) + \"|\" + Enumerable.Contains(new HashSet<int> { 1 }, 2) + \"|\" + Enumerable.Contains(\"abc\", 'b');"),
        // A collection is asked its own Contains where no comparer is written, and walked where one is, a null one too.
        ("over a sorted set, by its order", "var jobs = new SortedSet<Job> { new(1, \"a\") }; return Enumerable.Contains(jobs, new Job(1, \"b\")) + \"|\" + Enumerable.Contains(jobs, new Job(1, \"b\"), null) + \"|\" + Enumerable.Contains(jobs, new Job(2, \"a\"));"),
        ("over a set whose element moved", "var one = new Moved { Id = 1 }; var kept = new HashSet<Moved> { one }; one.Id = 2; return Enumerable.Contains(kept, one) + \"|\" + Enumerable.Contains(kept, one, null);"),
        ("its arguments named", "var asked = \"\"; T Ask<T>(string name, T value) { asked += name; return value; } "
            + "var found = Enumerable.Contains(comparer: Ask(\"c\", (IEqualityComparer<string>)new Loose()), value: Ask(\"v\", \"A\"), source: Ask(\"s\", new[] { \"a\" })); return found + asked;"));

    /// <summary>LINQ refuses a null source by its name, and an array's <c>Contains</c>, which C# binds to a span's, finds nothing in none.</summary>
    [SkippableFact]
    public void ANullSource_IsReadAsTheOverloadReadsIt() => SameAsDotNet(
        ("a list", "List<string> none = null!; try { return none.Contains(\"a\", new Loose()).ToString(); } catch (ArgumentNullException e) { return e.Message; }"),
        ("a list, in the static form", "List<string> none = null!; try { return Enumerable.Contains(none, \"a\").ToString(); } catch (ArgumentNullException e) { return e.Message; }"),
        ("an array", "string[] none = null!; return none.Contains(\"a\", new Loose()).ToString();"),
        ("an array behind a ?.", "string[]? none = null; string[]? some = [\"a\"]; return (none?.Contains(\"A\", StringComparer.OrdinalIgnoreCase) == null) + \"|\" + some?.Contains(\"A\", StringComparer.OrdinalIgnoreCase) + \"|\" + some?.Contains(\"b\", EqualityComparer<string>.Create((a, b) => a?.Length == b?.Length));"),
        ("behind a ?.", "List<string>? none = null; List<string>? some = new() { \"a\" }; return (none?.Contains(\"A\", new Loose()) == null) + \"|\" + some?.Contains(\"A\", new Loose());"));
}
