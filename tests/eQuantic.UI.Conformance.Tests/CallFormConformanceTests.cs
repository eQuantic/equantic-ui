using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// Conformance for the forms C# lets a call take that are not <c>receiver.Method(arguments)</c>: its method in parentheses,
/// a variable named <c>_</c> as an out, a member and a group read through <c>base</c>, and a struct that is called where it
/// is kept.
/// </summary>
public class CallFormConformanceTests
{
    private const string Types =
        "public record Point(int X, int Y);\n"
        + "public record Tagged(string Name, int Id) { public string Says() => Name + Id; }\n"
        + "public struct Cell { public int Value; public void Step() { Value++; } public int Read() => (this.Twice)(); public int Twice() => Value * 2; }\n"
        + "public record struct Spot(int At);\n"
        + "public record struct Pair(int X, int Y);\n"
        + "public record Mark(int At);\n"
        + "public record Box<T>(T Value);\n"
        + "public struct Slot<T> { public T Value; }\n"
        + "public readonly record struct Still(int At);\n"
        + "public delegate void Giver<T>(T value, out Box<T> box);\n"
        + "public record Maker<T> { public void Give(T value, out Box<T> box) { box = new Box<T>(value); } }\n"
        + "public record Holder { public Box<int>? Held; private void Give<T>(T value, out Box<T>? box) { box = new Box<T>(value); } public void Fill(int value) => Give(value, out Held); }\n"
        + "public record Two<T>(T First) { public void Deconstruct(out Box<T> a, out int b) { a = new Box<T>(First); b = 2; } }\n";

