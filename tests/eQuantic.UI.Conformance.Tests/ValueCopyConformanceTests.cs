using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A mutable struct and a value tuple are copied where C# copies them, never shared (#560). C# copies
/// such a value on every assignment, argument, return and boxing, and JavaScript handed the same object
/// over, so a write through one name showed through every other. The twin copies on write: the
/// variable, parameter, field or element that holds the value is given a copy before a member is
/// written or a method that writes the value's state is called, and <c>this</c> is copied where it
/// leaves its struct's member. A capture still reads the variable, as C#'s closure does.
/// </summary>
public class ValueCopyConformanceTests
{
    private const string Types =
        "public struct Pt { public int X; public int Y; public void Move(int by) { X += by; } public int Sum() => X + Y; "
        + "public int Twice() { System.Action<int> f = Move; f(3); f(3); return X; } public int Once() { System.Action<int> f = this.Move; f(2); return X; } }\n"
        + "public struct Line { public Pt A; public Pt B; }\n"
        + "public record Holder { public Pt P; public Pt Prop { get; set; } }\n"
        + "public struct Snapper { public int V; public int Snap() { var copy = this; V = 5; return copy.V; } }\n"
        + "public struct Pair { public int A; public int B; static void Swap(ref int x, ref int y) { var t = x; x = y; y = t; } public void Flip() => Swap(ref A, ref B); }\n";

