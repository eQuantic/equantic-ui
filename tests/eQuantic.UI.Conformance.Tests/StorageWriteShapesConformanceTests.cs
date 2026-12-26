using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The shapes a write into a value is made in, each by the rule <see cref="StorageWriteConformanceTests"/> holds: what a call
/// lists for a <c>params</c> parameter and what a reference names are evaluated once and in C#'s order, a value that writes
/// another value inside the same storage is seen to, and a deconstruction, a subscription, a key counted from the end and a
/// nested initializer are writes too. An iterator and an async method of a struct write a copy of it (#2857).
/// <para>
/// Each case runs in the SDK's TypeScript and in plain JavaScript.
/// </para>
/// </summary>
public class StorageWriteShapesConformanceTests
{
    private const string Types = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading.Tasks;

        public struct Dot
        {
            public int X; public string? Name;
            public Dot(int x) { X = x; Name = null; }
            public void Move(int by) { X += by; }
            public int Moved(int by) { X += by; return X; }
        }
        public struct Line { public Dot From; public Dot To; }
        public struct Acc
        {
            public int X;
            public void Add(int a, params int[] rest) { X += a + rest.Length; }
            public void Fill(params List<int> rest) { X += rest.Count * 10; foreach (var one in rest) X += one; }
            public void Take(ref int a, int b) { X += b; a = 9; }
        }
        public struct Table
        {
            private int[] _v;
            public Table(int size) { _v = new int[size]; Asked = 0; }
            public int Asked;
            public int this[params int[] at] { get => _v[at[0]]; set => _v[at[0]] = value + at.Length; }
        }
        public struct Tally { public int N; public int this[params int[] by] { get { N += by.Length; return N; } } }
        public struct Loop { private int _a; public readonly int Count => 3; public int this[int at] { get => _a + at; set => _a = value + at; } }
        public struct Counted { public int N; public readonly int Count => 2; public int this[int by] { get { N += by; return N; } } }
        public struct Gauge { public int Reads, V; public int Value { get { Reads++; return V; } set { V = value; } } }
        public struct Cursor { public int At; public int Advance() => ++At; public int Next { get { At++; return At; } } }
        public struct Parser { public Cursor C; public int Last, Total; public void Add(int n) { Total += n; } }
        public struct Duo { public int X, Y; public void Swap() => (X, Y) = (Y, X); }
        public struct Peeker { public int X; public int Next => ++X; public readonly int Peeked() => Next; public readonly int Twice() => Next + Next; }
        public struct Bellows { public event Action? Rang; public void Ring() => Rang?.Invoke(); }
        public class Rung { public int By; }
        public struct Rooted { public Rung R; public int Asked; public Rung Node() { Asked++; return R; } }

        public interface IWalk { IEnumerable<int> Self(); }
        public struct Steps(int x) : IWalk
        {
            public int X = x;
            public IEnumerable<int> Self() { yield return X; X++; yield return X; }
            public IEnumerable<int> Mine { get { yield return X; X++; yield return X; } }
            public async Task<int> Later() { X++; await Task.CompletedTask; X++; return X; }
            public int Sum() { var sum = 0; foreach (var one in Self()) sum += one; return sum; }
        }

        public struct Counter(int start) { public int Next() => ++start; public int Read => start++; public readonly int Seen => start; }
        public struct Placed(Dot at) { public int Go() { at.X += 3; return at.X; } public int Went() => at.Moved(3); public readonly int X => at.X; }
        public struct Stepped(int x) { public IEnumerable<int> Self() { yield return x; x++; yield return x; } }

        public class Homes
        {
            private static readonly Dot Origin = new(1);
            private static readonly Dot Start;
            private static readonly Dot Set;
            static Homes() { Start = Origin; Start.Move(4); Set = Origin; Set.X = 9; }
            public static string All() => Origin.X + "|" + Start.X + "|" + Set.X;
        }
        public class Kept
        {
            public readonly Dot D;
            public Kept(Dot given) { D = given; D.Move(4); D.X += 1; Func<int> later = () => D.Moved(5); Answered = later(); }
            public int Answered;
        }
        public class Inited { private readonly Dot _d; public Dot D { get => _d; init { _d = value; _d.Move(4); } } }
        public class Framed { public Dot D = T.Shared; public Line L = T.Ruled; }
        public class Leaf { public Dot D = new(1); public Leaf? Below { get; set; } }

        public class Deck
        {
            public int N;
            public Acc S;
            public Table T = new(2);
            public Tally K;
            public Gauge G;
            public Dot Held = new(1);
            public Duo Pairing { get; set; } = new() { X = 1, Y = 2 };
            public Dot[] Dots = { new(1), new(2), new(3) };
            public int Next() => N++;
            public int Later() { Held.Name = "late"; Held.X = 50; G.V = 50; return 7; }
            public int Replaced() { S = new Acc { X = 10 }; return 0; }
        }

