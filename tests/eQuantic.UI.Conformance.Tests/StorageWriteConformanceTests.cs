using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A write lands in the storage C# names, and a method that writes its value runs on that storage or on a copy, by what it
/// is called on (#2846, #2857, #2886). The twin gives a value a copy before it writes into it, so what names the storage has
/// to be evaluated once and before the copy, and the copy taken once everything else of the write ran.
/// <para>
/// Each case runs in the SDK's TypeScript and in plain JavaScript.
/// </para>
/// </summary>
public class StorageWriteConformanceTests
{
    private const string Types = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public interface IMover { void Move(int by); }
        public struct Dot : IMover
        {
            public int X; public string? Name;
            public Dot(int x) { X = x; Name = null; }
            public void Move(int by) { X += by; }
            public int Moved(int by) { X += by; return X; }
            public readonly int Peeked() => Moved(5);
            public readonly int PeekedAt() => this.Moved(5);
        }
        public struct Ticker { private int _n; public int Next { get { _n++; return _n; } } public int this[int by] { get { _n += by; return _n; } } public readonly int Peeked() => this.Next; public int Twice() => Next + Next; }
        public struct Mover { public int X; public int Plain(int by) { X += by; return X; } }
        public struct Teller
        {
            public int Told;
            public override string ToString() => "told " + ++Told;
            public override int GetHashCode() => ++Told;
        }
        public record struct Meter(int Read) { public bool Equals(Meter other) { Read++; return Read == other.Read; } public override int GetHashCode() => 1; }
        public struct Line { public Dot From; public Dot To; public List<Line>? Lines; }
        public struct Shelf { private int[] _slots; public Shelf(int size) { _slots = new int[size]; Top = default; } public Dot Top; public int this[int at] { get => _slots[at]; set => _slots[at] = value; } }
        public struct Dial { public int X; public int this[int at] { get => X + at; set => X = value + at; } public int Twice { get => X * 2; set => X = value / 2; } }
        public class Node { public string? Name; public int Count; }
        public class Leaf { public Dot D; public Dot P { get; set; } public Dot[] Dots = { new(1), new(2) }; public Leaf? Next; public Leaf Self() { Asked++; return this; } public int Asked; }

        public class Deck
        {
            public int N;
            public Dot[] Dots = { new(1), new(2), new(3) };
            public (int A, string? B)[] Pairs = { (1, "a"), (2, null) };
            public Dot[,] Grid = { { new(1), new(2) }, { new(3), new(4) } };
            public Mover? Maybe = new Mover { X = 1 };
            public Teller Teller { get; set; }
            public Ticker Ticker { get; set; }
            public Ticker[] Tickers = new Ticker[2];
            public Meter Meter { get; set; } = new(1);
            public Leaf? Root = new();
            public readonly Dot Fixed = new(1);
            public Dot Held = new(1);
            public Dot Prop { get; set; } = new(1);
            public int Next() => N++;
            public Dot[] All() { N += 10; return Dots; }
            public string Late() { Dots[0].Name = "late"; Pairs[0].A = 50; Held.X = 50; return "v"; }
            public int Later() { Dots[0].X = 50; Dots[0].Name = "late"; Held.Name = "late"; Held.X = 50; return 7; }
        }

        public struct Walker : IDisposable { private int _at; private readonly int _to; public Walker(int to) { _to = to; } public int Current => _at; public bool MoveNext() => ++_at <= _to; public void Dispose() { T.Left = _at; } }
        public struct Tally { public int N; public static implicit operator Tally(int n) => new() { N = n }; public int Up() => ++N; }
        public struct Lease : IDisposable { public Dot D; public int Drop() => D.X -= 1; public void Dispose() { T.Left = D.X; } }
        public class Gauge { public virtual int Step { get; set; } }
        public class Bumping : Gauge { public Dot P = new(1); public override int Step { get { P.Name = "b"; return 3; } set { } } public string Go() { Gauge g = this; P.X = g.Step; return P.X + "|" + P.Name; } }
        public class Loud { private readonly Deck _deck; public Loud(Deck deck) { _deck = deck; } public override string ToString() { _deck.Held.X = 50; return "loud"; } }

