namespace eQuantic.UI.Tests;

/// <summary>
/// The members C# and .NET call without a name in the code that makes the call (#3278), by the type that declares one and
/// what calls it. Marked <c>[ServerOnly]</c>, each case is refused (<c>AServerOnlyMemberNobodyNamesTests</c>), and with no mark
/// the same case answers in the browser as it does in .NET (<c>MembersNobodyNamesConformanceTests</c>).
/// </summary>
internal static class MembersNobodyNames
{
    internal const string Usings = "using System; using System.Collections; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; "
        + "using System.Runtime.CompilerServices; using eQuantic.UI.Primitives;";

    /// <summary>One way to reach the member.</summary>
    /// <param name="Name">What calls it.</param>
    /// <param name="Statements">The body of a method that does, which returns what it read.</param>
    /// <param name="Unanswered">Why the browser does not answer the unmarked case as .NET does, which is an issue of its own. Null
    /// where it does.</param>
    internal sealed record Case(string Name, string Statements, string? Unanswered = null);

    /// <summary>A member, and the cases that reach it.</summary>
    /// <param name="Name">The member, as the refusal names it.</param>
    /// <param name="Types">The types, with an <c>@</c> where the mark goes.</param>
    /// <param name="Cases">What calls it.</param>
    internal sealed record Family(string Name, string Types, Case[] Cases)
    {
        internal string Marked => Types.Replace("@", "[ServerOnly] ");
        internal string Free => Types.Replace("@", "");
        public override string ToString() => Name;
    }

    private const string AsText = "JavaScript asks one member for a text (EQ1007)", Awaiter = "an awaiter of the app's (#3294)", Twice = "two orders of one type are one member in JavaScript (EQ1007)";