    /// <summary>
    /// The parentheses around the method of a call mean nothing in C#. The strategies look for the receiver where the
    /// method is written without them, so the call read its parts off <c>this</c> or was refused (#2682).
    /// </summary>
    [SkippableTheory]
    [InlineData("int made = 0; Point Make() { made++; return new Point(3, 4); } (Make().Deconstruct)(out var a, out var b); return a + \"|\" + b + \"|\" + made;")] // "3|4|1"
    [InlineData("return (\"b\".ToUpperInvariant)();")]                                                             // "B"
    [InlineData("return ((new Tagged(\"a\", 2).Says))();")]                                                       // "a2"
    [InlineData("var all = new[] { new Tagged(\"a\", 1), new Tagged(\"b\", 2) }; return (all[1].Says)();")]       // "b2"
    [InlineData("return (new Cell { Value = 4 }).Read();")]                                                       // 8: `this` in one
    [InlineData("return (\"b\".PadLeft)(3, 'x') + (\"b\".Substring)(startIndex: 0, length: 1);")]                 // "xxbb"
    [InlineData("var map = new Dictionary<string, int> { [\"k\"] = 8 }; return ((map).TryGetValue)(\"k\", out var v) ? v : -1;")] // 8
    [InlineData("var a = new Cell { Value = 1 }; var b = a; ((a).Step)(); return b.Value + \"|\" + a.Value;")]    // "1|2": the copy a call takes
    [InlineData("int Twice(int x) => x * 2; return ((Twice))(4) + (((Twice)))(1);")]                             // 10
    [InlineData("int Add(ref int x, out int was) { was = x; x += 2; return x; } var n = 1; return ((Add))(ref n, out var w) + \"|\" + n + \"|\" + w;")] // "3|3|1"
    // A value the parentheses hold together stays one.
    [InlineData("Func<int, int> f = x => x + 1; Func<int, int>? g = null; return (g ?? f)(1);")]                  // 2
    [InlineData("Func<int> f = () => 1; Func<int> g = () => 2; return (f() > 1 ? f : g)();")]                    // 2
    public void ACallWithItsMethodInParentheses_IsTheCallWithoutThem(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Types);
    }

    /// <summary>
    /// What a call hands back through its outs: a variable named <c>_</c> where one is declared, and a generic record that
    /// knows what it is closed over, whether it is the answer or an out (#2683).
    /// </summary>
    [SkippableTheory]
    [InlineData("void Set(out int x) { x = 9; } int _ = 1; Set(out _); return _;")]                              // 9
    [InlineData("int Set(out int x) { x = 9; return 3; } return Set(out _);")]                                   // 3: a discard
    [InlineData("int Set(out int x, out int y) { x = 9; y = 4; return 3; } Set(out var _, out var y); return y;")] // 4
    [InlineData("Box<T> Make<T>(T value, out int n) { n = 1; return new Box<T>(value); } object a = Make<int>(1, out _); object b = new Box<double>(1); return a.Equals(b);")] // False
    [InlineData("Box<T> Make<T>(T value, out int n) { n = 1; return new Box<T>(value); } object a = Make<int>(1, out var n); object b = new Box<int>(1); return a.Equals(b) + \"|\" + n;")] // "True|1"
    [InlineData("Box<T> Make<T>(T value) => new Box<T>(value); object a = Make<int>(1); object b = new Box<double>(1); return a.Equals(b);")] // False
    [InlineData("void Give<T>(T value, out Box<T> box) { box = new Box<T>(value); } Give(1, out var box); object a = box; object b = new Box<double>(1); object c = new Box<int>(1); return a.Equals(b) + \"|\" + a.Equals(c);")] // "False|True"
    [InlineData("bool Give<T>(T value, ref Box<T> box) { box = new Box<T>(value); return true; } var box = new Box<int>(0); Give(1, ref box); object a = box; return a.Equals(new Box<double>(1)) + \"|\" + a.Equals(new Box<int>(1));")] // "False|True"
    // The variable is an element, a member, a parameter handed on, what a delegate or a deconstruction takes, and one left null.
    [InlineData("void Give<T>(T value, out Box<T> box) { box = new Box<T>(value); } var all = new Box<int>[2]; var i = 0; Give(1, out all[i++]); return all[0].Equals(new Box<int>(1)) + \"|\" + ((object)all[0]).Equals(new Box<double>(1)) + \"|\" + i;")] // "True|False|1"
    [InlineData("var h = new Holder(); h.Fill(1); return ((object)h.Held!).Equals(new Box<double>(1)) + \"|\" + ((object)h.Held!).Equals(new Box<int>(1));")] // "False|True"
    [InlineData("void Give<T>(T value, out Box<T> box) { box = new Box<T>(value); } void On(out Box<int> box) => Give(1, out box); On(out var box); return ((object)box).Equals(new Box<double>(1));")] // False
    [InlineData("void Give<T>(T value, out Box<T> box) { box = new Box<T>(value); } Giver<int> g = Give; g(1, out var box); return ((object)box).Equals(new Box<double>(1));")] // False
    [InlineData("var (a, b) = new Two<int>(1); return ((object)a).Equals(new Box<double>(1)) + \"|\" + ((object)a).Equals(new Box<int>(1)) + \"|\" + b;")] // "False|True|2"
    [InlineData("new Maker<int>().Give(1, out var box); return ((object)box).Equals(new Box<double>(1));")] // False
    [InlineData("bool Find<T>(T value, out Box<T>? box) { box = null; return false; } var was = Find(1, out var box); return was + \"|\" + (box is null);")] // "False|True"
    [InlineData("void Give<T>(T value, out Slot<T> slot) { slot = new Slot<T> { Value = value }; } Give(1, out var s); s.Value++; object a = s; return a.Equals(new Slot<double> { Value = 2 }) + \"|\" + a.Equals(new Slot<int> { Value = 2 });")] // "False|True"
    [InlineData("void Swap<T>(ref T x, ref T y) { (x, y) = (y, x); } var a = new Box<int>(1); var b = new Box<int>(2); Swap(ref a, ref b); return a.Value + \"|\" + b.Value + \"|\" + ((object)a).Equals(new Box<int>(2));")] // "2|1|True"
    public void WhatACallHandsBack_IsWhatItsOutsAre(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Types);
    }

    /// <summary>
    /// A bare <c>_</c> is a discard only where nothing has that name, in an assignment as in an out, and a discard among the
    /// targets of a deconstruction takes nothing.
    /// </summary>
    [SkippableTheory]
    [InlineData("int _ = 1; _ = 5; return _;")] // 5
    [InlineData("int _ = 1; _ += 5; return _;")] // 6
    [InlineData("string? _ = null; _ ??= \"x\"; return _;")] // "x"
    [InlineData("int n = 0; int Up() { n++; return n; } _ = Up(); return n;")] // 1: a discard
    [InlineData("int a; (a, _) = (1, 2); return a;")] // 1
    [InlineData("int b; ((_, b), _) = ((1, 2), 3); return b;")] // 2
    [InlineData("int _ = 0; int a; (a, _) = (1, 2); return a + \"|\" + _;")] // "1|2"
    public void AnUnderscore_IsADiscardOnlyWhereNothingHasThatName(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Types);
    }

    private const string Selves =
        "public struct Self { public int Value; public void Next() { Do.Bump(ref this); } public void Renew() { Do.Renew(out this); } }\n"
        + "public static class Do { public static void Bump(ref Self c) { c.Value++; } public static void Renew(out Self c) { c = new Self { Value = 9 }; } }\n";

    /// <summary>A struct's method hands <c>this</c> over by reference, which JavaScript assigns nothing to.</summary>
    [SkippableTheory]
    [InlineData("var a = new Self { Value = 1 }; var b = a; a.Next(); return a.Value + \"|\" + b.Value;")] // "2|1"
    [InlineData("var a = new Self { Value = 1 }; var b = a; a.Renew(); return a.Value + \"|\" + b.Value;")] // "9|1"
    public void ThisHandedByReference_IsTheValueItself(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet("using System;\n" + Selves, typeAnnotations: false, ("it", statements));
    }

    private const string Bases =
        "public record Totals { public int Total { get; set; } public int Twice => Total * 2; public virtual int Rate { get; set; } = 3; public virtual int Share => 2; public int Kept = 5; public int First { get; init; } = 7; }\n"
        + "public record Monthly : Totals { public override int Rate { get => base.Rate * 10; set => base.Rate = value; } public override int Share => 20; public int Read() => base.Total; public int Both() => base.Total + base.Twice + base.Rate + base.Share + base.Kept + base.First; "
        + "public int Write(int value) { base.Total = value; base.Total += 1; base.Total++; return base.Total; } public int Rates(int value) { base.Rate = value; return base.Rate * 100 + Rate; } }\n"
        + "public record Place(int X, int Y);\n"
        + "public record Named(int X, int Y, string Name) : Place(X, Y) { public int Sum() => base.X + base.Y; "
        + "public int Taken() { Parts take = base.Deconstruct; take(out var a, out var b); return a * 10 + b; } public int Whole() { Wholes take = this.Deconstruct; take(out var a, out var b, out var c); return a * 10 + b + c.Length; } }\n"
        + "public delegate void Parts(out int a, out int b);\npublic delegate void Wholes(out int a, out int b, out string c);\n";

    /// <summary>
    /// An automatic property nothing overrides is a field of the object in its twin, so <c>super</c>, which reads the base's
    /// prototype, found none and answered undefined (#2684). One with a body, and one an override can reach, are the base's.
    /// </summary>
    [SkippableTheory]
    [InlineData("var m = new Monthly { Total = 4 }; return m.Read();")]                                         // 4
    [InlineData("var m = new Monthly { Total = 4 }; return m.Both();")]                                         // 4 + 8 + 3 + 2 + 5 + 7
    [InlineData("var m = new Monthly(); return m.Write(6) + \"|\" + m.Total;")]                                  // "8|8"
    [InlineData("var m = new Monthly(); return m.Rates(4) + \"|\" + m.Rate;")]                                   // "440|40"
    [InlineData("return new Named(1, 2, \"a\").Sum();")]                                                       // 3
    [InlineData("return new Named(1, 2, \"abc\").Taken();")]                                                   // 12, by the base's own Deconstruct
    [InlineData("return new Named(1, 2, \"abc\").Whole();")]                                                   // 15
    public void AMemberReadThroughBase_IsTheObjectsOwn(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Bases);
    }

    /// <summary>
    /// A struct's method takes the variable itself, so a record struct's own <c>Deconstruct</c> reads the value the variable
    /// holds once the places its outs name were taken (#2685). A record class is the reference it was called on.
    /// </summary>
    [SkippableTheory]
    [InlineData("var xs = new int[1]; var s = new Spot(1); Func<int> reset = () => { s = new Spot(9); return 0; }; s.Deconstruct(out xs[reset()]); return xs[0];")]  // 9
    [InlineData("var xs = new int[1]; var s = new Mark(1); Func<int> reset = () => { s = new Mark(9); return 0; }; s.Deconstruct(out xs[reset()]); return xs[0];")]  // 1
    [InlineData("var xs = new int[1]; var all = new[] { new Spot(1), new Spot(2) }; var i = 0; Func<int> next = () => { i = 1; all[0] = new Spot(9); return 0; }; all[i].Deconstruct(out xs[next()]); return xs[0];")] // 9: the element found first
    [InlineData("var p = new Pair(1, 2); p.Deconstruct(out var x, out var y); return x + \"|\" + y;")]           // "1|2"
    [InlineData("int made = 0; Pair Make() { made++; return new Pair(3, 4); } Make().Deconstruct(out var x, out var y); return x + \"|\" + y + \"|\" + made;")] // "3|4|1"
    [InlineData("var p = new Pair(1, 2); var q = p; p.Deconstruct(out var x, out _); p.X = 8; return x + \"|\" + q.X;")] // "1|1"
    [InlineData("var xs = new int[1]; var s = new Still(1); Func<int> reset = () => { s = new Still(9); return 0; }; s.Deconstruct(out xs[reset()]); return xs[0];")] // 9: no member of it is written, and it is replaced whole
    [InlineData("var xs = new int[1]; void Take(ref Spot s) { Spot Next() => new(9); int Reset(ref Spot at) { at = Next(); return 0; } s.Deconstruct(out xs[Reset(ref s)]); } var s = new Spot(1); Take(ref s); return xs[0] + \"|\" + s.At;")] // "9|9"
    [InlineData("var all = new[] { new Pair(1, 2) }; all[0].Deconstruct(Y: out var y, X: out var x); return x + \"|\" + y;")] // "1|2"
    public void ARecordStructsParts_AreReadWhereItIsKept(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Types);
    }
}
