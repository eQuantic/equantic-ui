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

        public static class Search
        {
            public static bool Has<T>(IEnumerable<T> source, T value, IEqualityComparer<T>? comparer = null) => source.Contains(value, comparer);
        }
        """;

    private static void SameAsDotNet(params (string Name, string Statements)[] cases) => ModuleGraph.AssertSameAsDotNet(Types, false, cases);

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
        ("an enum", "return new List<Rank> { Rank.High }.Contains(Rank.High, null) + \"|\" + new List<Rank> { Rank.High }.Contains(Rank.Low, null);"),
        ("a tuple", "return new List<(int, string)> { (1, \"a\") }.Contains((1, \"a\"), null).ToString();"));

    [SkippableFact]
    public void TheStaticForm_IsTheExtension() => SameAsDotNet(
        ("with a comparer", "return Enumerable.Contains(new[] { \"a\" }, \"A\", StringComparer.OrdinalIgnoreCase) + \"|\" + Enumerable.Contains(new List<string> { \"a\" }, \"A\", new Loose());"),
        ("with none", "return Enumerable.Contains(new[] { new Row(1, \"a\") }, new Row(1, \"a\")) + \"|\" + Enumerable.Contains(new HashSet<int> { 1 }, 2) + \"|\" + Enumerable.Contains(\"abc\", 'b');"),
        ("its arguments named", "var asked = \"\"; T Ask<T>(string name, T value) { asked += name; return value; } "
            + "var found = Enumerable.Contains(comparer: Ask(\"c\", (IEqualityComparer<string>)new Loose()), value: Ask(\"v\", \"A\"), source: Ask(\"s\", new[] { \"a\" })); return found + asked;"));

    /// <summary>LINQ refuses a null source by its name, and an array's <c>Contains</c>, which C# binds to a span's, finds nothing in none.</summary>
    [SkippableFact]
    public void ANullSource_IsReadAsTheOverloadReadsIt() => SameAsDotNet(
        ("a list", "List<string> none = null!; try { return none.Contains(\"a\", new Loose()).ToString(); } catch (ArgumentNullException e) { return e.Message; }"),
        ("a list, in the static form", "List<string> none = null!; try { return Enumerable.Contains(none, \"a\").ToString(); } catch (ArgumentNullException e) { return e.Message; }"),
        ("an array", "string[] none = null!; return none.Contains(\"a\", new Loose()).ToString();"),
        ("behind a ?.", "List<string>? none = null; List<string>? some = new() { \"a\" }; return (none?.Contains(\"A\", new Loose()) == null) + \"|\" + some?.Contains(\"A\", new Loose());"));
}