    internal static readonly Family[] All =
    [
        new("R.Equals", "public sealed record R(int N) { @public bool Equals(R? other) => other is not null && N % 10 == other.N % 10; public override int GetHashCode() => N % 10; } "
            + "public static class Kept { public static HashSet<R> Set() => [new R(1)]; public static Dictionary<R, int> By() => new() { [new R(1)] = 1 }; public static ICollection<R> Some() => new List<R> { new(1) }; } "
            + "public static class Generic { public static bool Same<T>(T a, T b) where T : IEquatable<T> => a.Equals(b); } public class Shop { public HashSet<R> Sold { get; } = [new R(1)]; public Dictionary<R, int> By { get; } = new() { [new R(1)] = 1 }; }",
        [
            new("object.Equals by its parameters' names", "return Equals(objB: \"x\", objA: new R(1));"),
            new("a member's set handed one", "return new Shop { Sold = { new R(11) } }.Sold.Count;"),
            new("a member's dictionary handed one", "return new Shop { By = { { new R(2), 1 } } }.By.Count;"),
            new("a member's dictionary written to", "return new Shop { By = { [new R(11)] = 2 } }.By.Count;"),
            new("==", "return new R(1) == new R(11);"),
            new("!=", "return new R(1) != new R(11);"),
            new("object.Equals", "return Equals(new R(1), new R(11));"),
            new("a tuple's ==", "return (new R(1), 2) == (new R(11), 2);"),
            new("a tuple's !=", "return (new R(1), 1) != (new R(11), 1);"),
            new("a tuple's == past a null on both sides", "return (null, new R(1)) == (null, new R(11));", "a tuple's == finds a null on both sides unequal"),
            new("Contains", "return new List<R> { new R(1) }.Contains(new R(11));"),
            new("Queue.Contains", "return new Queue<R>([new R(1)]).Contains(new R(11));"),
            new("Stack.Contains", "return new Stack<R>([new R(1)]).Contains(new R(11));"),
            new("LinkedList.Contains", "return new LinkedList<R>([new R(1)]).Contains(new R(11));"),
            new("LinkedList.Find", "return new LinkedList<R>([new R(1)]).Find(new R(11)) is null;"),
            new("LinkedList.FindLast", "return new LinkedList<R>([new R(1)]).FindLast(new R(11)) is null;"),
            new("LinkedList.Remove", "return new LinkedList<R>([new R(1)]).Remove(new R(11));"),
            new("ICollection.Contains", "return Kept.Some().Contains(new R(11));"),
            new("ICollection.Remove", "return Kept.Some().Remove(new R(11));"),
            new("a set it is handed", "return Kept.Set().Contains(new R(11));"),
            new("Add to one", "return Kept.Set().Add(new R(11));"),
            new("Remove from one", "return Kept.Set().Remove(new R(11));"),
            new("SetEquals of one", "return Kept.Set().SetEquals(new[] { new R(11) });"),
            new("a dictionary it is handed", "return Kept.By()[new R(11)];"),
            new("a write to one", "var by = Kept.By(); by[new R(11)] = 2; return by.Count;"),
            new("a step of one", "var by = Kept.By(); by[new R(11)]++; return by.Count;"),
            new("a write to one by a tuple", "var by = Kept.By(); var n = 0; (by[new R(11)], n) = (2, 3); return by.Count + n;"),
            new("ContainsKey", "return Kept.By().ContainsKey(new R(11));"),
            new("TryGetValue", "return Kept.By().TryGetValue(new R(11), out var one) ? one : 0;"),
            new("GetValueOrDefault", "return Kept.By().GetValueOrDefault(new R(11));"),
            new("ThrowIfEqual", "try { ArgumentOutOfRangeException.ThrowIfEqual(new R(1), new R(11)); return \"passed\"; } catch (ArgumentOutOfRangeException) { return \"refused\"; }"),
            new("ThrowIfNotEqual", "try { ArgumentOutOfRangeException.ThrowIfNotEqual(new R(1), new R(11)); return \"passed\"; } catch (ArgumentOutOfRangeException) { return \"refused\"; }"),
        ]),
        new("R.Equals", "public record struct R(int N) { @public bool Equals(R other) => N % 10 == other.N % 10; public override int GetHashCode() => N % 10; }",
        [
            new("== of two structs", "return new R(1) == new R(11);"),
            new("== of a nullable", "R? a = new R(1); return a == new R(11);"),
            new("Nullable.Equals", "return Nullable.Equals<R>(new R(1), new R(11));"),
            new("a nullable's Equals", "R? a = new R(1); return a.Equals(new R(11));"),
        ]),
        new("B.Equals", "public record B(int N) { @public virtual bool Equals(B? other) => other is not null && N % 10 == other.N % 10; public override int GetHashCode() => N % 10; } public interface IOne; public record K(int N, int M) : B(N), IOne; public record L(int N) : K(N, 1);",
        [
            new("== through the base", "B a = new B(1); B b = new B(11); return a == b;"),
            new("== of a record derived from it", "return new K(1, 1) == new K(11, 1);"),
            new("Equals of a record derived from it", "return new K(1, 1).Equals(new K(11, 1));"),
            new("Equals of it and its base", "B one = new K(11, 1); return new K(1, 1).Equals(one);"),
            new("== of its heir's heir", "return new L(1) == new L(11);"),
            new("a set of the heir", "return new HashSet<K> { new K(1, 1), new K(11, 1) }.Count;"),
            new("a set of the heir from a list", "return new HashSet<K>(new List<K> { new K(1, 1), new K(11, 1) }).Count;"),
            new("a set of the heir from a collection expression", "HashSet<K> all = [new K(1, 1), new K(11, 1)]; return all.Count;"),
            new("a set of tuples of the heir", "return new HashSet<(K, int)> { (new K(1, 1), 1), (new K(11, 1), 1) }.Count;"),
            new("a dictionary keyed by the heir", "return new Dictionary<K, int> { [new K(1, 1)] = 1, [new K(11, 1)] = 2 }.Count;"),
            new("a dictionary of pairs of the heir", "return new Dictionary<K, int> { { new K(1, 1), 1 } }.Count;"),
            new("Contains of the heir", "return new List<K> { new K(1, 1) }.Contains(new K(11, 1));"),
            new("IndexOf the heir", "return new List<K> { new K(1, 1) }.IndexOf(new K(11, 1));"),
            new("LastIndexOf the heir", "return new List<K> { new K(1, 1) }.LastIndexOf(new K(11, 1));"),
            new("Remove of the heir", "return new List<K> { new K(1, 1) }.Remove(new K(11, 1));"),
            new("ICollection.Contains of the heir", "ICollection<K> all = new List<K> { new K(1, 1) }; return all.Contains(new K(11, 1));"),
            new("IList.IndexOf the heir", "IList<K> all = new List<K> { new K(1, 1) }; return all.IndexOf(new K(11, 1));"),
            new("Contains in an array of the heir", "return new[] { new K(1, 1) }.Contains(new K(11, 1));"),
            new("Array.IndexOf the heir", "return Array.IndexOf(new[] { new K(1, 1) }, new K(11, 1));"),
            new("Array.LastIndexOf the heir", "return Array.LastIndexOf(new[] { new K(1, 1) }, new K(11, 1));"),
            new("ContainsValue of the heir", "return new Dictionary<string, K> { [\"a\"] = new K(1, 1) }.ContainsValue(new K(11, 1));"),
            new("the default comparer over the heir", "return EqualityComparer<K>.Default.Equals(new K(1, 1), new K(11, 1));"),
            new("a tuple's Equals over the heir", "return (new K(1, 1), 1).Equals((new K(11, 1), 1));"),
            new("Contains over a query over the heir", "return new[] { new K(1, 1), new K(11, 1) }.Select(k => k).Contains(new K(11, 1));"),
            new("Distinct over the heir", "return new[] { new K(1, 1), new K(11, 1) }.Distinct().Count();"),
            new("Union over the heir", "return new[] { new K(1, 1), new K(11, 1) }.Union(new[] { new K(1, 1), new K(11, 1) }).Count();"),
            new("Except over the heir", "return new[] { new K(1, 1), new K(11, 1) }.Except(new[] { new K(1, 1) }).Count();"),
            new("Intersect over the heir", "return new[] { new K(1, 1), new K(11, 1) }.Intersect(new[] { new K(1, 1) }).Count();"),
            new("SequenceEqual over the heir", "return new[] { new K(1, 1), new K(11, 1) }.SequenceEqual(new[] { new K(1, 1), new K(11, 1) });"),
            new("ToHashSet over the heir", "return new[] { new K(1, 1), new K(11, 1) }.ToHashSet().Count;"),
            new("DistinctBy over the heir", "return new[] { new K(1, 1), new K(11, 1) }.DistinctBy(k => k).Count();"),
            new("GroupBy over the heir", "return new[] { new K(1, 1), new K(11, 1) }.GroupBy(k => k).Count();"),
            new("ToDictionary over the heir", "return new[] { new K(1, 1) }.ToDictionary(k => k).Count;"),
            new("ToLookup over the heir", "return new[] { new K(1, 1), new K(11, 1) }.ToLookup(k => k).Count;"),
            new("Join over the heir", "return new[] { new K(1, 1), new K(11, 1) }.Join(new[] { new K(1, 1), new K(11, 1) }, a => a, b => b, (a, b) => 1).Count();"),
            new("GroupJoin over the heir", "return new[] { new K(1, 1), new K(11, 1) }.GroupJoin(new[] { new K(1, 1), new K(11, 1) }, a => a, b => b, (a, b) => 1).Count();"),
            new("UnionBy over the heir", "return new[] { new K(1, 1), new K(11, 1) }.UnionBy(new[] { new K(1, 1), new K(11, 1) }, k => k).Count();"),
            new("ExceptBy over the heir", "return new[] { new K(1, 1), new K(11, 1) }.ExceptBy(new[] { new K(1, 1) }, k => k).Count();"),
            new("IntersectBy over the heir", "return new[] { new K(1, 1), new K(11, 1) }.IntersectBy(new[] { new K(1, 1) }, k => k).Count();"),
            new("Equals through an interface only the heir takes", "IOne a = new K(1, 1); return a.Equals(new K(11, 1));"),
            new("object.Equals of the heir", "return Equals(new K(1, 1), new K(11, 1));"),
            new("Contains in a queue of the heir", "return new Queue<K>([new K(1, 1)]).Contains(new K(11, 1));"),
            new("a method group of a record derived from it", "Func<K?, bool> same = new K(1, 1).Equals; return same(new K(11, 1));"),
            new("== over a type parameter that is one", "static bool Same<T>(T a, T b) where T : B => a == b; return Same(new B(1), new B(11));", "a type parameter that is a record is compared by reference"),
            new("Equals over one", "static bool Same<T>(T a, T b) where T : B => a.Equals(b); return Same(new B(1), new B(11));"),
            new("a tuple's == over a type parameter that is one", "static bool Same<T>(T a, T b) where T : B => (a, 1) == (b, 1); return Same(new B(1), new B(11));", "a type parameter that is a record is compared by reference"),
        ]),
        new("K.Equals", "public record B(int N); public sealed record K(int N) : B(N) { @public bool Equals(K? other) => other is not null && N % 10 == other.N % 10; public override int GetHashCode() => N % 10; }",
        [
            new("== of the derived record", "return new K(1) == new K(11);"),
            new("== through its base", "B one = new K(1); return one == new K(11);"),
        ]),
        new("M.Equals", "public record M(int N) { @public virtual bool Equals(M? other) => other is not null && N % 10 == other.N % 10; public override int GetHashCode() => N % 10; public static bool operator ==(M a, int b) => a.N == b; public static bool operator !=(M a, int b) => a.N != b; public static implicit operator int(M m) => m.N; }",
        [
            new("a tuple's == beside one the app wrote over a number", "return (new M(1), 1) == (new M(11), 1);", "a tuple's == takes the app's own over another type"),
        ]),
        new("M.Equals", "public record M(int N) { @public virtual bool Equals(M? other) => other is not null && N % 10 == other.N % 10; public override int GetHashCode() => N % 10; public static bool operator ==(M a, object b) => false; public static bool operator !=(M a, object b) => true; }",
        [
            new("a tuple's == beside one over object", "return (new M(1), 1) == (new M(11), 1);", "a tuple's == takes the app's own over another type"),
        ]),
        new("Page.Say", "public abstract class Doc { public virtual string Say() => \"doc\"; } public class Page : Doc { @public override string Say() => \"page\"; } public interface ITag; public interface ITag<T>; public class Open : Page, IDisposable, ITag, ITag<int> { public void Dispose() { } }",
        [
            new("a type parameter of its base and an interface", "static string Of<T>(T t) where T : Doc, ITag => t.Say(); return Of(new Open());"),
            new("one of a generic interface", "static string Of<T>(T t) where T : Doc, ITag<int> => t.Say(); return Of(new Open());"),
            new("one of .NET's", "static string Of<T>(T t) where T : Doc, IDisposable { using (t) return t.Say(); } return Of(new Open());"),
            new("a method group of one", "static string Of<T>(T t) where T : Doc, ITag { Func<string> say = t.Say; return say(); } return Of(new Open());"),
        ]),
        new("D.Dispose", "public class D(int start) : IDisposable { public int N = start; @public void Dispose() => Log.All += \"d\" + N; } public static class Log { public static string All = \"\"; }",
        [
            new("through IDisposable", "Log.All = \"\"; IDisposable d = new D(1); d.Dispose(); return Log.All;"),
            new("?.", "Log.All = \"\"; IDisposable? d = new D(1); d?.Dispose(); return Log.All;"),
            new("a cast", "Log.All = \"\"; ((IDisposable)new D(1)).Dispose(); return Log.All;"),
            new("a method group", "Log.All = \"\"; IDisposable d = new D(1); Action a = d.Dispose; a(); return Log.All;"),
            new("a pattern's variable", "Log.All = \"\"; object d = new D(1); if (d is IDisposable one) one.Dispose(); return Log.All;"),
            new("in a lambda", "Log.All = \"\"; new List<IDisposable> { new D(1) }.ForEach(d => d.Dispose()); return Log.All;"),
            new("using", "Log.All = \"\"; using (var d = new D(1)) { } return Log.All;"),
        ]),
        new("Bag.GetEnumerator", "public class Bag : IEnumerable<int> { public int N = 2; @public IEnumerator<int> GetEnumerator() { yield return 1; yield return N; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }",
        [
            new("string.Join", "return string.Join(\",\", new Bag());"),
            new("string.Concat", "return string.Concat(new Bag());"),
            new("new List", "return new List<int>(new Bag()).Count;"),
            new("new HashSet", "return new HashSet<int>(new Bag()).Count;"),
            new("new Queue", "return new Queue<int>(new Bag()).Count;"),
            new("new Stack", "return new Stack<int>(new Bag()).Count;"),
            new("new SortedSet", "return new SortedSet<int>(new Bag()).Count;"),
            new("new LinkedList", "return new LinkedList<int>(new Bag()).Count;"),
            new("AddRange", "var all = new List<int>(); all.AddRange(new Bag()); return all.Count;"),
            new("InsertRange", "var all = new List<int>(); all.InsertRange(0, new Bag()); return all.Count;"),
            new("UnionWith", "var all = new HashSet<int>(); all.UnionWith(new Bag()); return all.Count;"),
            new("SetEquals", "var all = new HashSet<int> { 1, 2 }; return all.SetEquals(new Bag());"),
            new("ToHashSet", "return new Bag().ToHashSet().Count;"),
            new("a Count over a Concat of it", "return new[] { 1 }.Concat(new Bag()).Count();"),
            new("a List of a Concat of it", "return new List<int>(new[] { 1 }.Concat(new Bag())).Count;"),
            new("a List of its Where", "return new List<int>(new Bag().Where(n => n > 0)).Count;"),
            new("a variable of the interface", "IEnumerable<int> all = new Bag(); return string.Join(\",\", all);"),
            new("a variable handed on", "IEnumerable<int> all = new Bag(); return new List<int>(all).Count;"),
            new("the second operand of ??", "Bag? all = new Bag(); return string.Join(\",\", all ?? new Bag());"),
            new("foreach", "var sum = 0; foreach (var one in new Bag()) sum += one; return sum;"),
            new("a query with three clauses", "return (from n in new Bag() where n > 0 orderby n select n).Count();"),
            new("a part of a SelectMany", "return new[] { 1, 2 }.SelectMany(n => new Bag()).Count();"),
            new("a part of one by a method", "static Bag Of(int n) => new Bag(); return new[] { 1, 2 }.SelectMany(Of).Count();"),
            new("a part of one by a delegate", "Func<int, Bag> of = n => new Bag(); return new[] { 1, 2 }.SelectMany(of).Count();"),
            new("what a method of the app's answers", "static IEnumerable<int> Of() => new Bag(); return string.Join(\",\", Of());"),
            new("either of two", "return string.Join(\",\", DateTime.Now.Year > 1 ? new Bag() : new List<int>().Where(n => n > 0));"),
            new("AsEnumerable", "return string.Join(\",\", new Bag().AsEnumerable());"),
            new("AsEnumerable of the interface", "IEnumerable<int> all = new Bag(); return string.Join(\",\", all.AsEnumerable());"),
            new("what an awaited method of the app's answers", "static async Task<IEnumerable<int>> Of() { await Task.Yield(); return new Bag(); } Func<Task<string>> said = async () => string.Join(\",\", await Of()); return said();", "the answer comes later, and the conformance suite waits for none"),
            new("the sequence with no type", "IEnumerable all = new Bag(); return all.Cast<object>().Count();"),
            new("OfType over it", "IEnumerable all = new Bag(); return all.OfType<int>().Count();"),
            new("foreach over it", "IEnumerable all = new Bag(); var times = 0; foreach (var one in all) times++; return times;"),
            new("a type parameter that takes the sequence", "static string Of<T>(T all) where T : IEnumerable<int> => string.Join(\",\", all); return Of(new Bag());"),
            new("a List of one", "static int Of<T>(T all) where T : IEnumerable<int> => new List<int>(all).Count; return Of(new Bag());"),
            new("Count of one", "static int Of<T>(T all) where T : IEnumerable<int> => all.Count(); return Of(new Bag());"),
            new("a spread of one", "static int Of<T>(T all) where T : IEnumerable<int> { int[] each = [.. all]; return each.Length; } return Of(new Bag());"),
            new("a type parameter of the class", "static string Of<T>(T all) where T : Bag => string.Join(\",\", all); return Of(new Bag());"),
        ]),
        new("Bag.GetEnumerator", "public class Bag : IEnumerable<int> { public int N = 2; public Bag Where(Func<int, bool> of) => this; @public IEnumerator<int> GetEnumerator() { yield return 1; yield return N; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }",
        [
            new("foreach over a query of its own Where", "var sum = 0; foreach (var one in from n in new Bag() where n > 1 select n) sum += one; return sum;"),
            new("a query that goes on in LINQ's Select", "return string.Join(\",\", from n in new Bag() where n > 1 select n * 2);"),
        ]),
        new("Bag.GetEnumerator", "public class Bag : IEnumerable<int> { public int N = 2; public Bag Select(Func<int, int> of) => this; @public IEnumerator<int> GetEnumerator() { yield return 1; yield return N; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }",
        [
            new("a spread of a query of its own Select", "int[] all = [.. from n in new Bag() select n]; return all.Length;"),
            new("string.Join of one", "return string.Join(\",\", from n in new Bag() select n + 1);"),
        ]),
        new("Bag.GetEnumerator", "public class Bag : IEnumerable<int> { public int N = 2; @public IEnumerator<int> GetEnumerator() { yield return 1; yield return N; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); } public static class Mine { public static Bag Where(this Bag all, Func<int, bool> of) => all; }",
        [
            new("foreach over a query of an extension's Where", "var sum = 0; foreach (var one in from n in new Bag() where n > 1 select n) sum += one; return sum;"),
        ]),
        new("Cursor.MoveNext", "public class Cursor : IEnumerator<int> { private int _at; @public bool MoveNext() => _at++ < 2; public int Current => _at; object IEnumerator.Current => Current; public void Reset() { } public void Dispose() { } } public class Bag : IEnumerable<int> { public IEnumerator<int> GetEnumerator() => new Cursor(); IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }",
        [
            new("foreach over its owner", "var sum = 0; foreach (var one in new Bag()) sum += one; return sum;"),
            new("Sum", "return new Bag().Sum();"),
        ]),
        new("C.CompareTo", "public class C(int start) : IComparable<C> { public int N = start; @public int CompareTo(C? other) => N.CompareTo(other?.N ?? 0); } public class Heir(int start) : C(start) { } public static class Kept { public static SortedDictionary<C, int> By() => new() { [new C(1)] = 1 }; public static SortedSet<C> Set() => [new C(1)]; }",
        [
            new("Sort", "var all = new List<C> { new C(2), new C(1) }; all.Sort(); return all[0].N;"),
            new("Sort of its heirs", "var all = new List<Heir> { new Heir(2), new Heir(1) }; all.Sort(); return all[0].N;"),
            new("Array.Sort", "var all = new[] { new C(2), new C(1) }; Array.Sort(all); return all[0].N;"),
            new("Max", "return new[] { new C(2), new C(1) }.Max()!.N;"),
            new("Min", "return new[] { new C(2), new C(1) }.Min()!.N;"),
            new("Max of what a lambda answers", "return new[] { 1, 2 }.Max(n => new C(n))!.N;"),
            new("SortedSet", "return new SortedSet<C> { new C(2), new C(1) }.First().N;"),
            new("SortedSet from a collection expression", "SortedSet<C> all = [new C(2), new C(1)]; return all.First().N;"),
            new("SortedDictionary", "return new SortedDictionary<C, int> { [new C(2)] = 2, [new C(1)] = 1 }.First().Value;"),
            new("SortedList", "return new SortedList<C, int> { [new C(2)] = 2, [new C(1)] = 1 }.First().Value;"),
            new("ThrowIfGreaterThan", "try { ArgumentOutOfRangeException.ThrowIfGreaterThan(new C(2), new C(1)); return \"passed\"; } catch (ArgumentOutOfRangeException) { return \"refused\"; }"),
            new("BinarySearch", "return new List<C> { new C(1), new C(2) }.BinarySearch(new C(2));"),
            new("a sorted dictionary it is handed", "return Kept.By()[new C(1)];"),
            new("a write to one", "var by = Kept.By(); by[new C(2)] = 2; return by.Count;"),
            new("a step of one", "var by = Kept.By(); by[new C(1)]++; return by.First().Value;"),
            new("a sorted set it is handed", "return Kept.Set().Contains(new C(1));"),
            new("UnionWith of one", "var all = Kept.Set(); all.UnionWith(new[] { new C(2) }); return all.Count;"),
            new("SetEquals of one", "return Kept.Set().SetEquals(new[] { new C(1) });"),
            new("a type parameter that takes the order", "static int Of<T>(List<T> all) where T : IComparable<T> { all.Sort(); return all.Count; } return Of(new List<C> { new C(2), new C(1) });", "a sort over a type parameter has no order to write (EQ1004)"),
            new("Order", "return new[] { new C(2), new C(1) }.Order().First().N;"),
            new("OrderBy", "return new[] { new C(2), new C(1) }.OrderBy(c => c).First().N;"),
            new("ThenByDescending", "return new[] { new C(2), new C(1) }.OrderBy(c => 1).ThenByDescending(c => c).First().N;"),
            new("MaxBy", "return new[] { 1, 2 }.MaxBy(n => new C(n));"),
            new("a tuple that is a key", "return new[] { new C(2), new C(1) }.OrderBy(c => (c, 1)).First().N;"),
            new("a tuple's CompareTo", "return (new C(1), 1).CompareTo((new C(2), 1));", "a tuple's CompareTo is not written"),
            new("a query's orderby", "return (from c in new[] { new C(2), new C(1) } orderby c select c.N).First();"),
            new("a query's second key", "return (from c in new[] { new C(2), new C(1) } orderby 1, c descending select c.N).First();"),
        ]),
        new("C.CompareTo", "public struct C(int start) : IComparable { public int N = start; @public int CompareTo(object? other) => N.CompareTo(((C)other!).N); }",
        [
            new("Sort by the contract with no type", "var all = new List<C> { new C(2), new C(1) }; all.Sort(); return all[0].N;"),
        ]),
        new("C.CompareTo", "public class P(int start) { public int N = start; } public class C(int start) : P(start), IComparable { @public int CompareTo(object? other) => N.CompareTo(((C)other!).N); }",
        [
            new("Sort of a base that takes no order", "var all = new List<P> { new C(2), new C(1) }; all.Sort(); return all[0].N;"),
        ]),
        new("D.CompareTo", "public class C(int start) : IComparable<C> { public int N = start; public int CompareTo(C? other) => N.CompareTo(other!.N); } public class D(int start) : C(start), IComparable<D> { @public int CompareTo(D? other) => other!.N.CompareTo(N); }",
        [
            new("Sort by an order of its own beside its base's", "var all = new List<D> { new D(1), new D(2) }; all.Sort(); return all[0].N;", Twice),
            new("OrderBy it", "return new[] { new D(1), new D(2) }.OrderBy(d => d).First().N;", Twice),
            new("Max of it", "return new[] { new D(1), new D(2) }.Max()!.N;", Twice),
            new("a sorted set of it", "return new SortedSet<D> { new D(1), new D(2) }.First().N;", Twice),
            new("a guard over it", "try { ArgumentOutOfRangeException.ThrowIfGreaterThan(new D(1), new D(2)); return \"passed\"; } catch (ArgumentOutOfRangeException) { return \"refused\"; }", Twice),
        ]),
        new("Cmp.Compare", "public class P(int start) { public int N = start; } public class Q(int start) : P(start); public class Cmp : IComparer<P>, IComparer<Q> { public int Compare(P? a, P? b) => a!.N - b!.N; @public int Compare(Q? a, Q? b) => b!.N - a!.N; }",
        [
            new("Sort by a comparer of the type and of its base", "var all = new List<Q> { new Q(1), new Q(2) }; all.Sort(new Cmp()); return all[0].N;", Twice),
            new("OrderBy with one", "return new[] { new Q(1), new Q(2) }.OrderBy(q => q, new Cmp()).First().N;", Twice),
        ]),
        new("Shades.GetEnumerator", "public class Shades : IReadOnlyList<ShadowSpec> { public int Count => 1; public ShadowSpec this[int at] => new(); @public IEnumerator<ShadowSpec> GetEnumerator() { yield return this[0]; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }",
        [
            new("foreach over what a style holds", "var times = 0; foreach (var one in new BoxStyle { Shadows = new Shades() }.Shadows!) times++; return times;"),
            new("foreach over it or none", "var style = new BoxStyle { Shadows = new Shades() }; var times = 0; foreach (var one in style.Shadows ?? []) times++; return times;"),
            new("a spread of it", "var style = new BoxStyle { Shadows = new Shades() }; ShadowSpec[] all = [.. style.Shadows!]; return all.Length;"),
            new("a Select of it", "var style = new BoxStyle { Shadows = new Shades() }; return style.Shadows!.Select(one => 1).Sum();"),
            new("a List of it", "var style = new BoxStyle { Shadows = new Shades() }; return new List<ShadowSpec>(style.Shadows!).Count;"),
        ]),
        new("Bag.GetEnumerator", "public class Bag : IEnumerable<int> { public int N = 2; @public IEnumerator<int> GetEnumerator() { yield return 1; yield return N; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); } public class M : IReadOnlyDictionary<string, int> { public int Count => 2; public int this[string key] => 1; public IEnumerable<string> Keys => [\"a\"]; public IEnumerable<int> Values => new Bag(); public bool ContainsKey(string key) => true; public bool TryGetValue(string key, out int value) { value = 1; return true; } public IEnumerator<KeyValuePair<string, int>> GetEnumerator() { yield break; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }",
        [
            new("foreach over the values of a dictionary of the app's", "IReadOnlyDictionary<string, int> all = new M(); var sum = 0; foreach (var one in all.Values) sum += one; return sum;", "the values of a dictionary of the app's are not lowered (#3288)"),
        ]),
        new("Own.Select", "public class Own { public int N = 1; public Own Where(Func<int, bool> of) => this; @public Own Select(Func<int, int> of) { N += of(1); return this; } }",
        [
            new("a query's select by the app's own", "return (from one in new Own() select one + 1).N;"),
            new("one after a where", "return (from one in new Own() where one > 0 select one + 1).N;"),
        ]),
        new("Own.Select", "public abstract class Owned { public int N = 1; public abstract Owned Select(Func<int, int> of); } public class Own : Owned { @public override Owned Select(Func<int, int> of) { N += of(1); return this; } }",
        [
            new("a query's select through its base", "Owned all = new Own(); return (from one in all select one + 1).N;"),
        ]),
        new("Mine.Where", "public class Own { public int N = 1; public Own Select(Func<int, int> of) => this; } public static class Mine { @public static Own Where(this Own all, Func<int, bool> of) { all.N++; return all; } }",
        [
            new("a query's where by an extension of the app's", "return (from one in new Own() where one > 0 select one).N;"),
        ]),
        new("Cmp.Compare", "public class Cmp : IComparer<int> { @public int Compare(int a, int b) => b - a; }",
        [
            new("Sort by a comparer", "var all = new List<int> { 1, 2 }; all.Sort(new Cmp()); return all[0];"),
            new("Sort by one of a type parameter", "static int Of<T>(T by) where T : IComparer<int> { var all = new List<int> { 1, 2 }; all.Sort(by); return all[0]; } return Of(new Cmp());"),
            new("OrderBy with a comparer", "return new[] { 1, 2 }.OrderBy(n => n, new Cmp()).First();"),
        ]),
        new("S.Slice", "public class S { public int Length => 4; public int this[int at] => at; @public string Slice(int from, int count) => from + \"+\" + count; }",
        [
            new("a range", "return new S()[1..3];"),
            new("a list pattern", "return new S() is [0, .. var rest] ? rest : \"\";", "a list pattern reads no Slice of the app's"),
            new("a list pattern in a switch statement", "switch (new S()) { case [0, .. var rest]: return rest; default: return \"\"; }", "a list pattern reads no Slice of the app's"),
        ]),
        new("S.Slice", "public abstract class Cut { public int Length => 4; public int this[int at] => at; @public abstract string Slice(int from, int count); } public class S : Cut { public override string Slice(int from, int count) => from + \"+\" + count; } public interface ITag; public class Heir : S, ITag;",
        [
            new("a range over an override", "return new S()[1..3];"),
            new("a range through the base", "Cut s = new S(); return s[1..3];"),
            new("a range through a type parameter of the base and an interface", "static string Of<T>(T s) where T : Cut, ITag => s[1..3]; return Of(new Heir());"),
        ]),
        new("Bag.Add", "public abstract class Pile : IEnumerable<int> { public List<int> All = []; @public abstract void Add(int n); public IEnumerator<int> GetEnumerator() { yield return All.Count; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); } public class Bag : Pile { public override void Add(int n) => All.Add(n); }",
        [
            new("a collection initializer over an override", "return new Bag { 1 }.All.Count;"),
            new("a target-typed one", "Bag all = new() { 1 }; return all.All.Count;"),
        ]),
        new("Bag.Add", "public class Bag : IEnumerable<int> { public List<int> All = []; @public void Add(int n, int m) => All.Add(n + m); public IEnumerator<int> GetEnumerator() { yield return All.Count; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }",
        [
            new("a collection initializer of two parts", "return new Bag { { 1, 2 } }.All[0];"),
        ]),
        new("F.ToString", "public class F(int start) : IFormattable { public int N = start; @public string ToString(string? format, IFormatProvider? provider) => \"f\" + N + format; }",
        [
            new("a hole", "return $\"{new F(1)}\";", AsText),
            new("a hole with a format", "return $\"{new F(1):N2}\";", AsText),
            new("string.Format", "return string.Format(\"{0:N2}\", new F(1));", AsText),
            new("string.Format of an array", "return string.Format(\"{0}\", new object[] { new F(1) });", AsText),
            new("string.Format of a collection expression", "return string.Format(\"{0}\", [new F(1)]);", AsText),
            new("Convert.ToString", "return Convert.ToString(new F(1))!;", AsText),
            new("a hole of a type parameter", "static string Of<T>(T f) where T : IFormattable => $\"{f}\"; return Of(new F(1));", AsText),
            new("a hole handed to Append", "return new System.Text.StringBuilder().Append($\"{new F(1)}\").ToString();", AsText),
            new("through IFormattable", "IFormattable f = new F(1); return f.ToString(\"N2\", null);", AsText),
        ]),
        new("H.AppendFormatted", "[InterpolatedStringHandler] public class H { public string All = \"\"; public H(int literal, int holes) { } public void AppendLiteral(string s) => All += s; @public void AppendFormatted<X>(X x) => All += \"<\" + x + \">\"; } public static class U { public static string Of(H h) => h.All; }",
        [
            new("an interpolation handed to a handler", "return U.Of($\"a{1}b\");", "a handler of the app's is handed the text"),
            new("a handler made of one", "H h = $\"a{1}b\"; return h.All;", "a handler of the app's is handed the text"),
        ]),
        new("A.GetAwaiter", "public class A { public int N = 1; @public TaskAwaiter<int> GetAwaiter() => Task.FromResult(5).GetAwaiter(); }",
        [
            new("await", "Func<Task<int>> of = async () => await new A(); return of();", Awaiter),
        ]),
        new("Waits.GetAwaiter", "public class A { public int N = 1; } public static class Waits { @public static TaskAwaiter<int> GetAwaiter(this A a) => Task.FromResult(5).GetAwaiter(); }",
        [
            new("await by an extension", "Func<Task<int>> of = async () => await new A(); return of();", Awaiter),
        ]),
        new("W.GetResult", "public class W : INotifyCompletion { public bool IsCompleted => false; @public int GetResult() => 5; public void OnCompleted(Action then) => then(); } public class A { public W GetAwaiter() => new(); }",
        [
            new("await of one that answers through it", "Func<Task<int>> of = async () => await new A(); return of();", Awaiter),
        ]),
        new("W.OnCompleted", "public class W : INotifyCompletion { public bool IsCompleted => false; public int GetResult() => 5; @public void OnCompleted(Action then) => then(); } public class A { public W GetAwaiter() => new(); }",
        [
            new("await of one that goes on through it", "Func<Task<int>> of = async () => await new A(); return of();", Awaiter),
        ]),
        new("W.UnsafeOnCompleted", "public class W : ICriticalNotifyCompletion { public bool IsCompleted => false; public int GetResult() => 5; public void OnCompleted(Action then) => then(); @public void UnsafeOnCompleted(Action then) => then(); } public class A { public W GetAwaiter() => new(); }",
        [
            new("await of one that goes on through the other", "Func<Task<int>> of = async () => await new A(); return of();", Awaiter),
        ]),
    ];

