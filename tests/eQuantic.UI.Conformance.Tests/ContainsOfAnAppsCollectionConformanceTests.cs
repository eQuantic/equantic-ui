using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// <c>Contains</c> over a collection of the app's own, held as an interface, and over a sequence that is null, executed on both sides
/// (#3315). The browser walked the collection by its elements' equality, so the <c>Contains</c> its class writes was never asked, and a
/// null sequence held nothing.
/// </summary>
public class ContainsOfAnAppsCollectionConformanceTests
{
    private const string Types = """
        #nullable enable
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        // Holds 1 and 2, and says it contains 42 alone: what it is asked shows in the answer.
        public class Bag : ICollection<int>
        {
            public static int Asked, Walked;
            public int Count => 2;
            public bool IsReadOnly => false;
            public virtual bool Contains(int item) { Asked++; return item == 42; }
            public void Add(int item) { }
            public void Clear() { }
            public bool Remove(int item) => false;
            public void CopyTo(int[] array, int at) { array[at] = 1; array[at + 1] = 2; }
            public IEnumerator<int> GetEnumerator() { Walked++; yield return 1; yield return 2; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public sealed class OddBag : Bag { public override bool Contains(int item) => item % 2 == 1; }

        public sealed class Row(params int[] cells) : IList<int>, IReadOnlyList<int>
        {
            public int this[int at] { get => cells[at]; set => cells[at] = value; }
            public int Count => cells.Length;
            public bool IsReadOnly => false;
            bool ICollection<int>.Contains(int item) => item == 42;
            public string Contains(string text) => text + "!";
            public int IndexOf(int item) => -1;
            public void Insert(int at, int item) { }
            public void RemoveAt(int at) { }
            public void Add(int item) { }
            public void Clear() { }
            public bool Remove(int item) => false;
            public void CopyTo(int[] array, int at) { }
            public IEnumerator<int> GetEnumerator() { foreach (var cell in cells) yield return cell; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        // Counts and is walked, and is no ICollection: LINQ never asks its Contains.
        public sealed class Shelf : IReadOnlyCollection<int>
        {
            public int Count => 2;
            public bool Contains(int item) => item == 42;
            public IEnumerator<int> GetEnumerator() { yield return 1; yield return 2; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public sealed record Card(int Rank, string Name) : IComparable<Card> { public int CompareTo(Card? other) => Rank.CompareTo(other?.Rank); }

        public static class Search
        {
            public static bool Has<T>(IEnumerable<T> source, T value) => source.Contains(value);
            public static bool Holds<TSource, T>(TSource source, T value) where TSource : ICollection<T> => source.Contains(value);
            public static string Told(Func<bool> ask) { try { return ask().ToString(); } catch (Exception e) { return e.GetType().Name + ": " + e.Message; } }
        }
        """;

    private static void SameAsDotNet(params (string Name, string Statements)[] cases) => ModuleGraph.AssertSameAsDotNet(Types, false, cases);

    private const string Count = " + \"|\" + Bag.Asked + \"|\" + Bag.Walked;";

    [SkippableFact]
    public void ACollectionOfTheApps_AnswersByItsOwnContains() => SameAsDotNet(
        ("held as ICollection", "Bag.Asked = Bag.Walked = 0; ICollection<int> held = new Bag(); return held.Contains(42) + \"|\" + held.Contains(1)" + Count),
        ("held as IEnumerable", "Bag.Asked = Bag.Walked = 0; IEnumerable<int> held = new Bag(); return held.Contains(42) + \"|\" + held.Contains(1)" + Count),
        ("LINQ's static form", "Bag.Asked = Bag.Walked = 0; var bag = new Bag(); return Enumerable.Contains(bag, 42) + \"|\" + Enumerable.Contains(value: 1, source: bag)" + Count),
        ("the class itself", "Bag.Asked = Bag.Walked = 0; var bag = new Bag(); return bag.Contains(42) + \"|\" + bag.Contains(1)" + Count),
        ("an override", "ICollection<int> held = new OddBag(); return held.Contains(3) + \"|\" + held.Contains(2) + \"|\" + new OddBag().AsEnumerable().Contains(3);"),
        ("a list's face, its Contains explicit", "IList<int> held = new Row(1, 2); return held.Contains(42) + \"|\" + held.Contains(1);"),
        ("a read-only list's face", "IReadOnlyList<int> held = new Row(1, 2); return held.Contains(42) + \"|\" + held.Contains(1);"),
        ("beside a public Contains of its own", "var row = new Row(1, 2); return row.Contains(\"a\") + \"|\" + ((ICollection<int>)row).Contains(42);"),
        ("behind a guard", "ICollection<int>? held = new Bag(); ICollection<int>? none = null; return held?.Contains(42) + \"|\" + (none?.Contains(42) == null);"),
        ("in generic code", "return Search.Has(new Bag(), 42) + \"|\" + Search.Holds<Bag, int>(new Bag(), 42) + \"|\" + Search.Holds<List<int>, int>(new List<int> { 1 }, 1);"),
        ("a predicate of another query", "ICollection<int> held = new Bag(); return string.Join(\",\", new[] { 1, 42 }.Where(held.Contains)) + \"|\" + string.Join(\",\", new[] { 1, 42 }.Where(x => held.Contains(x)));"));