    [SkippableTheory]
    // A tuple and a struct read into another variable keep their value when the first is written.
    [InlineData("var t = (1, 2); var u = t; t.Item1 = 9; return u.Item1 + \"|\" + t.Item1;")]                 // "1|9"
    [InlineData("var a = new Pt { X = 1, Y = 2 }; var b = a; a.X = 9; return b.X + \"|\" + a.X;")]             // "1|9"
    // An argument is the callee's own copy.
    [InlineData("void Bump(Pt p) { p.X += 10; } var a = new Pt { X = 1 }; Bump(a); return a.X;")]             // 1
    // A method that writes the value's state writes the caller's copy only.
    [InlineData("var c = new Pt { X = 1 }; var d = c; c.Move(4); return c.X + \"|\" + d.X + \"|\" + c.Sum();")] // "5|1|5"
    // A value inside a value, an element of an array and a struct field of a class.
    [InlineData("var l = new Line(); var m = l; l.A.X = 5; return l.A.X + \"|\" + m.A.X;")]                   // "5|0"
    [InlineData("var arr = new Pt[2]; var p = arr[0]; arr[0].X = 7; arr[1].Move(2); return arr[0].X + \"|\" + p.X + \"|\" + arr[1].X;")] // "7|0|2"
    [InlineData("var h = new Holder(); var q = h.P; h.P.X = 3; h.P.Y++; return h.P.X + \"|\" + h.P.Y + \"|\" + q.X;")] // "3|1|0"
    // A boxing is a copy, and a capture reads the variable.
    [InlineData("var a = new Pt { X = 1 }; object o = a; a.X = 2; return ((Pt)o).X + \"|\" + a.X;")]          // "1|2"
    [InlineData("var t = (1, 2); System.Func<int> f = () => t.Item1; t.Item1 = 9; return f();")]
    [InlineData("var p = new Pt { X = 1 }; object a = p; object b = p; return object.ReferenceEquals(a, b) + \"|\" + ((Pt)a).X;")] // "False|1"              // 9
    // `this` leaving its member is a copy, and a mutating call on a property's value runs on a copy.
    [InlineData("var s = new Snapper { V = 1 }; return s.Snap() + \"|\" + s.V;")]                              // "1|5"
    [InlineData("var h = new Holder(); h.Prop = new Pt { X = 1 }; h.Prop.Move(5); return h.Prop.X;")]         // 1
    // A mutating call on a foreach variable runs on a copy, and a deconstruction writes its values' copies.
    [InlineData("var arr = new Pt[] { new Pt { X = 1 } }; foreach (var p in arr) p.Move(5); return arr[0].X;")] // 1
    [InlineData("var a = new Pt { X = 1, Y = 2 }; var b = a; (a.X, a.Y) = (5, 6); return b.X + \"|\" + a.X;")] // "1|5"
    // A method that writes the value through a ref argument writes the caller's copy only.
    [InlineData("var p = new Pair { A = 1, B = 2 }; var q = p; p.Flip(); return q.A + \"|\" + p.A;")]       // "1|2"
    // A write handed to a builder as its value is one argument.
    [InlineData("var sb = new System.Text.StringBuilder(); var p = new Pt { X = 3 }; var q = p; sb.Append(p.X++); return sb + \"|\" + p.X + \"|\" + q.X;")] // "3|4|3"
    [InlineData("var p = new Pt { X = 1 }; System.Action<int> f = p.Move; f(4); f(4); return p.X;")]           // 1: the delegate moves its own copy
    [InlineData("var p = new Pt { X = 1 }; return p.Twice() + \"|\" + p.Once() + \"|\" + p.X;")]           // "1|1|1": over a copy of `this`
    // An out or a ref into a member writes the variable it names, and no other name that holds the value (#2561).
    [InlineData("void Read(out int x, out int y) { x = 5; y = 6; } var a = new Pt { X = 1, Y = 2 }; var b = a; Read(out a.X, out a.Y); return b.X + \"|\" + b.Y + \"|\" + a.X + \"|\" + a.Y;")] // "1|2|5|6"
    [InlineData("void Step(ref int x) { x += 4; } var l = new Line(); var m = l; Step(ref l.A.X); return m.A.X + \"|\" + l.A.X;")]    // "0|4"
    [InlineData("var t = (1, 2); var u = t; int.TryParse(\"7\", out t.Item1); return u.Item1 + \"|\" + t.Item1;")]                 // "1|7"
    [InlineData("var d = new System.Collections.Generic.Dictionary<string, int> { [\"k\"] = 8 }; var a = new Pt { X = 1 }; var b = a; d.TryGetValue(\"k\", out a.X); return b.X + \"|\" + a.X;")] // "1|8"
    [InlineData("var s = new Pt { X = 9 }; void Both(out Pt p, out int x) { p = s; x = 4; } Pt a; Both(out a, out a.X); return s.X + \"|\" + a.X;")] // "9|4": the value an earlier out handed over
    [InlineData("var s = new Pt { X = 9 }; void Both(out Pt p, out int x) { p = s; x = 4; } Both(out Pt a, out a.X); return s.X + \"|\" + a.X;")]    // "9|4": into a variable the call declares
    public void AMutableValue_IsCopiedWhereCSharpCopiesIt(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Types);
    }

    private const string Cells =
        "public struct Cell { public int Value; public Pt In; public void Add(int by) { Value += by; } public int Sum(int by) => Value + by; public static Cell operator +(Cell a, int by) { a.Value += by; return a; } "
        + "public static Cell operator *(Cell a, int by) => a; public static Cell operator ++(Cell a) { a.Value++; return a; } "
        + "public int TakeFrom(ref Cell other) { other.Value -= 1; Value += 1; return Value; } public void Both(int value, int x) { (Value, In.X) = (value, x); } "
        + "public int this[int i] { get => i == 0 ? Value : In.X; set { if (i == 0) Value = value; else In.X = value; } } public void First(int value) { this[0] = value; } }\n"
        + "public struct Pt { public int X; public int Y; }\n"
        + "public record Put { public Cell At; public Cell[] All = new Cell[2]; public int Keep(Cell c) { At = c; return 5; } public int KeepIn(in Cell c) { At = c; return 5; } public Cell Back(in Cell c) => c; public int Store(int by) { At = All[0]; return by; } "
        + "public void Own() { All[0].Value = 1; All[0].Value = Store(4); } }\n";

    /// <summary>
    /// A <c>ref</c> parameter is the caller's variable: what its method writes changes that variable, at once, and no other
    /// name that holds the value (#2686). Written in place on the object the names share, it changed them all.
    /// </summary>
    [SkippableTheory]
    [InlineData("void Step(ref Cell c) { c.Value++; } var a = new Cell { Value = 1 }; var b = a; Step(ref a); return b.Value + \"|\" + a.Value;")] // "1|2"
    [InlineData("void Step(ref Cell c) { c.In.X = 7; } var a = new Cell(); var b = a; Step(ref a); return b.In.X + \"|\" + a.In.X;")] // "0|7"
    [InlineData("var put = new Put { At = new Cell { Value = 1 } }; void Set(ref Cell c) { c = put.At; c.Value = 5; } var a = new Cell(); Set(ref a); return put.At.Value + \"|\" + a.Value;")] // "1|5"
    [InlineData("void Step(ref Cell c) { var was = c; c.Value = 9; c.In.X = was.Value; } var a = new Cell { Value = 1 }; Step(ref a); return a.Value + \"|\" + a.In.X;")] // "9|1": what leaves the method is a copy
    [InlineData("var put = new Put(); void Step(ref Cell c) { c.Value = put.Keep(c); } var a = new Cell { Value = 1 }; Step(ref a); return put.At.Value + \"|\" + a.Value;")] // "1|5"
    [InlineData("Cell Step(ref Cell c) { var next = c.Value > 0 ? c : new Cell(); c.Value = 9; return next; } var a = new Cell { Value = 1 }; return Step(ref a).Value + \"|\" + a.Value;")] // "1|9": by way of a choice
    [InlineData("void Swap(ref Cell x, ref Cell y) { var t = x; x = y; y = t; } var a = new Cell { Value = 1 }; var b = new Cell { Value = 2 }; var c = a; Swap(ref a, ref b); a.Value += 10; return a.Value + \"|\" + b.Value + \"|\" + c.Value;")] // "12|1|1"
    [InlineData("void Swap(ref Cell x, ref Cell y) { (x, y) = (y, x); } var a = new Cell { Value = 1 }; var b = new Cell { Value = 2 }; Swap(ref a, ref b); a.Value += 10; return a.Value + \"|\" + b.Value;")] // "12|1"
    [InlineData("void Step(ref Cell x, ref Cell y) { x.Value++; y.Value += 10; } var a = new Cell { Value = 1 }; var b = a; Step(ref a, ref a); return a.Value + \"|\" + b.Value;")] // "12|1": one variable twice
    [InlineData("void Step((int, int) given, ref (int, int) t) { t = given; t.Item1 = 9; } var u = (1, 2); var v = (3, 4); Step(u, ref v); return u.Item1 + \"|\" + v.Item1 + \"|\" + v.Item2;")] // "1|9|2"
    [InlineData("var put = new Put { At = new Cell { Value = 1 } }; void Set(ref Cell c) { (c, _) = (put.At, 1); c.Value = 5; } var a = new Cell(); Set(ref a); return put.At.Value + \"|\" + a.Value;")] // "1|5"
    [InlineData("var put = new Put { At = new Cell { Value = 1 } }; void Get(out Cell c) { c = put.At; } void Set(ref Cell c) { Get(out c); c.Value = 5; } var a = new Cell(); Set(ref a); return put.At.Value + \"|\" + a.Value;")] // "1|5"
    [InlineData("var map = new Dictionary<string, Cell> { [\"k\"] = new Cell { Value = 1 } }; void Set(ref Cell c) { map.TryGetValue(\"k\", out c); c.Value = 5; } var a = new Cell(); Set(ref a); return map[\"k\"].Value + \"|\" + a.Value;")] // "1|5"
    [InlineData("void Inner(ref Cell c) { c.Value = 3; } void Outer(ref Cell c) { var was = c; Inner(ref c); c.Value += was.Value; } var a = new Cell { Value = 1 }; var b = a; Outer(ref a); return a.Value + \"|\" + b.Value;")] // "4|1"
    [InlineData("void Plus(ref Cell c) { c += 4; } var a = new Cell { Value = 1 }; var b = a; Plus(ref a); return a.Value + \"|\" + b.Value;")] // "5|1"
    // An element, a field, and one whose position runs code.
    [InlineData("void Step(ref Cell c) { c.Value++; } var all = new Cell[2]; var b = all[1]; Step(ref all[1]); return b.Value + \"|\" + all[1].Value;")] // "0|1"
    [InlineData("void Step(ref Cell c) { c.Value++; } var put = new Put(); var b = put.At; Step(ref put.At); return b.Value + \"|\" + put.At.Value;")] // "0|1"
    [InlineData("void Step(ref Cell c) { c.Value++; } var all = new Cell[2]; var i = 0; var b = all[0]; Step(ref all[i++]); return b.Value + \"|\" + all[0].Value + \"|\" + i;")] // "0|1|1"
    // A lambda reads the variable while the method runs.
    [InlineData("var a = new Cell { Value = 1 }; Func<int> read = () => a.Value; int Step(ref Cell c) { c.Value = 7; return read(); } return Step(ref a) + \"|\" + a.Value;")] // "7|7"
    [InlineData("var a = new Cell { Value = 1 }; Func<int> read = () => a.Value; int Set(ref Cell c) { c = new Cell { Value = 7 }; return read(); } return Set(ref a) + \"|\" + a.Value;")] // "7|7"
    // A method that writes both its own value and one it is handed.
    [InlineData("var a = new Cell { Value = 1 }; var b = new Cell { Value = 5 }; var c = a; var d = b; a.TakeFrom(ref b); return a.Value + \"|\" + b.Value + \"|\" + c.Value + \"|\" + d.Value;")] // "2|4|1|5"
    public void ARefParameter_IsTheCallersVariable(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Cells);
    }

    /// <summary>
    /// What a <c>ref</c> parameter's method hands on is a copy, wherever it goes: the value of an assignment and of a step, a
    /// <c>??</c>, a pattern's variable, an operator's answer and an <c>in</c>. So is what a generic method, which cannot write
    /// a value it knows nothing of in place, is handed and hands back.
    /// </summary>
    [SkippableTheory]
    [InlineData("void Set(ref Cell c, Cell to, List<int> seen) { var kept = c = to; c.Value = 5; seen.Add(kept.Value); } var a = new Cell(); var seen = new List<int>(); Set(ref a, new Cell { Value = 1 }, seen); return seen[0] + \"|\" + a.Value;")] // "1|5"
    [InlineData("Cell Set(ref Cell c, Cell to) => c = to; var a = new Cell(); var b = Set(ref a, new Cell { Value = 1 }); a.Value = 5; return b.Value + \"|\" + a.Value;")] // "1|5"
    [InlineData("var put = new Put(); void Set(ref Cell c, Cell to) { put.Keep(c = to); c.Value = 5; } var a = new Cell(); Set(ref a, new Cell { Value = 1 }); return put.At.Value + \"|\" + a.Value;")] // "1|5"
    [InlineData("void Set(ref Cell c, List<int> seen) { Cell x; x = (c += 4); c.Value = 50; seen.Add(x.Value); } var a = new Cell { Value = 1 }; var seen = new List<int>(); Set(ref a, seen); return seen[0] + \"|\" + a.Value;")] // "5|50"
    [InlineData("void Set(ref Cell c, ref Cell d, Cell to) { c = d = to; c.Value = 5; } var a = new Cell(); var b = new Cell(); Set(ref a, ref b, new Cell { Value = 1 }); return a.Value + \"|\" + b.Value;")] // "5|1"
    [InlineData("void Set(ref (int, int) c, List<int> seen) { var kept = c = (1, 2); c.Item1 = 5; seen.Add(kept.Item1); } var a = (0, 0); var seen = new List<int>(); Set(ref a, seen); return seen[0] + \"|\" + a.Item1;")] // "1|5"
    [InlineData("var a = new Cell { Value = 1 }; Func<int> read = () => a.Value; int Next(ref Cell c) { c++; return read(); } return Next(ref a) + \"|\" + a.Value;")] // "2|2": a step is written at once
    [InlineData("int Next(ref Cell c) { var was = c++; c.Value = 50; return was.Value; } var a = new Cell { Value = 1 }; return Next(ref a) + \"|\" + a.Value;")] // "1|50"
    [InlineData("int Next(ref Cell c) { var now = ++c; c.Value = 50; return now.Value; } var a = new Cell { Value = 1 }; return Next(ref a) + \"|\" + a.Value;")] // "2|50"
    [InlineData("int Step(Cell? maybe, ref Cell c) { var kept = maybe ?? c; c = new Cell { Value = 9 }; return kept.Value; } var a = new Cell { Value = 1 }; return Step(null, ref a) + \"|\" + a.Value;")] // "1|9"
    [InlineData("int Step(Cell? maybe, ref Cell c) { maybe ??= c; c.Value = 9; return maybe.Value.Value; } var a = new Cell { Value = 1 }; return Step(null, ref a) + \"|\" + a.Value;")] // "1|9"
    [InlineData("int Step(ref Cell c) { if (c is var kept) { c.Value = 9; return kept.Value; } return -1; } var a = new Cell { Value = 1 }; return Step(ref a) + \"|\" + a.Value;")] // "1|9"
    [InlineData("int Step(ref Cell c) { if (c is { Value: 1 } kept) { c.Value = 9; return kept.Value; } return -1; } var a = new Cell { Value = 1 }; return Step(ref a) + \"|\" + a.Value;")] // "1|9"
    [InlineData("int Step(ref Cell c) { switch (c) { case var kept: c.Value = 9; return kept.Value; } } var a = new Cell { Value = 1 }; return Step(ref a) + \"|\" + a.Value;")] // "1|9"
    [InlineData("int Step(ref Cell c) { return c switch { var kept => Bump(ref c) + kept.Value * 100 }; } int Bump(ref Cell c) { c.Value = 9; return c.Value; } var a = new Cell { Value = 1 }; return Step(ref a) + \"|\" + a.Value;")] // "109|9"
    [InlineData("int Step(ref (Cell, int) c) { if (c is (var kept, _)) { c.Item1.Value = 9; return kept.Value; } return -1; } var a = (new Cell { Value = 1 }, 2); return Step(ref a) + \"|\" + a.Item1.Value;")] // "1|9"
    [InlineData("int Step(ref Cell c) { var kept = c * 0; c.Value = 9; return kept.Value; } var a = new Cell { Value = 1 }; return Step(ref a) + \"|\" + a.Value;")] // "1|9": an operator that answers what it was given
    [InlineData("var put = new Put(); int Step(ref Cell c) { put.KeepIn(in c); var kept = put.Back(in c); c.Value = 9; return kept.Value; } var a = new Cell { Value = 1 }; return Step(ref a) + \"|\" + put.At.Value + \"|\" + a.Value;")] // "1|1|9"
    [InlineData("int Step(ref Cell c) { Cell kept; (kept, _) = (c, 1); c.Value = 9; return kept.Value; } var a = new Cell { Value = 1 }; return Step(ref a) + \"|\" + a.Value;")] // "1|9"
    // A type parameter's.
    [InlineData("void Set<T>(ref T slot, T value) => slot = value; void Fill(ref Cell c, Cell to) { Set(ref c, to); c.Value = 5; } var a = new Cell(); var b = new Cell { Value = 1 }; Fill(ref a, b); return a.Value + \"|\" + b.Value;")] // "5|1"
    [InlineData("void Get<T>(out T slot, T value) => slot = value; void Fill(ref Cell c, Cell to) { Get(out c, to); c.Value = 5; } var a = new Cell(); var b = new Cell { Value = 1 }; Fill(ref a, b); return a.Value + \"|\" + b.Value;")] // "5|1"
    [InlineData("void Swap<T>(ref T x, ref T y) { var t = x; x = y; y = t; } void Turn(ref Cell p, ref Cell q) { Swap(ref p, ref q); p.Value += 10; } var a = new Cell { Value = 1 }; var b = new Cell { Value = 2 }; Turn(ref a, ref b); return a.Value + \"|\" + b.Value;")] // "12|1"
    [InlineData("var all = new List<object>(); void Keep<T>(ref T slot) { all.Add(slot!); } void Step(ref Cell c) { Keep(ref c); c.Value = 5; } var a = new Cell { Value = 1 }; Step(ref a); return ((Cell)all[0]).Value + \"|\" + a.Value;")] // "1|5"
    [InlineData("T Keep<T>(ref T slot) { return slot; } int Step(ref Cell c) { var was = Keep(ref c); c.Value = 5; return was.Value; } var a = new Cell { Value = 1 }; return Step(ref a) + \"|\" + a.Value;")] // "1|5"
    [InlineData("var a = new Cell(); Func<int> read = () => a.Value; void Set<T>(ref T slot, T value) => slot = value; int Fill(ref Cell c, Cell to) { Set(ref c, to); return read(); } return Fill(ref a, new Cell { Value = 3 }) + \"|\" + a.Value;")] // "3|3"
    public void WhatARefParameterHandsOn_IsACopy(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Cells);
    }

    /// <summary>
    /// A value's own indexer writes the value, so the variable that holds it is given its copy first, as for a member: once the
    /// keys and the value written are evaluated, each once.
    /// </summary>
    [SkippableTheory]
    [InlineData("var a = new Cell(); var b = a; a[0] = 5; return b[0] + \"|\" + a[0];")] // "0|5"
    [InlineData("var a = new Cell(); var b = a; a[1] += 5; a[1]++; return b[1] + \"|\" + a[1];")] // "0|6"
    [InlineData("var a = new Cell(); var b = a; a.First(5); return b[0] + \"|\" + a[0];")] // "0|5": by way of `this`
    [InlineData("var a = new Cell(); var b = a; a.Both(1, 2); return b.Value + \"|\" + b.In.X + \"|\" + a.Value + \"|\" + a.In.X;")] // "0|0|1|2": a deconstruction into members of `this`
    [InlineData("var a = new Cell(); var b = a; (a[0], a[1]) = (3, 4); return b[0] + \"|\" + a[0] + a[1];")] // "0|34"
    [InlineData("var a = new Cell(); var b = a; (a[0], b) = (3, a); return a[0] + \"|\" + b[0];")] // "3|0"
    [InlineData("var put = new Put(); var a = new Cell { Value = 1 }; a[0] = put.Keep(a); return put.At.Value + \"|\" + a.Value;")] // "1|5"
    [InlineData("var put = new Put(); var a = new Cell { Value = 1 }; var n = a[0] += put.Keep(a); return n + \"|\" + put.At.Value + \"|\" + a.Value;")] // "6|1|6"
    [InlineData("var put = new Put(); var all = new Cell[2]; var i = 0; int Next() { put.Keep(all[0]); return i++; } all[0][Next()] += 4; return put.At.Value + \"|\" + all[0].Value + \"|\" + i;")] // "0|4|1": stored by the key
    [InlineData("var put = new Put(); var a = new Cell { Value = 1 }; var i = 0; int Next() { put.Keep(a); return i++; } var was = a[Next()]++; return was + \"|\" + put.At.Value + \"|\" + a.Value + \"|\" + i;")] // "1|1|2|1"
    [InlineData("void Set(ref Cell c, int v) { c[0] = v; c[1] += v; (c[0], _) = (c[1] + 1, 2); } var a = new Cell(); var b = a; Set(ref a, 5); return b[0] + \"|\" + a[0] + \"|\" + a[1];")] // "0|6|5"
    public void AnIndexerOfAValue_WritesTheVariablesOwn(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Cells);
    }

    private const string Built = """
        public class Tally { public Tally(ref Cell c) { c.Value = 9; } }
        public class Deep : Tally { public Deep(ref Cell c) : base(ref c) { } }
        public class Prim(ref Cell c) : Tally(ref c);
        public class Own : Tally { public int Seen; public Own(Cell c) : base(ref c) { Seen = c.Value; } }
        public class Whole { public Whole(ref Cell c, Cell to) { c = to; } }
        public class Late { public Late(ref Cell c, int by) { c.Value += by; } }
        public class Chain { public Chain(ref Cell c) : this(ref c, 3) { c.Value++; } private Chain(ref Cell c, int by) { c.Value += by; } }
        public struct Vee { public int Seen; public Vee(ref Cell c) { c.Value = 6; Seen = c.Value; } }
        public class Hold<T> { public T Kept; public Hold(ref T c, T to) { Kept = to; } }
        public class Peek { private readonly int _two; public Peek(ref int n) { _two = n * 2; } public int Two => _two; }

        """;

    /// <summary>
    /// A constructor writes what it is handed by <c>ref</c> as a method does, and hands nothing back: the variable is given its
    /// own copy ahead of the <c>new</c>, the <c>: this(…)</c> or the <c>: base(…)</c>, and written in place.
    /// </summary>
    [SkippableTheory]
    [InlineData("var a = new Cell { Value = 1 }; var b = a; new Tally(ref a); return b.Value + \"|\" + a.Value;")] // "1|9"
    [InlineData("var a = new Cell { Value = 1 }; var b = a; new Whole(ref a, new Cell { Value = 7 }); return b.Value + \"|\" + a.Value;")] // "1|7"
    [InlineData("var a = new Cell { Value = 1 }; var b = a; new Whole(to: new Cell { Value = 7 }, c: ref a); return b.Value + \"|\" + a.Value;")] // "1|7"
    [InlineData("var a = new Cell { Value = 1 }; var b = a; new Deep(ref a); return b.Value + \"|\" + a.Value;")] // "1|9": through a base clause
    [InlineData("var a = new Cell { Value = 1 }; var b = a; new Prim(ref a); return b.Value + \"|\" + a.Value;")] // "1|9": a primary one's
    [InlineData("var a = new Cell { Value = 1 }; var b = a; new Chain(ref a); return b.Value + \"|\" + a.Value;")] // "1|5"
    [InlineData("var a = new Cell { Value = 1 }; var own = new Own(a); return a.Value + \"|\" + own.Seen;")] // "1|9": a parameter by value is the constructor's own
    [InlineData("var a = new Cell { Value = 1 }; var b = a; var v = new Vee(ref a); return b.Value + \"|\" + a.Value + \"|\" + v.Seen;")] // "1|6|6"
    [InlineData("var a = new Cell { Value = 1 }; var b = a; new Hold<Cell>(ref a, new Cell { Value = 4 }); return b.Value + \"|\" + a.Value;")] // "1|1"
    [InlineData("var put = new Put(); var b = put.At; new Tally(ref put.At); return b.Value + \"|\" + put.At.Value;")] // "0|9"
    [InlineData("var put = new Put(); var a = new Cell { Value = 1 }; new Late(ref a, put.Keep(a)); return put.At.Value + \"|\" + a.Value;")] // "1|6"
    [InlineData("var all = new Cell[2]; var b = all[0]; var i = 0; int Next() => i++; new Tally(ref all[Next()]); return b.Value + \"|\" + all[0].Value + \"|\" + all[1].Value + \"|\" + i;")] // "0|9|0|1": a place found by a call
    [InlineData("void Step(ref Cell c) { new Tally(ref c); } var a = new Cell { Value = 1 }; var b = a; Step(ref a); return b.Value + \"|\" + a.Value;")] // "1|9"
    [InlineData("var n = 1; var t = new Peek(ref n); return n + \"|\" + t.Two;")] // "1|2": one it only reads
    public void AConstructor_WritesTheCallersVariable(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet("using System;\nusing System.Collections.Generic;\n" + Cells + Built, typeAnnotations: false, ("it", statements));
    }

    /// <summary>The receiver of an extension over a <c>ref</c> is the caller's variable too. A value is written in place, and
    /// a number, or a type parameter's, is handed back beside what the method answers.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void TheReceiverOfARefExtension_IsTheCallersVariable(bool annotate)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet("using System;\n" + Cells
            + "public static class CellParts { public static void Bump(this ref Cell c) { c.Value++; } public static void Reset(this ref Cell c, Cell to) { c = to; c.Value++; } "
            + "public static void Next(this ref Cell c) { c++; } public static void Sum(this ref Cell c, int by) { c.Value += by; } public static int Low(this ref Cell c, Cell to) { var kept = c = to; c.Value = 5; return kept.Value; } "
            + "public static int Raise(this ref int n, int by) { n += by; return n * 10; } public static void Up(this ref int n) => n++; public static T Trade<T>(this ref T slot, T value) where T : struct { var was = slot; slot = value; return was; } }\n"
            + "public static class CellBlocks { extension(ref Cell c) { public void Lift() { c.Value++; } public void Renew(Cell to) { c = to; c.Value++; } public Cell Taken() { var was = c; c.Value = 0; return was; } } "
            + "extension(ref int n) { public int Doubled => n * 2; } extension(Cell c) { public int Shown() { c.Value += 100; return c.Value; } } }\n",
            annotate,
            ("a member written", "var a = new Cell { Value = 1 }; var b = a; a.Bump(); return b.Value + \"|\" + a.Value;"),             // "1|2"
            ("the whole value written", "var a = new Cell { Value = 1 }; var b = new Cell { Value = 4 }; a.Reset(b); return b.Value + \"|\" + a.Value;"), // "4|5"
            ("an element's", "var all = new Cell[2]; var b = all[1]; all[1].Bump(); return b.Value + \"|\" + all[1].Value;"),                // "0|1"
            ("a field's", "var put = new Put(); var b = put.At; put.At.Bump(); return b.Value + \"|\" + put.At.Value;"),                        // "0|1"
            ("a step", "var a = new Cell { Value = 1 }; var b = a; a.Next(); return b.Value + \"|\" + a.Value;"),                            // "1|2"
            ("one that answers", "var a = new Cell(); var b = new Cell { Value = 1 }; return a.Low(b) + \"|\" + b.Value + \"|\" + a.Value;"), // "1|1|5"
            ("an argument that stores it", "var put = new Put(); var a = new Cell { Value = 1 }; a.Sum(put.Keep(a)); return put.At.Value + \"|\" + a.Value;"), // "1|6"
            ("a number", "var n = 1; var m = n.Raise(2); n.Up(); var put = new Put(); put.At.In.X.Up(); var xs = new int[2]; xs[1].Up(); return n + \"|\" + m + \"|\" + put.At.In.X + \"|\" + xs[1];"), // "4|30|1|1"
            ("a number inside a value", "var put = new Put(); var b = put.At; put.At.In.X.Up(); return b.In.X + \"|\" + put.At.In.X;"),     // "0|1"
            ("a type parameter's", "var a = new Cell { Value = 1 }; var b = a.Trade(new Cell { Value = 2 }); b.Value += 10; return a.Value + \"|\" + b.Value;"), // "2|11"
            ("a type parameter's over a ref", "int Step(ref Cell c) { var was = c.Trade(new Cell { Value = 7 }); c.Value++; return was.Value; } var a = new Cell { Value = 1 }; return Step(ref a) + \"|\" + a.Value;"), // "1|8"
            ("a block's", "var a = new Cell { Value = 1 }; var b = a; a.Lift(); var to = new Cell { Value = 4 }; var c = a; a.Renew(to); return b.Value + \"|\" + c.Value + \"|\" + to.Value + \"|\" + a.Value;"), // "1|2|4|5"
            ("a block's that answers", "var put = new Put { At = new Cell { Value = 1 } }; var b = put.At; var was = put.At.Taken(); return b.Value + \"|\" + was.Value + \"|\" + put.At.Value;"), // "1|1|0"
            ("a block's over a value", "var a = new Cell { Value = 1 }; var n = a.Shown(); return n + \"|\" + a.Value;"),                    // "101|1"
            ("a block's that only reads", "var n = 3; return n.Doubled + \"|\" + n;"));                                                    // "6|3"
    }

    /// <summary>
    /// A value is copied when it is written, once the value written or the arguments of the call have been evaluated: any of
    /// them can store the value, and what they stored was the very copy written next (#2686).
    /// </summary>
    [SkippableTheory]
    [InlineData("var a = new Cell { Value = 1 }; Cell b; a.Value = (b = a).Value + 4; return b.Value + \"|\" + a.Value;")] // "1|5"
    [InlineData("var put = new Put(); var a = new Cell { Value = 1 }; a.Value = put.Keep(a); return put.At.Value + \"|\" + a.Value;")] // "1|5"
    [InlineData("var put = new Put(); var a = new Cell { Value = 1 }; a.Value += put.Keep(a); return put.At.Value + \"|\" + a.Value;")] // "1|6"
    [InlineData("var put = new Put(); var a = new Cell { Value = 1 }; a.In.X = put.Keep(a); return put.At.In.X + \"|\" + a.In.X;")] // "0|5"
    [InlineData("var put = new Put(); var a = (1, 2); (int, int) b; a.Item1 = (b = a).Item2 + 4; return b.Item1 + \"|\" + a.Item1;")] // "1|6"
    [InlineData("var put = new Put(); put.Own(); return put.At.Value + \"|\" + put.All[0].Value;")]                 // "1|4": by a path of its own
    [InlineData("var a = new Cell { Value = 1 }; Cell b = default; Func<int> keep = () => { b = a; return 5; }; a.Value = keep(); return b.Value + \"|\" + a.Value;")] // "1|5": through a capture
    // The place is found before the value runs, and read before it too.
    [InlineData("var put = new Put(); var i = 0; int Next(Cell c) { put.At = c; i = 1; return 5; } put.All[i].Value = Next(put.All[i]); return put.At.Value + \"|\" + put.All[0].Value + \"|\" + put.All[1].Value;")] // "0|5|0"
    [InlineData("var a = new Cell { Value = 1 }; Func<int> twice = () => { a.Value *= 10; return 2; }; a.Value += twice(); return a.Value;")] // 3
    // The value a mutating method is called on, and the argument it takes.
    [InlineData("var put = new Put(); var a = new Cell { Value = 1 }; a.Add(put.Keep(a)); return put.At.Value + \"|\" + a.Value;")] // "1|6"
    [InlineData("var put = new Put(); var i = 0; int Next(Cell c) { put.At = c; i = 1; return 5; } put.All[i].Add(Next(put.All[i])); return put.At.Value + \"|\" + put.All[0].Value + \"|\" + put.All[1].Value;")] // "0|5|0"
    [InlineData("var put = new Put(); void Step(ref Cell c, int by) { c.Value += by; } var a = new Cell { Value = 1 }; Step(ref a, put.Keep(a)); return put.At.Value + \"|\" + a.Value;")] // "1|6"
    [InlineData("var put = new Put(); void Step(int by, ref Cell c) { c.Value += by; } var a = new Cell { Value = 1 }; Step(c: ref a, by: put.Keep(a)); return put.At.Value + \"|\" + a.Value;")] // "1|6"
    [InlineData("var put = new Put(); int Both(ref Cell c, Cell was, out int seen) { c.Value = 9; seen = was.Value; return seen; } var a = new Cell { Value = 1 }; return Both(ref a, a, out var seen) + \"|\" + a.Value + \"|\" + seen;")] // "1|9|1"
    [InlineData("int Seen(ref Cell c, in Cell now) { c.Value = 9; return now.Value; } var a = new Cell { Value = 1 }; return Seen(ref a, in a) + \"|\" + a.Value;")] // "9|9": an in is read when it is read
    // What a call hands back is written into copies taken once it has answered.
    [InlineData("var put = new Put(); void Read(Cell c, out int x) { put.At = c; x = 5; } var a = new Cell { Value = 1 }; Read(a, out a.Value); return put.At.Value + \"|\" + a.Value;")] // "1|5"
    [InlineData("var put = new Put(); void Read(Cell c, ref int x) { put.At = c; x += 5; } var a = new Cell { Value = 1 }; Read(a, ref a.Value); return put.At.Value + \"|\" + a.Value;")] // "1|6"
    public void AValue_IsCopiedWhenItIsWritten(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Cells);
    }
}