        public class Rung { public int I; public int By { get; set; } public event Action? Rang; public void Ring() => Rang?.Invoke(); }
        public struct Slot { public Rung R; public Dot D; }
        public interface IBell { event Action Custom; void Fire(); }
        public class Bell : IBell
        {
            private readonly List<Action> _handlers = new();
            public event Action Custom { add { _handlers.Add(value); } remove { _handlers.Remove(value); } }
            public void Fire() { foreach (var handler in _handlers) handler(); }
        }
        public struct Mark { public int X; public static Mark operator <<(Mark a, int by) => new() { X = a.X * by * 2 }; }
        public struct Marked { public Mark V; }
        public class Rack
        {
            public (int N, int K) Pair = (1, 2);
            public (Rung A, int B) Rungs = (new Rung { I = 1 }, 2);
            public (Action? F, int B) Runs = (null, 1);
            public Bell Bell = new(); public IBell Told = new Bell();
            public int[,] Grid = { { 1, 2 }, { 3, 4 } };
            public Slot? Slot = new Slot { R = new Rung { I = 2 }, D = new Dot(1) };
            public Dictionary<string, int> Map = new() { ["a"] = 1 };
            public List<int> Items = new() { 1 };
            public int[] Numbers = { 1 };
            public Marked M = new() { V = new() { X = 3 } };
            private readonly Dictionary<string, int> _own = new() { ["k"] = 1 };
            public int this[string key] { get => _own[key]; set => _own[key] = value; }
            public Rung Rung(int at) { N++; return Rungs.A; } public int N;
        }

