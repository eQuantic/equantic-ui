using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What a pattern reads of the value it is asked of, and how many times. A list pattern was asked of a JavaScript array
/// alone, so a class that counts and has an indexer, and an interface that holds one, never matched, and what a
/// <c>..</c> leaves was asked nothing (#3062). A part was read again at each test, so a <c>when</c> that wrote it changed
/// what the arm after it tested (#3063). Each answer comes with the reads the value was asked, in their order.
/// </summary>
public class PatternReadsConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;
        public static class Log { public static string Said = ""; public static T Of<T>(string what, T value) { Said += what; return value; } public static string Read(object? answer) { var said = Said; Said = ""; return $"{answer} {said}"; } }
        public class Sack : IList<int>
        {
            private readonly List<int> _all = new();
            public Sack(params int[] all) { foreach (var one in all) _all.Add(one); }
            public int this[int index] { get => Log.Of($"[{index}]", _all[index]); set => _all[index] = value; }
            public int Count => Log.Of("n", _all.Count);
            public bool IsReadOnly => false;
            public void Add(int item) => _all.Add(item);
            public void Clear() => _all.Clear();
            public bool Contains(int item) => _all.Contains(item);
            public void CopyTo(int[] array, int arrayIndex) { }
            public int IndexOf(int item) => _all.IndexOf(item);
            public void Insert(int index, int item) => _all.Insert(index, item);
            public bool Remove(int item) => _all.Remove(item);
            public void RemoveAt(int index) => _all.RemoveAt(index);
            public IEnumerator<int> GetEnumerator() { foreach (var one in _all) yield return one; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
        public class Rack { public int[] All = { 1, 2, 3 }; public int Length => Log.Of("n", All.Length); public int this[int at] => Log.Of($"[{at}]", All[at]); }
        public class Shelf { public int[] All = { 1, 2, 3 }; public int Count => Log.Of("n", All.Length); public int this[Index at] => Log.Of($"[{at}]", All[at]); }
        public class Tape { public int[] All = { 1, 2, 3, 4 }; public int Length => Log.Of("n", All.Length); public int this[int at] => Log.Of($"[{at}]", All[at]); public int[] Slice(int from, int count) => Log.Of($"s{from},{count}", All.Skip(from).Take(count).ToArray()); }
        public class Gate { public int State { get; set; } = 1; public int Field = 1; public int Fixed { get; } = 1; public bool Move() { State = 2; Field = 2; return false; } public bool Say(string what) { Log.Said += what; return false; } }
        public class Turn { public int Value = 1; public int Own { get; set; } = 1; public int Next { get { Log.Said += "g"; Value += 1; Own += 1; return Value; } } }
        public record Pair(int A, int B) { public int A { get => Log.Of("a", field); init; } = A; public int B { get => Log.Of("b", field); init; } = B; }
        public record Plain(int A, int B);
        public class Shelves { public List<int> All { get; } = new() { 1, 2, 3 }; }
        public record Climb(int A, int B) { public int A { get => Log.Of("a", field++); init; } = A; }
        public record Steps(int A, int B) { public int B { get; set; } = B; public bool Up() { B = 3; return false; } }
        public record struct Spot(int A, int B);
        public class Node { public Node? Down { get; set; } public int Id { get; set; } public bool Cut() { Down = null; Id = 9; return false; } }
        public class Parts { public int A = 1; public int B = 2; public void Deconstruct(out int a, out int b) { Log.Said += "d"; a = A; b = B; } public bool Move() { A = 5; B = 6; return false; } }
        public class Hold { public Spot Spot = new Spot(1, 2); public (int, int) Two = (1, 2); public bool Write() { Spot.A = 5; Spot.B = 7; Two.Item1 = 5; Two.Item2 = 7; return false; } }
        public delegate bool Ask();
        public struct Dial { public int At; public int Past; public Dial(int at, int past) { At = at; Past = past; } public bool Turn() { At += 1; Past += 1; return false; } }
        public class Face { public Dial Dial = new Dial(1, 2); }
        public record Tick(int A, int B) { public int Reads; public int A { get { Reads += 1; return field; } init; } = A; }
        """;

    /// <summary>A list is asked for its count and its elements as an access of it asks, whatever class it is, each once.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AListPattern_AsksTheListItIsGiven(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a list of the app's", "var s = new Sack(1, 2); return Log.Read(s is [1, 2]);"),
            ("held as an interface", "IList<int> s = new Sack(1, 2); return Log.Read(s is [1, 2]);"),
            ("held as an interface, with a slice", "IList<int> s = new Sack(1, 2); return Log.Read(s is [1, ..]);"),
            ("a list of .NET's behind the interface", "IList<int> s = new List<int> { 1, 2 }; return Log.Read(s is [1, 2]);"),
            ("a read-only list behind the interface", "IReadOnlyList<int> s = new List<int> { 1, 2, 3 }; return Log.Read(s is [1, .., 3]);"),
            ("an array behind the interface", "IReadOnlyList<int> s = new[] { 1, 2, 3 }; return Log.Read(s is [1, .., 3]);"),
            ("too short", "IList<int> s = new Sack(1); return Log.Read(s is [1, 2]);"),
            ("another first", "IList<int> s = new Sack(3, 2); return Log.Read(s is [1, 2]);"),
            ("empty", "IList<int> s = new Sack(); return Log.Read(s is []);"),
            ("null", "IList<int>? s = null; return Log.Read(s is [1, 2]);"),
            ("not null", "IList<int>? s = null; return Log.Read(s is not [1, 2]);"),
            ("null of a class", "Rack? s = null; return Log.Read(s is [..]);"),
            ("a length and an indexer", "var s = new Rack(); return Log.Read(s is [1, 2, 3]);"),
            ("a slice in the middle", "var s = new Rack(); return Log.Read(s is [1, .., 3]);"),
            ("from the end", "var s = new Rack(); return Log.Read(s is [.., 2, 3]);"),
            ("an index of .NET's", "var s = new Shelf(); return Log.Read(s is [1, 2, ..]);"),
            ("bound", "var s = new Rack(); return Log.Read(s is [var a, .., var b] ? a * 10 + b : 0);"),
            ("bound and tested", "var s = new Rack(); return Log.Read(s is [1 and var a, .., > 2 and var b] ? a * 10 + b : 0);"),
            ("asked twice", "var s = new Rack(); return Log.Read(s is [2 or 1, ..]);"),
            ("in either", "var s = new Rack(); return Log.Read(s is [2, ..] or [1, .., 3]);"),
            ("discarded", "var s = new Rack(); return Log.Read(s is [_, 2, _]);"),
            ("a slice kept", "var s = new Tape(); return Log.Read(s is [1, .. var rest, 4] ? string.Join(\",\", rest) : \"none\");"),
            ("a slice asked", "var s = new Tape(); return Log.Read(s is [1, .. [2, 3], 4]);"),
            ("a slice asked, and not it", "var s = new Tape(); return Log.Read(s is [1, .. [3, 3], 4]);"),
            ("a slice of an array", "var s = new[] { 1, 2, 3, 4 }; return Log.Read(s is [1, .. var rest, 4] ? string.Join(\",\", rest) : \"none\");"),
            ("a slice discarded", "var s = new Tape(); return Log.Read(s is [1, .. _, 4]);"),
            ("in a switch", "var s = new Rack(); return Log.Read(s switch { [2, ..] => 1, [1, 2] => 2, [1, _, 4] => 3, [1, .., 3] => 4, _ => 5 });"),
            ("in a switch statement", "IList<int> s = new Sack(1, 2, 3); var said = 0; switch (s) { case [2, ..]: said = 1; break; case [1, 2]: said = 2; break; case [1, _, 3]: said = 3; break; default: said = 4; break; } return Log.Read(said);"),
            ("as an object", "object s = new Rack(); return Log.Read(s is Rack and [1, ..]);"),
            ("a string", "var s = \"abc\"; return Log.Read(s is ['a', .., 'c']);"),
            ("a string's slice", "var s = \"abcd\"; return Log.Read(s is ['a', .. var rest, 'd'] ? rest : \"none\");"),
            ("a list inside a member", "var s = (new Rack(), 2); return Log.Read(s is ([1, ..], 2));"),
            ("a list of lists", "IList<IList<int>> s = new List<IList<int>> { new Sack(1), new Sack(2, 3) }; return Log.Read(s is [[1], [2, 3]]);"),
            ("named", "IList<int> s = new Sack(1, 2); return Log.Read(s is [1, ..] all ? all.Count : 0);"),
            ("any", "var s = new Rack(); return Log.Read(s is [..]);"),
            ("any, bound", "var s = new Tape(); return Log.Read(s is [.. var all] ? all.Length : 0);"),
            ("counted twice", "var s = new Rack(); return Log.Read(s is { Length: 3 } and [.., 3]);"),
            ("known from one side", "var s = new Rack(); return Log.Read(s switch { [.., 4] => 1, [1, 2, 3] => 2, _ => 3 });"),
            ("known from the other side", "var s = new Rack(); return Log.Read(s switch { [1, 2, 4] => 1, [.., 3] => 2, _ => 3 });"),
            ("an array's slice asked", "var s = new[] { 1, 2, 3, 4 }; return Log.Read(s is [1, .. [3, 3], 4]);"),
            ("an array's slice asked, the right one", "var s = new[] { 1, 2, 3, 4 }; return Log.Read(s is [1, .. [2, 3], 4]);"),
            ("an array's slice's length", "var s = new[] { 1, 2, 3, 4 }; return Log.Read(s is [1, .. { Length: 3 }, 4]);"),
            ("a list's slice asked", "var s = new List<int> { 1, 2, 3, 4 }; return Log.Read(s is [1, .. [3, 3], 4]);"),
            ("bytes", "var s = new byte[] { 1, 2 }; return Log.Read(s is [1, 2]);"),
            ("a text by its letters", "var s = \"abc\"; return Log.Read(s is ['a', .. var rest] ? rest : \"no\");"),
            ("a text's middle", "var s = \"abcd\"; return Log.Read(s is ['a', .. \"bc\", 'd']);"),
            ("a null list", "int[]? s = null; return Log.Read(s is [..]);"),
            ("not any list", "int[]? s = null; return Log.Read(s is not [..]);"),
            ("lists in a list", "var s = new[] { new[] { 1, 2 }, new[] { 3, 4, 5 } }; return Log.Read(s is [[1, 2], [3, .. var rest]] ? rest.Length : 0);"),
            ("a list narrowed", "object s = new List<int> { 1, 2 }; return Log.Read(s is List<int> and [1, var b] ? b : 0);"),
            ("a list in a member", "var h = new Shelves(); return Log.Read(h is { All: [var first, .., var last] } ? first * 10 + last : 0);"),
            ("structs in a list", "var s = new List<Spot> { new(1, 2), new(3, 4) }; if (s is not [var a, { A: 3 } b]) return Log.Read(0); a.A = 9; b.A = 8; return Log.Read(s[0].A * 10 + s[1].A);"),
            ("a statement of lists", "var s = new Tape(); switch (s) { case [2, ..]: return Log.Read(1); case [1, .. var m, 4] when m.Length > 5: return Log.Read(2); case [.., 3, 4]: return Log.Read(3); } return Log.Read(4);"));

    /// <summary>What a part held when it was first read is what every later test and name of the operation has.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AMatch_ReadsEachPartOnce_WhateverRunsBetween(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("an automatic property", "var g = new Gate(); return g switch { { State: 1 } when g.Move() => 10, { State: 1 } => 20, _ => 30 };"),
            ("a field", "var g = new Gate(); return g switch { { Field: 1 } when g.Move() => 10, { Field: 1 } => 20, _ => 30 };"),
            ("a statement", "var g = new Gate(); switch (g) { case { State: 1 } when g.Move(): return 10; case { State: 1 }: return 20; default: return 30; }"),
            ("a statement over a field", "var g = new Gate(); switch (g) { case { Field: 1 } when g.Move(): return 10; case { Field: 2 }: return 20; default: return 30; }"),
            ("written in the guard itself", "var g = new Gate(); return g switch { { State: 1 } when (g.State = 2) == 3 => 10, { State: 1 } => 20, _ => 30 };"),
            ("stepped in the guard", "var g = new Gate(); return g switch { { Field: 1 } when g.Field++ > 5 => 10, { Field: 1 } => 20, _ => 30 };"),
            ("bound after", "var g = new Gate(); return g switch { { State: 1 } when g.Move() => 10, { State: var s } => s, _ => 30 };"),
            ("bound before and after", "var g = new Gate(); return g switch { { State: var s } when g.Move() => s, { State: var s } => s * 10, _ => 30 };"),
            ("not read before", "var g = new Gate(); return g switch { { State: 1 } when g.Move() => 10, { Field: 1 } => 20, _ => 30 };"),
            ("read on the way", "var g = new Gate(); return g switch { { State: 1, Field: 2 } => 5, { State: 1 } when g.Move() => 10, { Field: 1 } => 20, _ => 30 };"),
            ("a member's member", "var g = new Node { Down = new Node { Id = 3 } }; return g switch { { Down: { Id: 3 } } when g.Cut() => 10, { Down: { Id: 3 } } => 20, _ => 30 };"),
            ("a member's member, cut below", "var g = new Node { Down = new Node { Id = 3 } }; return g switch { { Down.Id: 3 } when g.Down!.Cut() => 10, { Down.Id: 3 } => 20, _ => 30 };"),
            ("a guard that writes nothing", "var g = new Gate(); return g switch { { State: 1 } when g.Field > 1 => 10, { State: 1 } => 20, _ => 30 };"),
            ("two guards", "var g = new Gate(); return g switch { { State: 1 } when g.Move() => 10, { State: 1 } when g.Say(\"x\") => 15, { State: 1, Field: 1 } => 20, { State: 1, Field: 2 } => 25, _ => 30 };"),
            ("a list cleared", "var l = new List<int> { 1, 2 }; return l switch { [1, 2] when Clear(l) => 10, [1, _] => 20, _ => 30 }; static bool Clear(List<int> l) { l.Clear(); return false; }"),
            ("a list's element written", "var l = new List<int> { 1, 2 }; return l switch { [1, 2] when (l[0] = 5) == 6 => 10, [1, _] => 20, _ => 30 };"),
            ("a list's count", "var l = new List<int> { 1, 2 }; return l switch { { Count: 2 } when Clear(l) => 10, { Count: 2 } => 20, _ => 30 }; static bool Clear(List<int> l) { l.Clear(); return false; }"),
            ("an array's element", "var l = new[] { 1, 2 }; return l switch { [1, 2] when (l[0] = 5) == 6 => 10, [1, _] => 20, _ => 30 };"),
            ("a tuple written", "var t = (1, 2); return t switch { (1, 2) when (t.Item1 = 5) == 6 => 10, (1, _) => 20, _ => 30 };"),
            ("a tuple of members", "var g = new Gate(); return (g.State, g.Field) switch { (1, 1) when g.Move() => 10, (1, 1) => 20, _ => 30 };"),
            ("a Deconstruct", "var p = new Parts(); return Log.Read(p switch { (1, 2) when p.Move() => 10, (1, _) => 20, _ => 30 });"),
            ("a record's parts", "var p = new Pair(1, 2); return Log.Read(p is (2 or 1, 2));"),
            ("a record's part left out", "var p = new Pair(1, 2); return Log.Read(p is (2, _));"),
            ("a record's part dropped", "var p = new Pair(1, 2); return Log.Read(p is (1, _));"),
            ("a record's parts bound", "var p = new Pair(1, 2); return Log.Read(p is (var a, var b) ? a * 10 + b : 0);"),
            ("a record's parts in a switch", "var p = new Pair(1, 2); return Log.Read(p switch { (2, _) => 1, (1, 3) => 2, (_, 2) => 3, _ => 4 });"),
            ("a record's parts and its members", "var p = new Pair(1, 2); return Log.Read(p is (1, 2) { A: 1 });"),
            ("a plain record", "var p = new Plain(1, 2); return Log.Read(p is (2 or 1, 2) and { A: 1 });"),
            ("a struct record written", "var p = new Spot(1, 2); return p switch { (1, 2) when (p.A = 5) == 6 => 10, (1, _) => 20, _ => 30 };"),
            ("a value read before a getter that writes it", "var c = new Turn(); return c is { Value: var v, Next: 2 } ? $\"{v} {c.Value}\" : \"none\";"),
            ("a value read after it", "var c = new Turn(); return c is { Next: 2, Value: var v } ? $\"{v} {c.Value}\" : \"none\";"),
            ("an automatic property read before it", "var c = new Turn(); return c is { Own: var v, Next: 2 } ? $\"{v} {c.Own}\" : \"none\";"),
            ("a value asked again", "var c = new Turn(); return c is { Value: 1, Next: 2 } and { Value: var v } ? $\"{v} {c.Value}\" : \"none\";"),
            ("two reads of a getter that writes", "var c = new Turn(); return c is { Next: 2 } and { Next: var n } ? $\"{n} {c.Value}\" : \"none\";"),
            ("a member dropped", "var p = new Pair(1, 2); return Log.Read(p is { A: _, B: 2 });"),
            ("a member kept under no test", "var p = new Pair(1, 2); return Log.Read(p is { A: var a, B: 3 });"),
            ("a member not reached", "var p = new Pair(1, 2); return Log.Read(p is { A: 2, B: 2 });"),
            ("a getter that writes and one that is read", "var t = new Turn(); return Log.Read(t is { Value: 1, Next: 2, Own: 2, Value: 1 });"),
            ("a delegate that writes", "var g = new Gate(); Func<bool> go = g.Move; return Log.Read(g switch { { State: 1 } when go() => 1, { State: 1 } => 2, _ => 3 });"),
            ("a delegate of the app's own that writes", "var g = new Gate(); Ask go = g.Move; return Log.Read(g switch { { State: 1 } when go() => 1, { State: 1 } => 2, _ => 3 });"),
            ("a struct that writes itself", "var f = new Face(); return f switch { { Dial: { At: 1 } } when f.Dial.Turn() => 10, { Dial: { At: 1, Past: 2 } } => 20, { Dial: { At: 1 } } => 25, _ => 30 };"),
            ("a struct that writes itself, bound", "var f = new Face(); return f switch { { Dial: { At: 1 } } when f.Dial.Turn() => \"no\", { Dial: var d } => $\"{d.At} {d.Past}\", _ => \"none\" };"),
            ("a struct written by reference", "var f = new Face(); return f switch { { Dial: { At: 1 } } when Nudge(ref f.Dial) => 10, { Dial: { At: 1, Past: 2 } } => 20, { Dial: { At: 1 } } => 25, _ => 30 }; static bool Nudge(ref Dial at) { at.At = 5; at.Past = 6; return false; }"),
            ("a struct in an array written by reference", "var a = new[] { new Dial(1, 2) }; return a switch { [{ At: 1 }] when Nudge(ref a[0]) => 10, [{ At: 1, Past: 2 }] => 20, [{ At: 1 }] => 25, _ => 30 }; static bool Nudge(ref Dial at) { at.At = 5; at.Past = 6; return false; }"),
            ("a struct that writes itself through its own field", "var f = new Face(); return f switch { { Dial: var d } when d.Turn() => \"no\", { Dial: { At: 1, Past: var p } } => $\"{p}\", _ => \"none\" };"),
            ("a member a record's own parts write", "var t = new Tick(1, 2); return t is { Reads: 0 } and (1, 2) and { Reads: 0 } ? $\"held {t.Reads}\" : $\"read again {t.Reads}\";"),
            ("named, and a getter that writes after", "var c = new Turn(); return c is { Own: var v } and { Next: 2 } ? $\"{v} {c.Own}\" : \"none\";"),
            ("named, and either that writes after", "var c = new Turn(); return c is { Own: var v } and ({ Next: 5 } or { Value: 2 }) ? $\"{v} {c.Own}\" : \"none\";"),
            ("a guard behind a method", "var g = new Gate(); return Log.Read(g switch { { State: 1 } when Twice(g) => 1, { State: 1 } => 2, _ => 3 }); static bool Twice(Gate g) => g.Move() || g.Move();"),
            ("a guard that writes by reference", "var g = new Gate(); return Log.Read(g switch { { Field: 1 } when Put(ref g.Field) => 1, { Field: 1 } => 2, _ => 3 }); static bool Put(ref int at) { at = 7; return false; }"),
            ("a guard that writes an out", "var g = new Gate(); return Log.Read(g switch { { Field: 1 } when int.TryParse(\"7\", out g.Field) && false => 1, { Field: 1 } => 2, _ => 3 });"),
            ("a record's part that writes", "var c = new Climb(1, 2); return Log.Read(c is (_, 2) and { A: 1 });"),
            ("a record's parts past a write", "var c = new Steps(1, 2); return Log.Read(c switch { (1, 3) => 1, (1, _) when c.Up() => 2, (1, 2) => 3, _ => 4 });"),
            ("a pair of a dictionary", "var d = new Dictionary<int, string> { [1] = \"a\" }; var n = 0; foreach (var e in d) if (e is (1, \"a\")) n++; return Log.Read(n);"),
            ("remembered past a write", "var l = new List<int> { 1, 2, 3 }; return l switch { [1, 2, 3] when (l[2] = 9) == 1 => 10, [.., 3] => 20, _ => 30 };"),
            ("remembered past a write, the other way", "var l = new List<int> { 1, 2, 3 }; return l switch { [.., 3] when (l[2] = 9) == 1 => 10, [1, 2, 3] => 20, _ => 30 };"),
            ("not known, past a write", "var l = new List<int> { 3 }; return l switch { [.., 3] when (l[0] = 9) == 1 => 10, [3, ..] => 20, _ => 30 };"),
            ("a struct written past", "var h = new Hold(); return h switch { { Spot: { A: 1 } } when h.Write() => 10, { Spot: { A: 1, B: 2 } } => 20, { Spot: { B: 7 } } => 25, _ => 30 };"),
            ("a tuple written past", "var h = new Hold(); return h switch { { Two: (1, _) } when h.Write() => 10, { Two: (1, 2) } => 20, _ => 30 };"),
            ("a struct bound past", "var h = new Hold(); return h switch { { Spot: { A: 1 } } when h.Write() => \"no\", { Spot: var s } => $\"{s.A} {s.B}\", _ => \"none\" };"),
            ("a guard that keeps a local", "var g = new Gate(); var seen = 0; return g switch { { State: var s } when (seen = s) > 5 => 10, { State: 1 } => 20 + seen, _ => 30 };"));

    /// <summary><c>var (a, b)</c> binds what <c>(var a, var b)</c> binds.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void NamesInParentheses_AreThePartsOfTheValue(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a tuple of vars", "var p = new Pair(1, 2); return Log.Read(p is var (a, b) ? a * 10 + b : 0);"),
            ("vars within vars", "var p = (new Plain(1, 2), 3); return Log.Read(p is var ((a, b), c) ? a * 100 + b * 10 + c : 0);"),
            ("vars and a discard", "var p = new Pair(1, 2); return Log.Read(p is var (_, b) ? b : 0);"),
            ("vars, in a switch", "var p = new Plain(1, 2); return Log.Read(p switch { var (a, b) when a > b => 1, var (a, b) => a * 10 + b });"),
            ("vars, in a statement", "var p = new Parts(); switch (p) { case var (a, b) when a > b: return Log.Read(1); case var (a, b): return Log.Read(a * 10 + b); } return Log.Read(0);"),
            ("vars over a null", "Plain? p = null; return Log.Read(p is var (a, b) ? 1 : 0);"),
            ("vars over a tuple", "var p = (1, 2); return Log.Read(p is var (a, b) ? a * 10 + b : 0);"),
            ("vars over a struct", "var p = new Spot(1, 2); return Log.Read(p is var (a, b) ? a * 10 + b : 0);"),
            ("no vars", "var p = new Pair(1, 2); return Log.Read(p is not var (a, b) ? 0 : a * 10 + b);"),
            ("a tuple of vars, of the app's", "var p = new Parts(); return Log.Read(p is var (a, b) ? a * 10 + b : 0);"));
}
