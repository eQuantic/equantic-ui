using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What an ordering, a <c>MinBy</c> and a <c>MaxBy</c> read and how they compare, executed on both sides. Each key is read
/// once an element, in .NET's order (#2767): the browser read it at every comparison, so a shuffle gave some orders more
/// often than others. The keys compare as their type does and by the comparer the call is handed (#2991): the browser
/// compared every key by <c>&lt;</c>, and dropped the comparer.
/// </summary>
public class OrderingConformanceTests
{
    private const string Types = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public enum Rank { Low, High, Average }

        [Flags]
        public enum Tags { None = 0, New = 1, Sale = 2 }

        public sealed record Row(string? Name, Rank Rank, double Size, decimal Price, int N);

        public sealed record Weight(int N) : IComparable<Weight>
        {
            public int CompareTo(Weight? other) => other is null ? 1 : N.CompareTo(other.N);
        }

        public abstract record Size;

        public sealed record Mm(int V) : Size, IComparable
        {
            public int CompareTo(object? other) => V.CompareTo(((Mm)other!).V);
        }

        public sealed record Inch(int V) : Size, IComparable
        {
            public int CompareTo(object? other) => other is Inch inch ? V.CompareTo(inch.V) : 1;
        }

        public sealed record Bare(int V) : Size;

        public sealed record Alike(int V) : Size, IComparable<Alike>
        {
            public int CompareTo(Alike? other) => V.CompareTo(other!.V);
        }

        public sealed record Named(int V) : Size
        {
            public int CompareTo(object? other) => V.CompareTo(((Named)other!).V);
        }

        public record struct Spot(int X);

        // Each writes its CompareTo as an explicit member of the interface, which .NET's default comparer asks (#3283).
        public sealed class Told(int given) : IComparable<Told>
        {
            public int N => given;
            int IComparable<Told>.CompareTo(Told? other) => other is null ? 1 : N.CompareTo(other.N);
        }

        public sealed record ToldRecord(int N) : IComparable<ToldRecord>
        {
            int IComparable<ToldRecord>.CompareTo(ToldRecord? other) => other is null ? 1 : N.CompareTo(other.N);
        }

        public readonly struct ToldStruct(int given) : IComparable<ToldStruct>
        {
            public int N => given;
            int IComparable<ToldStruct>.CompareTo(ToldStruct other) => N.CompareTo(other.N);
        }

        public class ToldBase(int given) : IComparable<ToldBase>
        {
            public int N => given;
            int IComparable<ToldBase>.CompareTo(ToldBase? other) => other is null ? 1 : N.CompareTo(other.N);
        }

        public sealed class ToldByItsBase(int given) : ToldBase(given) { }

        public sealed class ToldToAnObject(int given) : IComparable
        {
            public int N => given;
            int IComparable.CompareTo(object? other) => other is ToldToAnObject told ? N.CompareTo(told.N) : 1;
        }

        public interface IRanked<TSelf> : IComparable<TSelf> where TSelf : IRanked<TSelf>
        {
            int N { get; }
            int IComparable<TSelf>.CompareTo(TSelf? other) => other is null ? 1 : N.CompareTo(other.N);
        }

        public sealed class ToldByAnInterface(int given) : IRanked<ToldByAnInterface> { public int N => given; }

        // Each compares itself with ANOTHER type, which orders no two of its own.
        public sealed record Kelvin(int N);
        public sealed record Celsius(int N) : IComparable<Kelvin> { int IComparable<Kelvin>.CompareTo(Kelvin? other) => N.CompareTo(other!.N); }
        public sealed record Rankine(int N) : IComparable<Kelvin> { public int CompareTo(Kelvin? other) => N.CompareTo(other!.N); }

        // An interface whose values compare with each other, and one that says nothing of an order.
        public interface IShape : IComparable<IShape> { int N { get; } }
        public sealed class Square(int given) : IShape { public int N => given; int IComparable<IShape>.CompareTo(IShape? other) => N.CompareTo(other!.N); }
        public sealed class Round(int given) : IShape { public int N => given; public int CompareTo(IShape? other) => N.CompareTo(other!.N); }
        public interface IPlain { int N { get; } }
        public sealed class Told2(int given) : IPlain, IComparable { public int N => given; int IComparable.CompareTo(object? other) => N.CompareTo(((IPlain)other!).N); }
        public sealed class Untold(int given) : IPlain { public int N => given; }

        public interface IAny : IComparable<object> { int N { get; } }
        public sealed class Whole(int given) : IAny { public int N => given; public int CompareTo(object? other) => N.CompareTo(((IAny)other!).N); }

        public sealed class Box { }

        public sealed record Backwards : IComparer<int>
        {
            public int Compare(int a, int b) => b - a;
        }

        public sealed class Shelf
        {
            private readonly IOrderedEnumerable<Row> _rows = Data.Rows().OrderBy(row => row.N % 2);

            public string Refined() => Data.Of(_rows.ThenByDescending(row => row.N)) + "|" + Data.Of(_rows);
        }

        public static class Data
        {
            public static string Log = "";

