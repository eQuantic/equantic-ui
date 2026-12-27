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

    /// <summary>A struct's own value is copied wherever it is named, through whatever chooses it: a choice, a pattern's
    /// variable, a switch. Each member then writes the struct, and the copy keeps what it was.</summary>
    /// <summary>A method that writes the value it is called on, called on one inside storage C# never writes: it runs on a copy,
    /// as it does called on that storage itself.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AValueInsideWhatIsOnlyRead_IsWrittenOnACopy(bool annotate) => ModuleGraph.AssertSameAsDotNet("""
        using System;
        public struct Own { public int V; public int Up() => ++V; }
        public struct Line : IDisposable
        {
            public Own A;
            public Line(int v) { A.V = v; }
            public int Raised() => A.Up();
            public readonly int Peeked() => A.Up() + A.V;
            public readonly int PeekedWhole { get { Raised(); return A.V; } }
            public void Dispose() { }
        }
        public class Keeps
        {
            private static readonly Line One = new Line(1);
            private readonly Line _line;
            public Line Open;
            public Keeps(int v) { _line = new Line(v); _line.A.Up(); Open = _line; }
            public int OfAField() => _line.A.Up() * 10 + _line.A.V;
            public int OfAnOpenOne() => Open.A.Up() * 10 + Open.A.V;
            public static int OfAStatic() => One.A.Up() * 10 + One.A.V;
        }
        """, annotate,
        ("a readonly field, and one that is not", "var k = new Keeps(1); return (k.OfAField() * 10 + k.OfAnOpenOne()) * 10 + k.OfAField();"),
        ("a static readonly field", "return Keeps.OfAStatic() * 10 + Keeps.OfAStatic();"),
        ("a loop's variable", "var all = new[] { new Line(1) }; var n = 0; foreach (var line in all) n = line.A.Up() * 10 + line.A.Up(); return n * 10 + all[0].A.V;"),
        ("a using's variable", "using var line = new Line(1); return line.A.Up() * 10 + line.A.V;"),
        ("this, in a readonly member", "var line = new Line(1); return line.Peeked() * 100 + line.PeekedWhole * 10 + line.A.V;"),
        ("this, in one that is not", "var line = new Line(1); return line.Raised() * 10 + line.A.V;"));

    [SkippableTheory]
    [InlineData("Picked(true)")]
    [InlineData("Either(false)")]
    [InlineData("Or(null)")]
    [InlineData("Armed(1)")]
    [InlineData("Named()")]
    [InlineData("Matched()")]
    [InlineData("Cased()")]
    [InlineData("Answered()")]
    [InlineData("Given(true)")]
    public void AStructsOwnValue_ChosenOrNamed_IsACopy(string call)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet($"var own = new Own {{ V = 1 }}; return own.{call} * 10 + own.V;", """
            public struct Own
            {
                public int V;
                public int Picked(bool own) { var held = own ? this : new Own { V = 7 }; V = 5; return held.V; }
                public int Either(bool other) { var held = other ? new Own { V = 7 } : this; V = 5; return held.V; }
                public int Or(Own? other) { var held = other ?? this; V = 5; return held.V; }
                public int Armed(int arm) { var held = arm switch { 1 => this, _ => new Own { V = 7 } }; V = 5; return held.V; }
                public int Named() { if (this is var held) { V = 5; return held.V; } return 0; }
                public int Matched() { if (this is { V: 1 } held) { V = 5; return held.V; } return 0; }
                public int Cased() { switch (this) { case { V: 1 } held: V = 5; return held.V; default: return 0; } }
                public int Answered() => this switch { { V: 1 } held => Written() + held.V, _ => 0 };
                public int Given(bool own) { var held = Kept(own ? this : new Own { V = 7 }); V = 5; return held.V; }
                private int Written() { V = 5; return 0; }
                private static Own Kept(Own given) => given;
            }
            """);
    }
}