        public static class T
        {
            public static Dot Shared = new(1);
            public static Line Ruled;
            public static string After(Action first, Func<string> then) { first(); return then(); }
        }
        """;

    private static readonly (string, string)[] WhatACallTakes =
    [
        ("the elements a call lists", "var d = new Deck(); var b = d.S; d.S.Add(d.Next(), d.Next(), 2); return d.S.X + \"|\" + d.N + \"|\" + b.X;"),
        ("no element", "var d = new Deck { N = 4 }; d.S.Add(d.Next()); return d.S.X + \"|\" + d.N;"),
        ("the elements of a collection", "var d = new Deck(); d.S.Fill(1, 2); d.S.Fill(d.Next(), d.Next()); d.S.Fill(); return d.S.X + \"|\" + d.N;"),
        ("the keys of an indexer", "var d = new Deck(); var i = 0; d.T[i++, 2] = 5; d.T[d.Next() + 1] += 3; return d.T[0] + \"|\" + d.T[1] + \"|\" + i + \"|\" + d.N;"),
        ("the keys of a getter that writes", "var d = new Deck(); var b = d.K; var read = d.K[d.Next(), 1] + d.K[d.Next()]; return read + \"|\" + d.K.N + \"|\" + b.N + \"|\" + d.N;"),
        ("a reference before a value", "var d = new Deck(); var a = new int[2]; d.S.Take(ref a[d.Next()], d.Next()); return d.S.X + \"|\" + a[0] + \"|\" + a[1];"),
        ("a value before a reference", "var d = new Deck(); var a = new int[2]; d.S.Take(b: d.Next(), a: ref a[d.Next()]); return d.S.X + \"|\" + a[0] + \"|\" + a[1];"),
        ("a reference to a value's member", "var d = new Deck(); var b = d.Dots[0]; d.S.Take(ref d.Dots[d.Next()].X, d.Next()); return d.S.X + \"|\" + d.Dots[0].X + \"|\" + d.Dots[1].X + \"|\" + b.X;"),
        ("a reference whose position replaces the value", "var d = new Deck(); var a = new int[1]; d.S.Take(ref a[d.Replaced()], 1); return d.S.X + \"|\" + a[0];"),
        ("a reference to a position a later value steps", "var s = new Acc(); var a = new int[2]; var i = 0; s.Take(ref a[i], i++); s.Take(ref a[i], i); return s.X + \"|\" + a[0] + \"|\" + a[1];"),
    ];

    private static readonly (string, string)[] AValueInsideTheSameStorage =
    [
        ("a method of a value inside", "var p = new Parser(); p.Last = p.C.Advance(); var first = p.Last; p.Total += p.C.Advance(); p.Add(p.C.Advance()); return first + \"|\" + p.Last + \"|\" + p.Total + \"|\" + p.C.At;"),
        ("a tuple's item", "var t = (C: new Cursor(), N: 0); var u = t; t.N = t.C.Advance(); t.N += t.C.Next; return t.N + \"|\" + t.C.At + \"|\" + u.N + \"|\" + u.C.At;"),
        ("a deconstruction in the value", "var p = new Dot(1); var q = new Dot(5); int got; p.X = ((p, got) = (q, 7)).Item2; return p.X + \"|\" + q.X + \"|\" + got;"),
        ("a compound a getter that writes reads", "var d = new Deck(); var b = d.G; d.G.Value += d.Later(); return d.G.V + \"|\" + d.G.Reads + \"|\" + b.Reads + \"|\" + b.V;"),
        ("a compound a getter that writes reads, alone", "var g = new Gauge(); var b = g; g.Value += 2; g.Value++; return g.V + \"|\" + g.Reads + \"|\" + b.Reads;"),
    ];

    private static readonly (string, string)[] AParameterTheStructKeeps =
    [
        ("a method that steps it", "var a = new Counter(1); var b = a; a.Next(); return a.Next() + \"|\" + b.Next();"),
        ("a getter that steps it", "var a = new Counter(1); var b = a; var read = a.Read + a.Read; return read + \"|\" + a.Seen + \"|\" + b.Seen;"),
        ("a method that writes a value it holds", "var a = new Placed(new Dot(1)); var b = a; a.Go(); return a.X + \"|\" + b.X;"),
        ("a method that calls one of a value it holds", "var a = new Placed(new Dot(1)); var b = a; a.Went(); return a.X + \"|\" + b.X;"),
        ("an iterator that steps it", "var p = new Stepped(1); var first = string.Join(\",\", p.Self()); return first + \"|\" + string.Join(\",\", p.Self());"),
    ];

    private static readonly (string, string)[] AnArmsVariable =
    [
        ("a getter that writes", "object o = new Peeker(); return (o switch { Peeker p => p.Next + p.Next, _ => 0 }) + \"|\" + ((Peeker)o).X;"),
        ("a method", "object o = new Dot(1); return (o switch { Dot d => d.Moved(4) + \"|\" + d.X, _ => \"\" }) + \"|\" + ((Dot)o).X;"),
        ("a method over a variable", "var a = new Dot(1); return (a switch { { X: 1 } d => d.Moved(4), var d => d.Moved(9) }) + \"|\" + a.X;"),
        ("a method that writes by a deconstruction", "object o = new Duo { X = 1, Y = 2 }; return o switch { Duo d => T.After(() => d.Swap(), () => d.X + \"|\" + d.Y), _ => \"\" };"),
        ("an indexer that writes", "object o = new Counted { N = 1 }; return o switch { Counted c => c[2] + c[3], _ => 0 };"),
        ("a compound of a member", "object o = new Dot(1); return o switch { Dot d => (d.X += 4) + d.X, _ => 0 };"),
        ("a step of a number", "object o = 3; return o switch { int n when ++n > 3 => ++n, _ => 0 };"),
        ("in the guard", "object o = new Dot(1); return o switch { Dot d when d.Moved(4) > 4 => d.X, _ => 0 };"),
    ];

    private static readonly (string, string)[] OtherWrites =
    [
        ("a deconstruction into an element past the end of a class others derive from", "var d = new Deck(); var rungs = new Rung[1]; try { (rungs[d.Next() + 5], d.Held.X) = (new Rung(), d.Next()); } catch (IndexOutOfRangeException) { } return d.N + \"|\" + d.Held.X;"),
        ("the same into a value's", "var d = new Deck(); try { (d.Dots[d.Next() + 5], d.Held.X) = (new Dot(), d.Next()); } catch (IndexOutOfRangeException) { } return d.N + \"|\" + d.Held.X;"),
        ("the same counted from the end", "var d = new Deck(); var rungs = new Rung[2]; (rungs[^(d.Next() + 1)], d.Held.X) = (new Rung { By = 4 }, d.Next()); return rungs[1].By + \"|\" + d.N + \"|\" + d.Held.X;"),
        ("the same into a cell", "var d = new Deck(); var rungs = new Rung[1, 1]; try { (rungs[0, d.Next() + 5], d.Held.X) = (new Rung(), d.Next()); } catch (IndexOutOfRangeException) { } return d.N + \"|\" + d.Held.X;"),
        ("a deconstruction", "var d = new Deck(); var b = d.Dots[0]; (d.Dots[d.Next()].X, var y) = (9, 1); return b.X + \"|\" + d.Dots[0].X + \"|\" + y + \"|\" + d.N;"),
        ("a deconstruction whose value writes the field", "var d = new Deck(); (d.Held.X, var y) = (d.Later(), 1); return d.Held.X + \"|\" + d.Held.Name + \"|\" + y;"),
        ("a deconstruction into two values", "var a = new Dot(1); var b = a; var c = new Dot(2); var e = c; (a.X, c.X) = (c.X, a.X); return a.X + \"|\" + b.X + \"|\" + c.X + \"|\" + e.X;"),
        ("a deconstruction into two elements", "var a = new Dot[] { new(1), new(2) }; var b = a[0]; var i = 0; (a[i++].X, a[i].X) = (a[1].X, a[0].X); return a[0].X + \"|\" + a[1].X + \"|\" + b.X + \"|\" + i;"),
        ("a deconstruction nested", "var a = new Dot(1); var b = a; var n = 0; ((a.X, n), a.Name) = ((5, 6), \"n\"); return a.X + \"|\" + a.Name + \"|\" + b.X + \"|\" + (b.Name is null) + \"|\" + n;"),
        ("a method that writes by a deconstruction", "var a = new Duo { X = 1, Y = 2 }; var b = a; a.Swap(); return a.X + \"|\" + a.Y + \"|\" + b.X;"),
        ("the same through a property", "var d = new Deck(); d.Pairing.Swap(); return d.Pairing.X + \"|\" + d.Pairing.Y;"),
        ("a key from the end", "var a = new Loop(); var b = a; a[^1] = 5; a[^2] += 1; return a[0] + \"|\" + b[0];"),
        ("a key from the end of an element", "var loops = new Loop[1]; var b = loops[0]; var i = 0; loops[i++][^(i + 1)] = 5; return loops[0][0] + \"|\" + b[0] + \"|\" + i;"),
        ("a getter from the end that writes", "var t = new Counted(); var u = t; var read = t[^1] + t[^1]; return read + \"|\" + t.N + \"|\" + u.N;"),
        ("a subscription", "var n = 0; var a = new Bellows(); var b = a; a.Rang += () => n++; b.Ring(); a.Ring(); return n;"),
        ("a subscription to an element's", "var n = 0; var bells = new Bellows[1]; var b = bells[0]; var i = 0; bells[i++].Rang += () => n++; b.Ring(); bells[0].Ring(); return n + \"|\" + i;"),
        ("a nested initializer", "var c = new Framed { D = { X = 5 }, L = { From = { X = 7 } } }; return c.D.X + \"|\" + T.Shared.X + \"|\" + c.L.From.X + \"|\" + T.Ruled.From.X;"),
        ("a parameter by reference", "void Bump(ref Dot d) { d.X = 9; } var a = new Dot(1); var b = a; Bump(ref a); return a.X + \"|\" + b.X;"),
        ("a tuple by reference", "void Turn(ref (int A, int B) t) { t.A = 9; } var a = (A: 1, B: 2); var b = a; Turn(ref a); return a.A + \"|\" + b.A;"),
        ("a value inside one by reference", "void Grow(ref Line l) { l.From.X = 3; l.To.Move(4); } var a = new Line(); var b = a; Grow(ref a); return a.From.X + \"|\" + a.To.X + \"|\" + b.From.X + \"|\" + b.To.X;"),
        ("a parameter out", "bool Make(out Dot d) { d = T.Shared; d.X = 5; return true; } var x = Make(out var m) ? m.X : 0; return x + \"|\" + T.Shared.X;"),
        ("a member of an object a property answers", "var l = new Leaf { Below = new Leaf() }; var b = l.Below.D; l.Below.D.X = 5; return b.X + \"|\" + l.Below.D.X;"),
        ("a member of a list's element's", "var l = new List<Leaf> { new() }; var b = l[0].D; l[0].D.X = 5; return b.X + \"|\" + l[0].D.X;"),
        ("a member of a dictionary's entry's", "var m = new Dictionary<string, Leaf> { [\"k\"] = new() }; var b = m[\"k\"].D; m[\"k\"].D.X = 5; return b.X + \"|\" + m[\"k\"].D.X;"),
        ("a position that is computed", "var a = new Dot[] { new(1), new(2) }; var i = 0; var b = a[1]; a[i + 1].X = 5; return b.X + \"|\" + a[1].X;"),
    ];

    private static readonly (string, string)[] WhatMayBeWritten =
    [
        ("a static readonly field in its constructor", "return Homes.All();"),
        ("a readonly field in its constructor", "var a = new Dot(1); var k = new Kept(a); return a.X + \"|\" + k.D.X + \"|\" + k.Answered;"),
        ("a readonly field in an init accessor", "var a = new Dot(1); var k = new Inited { D = a }; return a.X + \"|\" + k.D.X;"),
        ("a getter read bare in a readonly member", "var t = new Peeker { X = 1 }; var u = t; return t.Peeked() + \"|\" + t.Twice() + \"|\" + t.X + \"|\" + u.X;"),
        ("a method of a nullable's value on the way to a write", "Rooted? maybe = new Rooted { R = new Rung() }; maybe?.Node().By = 3; return maybe!.Value.Asked + \"|\" + maybe.Value.R.By;"),
        ("an iterator", "var p = new Steps(1); var l = p.Self().ToList(); return string.Join(\",\", l) + \"|\" + p.X + \"|\" + p.Sum() + \"|\" + p.X;"),
        ("an iterator's getter", "var p = new Steps(1); var l = p.Mine.ToList(); return string.Join(\",\", l) + \"|\" + p.X;"),
        ("an iterator of a box", "IWalk w = new Steps(1); return string.Join(\",\", w.Self()) + \"|\" + string.Join(\",\", w.Self());"),
        ("an async method", "var p = new Steps(1); _ = p.Later(); return p.X;"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatACallTakes_IsEvaluatedOnceAndInItsOrder(bool typeAnnotations) => Same(typeAnnotations, WhatACallTakes);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AValueThatWritesInsideTheStorage_RunsBeforeTheCopyIsMade(bool typeAnnotations) => Same(typeAnnotations, AValueInsideTheSameStorage);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AWriteInAnotherShape_LeavesTheOtherNamesAsTheyWere(bool typeAnnotations) => Same(typeAnnotations, OtherWrites);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AParameterAStructKeeps_IsStateOfTheValue(bool typeAnnotations) => Same(typeAnnotations, AParameterTheStructKeeps);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatASwitchsArmBinds_IsAVariableTheArmCanWrite(bool typeAnnotations) => Same(typeAnnotations, AnArmsVariable);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AMethodWritesWhatItsReceiverIsHeldIn_OnlyWhereCSharpLetsIt(bool typeAnnotations) => Same(typeAnnotations, WhatMayBeWritten);

    private static void Same(bool typeAnnotations, (string, string)[] cases)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types, typeAnnotations, cases);
    }
}