            public static Row[] Rows() => new[]
            {
                new Row("b", Rank.Average, 2, 10m, 1), new Row("B", Rank.High, double.NaN, 9m, 2),
                new Row(null, Rank.Low, 1, 9.0m, 3), new Row("a", Rank.High, -1, 1.5m, 4),
            };

            public static string Of(IEnumerable<Row> rows) => string.Join(",", rows.Select(row => row.N));

            public static int Read(string key, int n) { Log += key + n; return n; }

            public static string Reads<T>(Func<int[], T> run) { Log = ""; var answer = run(new[] { 3, 1, 2 }); return Log + "|" + answer; }
        }
        """;

    private static void SameAsDotNet(params (string Name, string Body)[] cases)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types, true, cases);
    }

    /// <summary>How many times a key is read, and in which order: every element's first key, then every element's second,
    /// and only what an operator that takes one element needs.</summary>
    [SkippableFact]
    public void AKey_IsReadOnceAnElement_InDotNetsOrder() => SameAsDotNet(
        ("the whole order", "return Data.Reads(xs => string.Join(\",\", xs.OrderBy(x => Data.Read(\"a\", x)).ThenBy(x => Data.Read(\"b\", x))));"),
        ("the first", "return Data.Reads(xs => xs.OrderBy(x => Data.Read(\"a\", x)).ThenBy(x => Data.Read(\"b\", x)).First());"),
        ("the last", "return Data.Reads(xs => xs.OrderBy(x => Data.Read(\"a\", x)).ThenBy(x => Data.Read(\"b\", x)).Last());"),
        ("the first that passes", "return Data.Reads(xs => xs.OrderBy(x => Data.Read(\"a\", x)).First(x => x > 1));"),
        ("one of them", "return Data.Reads(xs => xs.OrderBy(x => Data.Read(\"a\", x)).ElementAt(1));"),
        ("the first two", "return Data.Reads(xs => string.Join(\",\", xs.OrderBy(x => Data.Read(\"a\", x)).Take(2)));"),
        ("the last of the first two", "return Data.Reads(xs => xs.OrderBy(x => Data.Read(\"a\", x)).Take(2).Last());"),
        ("the last of more than there are", "return Data.Reads(xs => xs.OrderBy(x => Data.Read(\"a\", x)).ThenBy(x => Data.Read(\"b\", x)).Take(9).Last());"),
        ("the first of the first one", "return Data.Reads(xs => xs.OrderBy(x => Data.Read(\"a\", x)).ThenBy(x => Data.Read(\"b\", x)).Take(1).First());"),
        ("the first after one", "return Data.Reads(xs => xs.OrderBy(x => Data.Read(\"a\", x)).Skip(1).First());"),
        ("one of a page", "return Data.Reads(xs => xs.OrderBy(x => Data.Read(\"a\", x)).Skip(1).Take(1).ElementAt(0));"),
        ("a page past the end", "return Data.Reads(xs => string.Join(\",\", xs.OrderBy(x => Data.Read(\"a\", x)).Skip(3).Take(2)));"),
        ("all of one, none of it skipped", "return Data.Reads(xs => string.Join(\",\", xs.Take(1).OrderBy(x => Data.Read(\"a\", x)).Skip(0)));"),
        ("all of them, none of it skipped", "return Data.Reads(xs => string.Join(\",\", xs.OrderBy(x => Data.Read(\"a\", x)).Skip(-1)));"),
        ("none of them", "return Data.Reads(xs => string.Join(\",\", xs.OrderBy(x => Data.Read(\"a\", x)).Take(0)));"),
        ("how many of the first two", "return Data.Reads(xs => xs.OrderBy(x => Data.Read(\"a\", x)).Take(2).Count());"),
        ("how many after one, of a query", "return Data.Reads(xs => xs.Where(x => Data.Read(\"w\", x) > 0).OrderBy(x => Data.Read(\"a\", x)).Skip(1).Count());"),
        ("whether a query has one", "return Data.Reads(xs => xs.Where(x => Data.Read(\"w\", x) > 0).OrderBy(x => Data.Read(\"a\", x)).Any());"),
        ("how many", "return Data.Reads(xs => xs.OrderBy(x => Data.Read(\"a\", x)).Count());"),
        ("whether there is one", "return Data.Reads(xs => xs.OrderBy(x => Data.Read(\"a\", x)).Any());"),
        ("an ordering of an ordering", "return Data.Reads(xs => string.Join(\",\", xs.OrderBy(x => Data.Read(\"a\", x)).OrderBy(x => Data.Read(\"b\", x))));"),
        ("a source that is a query", "return Data.Reads(xs => xs.Where(x => Data.Read(\"w\", x) > 0).OrderBy(x => Data.Read(\"a\", x)).First());"),
        ("walked twice", "return Data.Reads(xs => { var q = xs.OrderBy(x => Data.Read(\"a\", x)); return q.First() + q.Last(); });"),
        ("the least", "return Data.Reads(xs => xs.MinBy(x => Data.Read(\"a\", x)));"),
        ("the greatest", "return Data.Reads(xs => xs.MaxBy(x => Data.Read(\"a\", x)));"));

    /// <summary>The type of the key says how it compares, as it does to <c>Max</c> and to a sorted collection.</summary>
    [SkippableFact]
    public void AKey_OrdersAsItsTypeDoes() => SameAsDotNet(
        ("a string", "return Data.Of(Data.Rows().OrderBy(r => r.Name));"),
        ("a string, descending", "return Data.Of(Data.Rows().OrderByDescending(r => r.Name));"),
        ("a decimal", "return Data.Of(Data.Rows().OrderBy(r => r.Price));"),
        ("an enum", "return Data.Of(Data.Rows().OrderBy(r => r.Rank));"),
        ("an enum, then a string", "return Data.Of(Data.Rows().OrderBy(r => r.Rank).ThenBy(r => r.Name));"),
        ("an enum, then a string descending", "return Data.Of(Data.Rows().OrderBy(r => r.Rank).ThenByDescending(r => r.Name));"),
        ("a double with a NaN", "return Data.Of(Data.Rows().OrderBy(r => r.Size));"),
        ("an int that may be null", "return string.Join(\",\", new int?[] { 3, null, -1 }.OrderBy(x => x));"),
        ("a tuple", "return string.Join(\"|\", new[] { (10, \"a\"), (9, \"b\"), (9, \"B\") }.OrderBy(t => t));"),
        ("a Guid", "return string.Join(\"|\", new[] { new Guid(\"0000000a-0000-0000-0000-000000000000\"), new Guid(\"00000001-0000-0000-0000-000000000000\") }.OrderBy(g => g));"),
        ("two Guids compared", "var less = new Guid(\"7fffffff-0000-0000-0000-000000000000\"); var more = new Guid(\"80000000-0000-0000-0000-000000000000\"); return Math.Sign(less.CompareTo(more)) + \"|\" + Math.Sign(more.CompareTo(less)) + \"|\" + less.CompareTo(less);"),
        ("a date", "return string.Join(\",\", new[] { new DateTime(2026, 10, 1), new DateTime(2026, 9, 1), new DateTime(2025, 12, 1) }.OrderBy(d => d).Select(d => d.Year * 100 + d.Month));"),
        ("a span", "return string.Join(\",\", new[] { TimeSpan.FromHours(10), TimeSpan.FromHours(9), TimeSpan.FromHours(-1) }.OrderBy(s => s).Select(s => s.TotalHours));"),
        ("a long", "return string.Join(\",\", new[] { 9007199254740993, 9007199254740992, -1 }.OrderBy(n => n));"),
        ("flags", "return string.Join(\",\", new[] { Tags.New | Tags.Sale, Tags.Sale, Tags.None, Tags.New }.OrderBy(t => t).Select(t => (int)t));"),
        ("an enum that may be null", "return string.Join(\",\", new Rank?[] { Rank.Average, null, Rank.High, Rank.Low }.OrderBy(r => r).Select(r => r is null ? \"-\" : r.ToString()));"),
        ("the first, the second key descending", "return Data.Rows().OrderBy(r => r.Rank).ThenByDescending(r => r.N).Skip(1).First().N + \"|\" + Data.Rows().OrderBy(r => r.N % 2).ThenByDescending(r => r.N).First().N;"),
        ("the last, the second key descending", "return Data.Rows().OrderBy(r => r.N % 2).ThenByDescending(r => r.N).Last().N.ToString();"),
        ("a tuple held as a comparable", "Func<Row, IComparable> key = r => (r.N % 2, r.Name); return Data.Of(Data.Rows().OrderBy(key));"),
        ("a tuple held as an object", "return Data.Of(Data.Rows().OrderByDescending(r => (object)(r.Price, r.N)));"),
        ("a comparable of the app's", "return string.Join(\",\", new[] { new Weight(3), new Weight(1) }.OrderBy(w => w).Select(w => w.N));"),
        ("a key held as an object", "return Data.Of(Data.Rows().OrderBy(r => (object)r.Price));"),
        ("an enum held as an Enum", "Func<Row, Enum> key = r => r.Rank; return Data.Of(Data.Rows().OrderBy(key));"),
        ("a text held as a sequence", "Func<Row, IEnumerable<char>?> key = r => r.Name; return Data.Of(Data.Rows().OrderBy(key));"),
        ("a comparable held as its base", "return string.Join(\",\", new Size[] { new Mm(3), new Mm(1), new Mm(2) }.OrderBy(size => size).Select(size => ((Mm)size).V));"),
        ("a list of them, sorted", "var sizes = new List<Size> { new Mm(3), new Mm(1), new Mm(2) }; sizes.Sort(); return string.Join(\",\", sizes.Select(size => ((Mm)size).V));"),
        ("one with no order beside one that has it", "return string.Join(\",\", new Size[] { new Inch(3), new Bare(0), new Inch(1) }.OrderBy(size => size).Select(size => size is Inch inch ? inch.V : 0));"),
        ("the least of them", "return ((Mm)new Size[] { new Mm(3), new Mm(1), new Mm(2) }.MinBy(size => size)!).V.ToString();"),
        ("strings of their own", "return string.Join(\",\", new[] { \"b\", \"B\", \"a\", \"C\" }.Order());"),
        ("strings of their own, descending", "return string.Join(\",\", new[] { \"b\", \"B\", \"a\", \"C\" }.OrderDescending());"),
        ("enums of their own", "return string.Join(\",\", new[] { Rank.High, Rank.Average, Rank.Low }.Order());"),
        ("a query's orderby", "return string.Join(\",\", from x in new[] { \"b\", \"B\", \"a\" } orderby x select x);"),
        ("a query's orderby, two keys", "return Data.Of(from r in Data.Rows() orderby r.Rank descending, r.Name select r);"),
        ("the least string", "return Data.Rows().MinBy(r => r.Name)!.N.ToString();"),
        ("the greatest enum", "return Data.Rows().MaxBy(r => r.Rank)!.N.ToString();"),
        ("the least with a NaN", "return Data.Rows().MinBy(r => r.Size)!.N.ToString();"),
        ("the greatest with a NaN", "return Data.Rows().MaxBy(r => r.Size)!.N.ToString();"),
        ("the first of two equal", "return Data.Rows().MaxBy(r => r.Rank == Rank.High)!.N.ToString();"),
        ("the least of none", "return new Row[0].MinBy(r => r.N) is null ? \"null\" : \"some\";"),
        ("the least of no number", "try { return new int[0].MinBy(r => r).ToString(); } catch (InvalidOperationException e) { return e.Message; }"),
        ("the least of none, of a struct a type parameter names", "T Least<T>(IEnumerable<T> xs, Func<T, int> key) where T : struct => xs.MinBy(key); try { return Least(new int[0], x => x).ToString(); } catch (InvalidOperationException e) { return e.Message; }"),
        ("the least of none, of a class a type parameter names", "T? Least<T>(IEnumerable<T> xs, Func<T, int> key) where T : class => xs.MinBy(key); return Least(new Row[0], r => r.N) is null ? \"null\" : \"some\";"));

    /// <summary>
    /// A <c>CompareTo</c> written as an explicit member of the interface is the one .NET's default comparer asks, so its type
    /// orders wherever one with a public <c>CompareTo</c> does. The sorted collections took every value of it as equal and kept one.
    /// </summary>
    [SkippableTheory]
    [InlineData("Told")]
    [InlineData("ToldRecord")]
    [InlineData("ToldStruct")]
    [InlineData("ToldByItsBase")]
    [InlineData("ToldToAnObject")]
    [InlineData("ToldByAnInterface")]
    public void AnExplicitCompareTo_OrdersItsType(string type) => SameAsDotNet([.. new (string Name, string Body)[]
    {
        ("ordered by", "return string.Join(\",\", Three().OrderBy(x => x).Select(x => x.N));"),
        ("in order", "return string.Join(\",\", Three().Order().Select(x => x.N)) + \"|\" + string.Join(\",\", Three().OrderDescending().Select(x => x.N));"),
        ("the least and the greatest", "return Three().MinBy(x => x)!.N + \"|\" + Three().Max()!.N;"),
        ("a list, sorted and searched", "var list = Three().ToList(); list.Sort(); return string.Join(\",\", list.Select(x => x.N)) + \"|\" + list.BinarySearch(new #(2));"),
        ("a sorted set", "var set = new SortedSet<#>(Three()); return set.Count + \"|\" + string.Join(\",\", set.Select(x => x.N)) + \"|\" + set.Contains(new #(2));"),
        ("a sorted set, added to", "var set = new SortedSet<#>(); foreach (var x in Three()) set.Add(x); return string.Join(\",\", set.Select(x => x.N)) + \"|\" + set.Add(new #(3));"),
        ("a sorted set, from a collection expression", "SortedSet<#> set = [.. Three()]; return string.Join(\",\", set.Select(x => x.N));"),
        ("a sorted dictionary", "var held = new SortedDictionary<#, string>(); foreach (var x in Three()) held[x] = \"v\" + x.N; return string.Join(\",\", held.Values) + \"|\" + held[new #(2)];"),
        ("a sorted list", "var held = new SortedList<#, int>(); foreach (var x in Three()) held.Add(x, x.N); return string.Join(\",\", held.Values);"),
        ("a tuple of it", "return string.Join(\",\", Three().Select(x => (1, x)).Order().Select(x => x.Item2.N));"),
    }.Select(one => (one.Name, $"#[] Three() => new[] {{ new #(3), new #(1), new #(2) }}; {one.Body}".Replace("#", type)))]);

    /// <summary>A sorted collection of a type .NET cannot compare throws once two of its values are, where it kept the first alone.</summary>
    [SkippableFact]
    public void ASortedCollectionOfWhatDoesNotCompare_Throws() => SameAsDotNet(
        ("a set of one", "var set = new SortedSet<Bare> { new Bare(1) }; return set.Count.ToString();"),
        ("a set of two", "var set = new SortedSet<Bare> { new Bare(1) }; try { set.Add(new Bare(2)); return set.Count.ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("a set of two structs", "var set = new SortedSet<Spot> { new Spot(1) }; try { set.Add(new Spot(2)); return set.Count.ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("a dictionary", "var held = new SortedDictionary<Bare, int> { [new Bare(1)] = 1 }; try { held[new Bare(2)] = 2; return held.Count.ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("a list of lists", "var set = new SortedSet<List<int>> { new List<int> { 1 } }; try { set.Add(new List<int> { 2 }); return set.Count.ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("a struct beside itself", "var s = new Spot(1); var set = new SortedSet<Spot> { s }; try { return set.Add(s).ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("a struct, looked for", "var s = new Spot(1); var set = new SortedSet<Spot>(); var none = set.Contains(s); set.Add(s); try { return none + \"|\" + set.Contains(s); } catch (ArgumentException e) { return none + e.Message; }"),
        ("a struct as a key", "var s = new Spot(1); var held = new SortedDictionary<Spot, int>(); held[s] = 1; try { return held[s].ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("a nullable struct", "var set = new SortedSet<Spot?> { null, null }; var many = set.Count; set.Add(new Spot(1)); try { set.Add(new Spot(2)); return many + \"|\" + set.Count; } catch (ArgumentException e) { return many + e.Message; }"),
        ("a class beside itself", "var one = new Bare(1); var set = new SortedSet<Bare> { one }; return set.Add(one) + \"|\" + set.Contains(one);"),
        ("a tuple, tied", "var set = new SortedSet<(int, Bare)> { (2, new Bare(1)), (1, new Bare(1)) }; var first = set.Min.Item1; try { set.Add((1, new Bare(2))); return first + \"|\" + set.Count; } catch (ArgumentException e) { return first + e.Message; }"),
        ("a collection expression", "try { SortedSet<Bare> set = [new Bare(1), new Bare(2)]; return set.Count.ToString(); } catch (InvalidOperationException e) { return \"sorted: \" + e.Message; } catch (ArgumentException e) { return \"added: \" + e.Message; }"),
        ("a copy", "try { var set = new SortedSet<Bare>(new[] { new Bare(1), new Bare(2) }); return set.Count.ToString(); } catch (InvalidOperationException e) { return \"sorted: \" + e.Message; } catch (ArgumentException e) { return \"added: \" + e.Message; }"),
        ("one asked for by its comparer", "var set = new SortedSet<Bare>(Comparer<Bare>.Default) { new Bare(1) }; try { set.Add(new Bare(2)); return set.Count.ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("a base, one derived from it comparing", "var set = new SortedSet<Size> { new Mm(3), new Mm(1) }; return string.Join(\",\", set.Select(size => ((Mm)size).V));"));

    /// <summary>A <c>SortedList</c> searches an array, and .NET wraps what a comparison throws there, where a set and a dictionary
    /// let it out as it is.</summary>
    [SkippableTheory]
    [InlineData("held.Add(new Bare(2), 2); return \"\";")]
    [InlineData("held[new Bare(2)] = 2; return \"\";")]
    [InlineData("return held[new Bare(2)].ToString();")]
    [InlineData("return held.ContainsKey(new Bare(2)).ToString();")]
    [InlineData("return held.TryGetValue(new Bare(2), out var found).ToString();")]
    [InlineData("return held.Remove(new Bare(2)).ToString();")]
    public void ASortedList_WrapsWhatAComparisonThrows(string use) => SameAsDotNet([.. new[] { "SortedList", "SortedDictionary" }.Select(type =>
        (type, $"var held = new {type}<Bare, int> {{ {{ new Bare(1), 1 }} }}; try {{ {use} }} "
            + "catch (InvalidOperationException e) { return \"wrapped: \" + e.Message; } catch (ArgumentException e) { return \"as it is: \" + e.Message; }"))]);

    /// <summary>A type that compares itself with another one is no comparable type of its own, and .NET throws for two of it. Its
    /// <c>CompareTo</c> was called with one of its own, which answered an order.</summary>
    [SkippableTheory]
    [InlineData("Celsius")]
    [InlineData("Rankine")]
    public void ATypeThatComparesWithAnother_OrdersNoneOfItsOwn(string type) => SameAsDotNet([.. new (string Name, string Body)[]
    {
        ("in order", "return string.Join(\",\", Two().Order().Select(x => x.N));"),
        ("the greatest", "return Two().MaxBy(x => x)!.N.ToString();"),
        ("a list, sorted", "var list = Two().ToList(); list.Sort(); return list[0].N.ToString();"),
        ("a sorted set", "var set = new SortedSet<#>(); foreach (var x in Two()) set.Add(x); return set.Count.ToString();"),
    }.Select(one => (one.Name, ($"#[] Two() => new[] {{ new #(3), new #(1) }}; try {{ {one.Body} }} "
        + "catch (InvalidOperationException e) { return e.Message; } catch (ArgumentException e) { return e.Message; }").Replace("#", type)))]);

    /// <summary>What an interface or an <c>object</c> holds orders by what each value is: by the interface's own order, by the value's
    /// <c>IComparable</c>, and none that has neither, in a sorted collection as in a LINQ ordering.</summary>
    [SkippableFact]
    public void WhatAnInterfaceHolds_OrdersAsEachValueSays() => SameAsDotNet(
        ("an interface with an order", "IShape[] shapes = [new Square(3), new Round(1), new Square(2)]; return string.Join(\",\", shapes.Order().Select(s => s.N)) + \"|\" + shapes.MaxBy(s => s)!.N + \"|\" + string.Join(\",\", new SortedSet<IShape>(shapes).Select(s => s.N));"),
        ("one with none, its values comparing", "var set = new SortedSet<IPlain> { new Told2(3), new Told2(1), new Told2(2) }; return string.Join(\",\", set.Select(p => p.N));"),
        ("one with none, one value comparing", "var set = new SortedSet<IPlain> { new Untold(2) }; set.Add(new Told2(1)); return string.Join(\",\", set.Select(p => p.N));"),
        ("one with none, no value comparing", "var set = new SortedSet<IPlain> { new Untold(2) }; try { set.Add(new Untold(1)); return set.Count.ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("objects that are numbers", "var set = new SortedSet<object> { 10, 9, 1 }; return string.Join(\",\", set);"),
        ("objects of two types", "var set = new SortedSet<object> { 10 }; try { set.Add(\"a\"); return set.Count.ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("an interface that compares with an object", "var set = new SortedSet<IAny> { new Whole(3), new Whole(1), new Whole(2) }; return string.Join(\",\", set.Select(w => w.N));"),
        ("the keys of a dictionary", "var held = new SortedDictionary<object, int> { [\"b\"] = 1, [\"B\"] = 2, [\"a\"] = 3 }; return string.Join(\",\", held.Keys);"));

    /// <summary>A type of the SDK's own that compares is asked by the twin the runtime has of it.</summary>
    [SkippableFact]
    public void ATypeOfTheSdks_OrdersAsItsTwinCompares() => SameAsDotNet(
        ("a cell, in a set", "var set = new SortedSet<eQuantic.UI.Sheet.CellRef> { new(1, 0), new(0, 10), new(0, 9) }; return string.Join(\",\", set.Select(c => c.ToA1()));"),
        ("a cell, a key", "var held = new SortedDictionary<eQuantic.UI.Sheet.CellRef, int> { [new(0, 10)] = 1, [new(0, 9)] = 2 }; return string.Join(\",\", held.Values);"),
        ("a cell, in order", "eQuantic.UI.Sheet.CellRef[] cells = [new(1, 0), new(0, 10), new(0, 9)]; return string.Join(\",\", cells.Order().Select(c => c.ToA1())) + \"|\" + cells.Max().ToA1();"),
        ("a cell, sorted in place", "var cells = new List<eQuantic.UI.Sheet.CellRef> { new(1, 0), new(0, 10), new(0, 9) }; cells.Sort(); return string.Join(\",\", cells.Select(c => c.ToA1()));"),
        ("a position in a text", "var set = new SortedSet<eQuantic.UI.Code.CodePosition> { new(10, 0), new(9, 5), new(9, 12) }; return string.Join(\",\", set.Select(p => p.Line + \":\" + p.Column));"));

    /// <summary>A collection expression adds each element in turn, so of two equal ones the first stays.</summary>
    [SkippableFact]
    public void ACollectionExpression_AddsEachElementInTurn() => SameAsDotNet(
        ("equal decimals", "SortedSet<decimal> set = [1.00m, 2m, 1.0m]; return string.Join(\",\", set);"),
        ("under a cast", "return string.Join(\",\", (SortedSet<string>)[\"b\", \"B\", \"a\"]);"),
        ("a set under a cast", "return ((HashSet<int>)[1, 2, 1]).Count.ToString();"),
        ("a dictionary under a cast", "var held = (Dictionary<string, int>)[]; held[\"a\"] = 1; return held.Count.ToString();"),
        ("equal decimals, spread", "decimal[] more = [3.0m, 1.0m]; SortedSet<decimal> set = [3m, .. more, 1m]; return string.Join(\",\", set);"),
        ("the order it is asked in", "SortedSet<int> set = [5, 1, 4, 2, 3, 7, 6]; var asked = \"\"; set.RemoveWhere(n => { asked += n; return false; }); return asked;"));

    /// <summary>The guards ask the order of a type that wrote it as an explicit member too.</summary>
    [SkippableFact]
    public void AGuardOverAnExplicitCompareTo_AsksIt() => SameAsDotNet(
        ("greater", "try { ArgumentOutOfRangeException.ThrowIfGreaterThan(new Told(3), new Told(2)); return \"none\"; } catch (ArgumentOutOfRangeException) { return \"thrown\"; }"),
        ("not greater", "try { ArgumentOutOfRangeException.ThrowIfGreaterThan(new Told(2), new Told(2)); return \"none\"; } catch (ArgumentOutOfRangeException) { return \"thrown\"; }"));

    /// <summary>A comparer handed to the call is the one that compares.</summary>
    [SkippableFact]
    public void AComparerHanded_IsTheOneThatCompares() => SameAsDotNet(
        ("a string's, whatever its case", "return string.Join(\",\", new[] { \"b\", \"B\", \"a\", \"C\" }.OrderBy(x => x, StringComparer.OrdinalIgnoreCase));"),
        ("a string's, by its code units", "return string.Join(\",\", new[] { \"b\", \"B\", \"a\", \"C\" }.OrderBy(x => x, StringComparer.Ordinal));"),
        ("one a lambda makes", "return string.Join(\",\", new[] { 1, 2, 3 }.OrderBy(x => x, Comparer<int>.Create((a, b) => b - a)));"),
        ("on the second key", "return Data.Of(Data.Rows().OrderBy(r => r.N % 2).ThenBy(r => r.N, Comparer<int>.Create((a, b) => b - a)));"),
        ("one that is null", "IComparer<string>? none = null; return string.Join(\",\", new[] { \"b\", \"B\", \"a\" }.OrderBy(x => x, none));"),
        ("of the elements", "return string.Join(\",\", new[] { 1, 2, 3 }.Order(Comparer<int>.Create((a, b) => b - a)));"),
        ("of a key only a type parameter names", "string Sorted<T, TKey>(T[] items, Func<T, TKey> key, Comparison<TKey> compare) => string.Join(\",\", items.OrderBy(key, Comparer<TKey>.Create(compare)).Select(item => Array.IndexOf(items, item))); "
            + "return Sorted(new[] { Rank.High, Rank.Average, Rank.Low }, rank => rank, (a, b) => (int)a - (int)b);"),
        ("a class of the app's", "string Sorted<T>(T[] items, IComparer<T> compare) => string.Join(\",\", items.OrderBy(x => x, compare)); return Sorted(new[] { 1, 3, 2 }, new Backwards());"),
        ("of the least", "return new[] { 1, 2, 3 }.MinBy(x => x, Comparer<int>.Create((a, b) => b - a)).ToString();"),
        ("one that never says equal, of the first of a descending order", "return new[] { (k: 1, n: \"a\"), (k: 1, n: \"b\") }.OrderByDescending(r => r.k, Comparer<int>.Create((a, b) => a <= b ? -1 : 1)).First().n;"),
        ("one that never says equal, of the last of more than there are", "return new[] { (k: 1, n: \"a\"), (k: 1, n: \"b\") }.OrderByDescending(r => r.k, Comparer<int>.Create((a, b) => a <= b ? -1 : 1)).Take(5).Last().n;"),
        ("one that calls near ones equal, of the last", "return new[] { 1.0, 1.6, 0.3 }.OrderBy(x => x, Comparer<double>.Create((a, b) => Math.Abs(a - b) < 1 ? 0 : a.CompareTo(b))).Last().ToString();"),
        ("one that never says equal, of the last that passes", "return new[] { (k: 1, n: \"a\"), (k: 1, n: \"b\") }.OrderByDescending(r => r.k, Comparer<int>.Create((a, b) => a <= b ? -1 : 1)).Last(r => r.k > 0).n;"));

    /// <summary>An ordering is a value: a <c>ThenBy</c> of one that is held refines it, and leaves the one held as it was.</summary>
    [SkippableFact]
    public void AThenBy_RefinesAnOrderingThatIsHeld() => SameAsDotNet(
        ("a local", "var held = Data.Rows().OrderBy(r => r.N % 2); return Data.Of(held.ThenByDescending(r => r.N)) + \"|\" + Data.Of(held);"),
        ("a field", "return new Shelf().Refined();"),
        ("a parameter", "string Refined(IOrderedEnumerable<Row> rows) => Data.Of(rows.ThenByDescending(r => r.N)); return Refined(Data.Rows().OrderBy(r => r.N % 2));"),
        ("two of one", "var held = Data.Rows().OrderBy(r => r.N % 2); return Data.Of(held.ThenBy(r => r.Name)) + \"|\" + Data.Of(held.ThenByDescending(r => r.Name));"));

    /// <summary>A key .NET cannot compare throws once two of them are compared, and one that throws is not swallowed.</summary>
    [SkippableFact]
    public void AKeyThatDoesNotCompare_Throws() => SameAsDotNet(
        ("a row", "try { return Data.Rows().OrderBy(r => r).First().N.ToString(); } catch (InvalidOperationException e) { return e.Message; } catch (ArgumentException e) { return e.Message; }"),
        ("the whole of them", "try { return Data.Of(Data.Rows().OrderBy(r => r)); } catch (Exception e) { return e is InvalidOperationException ? e.Message : \"another\"; }"),
        ("a part of them", "try { return Data.Of(Data.Rows().OrderBy(r => r).Take(2)); } catch (Exception e) { return e is ArgumentException ? e.Message : \"another\"; }"),
        ("one of them", "try { return Data.Rows().OrderBy(r => r).ElementAt(1).N.ToString(); } catch (Exception e) { return e is ArgumentException ? e.Message : \"another\"; }"),
        ("the only one", "return Data.Rows().Take(1).OrderBy(r => r).First().N.ToString();"),
        ("one object at each", "var one = new Box(); return Data.Of(Data.Rows().OrderBy(r => one).ThenByDescending(r => r.N));"),
        ("one object at each, held as an object", "object one = new Box(); return Data.Of(Data.Rows().OrderBy(r => one).ThenByDescending(r => r.N));"),
        ("no object at all", "Box? none = null; return Data.Of(Data.Rows().OrderBy(r => none).ThenByDescending(r => r.N));"),
        ("one object, and none before it", "var one = new Box(); return Data.Of(Data.Rows().OrderBy(r => r.N > 2 ? null : one));"),
        ("the least by one object", "var one = new Box(); return Data.Rows().MinBy(r => one)!.N.ToString();"),
        ("a list held as an object", "try { return Data.Of(Data.Rows().OrderBy(r => (object)new List<int> { r.N })); } catch (InvalidOperationException e) { return e.Message; }"),
        ("a list held as itself", "try { return Data.Of(Data.Rows().OrderBy(r => new List<int> { r.N })); } catch (InvalidOperationException e) { return e.Message; }"),
        ("the first by a list", "try { return Data.Rows().OrderBy(r => new List<int> { r.N }).First().N.ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("lists, sorted", "var lists = new List<List<int>> { new() { 2 }, new() { 1 } }; try { lists.Sort(); return lists[0][0].ToString(); } catch (InvalidOperationException e) { return e.Message; }"),
        ("arrays, sorted", "var arrays = new[] { new[] { 2 }, new[] { 1 } }; try { Array.Sort(arrays); return arrays[0][0].ToString(); } catch (InvalidOperationException e) { return e.Message; }"),
        ("one that compares with its own type alone, held as its base", "try { return ((Alike)new Size[] { new Alike(3), new Alike(1) }.OrderBy(size => size).First()).V.ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("a list of them, sorted", "var sizes = new List<Size> { new Alike(3), new Alike(1) }; try { sizes.Sort(); return ((Alike)sizes[0]).V.ToString(); } catch (InvalidOperationException e) { return e.Message; }"),
        ("one with a method of that name, held as an object", "try { return new[] { new Named(3), new Named(1) }.OrderBy(named => (object)named).First().V.ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("one object twice, sorted", "var one = new Box(); var boxes = new List<Box> { one, one }; boxes.Sort(); return boxes.Count.ToString();"),
        ("one struct twice, sorted", "var one = new Spot(1); var spots = new List<Spot> { one, one }; try { spots.Sort(); return spots.Count.ToString(); } catch (InvalidOperationException e) { return e.Message; }"),
        ("one struct at each", "var one = new Spot(1); try { return Data.Of(Data.Rows().OrderBy(r => one)); } catch (InvalidOperationException e) { return e.Message; }"),
        ("a list held as a list to read", "Func<Row, IReadOnlyList<int>> key = r => new[] { r.N, 1 }; try { return Data.Of(Data.Rows().OrderBy(key)); } catch (InvalidOperationException e) { return e.Message; }"),
        ("a base whose values do not compare", "Func<Row, Row> key = r => r; try { return Data.Rows().OrderBy(key).First().N.ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("all of them, none of it skipped", "try { return Data.Of(Data.Rows().OrderBy(r => r).Skip(0)); } catch (InvalidOperationException e) { return e.Message; }"),
        ("a selector that throws", "try { return new[] { 2, 1 }.OrderBy(x => x == 1 ? throw new InvalidOperationException(\"no key\") : x).First().ToString(); } catch (InvalidOperationException e) { return e.Message; }"));

    /// <summary>
    /// The six orders of three items come out evenly from a shuffle, six thousand times over: a thousand each, and one far
    /// from it on either side fails. The browser gave some of them near twice the others.
    /// </summary>
    [SkippableTheory]
    [InlineData("xs.OrderBy(_ => Random.Shared.Next())")]
    [InlineData("xs.OrderBy(_ => Random.Shared.NextDouble())")]
    [InlineData("xs.OrderBy(_ => Guid.NewGuid())")]
    [InlineData("xs.OrderBy(_ => 0).ThenBy(_ => Random.Shared.Next())")]
    public void AShuffle_GivesEachOrderAnEvenShare(string shuffled)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(
            "var xs = new[] { 1, 2, 3 }; var seen = new Dictionary<string, int>(); "
            + $"for (var i = 0; i < 6000; i++) {{ var order = string.Join(\",\", {shuffled}); seen[order] = seen.GetValueOrDefault(order) + 1; }} "
            + "return seen.Count + \"|\" + seen.Values.All(count => count > 800 && count < 1200);");
    }

    /// <summary>And each item has an even chance to be the least and the greatest.</summary>
    [SkippableTheory]
    [InlineData("xs.MinBy(_ => Random.Shared.Next())")]
    [InlineData("xs.MaxBy(_ => Guid.NewGuid())")]
    public void ADraw_GivesEachItemAnEvenShare(string drawn)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(
            "var xs = new[] { 1, 2, 3 }; var seen = new Dictionary<int, int>(); "
            + $"for (var i = 0; i < 6000; i++) {{ var one = {drawn}; seen[one] = seen.GetValueOrDefault(one) + 1; }} "
            + "return seen.Count + \"|\" + seen.Values.All(count => count > 1700 && count < 2300);");
    }
}