    /// <summary>One that is no collection is walked, whatever members it has, and so is any handed a comparer.</summary>
    [SkippableFact]
    public void AnyOther_IsWalked() => SameAsDotNet(
        ("a read-only collection", "IReadOnlyCollection<int> held = new Shelf(); return held.Contains(42) + \"|\" + held.Contains(1);"),
        ("with a comparer", "Bag.Asked = Bag.Walked = 0; return new Bag().Contains(1, null) + \"|\" + new Bag().Contains(42, EqualityComparer<int>.Default)" + Count),
        ("what an intersection reads", "Bag.Asked = 0; return string.Join(\",\", new[] { 1, 42 }.Intersect(new Bag())) + \"|\" + Bag.Asked;"));

    /// <summary>The runtime's own collections, each by the equality or the order it finds by.</summary>
    [SkippableFact]
    public void ACollectionOfDotNets_AnswersAsItFinds() => SameAsDotNet(
        ("a list, an array and a set", "IReadOnlyCollection<int>[] held = [new List<int> { 1 }, new[] { 1 }, new HashSet<int> { 1 }, new Queue<int>([1]), new Stack<int>([1]), new LinkedList<int>([1])]; "
            + "return string.Join(\",\", held.Select(each => each.Contains(1) + \"/\" + each.Contains(2)));"),
        ("a sorted set, by its order", "ICollection<Card> held = new SortedSet<Card> { new(1, \"a\") }; return held.Contains(new Card(1, \"b\")) + \"|\" + held.Contains(new Card(2, \"a\"));"),
        ("a dictionary's pairs", "ICollection<KeyValuePair<string, int>> held = new Dictionary<string, int> { [\"a\"] = 1 }; return held.Contains(new(\"a\", 1)) + \"|\" + held.Contains(new(\"a\", 2));"),
        ("a list's records", "IList<Card> held = new List<Card> { new(1, \"a\") }; return held.Contains(new Card(1, \"a\")) + \"|\" + held.Contains(new Card(1, \"b\"));"));

    [SkippableFact]
    public void ANullOne_IsRefusedAsDotNetRefusesIt() => SameAsDotNet(
        ("a sequence", "IEnumerable<int>? none = null; return Search.Told(() => none!.Contains(1));"),
        ("a read-only collection", "IReadOnlyCollection<int>? none = null; return Search.Told(() => none!.Contains(1));"),
        ("LINQ's static form", "return Search.Told(() => Enumerable.Contains(null!, 1));"),
        ("a collection", "ICollection<int>? none = null; return Search.Told(() => none!.Contains(1)).Split(':')[0];"),
        ("a list", "List<int>? none = null; return Search.Told(() => none!.Contains(1)).Split(':')[0];"),
        ("an array, which a span of nothing is", "int[]? none = null; return Search.Told(() => none!.Contains(1));"),
        ("an array of records", "Card[]? none = null; return Search.Told(() => none!.Contains(new Card(1, \"a\")));"),
        ("an array held as a sequence", "IEnumerable<int> none = (int[])null!; return Search.Told(() => none.Contains(1));"));
}
