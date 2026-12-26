using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A variable the body of a call holds by another name while it writes it through a <c>ref</c>, on both sides: the struct a
/// method runs on, an <c>in</c> of the same call, and <c>this</c> handed by reference. In C# they are one variable, so what is
/// written by one name is read by the other, and no name outside the call changes (#2652).
/// </summary>
public class HeldValueConformanceTests
{
    private const string Types = """
        #nullable enable
        using System; using System.Collections.Generic;
        public struct Cell
        {
            public int Value; public int Other;
            public Cell(int value) { Value = value; Other = 0; }
            public void Both(ref Cell o) { Value++; o.Value += 10; Value++; }
            public void Read(ref Cell o) { o.Value = 7; Other = Value; }
            public int Peek(ref Cell o) { o.Value += 5; return Value; }
            public void Num(ref int n) { Value++; n += 10; Value++; }
            public void Whole(ref Cell o) { o = new Cell(40); Value++; }
            public void Take(ref Cell o) { Value += o.Value; o.Value = 0; Value++; }
            public int Keep(ref Cell o) { var k = o; o.Value += 5; return k.Value * 10 + o.Value; }
            public void Pass(ref Cell o) { Both(ref o); Value++; }
            public void Out(out Cell o) { o = new Cell(9); Value++; }
            public int Thrown() { try { Refs.Throw(ref this); } catch (Exception) { Other = Value; } return Value * 10 + Other; }
            public int ThrownOut() { try { Refs.ThrowOut(out this); } catch (Exception) { Other = Value; } return Value * 10 + Other; }
            public int Argument() => Refs.Raise(ref this, Value++) * 10 + Value;
            public int Member() => Refs.RaiseBoth(ref this, ref Value) * 10 + Value;
            public void Trade(ref Cell o) => Refs.Swap(ref this, ref o);
            public int Kept() { Refs.Hold(ref this); Value = 90; return Refs.Held.Value * 100 + Value; }
            public int KeptAsAny() { Refs.HoldAny(ref this); Value = 90; return ((Cell)Refs.Any!).Value * 100 + Value; }
            public int ReadAsIn() => Refs.RefIn(ref this, in this);
            public void OfAStatic() { Value++; Refs.Add(ref Refs.At); Value++; }
            public int Replaced(ref Cell o) { var k = new Cell(5); Refs.At = k; o = new Cell(8); return k.Value; }
            public void ByALocalFunction() { void Add(ref Cell o) { o.Value += 10; } Value++; Add(ref this); Value++; }
        }
        public struct Box { public Cell In; public void Deep(ref Cell c) { In.Value++; c.Value += 10; In.Value++; } }
        public class Holder { public Cell Mine; public void Go(Holder other) { Mine.Both(ref other.Mine); } }
        public delegate void Two(ref Cell a, in Cell b);
        public static class Refs
        {
            public static Cell At; public static Cell Held; public static object? Any;
            public static void Throw(ref Cell c) { c.Value = 7; throw new Exception(); }
            public static void ThrowOut(out Cell c) { c = new Cell(8); throw new Exception(); }
            public static int Raise(ref Cell c, int by) { c.Value += by; return c.Value; }
            public static int RaiseBoth(ref Cell c, ref int n) { c.Value += 5; n += 1; return c.Value; }
            public static void Swap<T>(ref T a, ref T b) { var held = a; a = b; b = held; }
            public static void Hold(ref Cell c) { Held = c; c.Value++; }
            public static void HoldAny<T>(ref T c) { Any = c; }
            public static void Add(ref Cell c) { c.Value += 10; }
            public static int Keep(Cell c) { Held = c; return 5; }
            public static int RefIn(ref Cell a, in Cell b) { a.Value = 9; a.Other = b.Value; return a.Other; }
            public static int RefInPlus(ref Cell a, in Cell b, int by) { a.Value = 9; a.Other = b.Value + by; return a.Other; }
            public static int RefReadonly(ref Cell a, ref readonly Cell b) { a.Value = 9; a.Other = b.Value; return a.Other; }
            public static int HandedOn(ref Cell a, in Cell b) => RefIn(ref a, in b);
            public static int KeptIn(ref Cell a, in Cell b) { var k = b; a.Value = 9; return k.Value * 10 + b.Value; }
            public static int InABox(ref Cell a, in Box b) { a.Value = 9; return b.In.Value; }
            public static void Pair(ref (int A, int B) a, in (int A, int B) b) { a.A = 9; a.B = b.A; }
            public static void BothOf(ref Cell a, ref Cell b) { a.Both(ref b); }
        }
        """;

