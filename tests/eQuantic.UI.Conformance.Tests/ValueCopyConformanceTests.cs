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
        + "public int TakeFrom(ref Cell other) { other.Value -= 1; Value += 1; return Value; } }\n"
        + "public struct Pt { public int X; public int Y; }\n"
        + "public record Put { public Cell At; public Cell[] All = new Cell[2]; public int Keep(Cell c) { At = c; return 5; } public int Store(int by) { At = All[0]; return by; } "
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

    /// <summary>The receiver of an extension over a <c>ref</c> is the caller's variable too, and no call hands it back.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void TheReceiverOfARefExtension_IsTheCallersVariable(bool annotate)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet("using System;\n" + Cells
            + "public static class CellParts { public static void Bump(this ref Cell c) { c.Value++; } public static void Reset(this ref Cell c, Cell to) { c = to; c.Value++; } }\n",
            annotate,
            ("a member written", "var a = new Cell { Value = 1 }; var b = a; a.Bump(); return b.Value + \"|\" + a.Value;"),             // "1|2"
            ("the whole value written", "var a = new Cell { Value = 1 }; var b = new Cell { Value = 4 }; a.Reset(b); return b.Value + \"|\" + a.Value;"), // "4|5"
            ("an element's", "var all = new Cell[2]; var b = all[1]; all[1].Bump(); return b.Value + \"|\" + all[1].Value;"),                // "0|1"
            ("a field's", "var put = new Put(); var b = put.At; put.At.Bump(); return b.Value + \"|\" + put.At.Value;"));                       // "0|1"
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