        public static class T
        {
            public static (string A, int B)[] Ts = { ("", 0) };
            public static Dot Shared = new(1);
            public static int Ix() => 0;
            public static int Left;
            public static string V() { Ts[0].A = "w"; return "v1"; }
            public static string Try(Func<object?> run)
            {
                try { return run()?.ToString() ?? "null"; }
                catch (IndexOutOfRangeException) { return "index"; }
                catch (ArgumentOutOfRangeException) { return "argument"; }
                catch (InvalidOperationException) { return "version"; }
                catch (NullReferenceException) { return "nothing"; }
            }
        }
        """;

    private static readonly (string, string)[] PastTheEnd =
    [
        ("a write", "var a = new[] { \"x\" }; return T.Try(() => a[1] = \"y\") + a.Length;"),
        ("a write before the start", "var a = new[] { 1 }; return T.Try(() => a[-1] = 2) + a.Length;"),
        ("a write counted from the end", "var a = new[] { \"x\" }; return T.Try(() => a[^2] = \"b\") + a.Length;"),
        ("a step", "var a = new[] { 1 }; return T.Try(() => a[1]++) + a.Length;"),
        ("a compound", "var a = new[] { 1 }; return T.Try(() => a[1] += 2) + a.Length;"),
        ("a text's compound", "var a = new[] { \"x\" }; return T.Try(() => a[1] += \"b\") + a.Length;"),
        ("a coalescing write", "var a = new[] { \"x\" }; return T.Try(() => a[1] ??= \"b\") + a.Length;"),
        ("a guarded write", "string[]? a = new[] { \"x\" }; return T.Try(() => a?[1] = \"b\") + a.Length;"),
        ("a guarded compound", "string[]? a = new[] { \"x\" }; return T.Try(() => a?[1] += \"b\") + a.Length;"),
        ("a deconstruction", "var a = new[] { 1 }; return T.Try(() => { (a[1], var b) = (2, 3); return b; }) + a.Length;"),
        ("a deconstruction leaves the target before it", "var a = new[] { 1, 2 }; var n = 2; return T.Try(() => { (a[0], a[n]) = (a[n - 1], a[0]); return 1; }) + a[0];"),
        ("a deconstruction does not run its value", "var a = new[] { 1 }; var x = 0; var ran = 0; int V() { ran++; return 1; } return T.Try(() => { (a[5], x) = (V(), 1); return x; }) + ran;"),
        ("a deconstruction over texts", "var a = new[] { \"a\", \"b\" }; return T.Try(() => { (a[0], a[2]) = (\"x\", \"y\"); return 1; }) + a[0];"),
        ("a deconstruction over arrays", "var a = new[] { new[] { 1 } }; return T.Try(() => { (a[0], a[3]) = (new[] { 5 }, new[] { 6 }); return 1; }) + a[0][0];"),
        ("a deconstruction over a class others derive from", "var a = new[] { new Node { Name = \"a\" }, new Node() }; return T.Try(() => { (a[0], a[2]) = (new Node { Name = \"x\" }, new Node()); return 1; }) + a[0].Name;"),
        ("a deconstruction over an interface", "var a = new IComparable[] { \"a\", \"b\" }; return T.Try(() => { (a[0], a[2]) = (\"x\", \"y\"); return 1; }) + a[0];"),
        ("a deconstruction over cells", "var a = new int[1, 2]; return T.Try(() => { (a[0, 0], a[0, 5]) = (5, 6); return 1; }) + a[0, 0];"),
        ("a deconstruction from the end", "var a = new[] { 1, 2 }; return T.Try(() => { (a[0], a[^3]) = (5, 6); return 1; }) + a[0];"),
        ("a deconstruction in parentheses", "var a = new[] { 1 }; return T.Try(() => { ((a[1]), var b) = (2, 3); return b; }) + a.Length;"),
        ("an out", "var a = new[] { 1 }; void Set(out int x) => x = 3; return T.Try(() => { Set(out a[1]); return 1; }) + a.Length;"),
        ("a ref", "var a = new[] { 1 }; var ran = 0; void Add(ref int x) { ran++; x++; } return T.Try(() => { Add(ref a[1]); return 1; }) + a.Length + ran;"),
        ("a platform's out", "var a = new[] { 1 }; return T.Try(() => int.TryParse(\"7\", out a[1])) + a.Length;"),
        ("a member of the element", "var a = new Dot[1]; return T.Try(() => a[1].X = 3) + a.Length;"),
        ("a method of the element", "var a = new Dot[1]; return T.Try(() => a[1].Moved(3)) + a.Length;"),
        ("the value runs before a write is refused", "var a = new[] { 1 }; var ran = 0; int V() { ran++; return 2; } return T.Try(() => a[1] = V()) + ran;"),
        ("the value does not run where a compound is refused", "var a = new[] { 1 }; var ran = 0; int V() { ran++; return 2; } return T.Try(() => a[1] += V()) + ran;"),
        ("a byte's compound", "var a = new byte[] { 250 }; a[0] += 10; return a[0] + T.Try(() => a[1] += 2) + a.Length;"),
        ("a list's write", "var a = new List<string> { \"x\" }; return T.Try(() => a[1] = \"b\") + a.Count;"),
        ("a list's compound", "var a = new List<string> { \"x\" }; return T.Try(() => a[1] += \"b\") + a.Count;"),
        ("a list's guarded write", "List<string>? a = new() { \"x\" }; return T.Try(() => a?[1] = \"b\") + a.Count;"),
        ("a list's guarded compound", "List<string>? a = new() { \"x\" }; return T.Try(() => a?[1] += \"b\") + a.Count;"),
        ("a list's guarded write in a loop over it", "List<int>? a = new() { 1, 2 }; return T.Try(() => { foreach (var x in a) a?[1] = 5; return 1; });"),
        ("a dictionary's guarded compound", "Dictionary<string, int>? m = new() { [\"k\"] = 1 }; m?[\"k\"] += 2; return m[\"k\"];"),
        ("writes in range", "var a = new[] { 1, 2, 3 }; a[0] = 5; a[1] += 5; a[2]++; a[^1] *= 2; var b = a[0] = 6; return string.Join(\"|\", a) + \"|\" + b;"),
        ("deconstructions in range", "var a = new[] { 1, 2, 3 }; var i = 0; (a[i++], a[i++]) = (a[1], a[0]); (a[^1], a[0]) = (a[0], a[^1]); var g = new int[1, 2]; (g[0, 1], g[0, 0]) = (4, 5); return string.Join(\"|\", a) + \"|\" + i + \"|\" + g[0, 0] + g[0, 1];"),
        ("a postfix answers the old value", "var a = new[] { 1, 2 }; var i = 0; var old = a[i++]++; return old + \"|\" + a[0] + \"|\" + i;"),
    ];

    private static readonly (string, string)[] NamedOnce =
    [
        ("??= over a class", "var a = new[] { new Node(), new Node() }; var i = 0; a[i++].Name ??= \"y\"; return a[0].Name + \"|\" + a[1].Name + \"|\" + i;"),
        ("??= over a struct", "var a = new Dot[2]; var i = 0; a[i++].Name ??= \"y\"; return a[0].Name + \"|\" + a[1].Name + \"|\" + i;"),
        ("??= over an element", "var a = new string?[2]; var i = 0; a[i++] ??= \"y\"; return a[0] + \"|\" + a[1] + \"|\" + i;"),
        ("??= behind a call", "var leaf = new Leaf(); leaf.Self().Self().Next ??= new Leaf(); return leaf.Asked + \"|\" + (leaf.Next is null);"),
        ("a write", "var d = new Deck(); var b = d.Dots[0]; d.Dots[d.Next()].X = 9; return b.X + \"|\" + d.Dots[0].X + \"|\" + d.N;"),
        ("a compound", "var d = new Deck(); var b = d.Dots[0]; d.Dots[d.Next()].X += 9; return b.X + \"|\" + d.Dots[0].X + \"|\" + d.N;"),
        ("a step", "var d = new Deck(); var b = d.Dots[0]; var old = d.Dots[d.Next()].X++; return b.X + \"|\" + d.Dots[0].X + \"|\" + old + \"|\" + d.N;"),
        ("a method", "var d = new Deck(); var b = d.Dots[0]; d.Dots[d.Next()].Move(9); return b.X + \"|\" + d.Dots[0].X + \"|\" + d.N;"),
        ("a platform's out", "var d = new Deck(); var b = d.Dots[0]; int.TryParse(\"7\", out d.Dots[d.Next()].X); return b.X + \"|\" + d.Dots[0].X + \"|\" + d.N;"),
        ("an app's ref", "void Add(ref int x) => x += 4; var d = new Deck(); var b = d.Dots[0]; Add(ref d.Dots[d.Next()].X); return b.X + \"|\" + d.Dots[0].X + \"|\" + d.N;"),
        ("the array too", "var d = new Deck(); var b = d.Dots[1]; d.All()[1].X = 9; return b.X + \"|\" + d.Dots[1].X + \"|\" + d.N;"),
        ("from the end", "var d = new Deck(); var b = d.Dots[2]; d.All()[^1].X = 9; return b.X + \"|\" + d.Dots[2].X + \"|\" + d.N;"),
        ("a tuple's write", "var d = new Deck(); var b = d.Pairs[0]; d.Pairs[d.Next()].A = 9; return b.A + \"|\" + d.Pairs[0].A + \"|\" + d.N;"),
        ("a tuple's compound", "var d = new Deck(); var b = d.Pairs[0]; d.Pairs[d.Next()].A += 9; return b.A + \"|\" + d.Pairs[0].A + \"|\" + d.N;"),
        ("a tuple's ??=", "var d = new Deck { N = 1 }; var b = d.Pairs[1]; d.Pairs[d.Next()].B ??= \"z\"; return b.B + \"|\" + d.Pairs[1].B + \"|\" + d.N;"),
        ("a tuple's out", "var d = new Deck(); var b = d.Pairs[0]; int.TryParse(\"7\", out d.Pairs[d.Next()].A); return b.A + \"|\" + d.Pairs[0].A + \"|\" + d.N;"),
        ("a cell's write", "var d = new Deck(); var b = d.Grid[0, 1]; d.Grid[d.Next(), 1].X = 9; return b.X + \"|\" + d.Grid[0, 1].X + \"|\" + d.N;"),
        ("a cell's compound", "var d = new Deck(); var b = d.Grid[0, 1]; d.Grid[d.Next(), d.Next()].X += 9; return b.X + \"|\" + d.Grid[0, 1].X + \"|\" + d.N;"),
        ("a cell's method", "var d = new Deck(); var b = d.Grid[0, 0]; d.Grid[d.Next(), 0].Move(9); return b.X + \"|\" + d.Grid[0, 0].X + \"|\" + d.N;"),
        ("a cell's out", "var d = new Deck(); var b = d.Grid[0, 0]; int.TryParse(\"7\", out d.Grid[d.Next(), 0].X); return b.X + \"|\" + d.Grid[0, 0].X + \"|\" + d.N;"),
        ("a cell past the end", "var d = new Deck(); return T.Try(() => d.Grid[5, 0].X = 2) + d.Grid.Length;"),
        ("a write in parentheses", "var a = new Dot[2]; var i = 0; var b = a[0]; (a[i++]).X = 9; ((a[i])).X += 4; return a[0].X + \"|\" + a[1].X + \"|\" + b.X + \"|\" + i;"),
        ("a value in a value", "var lines = new Line[2]; var i = 0; var b = lines[0]; lines[i++].From.X = 9; return b.From.X + \"|\" + lines[0].From.X + \"|\" + i;"),
        ("the index in the value", "var a = new Dot[2]; var i = 0; var b = a[0]; a[i].X = i = 1; return a[0].X + \"|\" + a[1].X + \"|\" + b.X;"),
        ("the element and its position in a value", "var a = new Dot[2]; var i = 0; var b = a[0]; a[i++].X = a[i++].X + i; return a[0].X + \"|\" + a[1].X + \"|\" + b.X + \"|\" + i;"),
    ];

    private static readonly (string, string)[] TheValueRunsFirst =
    [
        ("a compound whose value writes the element", "T.Ts[0] = (\"\", 0); T.Ts[T.Ix()].A += T.V(); return T.Ts[0].A;"),
        ("the same by a plain index", "T.Ts[0] = (\"\", 0); T.Ts[0].A += T.V(); return T.Ts[0].A;"),
        ("a local's tuple", "var t = (A: \"\", B: 0); string V() { t.A = \"w\"; t.B = 3; return \"v1\"; } t.A += V(); return t.A + t.B;"),
        ("a write whose value writes the element", "T.Ts[0] = (\"\", 0); T.Ts[T.Ix()].A = T.V() + \"!\"; return T.Ts[0].A;"),
        ("a write whose value writes another member", "var d = new Deck(); var b = d.Dots[0]; d.Dots[0].X = d.Later(); return b.X + \"|\" + b.Name + \"|\" + d.Dots[0].X + \"|\" + d.Dots[0].Name;"),
        ("a field's", "var d = new Deck(); var b = d.Held; d.Held.X = d.Later(); return b.X + \"|\" + d.Held.X + \"|\" + d.Held.Name;"),
        ("a field's compound", "var d = new Deck(); var b = d.Held; d.Held.X += d.Later(); return b.X + \"|\" + d.Held.X + \"|\" + d.Held.Name;"),
        ("a ??= whose value writes the element", "var d = new Deck(); var b = d.Dots[0]; d.Dots[0].Name ??= d.Late(); return b.Name + \"|\" + d.Dots[0].Name + \"|\" + d.Pairs[0].A;"),
        ("a ??= that does not write", "var d = new Deck(); d.Dots[0].Name = \"n\"; d.Dots[0].Name ??= d.Late(); return d.Dots[0].Name + \"|\" + d.Pairs[0].A;"),
        ("a method whose argument writes the value", "var d = new Deck(); var b = d.Held; d.Held.Move(d.Later()); return b.X + \"|\" + d.Held.X + \"|\" + d.Held.Name;"),
        ("a value that reads it whole", "var l = new Line(); l.From.X = 1; l.Lines = [l]; l.From.X = 2; return l.Lines[0].From.X + \"|\" + (l.Lines[0].Lines is null) + \"|\" + l.From.X;"),
        ("a chain", "var p = new Dot(1); var q = p; p.X = p.X + (p.X = 3); return p.X + \"|\" + q.X;"),
        ("a chain into two values", "var a = new Dot(1); var b = a; var c = a; a.X = b.X = 3; return a.X + \"|\" + b.X + \"|\" + c.X;"),
        ("an indexer of a value", "var s = new Shelf(2); var t = s; s[0] = 4; s.Top.X = 5; s[1] += 6; return t[0] + \"|\" + t.Top.X + \"|\" + s[1];"),
        ("an indexer that writes its value", "var a = new Dial { X = 1 }; var b = a; a[1] = 5; a[0] += 2; var dials = new Dial[1]; var c = dials[0]; var i = 0; dials[i++][i] = 5; return a.X + \"|\" + b.X + \"|\" + dials[0].X + \"|\" + c.X + \"|\" + i;"),
        ("a setter that writes its value", "var a = new Dial { X = 1 }; var b = a; a.Twice = 8; a.Twice += 2; a.Twice++; return a.X + \"|\" + b.X;"),
        ("a delegate that writes the value", "var p = new Dot(1); Func<string> f = () => { p.X = 10; return \"n\"; }; p.Name = f(); return p.X + \"|\" + p.Name;"),
        ("a method whose argument a delegate answers", "var p = new Dot(1); Func<int> f = () => { p.Name = \"f\"; return 4; }; p.Move(f()); return p.X + \"|\" + p.Name;"),
        ("an element whose value a delegate answers", "var d = new Deck(); Func<int> f = d.Later; d.Dots[0].X = f(); d.Held.X += f(); return d.Dots[0].X + \"|\" + d.Dots[0].Name + \"|\" + d.Held.X + \"|\" + d.Held.Name;"),
        ("a query that writes the value", "var p = new Dot(1); var q = new[] { 1, 2 }.Select(x => { p.Name += x; return x; }); p.X += q.Sum(); return p.X + \"|\" + p.Name;"),
        ("a property a derived class computes", "return new Bumping().Go();"),
        ("the text of an object", "var d = new Deck(); object o = new Loud(d); d.Held.Name = \"\" + o; return d.Held.X + \"|\" + d.Held.Name;"),
        ("a static's", "var b = T.Shared; T.Shared.X += T.Shared.Moved(2); var x = T.Shared.X; T.Shared = b; return x + \"|\" + b.X;"),
    ];

    private static readonly (string, string)[] OnACopy =
    [
        ("a choice", "var a = new Dot(1); var b = new Dot(2); var c = a.X == 1; (c ? a : b).Move(4); return a.X + \"|\" + b.X;"),
        ("a switch", "var a = new Dot(1); var n = a.X; (n switch { 1 => a, _ => default }).Move(4); return a.X;"),
        ("a ??", "Dot? n = null; var b = new Dot(1); (n ?? b).Move(4); n = b; (n ?? b).Move(4); return b.X + \"|\" + n.Value.X;"),
        ("an assignment", "var a = new Dot(1); Dot b; (b = a).Move(4); return a.X + \"|\" + b.X;"),
        ("an unboxing", "object o = new Dot(1); ((Dot)o).Move(4); return ((Dot)o).X;"),
        ("a box", "object o = new Dot(1); ((IMover)o).Move(4); return ((Dot)o).X;"),
        ("a nullable's value", "Dot? n = new Dot(1); n.Value.Move(4); n.GetValueOrDefault().Move(4); return n.Value.X;"),
        ("a nullable behind ?.", "var d = new Deck(); var answered = d.Maybe?.Plain(3); return answered + \"|\" + d.Maybe!.Value.X;"),
        ("a local's behind ?.", "Mover? m = new Mover { X = 1 }; var answered = m?.Plain(3); return answered + \"|\" + m.Value.X;"),
        ("a readonly field", "var d = new Deck(); d.Fixed.Move(4); return d.Fixed.X;"),
        ("an in parameter", "int Of(in Dot dot) { dot.Move(4); return dot.X; } var a = new Dot(1); return Of(in a) + \"|\" + a.X;"),
        ("a readonly member's this", "var a = new Dot(1); return a.Peeked() + \"|\" + a.PeekedAt() + \"|\" + a.X;"),
        ("a tuple's item answered by a call", "(Dot D, int N) Of(Dot dot) => (dot, 1); var a = new Dot(1); Of(a).D.Move(4); return a.X;"),
        ("a value read off a property", "var leaf = new Leaf { P = new Dot(1) }; leaf.P.Move(4); return leaf.P.X;"),
        ("the text of a property's value", "var d = new Deck(); return d.Teller.ToString() + \"|\" + d.Teller + \"|\" + $\"{d.Teller}\" + \"|\" + d.Teller.Told;"),
        ("the text of a variable", "var t = new Teller(); var u = t; var text = t.ToString() + t.ToString(); return text + \"|\" + t.Told + \"|\" + u.Told;"),
        ("a text written from a variable", "var t = new Teller(); var text = \"\" + t + t; return text + \"|\" + $\"{t}\" + \"|\" + t.Told;"),
        ("the hash of a property's value", "var d = new Deck(); return d.Teller.GetHashCode() + \"|\" + d.Teller.GetHashCode() + \"|\" + d.Teller.Told;"),
        ("a record struct's ==", "var d = new Deck(); var other = new Meter(2); return (d.Meter == other) + \"|\" + (d.Meter == other) + \"|\" + (d.Meter != other) + \"|\" + d.Meter.Read;"),
        ("a record struct's == on a variable", "var a = new Meter(1); var other = new Meter(2); return (a == other) + \"|\" + (a == other) + \"|\" + a.Read;"),
        ("a record struct's Equals on a variable", "var a = new Meter(1); var b = a; var other = new Meter(2); return a.Equals(other) + \"|\" + a.Equals(other) + \"|\" + a.Read + \"|\" + b.Read;"),
        ("a getter that writes its value", "var t = new Ticker(); var u = t; var read = t.Next + \"|\" + t[3] + \"|\" + t.Next; return read + \"|\" + u.Next;"),
        ("a getter of a property's value", "var d = new Deck(); return d.Ticker.Next + \"|\" + d.Ticker.Next + \"|\" + d.Ticker[2] + \"|\" + d.Ticker.Next;"),
        ("a getter of an element", "var d = new Deck(); var b = d.Tickers[0]; var read = d.Tickers[d.Next()].Next + d.Tickers[0].Next; return read + \"|\" + b.Next + \"|\" + d.N;"),
        ("a getter a readonly member reads", "var t = new Ticker(); return t.Peeked() + \"|\" + t.Peeked() + \"|\" + t.Twice() + \"|\" + t.Next;"),
        ("a getter behind a guard", "Ticker? t = new Ticker(); var first = t?.Next; return first + \"|\" + t?.Next + \"|\" + t!.Value.Next;"),
        ("a getter of a loop's variable", "var tickers = new Ticker[1]; var seen = 0; foreach (var t in tickers) seen += t.Next; return seen + \"|\" + tickers[0].Next;"),
        ("a nullable record struct's ==", "Meter? a = new Meter(1); var other = new Meter(2); return (a == other) + \"|\" + (a == other) + \"|\" + a.Value.Read;"),
        ("a record struct's == with a nullable one", "var a = new Meter(1); Meter? other = new Meter(2), none = null; return (a == other) + \"|\" + (a != other) + \"|\" + (a == none) + \"|\" + (none == a) + \"|\" + (none == null) + \"|\" + a.Read;"),
        ("the text of a nullable variable", "Teller? t = new Teller(), none = null; var text = \"\" + t + $\"{t}\" + none; return text + \"|\" + t.Value.Told;"),
        ("an element is storage", "var a = new Dot[] { new(1) }; var b = a[0]; a[0].Move(4); return a[0].X + \"|\" + b.X;"),
    ];

    private static readonly (string, string)[] OnALoopsOrAUsingsVariable =
    [
        ("a getter read twice", "var tickers = new List<Ticker> { new(), new() }; var seen = \"\"; foreach (var t in tickers) seen += t.Next + \"|\" + t.Next + \";\"; return seen + tickers[0].Next;"),
        ("a method", "var dots = new Dot[] { new(1), new(2) }; var seen = \"\"; foreach (var dot in dots) { dot.Move(4); dot.Move(4); seen += dot.X + \";\"; } return seen + dots[0].X + dots[1].X;"),
        ("a method of a field", "var lines = new Line[1]; var seen = 0; foreach (var line in lines) { line.From.Move(4); seen += line.From.X; } return seen + \"|\" + lines[0].From.X;"),
        ("a method of a tuple's item", "var pairs = new (Dot D, int N)[] { (new(1), 2) }; var seen = 0; foreach (var pair in pairs) { pair.D.Move(4); seen += pair.D.X; } return seen + \"|\" + pairs[0].D.X;"),
        ("a variable a function holds", "var dots = new Dot[] { new(1), new(2) }; var asked = new List<Func<int>>(); foreach (var dot in dots) { asked.Add(() => dot.X); dot.Move(4); } return string.Join(\",\", asked.Select(ask => ask()));"),
        ("a part of a deconstruction", "var pairs = new (Dot D, int N)[] { (new(1), 2) }; var seen = 0; foreach (var (dot, n) in pairs) { dot.Move(n); seen += dot.X; } return seen + \"|\" + pairs[0].D.X;"),
        ("an element made into the variable's type", "var seen = \"\"; foreach (Tally tally in new[] { 1, 5 }) { tally.Up(); seen += tally.Up() + \";\"; } return seen;"),
        ("a using declaration", "string Walk() { using var walker = new Walker(3); var sum = 0; while (walker.MoveNext()) sum += walker.Current; return sum + \"|\" + walker.Current; } T.Left = 0; return Walk() + \"|\" + T.Left;"),
        ("a using statement", "T.Left = 0; var sum = 0; using (var walker = new Walker(3)) { while (walker.MoveNext()) sum += walker.Current; } return sum + \"|\" + T.Left;"),
        ("a method of a using's field", "T.Left = 0; using (var lease = new Lease { D = new(5) }) { lease.D.Move(4); lease.Drop(); } return T.Left;"),
        ("a using of what another name holds", "var kept = new Walker(3); T.Left = 0; using (var walker = kept) { walker.MoveNext(); walker.MoveNext(); } return kept.Current + \"|\" + T.Left;"),
    ];

    private static readonly (string, string)[] Guarded =
    [
        ("a method of a field", "var d = new Deck(); var b = d.Root!.D; d.Root?.D.Move(4); return b.X + \"|\" + d.Root.D.X;"),
        ("a local's field", "Leaf? leaf = new(); var b = leaf.D; leaf?.D.Move(4); return b.X + \"|\" + leaf.D.X;"),
        ("an element", "var d = new Deck(); var b = d.Root!.Dots[1]; d.Root?.Dots[1].Move(4); return b.X + \"|\" + d.Root.Dots[1].X;"),
        ("an element by a position that runs", "var d = new Deck(); var b = d.Root!.Dots[0]; d.Root?.Dots[d.Next()].Move(4); return b.X + \"|\" + d.Root.Dots[0].X + \"|\" + d.N;"),
        ("behind a call", "var d = new Deck(); var b = d.Root!.D; d.Root?.Self().D.Move(4); return b.X + \"|\" + d.Root.D.X + \"|\" + d.Root.Asked;"),
        ("an array's element", "var a = new Dot[] { new(1) }; Dot[]? n = a; var b = a[0]; n?[0].Move(4); return b.X + \"|\" + a[0].X;"),
        ("nothing", "var d = new Deck { Root = null }; d.Root?.Dots[d.Next()].Move(4); return d.N;"),
        ("a write of a field's member", "var d = new Deck(); var b = d.Root!.D; d.Root?.D.X = 9; return b.X + \"|\" + d.Root.D.X;"),
        ("a compound of a field's member", "var d = new Deck(); var b = d.Root!.D; d.Root?.D.X += 9; return b.X + \"|\" + d.Root.D.X;"),
        ("a write of an element's member", "var d = new Deck(); var b = d.Root!.Dots[0]; d.Root?.Dots[d.Next()].X = 9; return b.X + \"|\" + d.Root.Dots[0].X + \"|\" + d.N;"),
        ("a write of an array's element's member", "Dot[]? a = new Dot[] { new(1), new(2) }; var i = 0; var b = a[0]; a?[i++].X = 9; return b.X + \"|\" + a[0].X + \"|\" + a[1].X + \"|\" + i;"),
        ("a write behind a call", "var d = new Deck(); d.Root?.Self().Asked = 9; return d.Root!.Asked;"),
        ("a chain of guards", "var d = new Deck(); d.Root!.Next = new Leaf(); var b = d.Root.Next.D; d.Root?.Next?.D.X = 9; d.Root?.Next?.Next?.D.X = d.Next(); return b.X + \"|\" + d.Root.Next.D.X + \"|\" + d.N;"),
        ("a method through two guards", "var d = new Deck(); d.Root!.Next = new Leaf(); var b = d.Root.Next.D; d.Root?.Next?.D.Move(4); return b.X + \"|\" + d.Root.Next.D.X;"),
        ("in a loop over it", "var d = new Deck(); var seen = new List<Dot>(); for (var i = 0; i < 3; i++) { d.Root?.D.X += 1; seen.Add(d.Root!.D); } return string.Join(\",\", seen.Select(s => s.X));"),
        ("an operator of the value's own", "Rack? r = new(); var copy = r.M; r?.M.V <<= 2; return copy.V.X + \"|\" + r.M.V.X;"),
        ("a tuple's item", "Rack? r = new(); var b = r.Pair; r?.Pair.N += 5; r?.Pair.K = 9; r?.Pair.Item1 += 1; return r.Pair.N + \"|\" + r.Pair.K + \"|\" + b.N + \"|\" + b.K;"),
        ("a member of a tuple's item", "Rack? r = new(); r?.Rungs.A.I += 5; return r.Rungs.A.I;"),
        ("a nullable tuple's", "(Rung A, int B)? t = (new Rung { I = 1 }, 2); t?.A?.I += 5; t?.A.I += 1; return t.Value.A.I;"),
        ("a delegate in a tuple", "Rack? r = new(); var ran = 0; r?.Runs.F += () => ran++; r!.Runs.F!(); return ran;"),
        ("an event with accessors", "Rack? r = new(); var ran = 0; Action f = () => ran++; r?.Bell.Custom += f; r!.Bell.Fire(); r?.Bell.Custom -= f; r.Bell.Fire(); r?.Told.Custom += f; r.Told.Fire(); return ran;"),
        ("an event of a member", "Rack? r = new(); var ran = 0; r?.Rungs.A.Rang += () => ran++; r!.Rungs.A.Ring(); return ran;"),
        ("a cell", "int[,]? g = { { 1, 2 }, { 3, 4 } }; g?[1, 1] += 3; g?[0, 1] = 9; Rack? r = new(); r?.Grid[1, 0] += 5; return g![1, 1] + \"|\" + g[0, 1] + \"|\" + r!.Grid[1, 0];"),
        ("a nullable's value", "Rack? r = new(); r?.Slot!.Value.R.I += 5; return r!.Slot!.Value.R.I;"),
        ("what a nullable's value answers", "Rack? r = new(); Rack? none = null; return r?.Slot!.Value.R.I + \"|\" + (none?.Slot!.Value.R.I is null);"),
        ("an entry of a dictionary", "Dictionary<string, int>? m = new() { [\"k\"] = 1 }; m?[\"k\"] += 5; Rack? r = new(); r?.Map[\"a\"] += 1; return m![\"k\"] + \"|\" + r!.Map[\"a\"];"),
        ("an entry of an indexer's", "Rack? r = new(); r?[\"k\"] += 5; return r![\"k\"];"),
        ("an element from the end", "int[]? a = { 1, 2, 3 }; a?[^1] += 5; List<int>? l = new() { 1, 2 }; l?[^1] += 5; return a![2] + \"|\" + l![1];"),
        ("an element of a member", "Rack? r = new(); r?.Items[0] += 1; r?.Numbers[0] += 1; return r!.Items[0] + \"|\" + r.Numbers[0];"),
        ("a member of a list's element", "List<Rung>? l = new() { new Rung { By = 4 } }; l?[0].By += 10; l?[0]?.By += 10; return l![0].By;"),
        ("a member of what a call answers", "Rack? r = new(); r?.Rung(1).By += 10; return r!.Rungs.A.By + \"|\" + r.N;"),
        ("a coalescing write", "Leaf? leaf = new(); leaf?.Dots[0].Name ??= \"y\"; leaf?.Next ??= new Leaf(); leaf?.D.Name ??= \"z\"; return leaf!.Dots[0].Name + \"|\" + (leaf.Next is null) + \"|\" + leaf.D.Name;"),
        ("a local the argument replaces", "Leaf? leaf = new(); var old = leaf; var other = new Leaf(); int V() { leaf = other; return 4; } leaf?.D.Move(V()); return old.D.X + \"|\" + other.D.X;"),
        ("a local the argument empties", "Leaf? leaf = new(); var old = leaf; int V() { leaf = null; return 4; } leaf?.D.Move(V()); return old.D.X + \"|\" + (leaf is null);"),
        ("a local's element, the local replaced", "Dot[]? a = new Dot[] { new(1) }; var old = a; int V() { a = null; return 4; } a?[0].Move(V()); return old[0].X + \"|\" + (a is null);"),
        ("a local the value replaces", "Leaf? leaf = new(); var old = leaf; int V() { leaf = null; return 4; } leaf?.D.X += V(); return old.D.X + \"|\" + (leaf is null);"),
        ("a value that writes the field", "var d = new Deck(); Leaf? leaf = d.Root; int V() { d.Root!.D.X = 50; return 7; } leaf?.D.X += V(); return leaf!.D.X;"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AWritePastAnArraysEnd_IsRefused(bool typeAnnotations) => Same(typeAnnotations, PastTheEnd);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatNamesTheStorage_IsEvaluatedOnce(bool typeAnnotations) => Same(typeAnnotations, NamedOnce);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheValueRunsBeforeTheCopyIsMade(bool typeAnnotations) => Same(typeAnnotations, TheValueRunsFirst);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AMethodOfAValueThatIsNoStorage_RunsOnACopy(bool typeAnnotations) => Same(typeAnnotations, OnACopy);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AMethodOfALoopsOrAUsingsVariable_RunsOnIt(bool typeAnnotations) => Same(typeAnnotations, OnALoopsOrAUsingsVariable);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AWriteBehindAGuard_IsThePlainOne(bool typeAnnotations) => Same(typeAnnotations, Guarded);

    private static void Same(bool typeAnnotations, (string, string)[] cases)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types, typeAnnotations, cases);
    }
}