    /// <summary>The struct a method runs on, handed to it by reference too, and the same method handed another.</summary>
    [SkippableTheory]
    [InlineData("var c = new Cell(1); var d = c; c.Both(ref c); return c.Value * 100 + d.Value;")] // 1301
    [InlineData("var c = new Cell(1); var d = c; c.Both(ref d); return c.Value * 100 + d.Value;")] // 311: two variables
    [InlineData("var c = new Cell(1); c.Read(ref c); return c.Other * 10 + c.Value;")] // 77
    [InlineData("var c = new Cell(1); var d = c; var p = c.Peek(ref c); return p * 100 + c.Value * 10 + d.Value;")] // 661: a method that writes nothing of its own
    [InlineData("var c = new Cell(1); var d = c; c.Num(ref c.Value); return c.Value * 10 + d.Value;")] // 131: a member of it
    [InlineData("var c = new Cell(1); var d = c; c.Whole(ref c); return c.Value * 100 + d.Value;")] // 4101: assigned whole
    [InlineData("var c = new Cell(1); return c.Keep(ref c);")] // 16: a value the body keeps is its own
    [InlineData("var c = new Cell(1); c.Pass(ref c); return c.Value;")] // 14: handed on
    [InlineData("var c = new Cell(1); c.Out(out c); return c.Value;")] // 10
    [InlineData("Refs.At = new Cell(1); Refs.At.Both(ref Refs.At); return Refs.At.Value;")] // 13: a static
    [InlineData("Refs.At = new Cell(1); var k = Refs.At.Replaced(ref Refs.At); return Refs.At.Value * 10 + k;")] // 85: one the body gave another value by its own name
    [InlineData("var h = new Holder { Mine = new Cell(1) }; h.Go(h); return h.Mine.Value;")] // 13: a field, of one object by two names
    [InlineData("var h = new Holder { Mine = new Cell(1) }; var g = new Holder { Mine = h.Mine }; h.Go(g); return h.Mine.Value * 100 + g.Mine.Value;")] // 311: and of two
    [InlineData("var a = new[] { new Cell(1), new Cell(2) }; int i = 1, j = 1; a[i].Take(ref a[j]); return a[1].Value;")] // 1: an element by two indexes
    [InlineData("var a = new[] { new Cell(1), new Cell(2) }; int i = 1, j = 0; a[i].Take(ref a[j]); return a[1].Value * 10 + a[0].Value;")] // 40
    [InlineData("var b = new Box(); var d = b; b.Deep(ref b.In); return b.In.Value * 100 + d.In.Value;")] // 1200: inside it
    [InlineData("var c = new Cell(1); Refs.BothOf(ref c, ref c); return c.Value;")] // 13: by two parameters of the caller
    [InlineData("var c = new Cell(1); void Add(ref Cell o) { c.Both(ref o); } Add(ref c); return c.Value;")] // 13: a local a function of its own reaches
    public void TheStructAMethodRunsOn_IsTheVariableItIsHanded(string statements) => Same(statements);

    /// <summary>An <c>in</c> beside a <c>ref</c> of one variable reads what is written.</summary>
    [SkippableTheory]
    [InlineData("var c = new Cell(1); var d = c; return Refs.RefInPlus(ref c, in c, 1) * 100 + c.Value * 10 + d.Value;")] // 1091
    [InlineData("var c = new Cell(1); return Refs.RefInPlus(ref c, c, 1);")] // 10: with no keyword
    [InlineData("var c = new Cell(1); return Refs.RefReadonly(ref c, ref c);")] // 9
    [InlineData("var c = new Cell(1); return Refs.HandedOn(ref c, in c);")] // 9
    [InlineData("var c = new Cell(1); return Refs.KeptIn(ref c, in c);")] // 19
    [InlineData("var b = new Box { In = new Cell(1) }; return Refs.InABox(ref b.In, in b);")] // 9: a member of what the in names
    [InlineData("var t = (1, 2); var d = t; Refs.Pair(ref t, in t); return t.Item1 * 100 + t.Item2 * 10 + d.Item1;")] // 991: a tuple
    [InlineData("Two f = (ref Cell a, in Cell b) => { a.Value = 9; a.Other = b.Value; }; var c = new Cell(1); f(ref c, in c); return c.Other;")] // 9: a delegate's
    public void AnInOfTheVariable_ReadsWhatTheRefWrites(string statements) => Same(statements);