    /// <summary>What reaches no marked member: the build says nothing of it beside <see cref="OthersMarked"/>, and it answers as .NET
    /// does.</summary>
    internal static readonly Family Beside = new("beside",
        "public class Bag : IEnumerable<int> { public int N = 2; @public IEnumerator<int> GetEnumerator() { yield return 1; yield return N; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); } "
        + "public class C(int start) : IComparable<C> { public int N = start; @public int CompareTo(C? other) => 0; } public class ByN : IComparer<C> { public int Compare(C? a, C? b) => a!.N - b!.N; } public record Q(int N); public record Root(int N); public record Kin(int N) : Root(N); public interface ICopied; public record Copied(int N) : Root(N), ICopied; public record B(int N) { @public virtual bool Equals(B? other) => other is not null; public override int GetHashCode() => 1; } "
        + "public record J(int N, int M) : B(N) { public virtual bool Equals(J? other) => other is not null && M == other.M; public override int GetHashCode() => M; } public record Parcel(B One, int Size) { public virtual bool Equals(Parcel? other) => other is not null && Size == other.Size; public override int GetHashCode() => Size; } public class Plain { public int N; } "
        + "public class E : IDisposable { public int Ends; public void Dispose() => Ends++; } public static class Say { public static string It<T>(T value) => $\"{value}\"; public static int Kept(IEnumerable<int>? all) => all is null ? 0 : 1; public static IEnumerable<int> Each() { yield return 1; yield return 2; } } "
        + "public record O(int N) { @public virtual bool Equals(O? other) => other is not null && N == other.N; public override int GetHashCode() => N; public bool Equals(string text) => text == \"a\" + N; } public record Tagged(object Tag); public record Crate<T>(T One); public record Tally(int N) { @public virtual bool Equals(Tally? other) => other is not null && N == other.N; public override int GetHashCode() => N; public static bool operator ==(Tally a, int b) => a.N == b; public static bool operator !=(Tally a, int b) => a.N != b; } "
        + "public class P(int start) { public int N = start; } public abstract class Shape; public class Line : Shape, IEnumerable<int> { public IEnumerator<int> GetEnumerator() { yield return 1; yield return 2; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); } "
        + "public readonly record struct Grain(int N) { @public bool Equals(Grain other) => N == other.N; public override int GetHashCode() => N; } "
        + "public class S { public int Length => 4; public int this[int at] => at; @public string Slice(int from, int count) => from + \"+\" + count; }",
        [
            new("a method of the app's that walks nothing", "return Say.Kept(new Bag());"),
            new("a list it is put in", "var all = new List<Bag>(); all.Add(new Bag()); return all.Count;"),
            new("Sort by a comparer", "var all = new List<C> { new C(2), new C(1) }; all.Sort(new ByN()); return all[0].N;"),
            new("== null", "B? one = new B(1); return one == null;"),
            new("!= null", "B? one = null; return null != one;"),
            new("string.Join of a list", "return string.Join(\",\", new List<int> { 1, 2 });"),
            new("string.Join of texts", "IEnumerable<string> all = new[] { \"a\" }; return string.Join(\",\", all);"),
            new("new List of an array", "return new List<int>(new[] { 1, 2 }).Count;"),
            new("Order of numbers", "return new[] { 2, 1 }.Order().First();"),
            new("Sort of texts", "var all = new List<string> { \"b\", \"a\" }; all.Sort(); return all[0];"),
            new("OrderBy a member", "return new[] { new C(2), new C(1) }.OrderBy(c => c.N).First().N;"),
            new("Sort by a comparison", "var all = new List<C> { new C(2), new C(1) }; all.Sort((a, b) => a.N - b.N); return all[0].N;"),
            new("== of another record", "return new Q(1) == new Q(1);"),
            new("== of a record whose sibling keeps its own", "return new Kin(1) == new Kin(1);"),
            new("== of a record that writes its own over a marked one", "return new J(1, 2) == new J(2, 2);"),
            new("== of one and its base", "B one = new J(2, 2); return new J(1, 2) == one;"),
            new("== of a record and its base, whose other heir keeps its own", "Root one = new Kin(1); return new Kin(1) == one;"),
            new("Equals of a type parameter no marked one can be", "static bool Same<T>(T a, T b) where T : Root, ICopied => a.Equals(b); return Same(new Copied(1), new Copied(1));"),
            new("== of tuples of them", "Root one = new Kin(1); return (new Kin(1), 1) == (one, 1);"),
            new("Equals of a record's own over a text", "return new O(1).Equals(\"a1\");"),
            new("a method group of it", "Func<string, bool> same = new O(1).Equals; return same(\"a1\");"),
            new("object.Equals of a text and a record by its parameters' names", "return Equals(objB: new O(1), objA: \"x\");"),
            new("Sort by a comparer .NET makes", "var all = new List<int> { 1, 2 }; all.Sort(Comparer<int>.Create((a, b) => b - a)); return all[0];"),
            new("OrderBy with one", "return new[] { 1, 2 }.OrderBy(n => n, Comparer<int>.Create((a, b) => b - a)).First();"),
            new("Sort of texts by .NET's own", "var all = new List<string> { \"b\", \"a\" }; all.Sort(StringComparer.Ordinal); return all[0];"),
            new("OrderBy texts with it", "return new[] { \"b\", \"a\" }.OrderBy(text => text, StringComparer.Ordinal).First();"),
            new("a set of the records of another", "return new HashSet<Q> { new Q(1), new Q(1) }.Count;"),
            new("== of a record whose own reads no marked part", "return new Parcel(new B(1), 2) == new Parcel(new B(2), 2);"),
            new("== of two references", "return new Plain() == new Plain();"),
            new("== of numbers", "return 1 == 2;"),
            new("== of tuples", "return (1, \"a\") == (1, \"a\");"),
            new("another Dispose", "var e = new E(); e.Dispose(); return e.Ends;"),
            new("another using", "var e = new E(); using (e) { } return e.Ends;"),
            new("a hole over others", "return $\"{1} {\"a\"} {new Q(1)}\";"),
            new("a hole over object", "object o = 1; return $\"{o}\";"),
            new("a hole over a type parameter", "return Say.It(1) + Say.It(\"a\");"),
            new("Max of numbers", "return new[] { 1, 2 }.Max();"),
            new("Contains of another", "return new List<Q> { new Q(1) }.Contains(new Q(1));"),
            new("a query over numbers", "return (from n in new[] { 2, 1 } orderby n select n).First();"),
            new("Contains over values typed object", "return new List<object> { 1, \"a\" }.Contains(\"a\");"),
            new("Equals of one typed object", "object one = 1; return one.Equals(1);"),
            new("object.Equals of two typed object", "object a = 1, b = 1; return Equals(a, b);"),
            new("a set of values typed object", "return new HashSet<object> { 1, \"a\", 1 }.Count;"),
            new("Contains of a set of them", "return new HashSet<object> { 1, \"a\" }.Contains(\"a\");"),
            new("Distinct of them", "return new object[] { 1, 1 }.Distinct().Count();"),
            new("ContainsValue of them", "return new Dictionary<string, object> { [\"a\"] = 1 }.ContainsValue(1);"),
            new("Equals of a pair of one", "return new KeyValuePair<string, object>(\"a\", 1).Equals(new KeyValuePair<string, object>(\"a\", 1));"),
            new("== of a record of one", "return new Tagged(1) == new Tagged(1);"),
            new("Equals of a type parameter", "static bool Same<T>(T a, T b) => a!.Equals(b); return Same(1, 1);"),
            new("object.Equals of a type parameter", "static bool Same<T>(T a, T b) => Equals(a, b); return Same(1, 1);"),
            new("== of a record of a type parameter", "static bool Same<T>(Crate<T> a, Crate<T> b) => a == b; return Same(new Crate<int>(1), new Crate<int>(1));"),
            new("== the app wrote over another type", "return new Tally(1) == 1;"),
            new("!= the app wrote", "return new Tally(1) != 2;"),
            new("== of tuples through it", "return (new Tally(1), 2) == (1, 2);"),
            new("== of a tuple and one of nulls", "Tally? one = null; return (one, 1) == (null, 1);"),
            new("== of nulls and a tuple of it", "Tally? one = null; return (null, 1) == (one, 1);"),
            new("== of a nullable and default", "Grain? one = new Grain(1); return one == default;"),
            new("== of one and default of its type", "Grain? one = new Grain(1); return one == default(Grain?);"),
            new("== of a null that is cast", "B? one = new B(1); return one == (B?)null;"),
            new("== of a tuple and one of defaults", "return (new B(1), 1) == (default, 1);"),
            new("object.Equals of a null", "return Equals(new Tally(1), null);"),
            new("object.Equals of a null and it", "return Equals(null, new Tally(1));"),
            new("string.Join of a Where", "return string.Join(\",\", new List<int> { 1, 2 }.Where(n => n > 1));"),
            new("string.Join of a Range", "return string.Join(\",\", Enumerable.Range(1, 3));"),
            new("string.Join of a query", "return string.Join(\",\", from n in new[] { 1, 2 } where n > 1 select n);"),
            new("string.Join of a collection expression", "return string.Join(\",\", (IEnumerable<int>)[1, 2]);"),
            new("string.Join of a list by its interface", "return string.Join(\",\", (IEnumerable<int>)new List<int> { 1, 2 });"),
            new("string.Join of an iterator of the app's", "return string.Join(\",\", Say.Each());"),
            new("string.Join of either of two", "var all = new List<int> { 1, 2 }; return string.Join(\",\", all.Count > 1 ? all.Where(n => n > 1) : all);"),
            new("string.Join of a part of a lookup", "return string.Join(\",\", new[] { 1, 2 }.ToLookup(n => n % 2)[0]);"),
            new("string.Join of the values of a dictionary", "IReadOnlyDictionary<string, int> all = new Dictionary<string, int> { [\"a\"] = 1 }; return string.Join(\",\", all.Values);"),
            new("new List of a Select", "return new List<int>(new[] { 1, 2 }.Select(n => n + 1)).Count;"),
            new("AddRange of a Where", "var all = new List<int>(); all.AddRange(new[] { 1, 2 }.Where(n => n > 1)); return all.Count;"),
            new("foreach over a Where", "var sum = 0; foreach (var n in new[] { 1, 2 }.Where(n => n > 1)) sum += n; return sum;"),
            new("a spread of a Where", "int[] all = [.. new[] { 1, 2 }.Where(n => n > 1)]; return all.Length;"),
            new("Sum of a Where", "return new[] { 1, 2 }.Where(n => n > 1).Sum();"),
            new("Sum of a Where in parentheses", "return (new[] { 1, 2 }.Where(n => n > 1)).Sum();"),
            new("Sum of a Where that is sure", "return new[] { 1, 2 }.Where(n => n > 1)!.Sum();"),
            new("Sum of a query", "return (from n in new[] { 1, 2 } where n > 1 select n).Sum();"),
            new("foreach over a query in parentheses", "var sum = 0; foreach (var one in (from n in new[] { 1, 2 } where n > 1 select n)) sum += one; return sum;"),
            new("a SelectMany of lists", "return new[] { 1, 2 }.SelectMany(n => new List<int> { n, n }).Sum();"),
            new("a SelectMany by a method", "static List<int> Of(int n) => [n, n]; return new[] { 1, 2 }.SelectMany(Of).Sum();"),
            new("a type parameter that takes another sequence", "static string Of<T>(T all) where T : IEnumerable<string> => string.Join(\",\", all); return Of(new List<string> { \"a\" });"),
            new("a type parameter no marked one can be", "static string Of<T>(T all) where T : Shape, IEnumerable<int> => string.Join(\",\", all); return Of(new Line());"),
            new("Sum of one", "static int Of<T>(T all) where T : Shape, IEnumerable<int> => all.Sum(); return Of(new Line());"),
            new("a spread of one", "static int Of<T>(T all) where T : Shape, IEnumerable<int> { int[] each = [.. all]; return each.Length; } return Of(new Line());"),
            new("a type parameter that says nothing", "static string Of<T>(T one) => $\"{one}\"; return Of(1);"),
            new("a list pattern that discards its part", "return new S() is [0, .. _];", "a list pattern over a type of the app's reads its last part wrong"),
            new("a list pattern with no part", "return new S() is [0, ..];", "a list pattern over a type of the app's reads its last part wrong"),
        ]);

    /// <summary>One of each member marked, which nothing of <see cref="Beside"/> can hold.</summary>
    internal const string OthersMarked =
        "public record R(int N) { [ServerOnly] public virtual bool Equals(R? other) => other is not null; public override int GetHashCode() => 1; } "
        + "public record Other(int N) : Root(N) { [ServerOnly] public virtual bool Equals(Other? other) => other is not null; public override int GetHashCode() => 1; } "
        + "public class D : IDisposable { [ServerOnly] public void Dispose() { } } public class A { [ServerOnly] public TaskAwaiter<int> GetAwaiter() => Task.FromResult(5).GetAwaiter(); } "
        + "public class F : IFormattable { [ServerOnly] public string ToString(string? format, IFormatProvider? provider) => \"f\"; } "
        + "public class Numbers : Comparer<int> { [ServerOnly] public override int Compare(int a, int b) => a - b; } "
        + "public class Texts : StringComparer { [ServerOnly] public override int Compare(string? a, string? b) => 0; public override bool Equals(string? a, string? b) => true; public override int GetHashCode(string text) => 1; } ";
}
