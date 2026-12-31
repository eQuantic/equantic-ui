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

        // Holds "a", and says it contains "z" alone.
        public class Words : ICollection<string>
        {
            public int Count => 1;
            public bool IsReadOnly => false;
            public bool Contains(string item) => item == "z";
            public void Add(string item) { }
            public void Clear() { }
            public bool Remove(string item) => false;
            public void CopyTo(string[] array, int at) => array[at] = "a";
            public IEnumerator<string> GetEnumerator() { yield return "a"; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        // A set of its own, which holds 1 and says 42.
        public sealed class Marks : IReadOnlySet<int>
        {
            public int Count => 1;
            public bool Contains(int item) => item == 42;
            public bool IsProperSubsetOf(IEnumerable<int> other) => false;
            public bool IsProperSupersetOf(IEnumerable<int> other) => false;
            public bool IsSubsetOf(IEnumerable<int> other) => false;
            public bool IsSupersetOf(IEnumerable<int> other) => false;
            public bool Overlaps(IEnumerable<int> other) => false;
            public bool SetEquals(IEnumerable<int> other) => false;
            public IEnumerator<int> GetEnumerator() { yield return 1; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        // Holds what it is given, and says it contains the last alone.
        public class Crate<T>(params T[] all) : ICollection<T>
        {
            public int Count => all.Length;
            public bool IsReadOnly => true;
            public bool Contains(T item) => EqualityComparer<T>.Default.Equals(item, all[^1]);
            public void Add(T item) { }
            public void Clear() { }
            public bool Remove(T item) => false;
            public void CopyTo(T[] array, int at) { foreach (var item in all) array[at++] = item; }
            public IEnumerator<T> GetEnumerator() { foreach (var item in all) yield return item; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public sealed record Kept(IEnumerable<object> All);
        public sealed record Card(int Rank, string Name) : IComparable<Card> { public int CompareTo(Card? other) => Rank.CompareTo(other?.Rank); }

        // Says it contains every card.
        public sealed class Hand(params Card[] cards) : IReadOnlyList<Card>, ICollection<Card>
        {
            public Card this[int at] => cards[at];
            public int Count => cards.Length;
            public bool IsReadOnly => true;
            public bool Contains(Card item) => true;
            public void Add(Card item) { }
            public void Clear() { }
            public bool Remove(Card item) => false;
            public void CopyTo(Card[] array, int at) { foreach (var card in cards) array[at++] = card; }
            public IEnumerator<Card> GetEnumerator() { foreach (var card in cards) yield return card; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        // Equal to another by nothing, and by its number where it is asked as an IEquatable alone.
        public sealed class Plain(int id) { public int Id { get; } = id; }
        public sealed class Numbered(int id, string name) : IEquatable<Numbered> { public string Name { get; } = name; public int Id { get; } = id; public bool Equals(Numbered? other) => other?.Id == Id; }

        public static class Search
        {
            public static bool Has<T>(IEnumerable<T> source, T value) => source.Contains(value);
            public static Queue<T> Of<T>(T item) => new([item]);
            public static bool Holds<TSource, T>(TSource source, T value) where TSource : ICollection<T> => source.Contains(value);
            public static string Told(Func<bool> ask) { try { return ask().ToString(); } catch (ArgumentNullException e) { return "ArgumentNullException: " + e.Message; } catch (NullReferenceException) { return "NullReferenceException"; } }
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
        ("a set of the app's", "IReadOnlySet<int> held = new Marks(); return held.Contains(42) + \"|\" + held.Contains(1);"),
        ("in generic code", "return Search.Has(new Bag(), 42) + \"|\" + Search.Holds<Bag, int>(new Bag(), 42) + \"|\" + Search.Holds<List<int>, int>(new List<int> { 1 }, 1);"),
        ("a predicate of another query", "ICollection<int> held = new Bag(); return string.Join(\",\", new[] { 1, 42 }.Where(held.Contains)) + \"|\" + string.Join(\",\", new[] { 1, 42 }.Where(x => held.Contains(x)));"));

    /// <summary>One that is no collection is walked, whatever members it has, and so is any handed a comparer.</summary>
    [SkippableFact]
    public void AnyOther_IsWalked() => SameAsDotNet(
        ("a read-only collection", "IReadOnlyCollection<int> held = new Shelf(); return held.Contains(42) + \"|\" + held.Contains(1);"),
        ("with a comparer", "Bag.Asked = Bag.Walked = 0; return new Bag().Contains(1, null) + \"|\" + new Bag().Contains(42, EqualityComparer<int>.Default)" + Count),
        ("held as a sequence of a base", "IEnumerable<object> held = new Words(); return held.Contains(\"z\") + \"|\" + held.Contains(\"a\");"),
        ("handed on as one", "return Enumerable.Contains<object>(new Words(), \"z\") + \"|\" + Enumerable.Contains<object>(new Words(), \"a\") + \"|\" + new Words().Contains<object>(\"a\");"),
        ("held as a sequence of its own", "IEnumerable<string> held = new Words(); return held.Contains(\"z\") + \"|\" + held.Contains(\"a\");"),
        ("records held as a sequence of a base", "IEnumerable<object> held = new Hand(new Card(1, \"a\")); IEnumerable<Card> own = new Hand(new Card(1, \"a\")); return held.Contains(new Card(1, \"a\")) + \"|\" + held.Contains(new Card(2, \"b\")) + \"|\" + own.Contains(new Card(2, \"b\"));"),
        ("what an intersection and a difference of records read", "IReadOnlyList<Card> hand = new Hand(new Card(1, \"a\")); Card[] all = [new(1, \"a\"), new(2, \"b\")]; return string.Join(\",\", all.Intersect(hand).Select(card => card.Name)) + \"|\" + string.Join(\",\", all.Except(hand).Select(card => card.Name));"),
        ("a string", "IEnumerable<char> held = \"ab\"; return held.Contains('b') + \"|\" + held.Contains('c');"),
        ("a query", "return new[] { 1, 2 }.Where(n => n > 1).Contains(2) + \"|\" + new[] { 1, 2 }.Where(n => n > 1).Contains(1);"),
        ("what an intersection reads", "Bag.Asked = 0; return string.Join(\",\", new[] { 1, 42 }.Intersect(new Bag())) + \"|\" + Bag.Asked;"));

    /// <summary>One of .NET's own, and a generic one of the app's, say nothing of what they hold in the browser, and keep it where C#
    /// hands them on as a sequence of a base, which none is an <c>ICollection&lt;T&gt;</c> of.</summary>
    [SkippableFact]
    public void OneHandedOnAsASequenceOfABase_IsWalked() => SameAsDotNet(
        ("a sorted set, and the same asked as its own", "var set = new SortedSet<Card> { new(1, \"a\") }; IEnumerable<object> held = set; IEnumerable<Card> own = set; "
            + "return held.Contains(new Card(1, \"b\")) + \"|\" + own.Contains(new Card(1, \"b\")) + \"|\" + held.Contains(new Card(1, \"a\"));"),
        ("a sequence of its own first", "IEnumerable<Card> own = new SortedSet<Card> { new(1, \"a\") }; IReadOnlyCollection<object> held = (IReadOnlyCollection<Card>)own; "
            + "return held.Contains(new Card(1, \"b\")) + \"|\" + own.Contains(new Card(1, \"b\"));"),
        ("handed to the call", "var set = new SortedSet<Card> { new(1, \"a\") }; return Enumerable.Contains<object>(set, new Card(1, \"b\")) + \"|\" + set.Contains<object>(new Card(1, \"b\")) + \"|\" + set.Contains(new Card(1, \"b\"));"),
        ("a sorted dictionary's keys", "IEnumerable<object> held = new SortedDictionary<Card, int> { [new(1, \"a\")] = 7 }.Keys; return held.Contains(new Card(1, \"b\")) + \"|\" + held.Contains(new Card(1, \"a\"));"),
        ("a dictionary's keys that answer IEquatable alone", "var all = new Dictionary<Numbered, int> { [new(1, \"a\")] = 7 }; IEnumerable<object> held = all.Keys; IEnumerable<Numbered> own = all.Keys; "
            + "return held.Contains(new Numbered(1, \"z\")) + \"|\" + own.Contains(new Numbered(1, \"z\"));"),
        ("a set of the same", "var set = new HashSet<Numbered> { new(1, \"a\") }; IEnumerable<object> held = set; IEnumerable<Numbered> own = set; "
            + "return held.Contains(new Numbered(1, \"z\")) + \"|\" + own.Contains(new Numbered(1, \"z\"));"),
        ("one a record keeps, which writes its text", "var held = new Kept(new SortedSet<Card> { new(1, \"a\") }); return held.All.Contains(new Card(1, \"b\")) + \"|\" + held.All.Contains(new Card(1, \"a\"));"),
        ("a generic collection of the app's", "var crate = new Crate<string>(\"a\", \"z\"); IEnumerable<object> held = crate; IEnumerable<string> own = crate; "
            + "return held.Contains(\"a\") + \"|\" + own.Contains(\"a\") + \"|\" + own.Contains(\"z\");"),
        ("in generic code asked for the base", "return Search.Has<object>(new Words(), \"z\") + \"|\" + Search.Has<object>(new Words(), \"a\") + \"|\" + Search.Has(new Words(), \"z\") + \"|\" + Search.Has<object>(new Crate<string>(\"a\", \"z\"), \"a\");"));

    /// <summary>The runtime's own collections, each by the equality or the order it finds by.</summary>
    [SkippableFact]
    public void ACollectionOfDotNets_AnswersAsItFinds() => SameAsDotNet(
        ("a list, an array and a set", "IReadOnlyCollection<int>[] held = [new List<int> { 1 }, new[] { 1 }, new HashSet<int> { 1 }, new Queue<int>([1]), new Stack<int>([1]), new LinkedList<int>([1])]; "
            + "return string.Join(\",\", held.Select(each => each.Contains(1) + \"/\" + each.Contains(2)));"),
        ("a sorted set, by its order", "ICollection<Card> held = new SortedSet<Card> { new(1, \"a\") }; return held.Contains(new Card(1, \"b\")) + \"|\" + held.Contains(new Card(2, \"a\"));"),
        ("a dictionary's pairs", "ICollection<KeyValuePair<string, int>> held = new Dictionary<string, int> { [\"a\"] = 1 }; return held.Contains(new(\"a\", 1)) + \"|\" + held.Contains(new(\"a\", 2));"),
        ("a sorted dictionary's pairs, by its order", "ICollection<KeyValuePair<Card, int>> held = new SortedDictionary<Card, int> { [new(1, \"a\")] = 7 }; "
            + "return held.Contains(new(new Card(1, \"b\"), 7)) + \"|\" + held.Contains(new(new Card(1, \"b\"), 8)) + \"|\" + held.Contains(new(new Card(2, \"a\"), 7));"),
        ("a sorted dictionary's keys, by its order", "var sorted = new SortedDictionary<Card, int> { [new(1, \"a\")] = 7 }; ICollection<Card> keys = sorted.Keys; IEnumerable<Card> walked = sorted.Keys; "
            + "return keys.Contains(new Card(1, \"b\")) + \"|\" + walked.Contains(new Card(1, \"b\")) + \"|\" + keys.Contains(new Card(2, \"a\"));"),
        ("a dictionary's values", "ICollection<int> held = new Dictionary<string, int> { [\"a\"] = 1 }.Values; return held.Contains(1) + \"|\" + held.Contains(2);"),
        ("a sorted set behind a set's face", "IReadOnlySet<int> held = new SortedSet<int> { 1 }; ISet<Card> cards = new SortedSet<Card> { new(1, \"a\") }; return held.Contains(1) + \"|\" + held.Contains(2) + \"|\" + cards.Contains(new Card(1, \"b\"));"),
        ("a hash set behind a set's face", "ISet<Card> held = new HashSet<Card> { new(1, \"a\") }; return held.Contains(new Card(1, \"a\")) + \"|\" + held.Contains(new Card(1, \"b\"));"),
        ("a regular expression's matches", "var all = System.Text.RegularExpressions.Regex.Matches(\"aba\", \"a\"); ICollection<System.Text.RegularExpressions.Match> held = all; "
            + "return held.Contains(all[1]) + \"|\" + held.Contains(System.Text.RegularExpressions.Regex.Match(\"aba\", \"a\"));"),
        ("a list's records", "IList<Card> held = new List<Card> { new(1, \"a\") }; return held.Contains(new Card(1, \"a\")) + \"|\" + held.Contains(new Card(1, \"b\"));"));

    /// <summary>A queue, a stack and a linked list find an element by its type's own equality (#3322): each compared the members of a
    /// class that has no <c>Equals</c>, and never asked one its <c>IEquatable&lt;T&gt;</c>.</summary>
    [SkippableFact]
    public void AQueueAStackAndALinkedList_FindByTheElementsOwnEquality() => SameAsDotNet(
        ("a class with no Equals", "var one = new Plain(1); return string.Join(\",\", new Queue<Plain>([one]).Contains(one), new Queue<Plain>([one]).Contains(new Plain(1)), new Stack<Plain>([one]).Contains(new Plain(1)), new LinkedList<Plain>([one]).Contains(new Plain(1)));"),
        ("a class that answers IEquatable alone", "Numbered one = new(1, \"a\"), same = new(1, \"b\"), other = new(2, \"a\"); return string.Join(\",\", new Queue<Numbered>([one]).Contains(same), new Stack<Numbered>([one]).Contains(same), new LinkedList<Numbered>([one]).Contains(same), new Queue<Numbered>([one]).Contains(other));"),
        ("an array", "return new Queue<int[]>([[1]]).Contains([1]) + \"|\" + new LinkedList<int[]>([[1]]).Contains([1]);"),
        ("a record, a decimal and a tuple", "return new Queue<Card>([new(1, \"a\")]).Contains(new(1, \"a\")) + \"|\" + new Stack<decimal>([1.0m]).Contains(1.00m) + \"|\" + new LinkedList<(int, Card)>([(1, new(1, \"a\"))]).Contains((1, new(1, \"a\")));"),
        ("found from either end of a linked list", "var all = new LinkedList<Numbered>([new(1, \"a\"), new(2, \"b\"), new(1, \"c\")]); return all.Find(new(1, \"z\"))!.Value.Name + all.FindLast(new(1, \"z\"))!.Value.Name + (all.Find(new(3, \"a\")) == null);"),
        ("found by no member of a class", "var all = new LinkedList<Plain>([new(1)]); return (all.Find(new(1)) == null) + \"|\" + (all.FindLast(new(1)) == null) + \"|\" + all.Remove(new Plain(1)) + \"|\" + all.Count;"),
        ("removed by its own equality", "var all = new LinkedList<Numbered>([new(1, \"a\"), new(2, \"b\")]); return all.Remove(new Numbered(2, \"z\")) + \"|\" + all.Count;"),
        ("a linked list behind its face", "ICollection<Plain> held = new LinkedList<Plain>([new(1)]); ICollection<Numbered> numbered = new LinkedList<Numbered>([new(1, \"a\")]); return held.Contains(new Plain(1)) + \"|\" + held.Remove(new Plain(1)) + \"|\" + numbered.Contains(new Numbered(1, \"z\")) + \"|\" + numbered.Remove(new Numbered(1, \"z\")) + \"|\" + numbered.Count;"),
        ("handed on as a method", "var held = new Queue<Numbered>([new(1, \"a\")]); return new Numbered[] { new(1, \"z\"), new(2, \"z\") }.Count(held.Contains);"),
        ("handed on as a method, over what has no name", "var held = Search.Of(new { Id = 1 }); return new[] { new { Id = 1 }, new { Id = 2 } }.Count(held.Contains);"),
        // The delegate is one for the queue and the method, as one of any other method is (#959).
        ("handed on as one delegate", "var held = new Queue<Numbered>(); Func<Numbered, bool> one = held.Contains, same = held.Contains, other = new Queue<Numbered>().Contains; return (one == same) + \"|\" + (one == other);"));

    [SkippableFact]
    public void ANullOne_IsRefusedAsDotNetRefusesIt() => SameAsDotNet(
        ("a sequence", "IEnumerable<int>? none = null; return Search.Told(() => none!.Contains(1));"),
        ("a read-only collection", "IReadOnlyCollection<int>? none = null; return Search.Told(() => none!.Contains(1));"),
        ("LINQ's static form", "return Search.Told(() => Enumerable.Contains(null!, 1));"),
        ("a collection", "ICollection<int>? none = null; return Search.Told(() => none!.Contains(1)).Split(':')[0];"),
        ("a list", "List<int>? none = null; return Search.Told(() => none!.Contains(1)).Split(':')[0];"),
        ("a list asked as a sequence of a base", "List<string>? none = null; object sought = \"a\"; return Search.Told(() => none!.Contains(sought));"),
        ("a list that may be none, asked so", "List<string>? some = Bag.Asked >= 0 ? null : []; return Search.Told(() => some!.Contains<object>(\"a\"));"),
        ("an array, which a span of nothing is", "int[]? none = null; return Search.Told(() => none!.Contains(1));"),
        ("an array of records", "Card[]? none = null; return Search.Told(() => none!.Contains(new Card(1, \"a\")));"),
        ("an array held as a sequence", "IEnumerable<int> none = (int[])null!; return Search.Told(() => none.Contains(1));"));
}