    /// <summary><c>this</c> handed by reference is the struct at once, not when the call returns.</summary>
    [SkippableTheory]
    [InlineData("var c = new Cell(1); return c.Thrown();")] // 77: the body throws
    [InlineData("var c = new Cell(1); return c.ThrownOut();")] // 88
    [InlineData("var c = new Cell(1); return c.Argument();")] // 33: an argument after it writes the struct
    [InlineData("var c = new Cell(1); return c.Member();")] // 77: a member of it handed beside it
    [InlineData("var a = new Cell(1); var b = new Cell(2); var d = a; a.Trade(ref b); return a.Value * 100 + b.Value * 10 + d.Value;")] // 211: by a method generic over its type
    [InlineData("var a = new Cell(1); a.Trade(ref a); return a.Value;")] // 1: with itself
    [InlineData("var c = new Cell(1); return c.Kept();")] // 190: what the body keeps is a value of its own
    [InlineData("var c = new Cell(1); return c.KeptAsAny();")] // 190
    [InlineData("var c = new Cell(1); return c.ReadAsIn();")] // 9
    [InlineData("var c = new Cell(1); c.ByALocalFunction(); return c.Value;")] // 13
    [InlineData("Refs.At = new Cell(1); Refs.At.OfAStatic(); return Refs.At.Value;")] // 13: the static the member runs on, by its own name
    [InlineData("Refs.At = new Cell(1); var c = new Cell(5); c.OfAStatic(); return c.Value * 100 + Refs.At.Value;")] // 711: and another
    public void ThisByReference_IsTheStructAtOnce(string statements) => Same(statements);

    /// <summary>A write changes the variable it names and no other name that holds the value: through a reference, or beside
    /// a right side that keeps what it is written over (#2686).</summary>
    [SkippableTheory]
    [InlineData("var a = new Cell(1); var b = a; void Step(ref Cell c) { c.Value++; } Step(ref a); return b.Value * 10 + a.Value;")] // 12
    [InlineData("var put = new Holder { Mine = new Cell(1) }; var x = new Cell(0); void Set(ref Cell c) { c = put.Mine; c.Value = 5; } Set(ref x); return put.Mine.Value * 10 + x.Value;")] // 15
    [InlineData("var a = new Cell(1); var b = new Cell(0); a.Value = (b = a).Value + 4; return b.Value * 10 + a.Value;")] // 15
    [InlineData("var cell = new Cell(1); cell.Value = Refs.Keep(cell); return Refs.Held.Value * 10 + cell.Value;")] // 15
    [InlineData("var cell = new Cell(1); cell.Value += Refs.Keep(cell); return Refs.Held.Value * 10 + cell.Value;")] // 16
    [InlineData("var put = new Holder { Mine = new Cell(1) }; put.Mine.Value += Refs.Keep(put.Mine); return Refs.Held.Value * 10 + put.Mine.Value;")] // 16
    [InlineData("var a = new Cell(1); var b = a; var log = 0; System.Action read = () => log = log * 10 + a.Value; void Step(ref Cell c) { c.Value++; read(); c = new Cell(9); read(); } Step(ref a); return log * 100 + b.Value * 10 + a.Value;")] // 2919: a lambda reads the variable while the method runs
    [InlineData("var all = new[] { new Cell(1) }; var b = all[0]; void Step(ref Cell c) { c.Value++; } Step(ref all[0]); return b.Value * 10 + all[0].Value;")] // 12
    public void AWrite_ChangesTheVariableItNamesAlone(string statements) => Same(statements);

    /// <summary>A value inside the variable handed, which a write through the reference would replace, and one a body
    /// generic over its type may change through an interface, are refused: each has a local to hand instead.</summary>
    [Theory]
    [InlineData("var b = new Outer(); b.In.Of(ref b); return b.In.Value;")]
    [InlineData("var b = new Outer(); b.Meet(ref b); return b.In.Value;")]
    public void AValueInsideTheVariableHanded_IsRefused(string statements) =>
        ConformanceRunner.AssertStatementsRefusedByTheBuild(statements, "EQ2008", """
            public interface IStep { void Step(); }
            public struct Inner { public int Value; public void Of(ref Outer o) { Value++; o.In.Value += 10; Value++; } }
            public struct Outer : IStep { public Inner In; public void Step() { In.Value++; } public void Meet<T>(ref T o) where T : IStep { In.Value++; o.Step(); } }
            """);

    private static void Same(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types, typeAnnotations: true, ("held", statements));
    }
}
