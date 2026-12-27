using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A call read from its syntax evaluates its arguments in the order they are written, and an <c>out</c>
/// argument shifts none of the ones after it (#1071), both sides executed. Named arguments were placed in
/// parameter order and evaluated so, so <c>M(b: Log("b"), a: Log("a"))</c> logged <c>a</c> first in the
/// browser, and the argument after an <c>out</c> one took the value of the next. The twins eqc writes
/// already kept the written order (<c>BoundArguments.Of</c>); an app's method call and a vocabulary
/// type's constructor did not.
/// </summary>
public class WrittenArgumentOrderConformanceTests
{
    private const string Source = """
        using System;
        using eQuantic.UI.Primitives;

        public static class Seq
        {
            public static string Seen = "";
            public static int Int(int value) { Seen += value; return value; }
            public static string Str(string value) { Seen += value; return value; }
            public static float F(float value) { Seen += value; return value; }
            public static void Hit() { Seen += "!"; }
        }

        public static class Calls
        {
            public static string Pair(int a, int b) => a + "," + b;
            public static string Three(int a, int b = 20, int c = 30) => a + "," + b + "," + c;
            public static bool Try(out int found, int a = 1, int b = 2) { found = a * 10 + b; return true; }
            public static string Listed(int head, params int[] rest) => head + ":" + string.Join(",", rest);
            public static string RefPair(int a, ref int b) { var read = a + "," + b; b = 100; return read; }
            public static string InPair(int a, in int b) => a + "," + b;
            public static string Pay(int a, Money b) => a + ":" + b.Value;
            public static int Fail() { Seq.Hit(); throw new InvalidOperationException("initializer"); }
        }

        // A conversion C# inserts at the parameter, which runs code.
        public readonly struct Money
        {
            public readonly int Value;
            public Money(int value) { Value = value; }
            public static implicit operator Money(int value) { Seq.Seen += "M"; return new Money(value); }
        }

        // Initializers, where no statement is open to declare a temporary (#1201).
        public sealed class Holder
        {
            public string Value = Calls.Pair(b: Seq.Int(2), a: Seq.Int(1));
            public string Prop { get; } = Calls.Pair(b: Seq.Int(4), a: Seq.Int(3));
        }

        public sealed record Rec(int X)
        {
            public string Value { get; } = Calls.Pair(b: Seq.Int(6), a: Seq.Int(5));
        }

        public class Pairing
        {
            public string Value;
            public Pairing(int a, int b) { Value = a + "," + b; }
        }

        public sealed class Chained : Pairing
        {
            public Chained() : base(b: Seq.Int(2), a: Seq.Int(1)) { }
        }

        // A params parameter that is the array it is on the twin, its elements packed after the arguments are
        // evaluated as written (#1192 beside #1071): a method's and a class's constructor.
        public sealed class Packed
        {
            public string Value;
            public Packed(string tag, params int[] items) { Value = tag + ":" + string.Join(",", items) + ":" + items.Length; }
        }

        // A read of a static readonly field of a type whose statics are plain fields runs nothing, so a call written
        // out of its signature's order passes it where it is written (#2470).
        public static class Steps
        {
            public static readonly int Small = 4;
            public static readonly int Big = 300;
            public static readonly string Name = "n";
        }

        // A static constructor runs at the first access, so where the field is read among the arguments is seen.
        // One type each, so a case meets its constructor first.
        public static class GuardedFirst
        {
            static GuardedFirst() { Seq.Seen += "G"; }
            public static readonly int Value = 9;
        }

        // A static initializer that is not a constant runs at the first read, on the twin as in .NET, which runs it at
        // or before the first access: what it does can never land after an argument written after the read.
        public static class LazyFirst
        {
            public static readonly int Small = Seq.Int(4);
        }

        public static class LazySecond
        {
            public static readonly int Small = Seq.Int(5);
        }

        public static class LazyInOrder
        {
            public static readonly int Small = Seq.Int(6);
        }

        public static class Throws
        {
            public static readonly int Small = Calls.Fail();
        }

        // A read inside the type's own initializers, which a write further in the same expression follows.
        public static class Own
        {
            public static readonly int Small = 4;
            public static readonly string Label = Calls.Pair(b: Small, a: Small = 7);
        }

        public static class GuardedSecond
        {
            static GuardedSecond() { Seq.Seen += "H"; }
            public static readonly int Value = 8;
        }

        public static class Shared
        {
            // A static constructor, so .NET runs the initializer at the first access and not before it.
            static Shared() { }
            public static string Value = Calls.Pair(b: Seq.Int(8), a: Seq.Int(7));
        }
        """;

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("named arguments out of order, each with an effect",
            "Seq.Seen = \"\"; var r = Calls.Pair(b: Seq.Int(2), a: Seq.Int(1)); return r + \"|\" + Seq.Seen;"),
        ("a skipped optional between two named arguments out of order",
            "Seq.Seen = \"\"; var r = Calls.Three(c: Seq.Int(3), a: Seq.Int(1)); return r + \"|\" + Seq.Seen;"),
        ("named arguments in order still pass as they stand",
            "Seq.Seen = \"\"; var r = Calls.Pair(a: Seq.Int(1), b: Seq.Int(2)); return r + \"|\" + Seq.Seen;"),
        ("an out argument, then a named one",
            "Calls.Try(out var found, b: 7); return found;"),
        ("an out argument, then two named ones out of order",
            "Seq.Seen = \"\"; Calls.Try(out var found, b: Seq.Int(7), a: Seq.Int(4)); return found + \"|\" + Seq.Seen;"),
        ("a name an argument written after it changes",
            "var i = 1; return Calls.Pair(b: i, a: ++i);"),
        ("a name an argument written after it changes, past an out argument",
            "var i = 1; Calls.Try(out var found, b: i, a: ++i); return found;"),
        // A reference is read by the callee, after every argument ran: never held where it is written.
        ("a ref argument an argument written after it changes",
            "var i = 1; var r = Calls.RefPair(b: ref i, a: ++i); return r + \"|\" + i;"),
        ("an in argument an argument written after it changes",
            "var i = 1; return Calls.InPair(b: in i, a: ++i);"),
        ("a ref element taken before the call, which an argument written after it changes",
            "var arr = new[] { 1, 2 }; var r = Calls.RefPair(b: ref arr[^1], a: arr[1] = 5); return r + \"|\" + string.Join(\",\", arr);"),
        ("a vocabulary record with a twin of its own, built with named arguments out of order",
            "Seq.Seen = \"\"; var style = new TypeStyle(LineHeight: Seq.F(24), Size: Seq.F(16), Weight: FontWeight.Bold, Tracking: 0, Scaling: TypeScaling.Linear(1, Seq.F(2))); "
            + "return style.Size + \",\" + style.LineHeight + \",\" + style.Scaling.Ceiling + \"|\" + Seq.Seen;"),
        ("a field's and a property's initializers, named arguments out of order",
            "Seq.Seen = \"\"; var h = new Holder(); return h.Value + \"|\" + h.Prop + \"|\" + Seq.Seen;"),
        ("a record's property initializer, named arguments out of order",
            "Seq.Seen = \"\"; var r = new Rec(1); return r.Value + \"|\" + Seq.Seen;"),
        ("a constructor's base call, named arguments out of order",
            "Seq.Seen = \"\"; var c = new Chained(); return c.Value + \"|\" + Seq.Seen;"),
        ("a static's initializer, named arguments out of order",
            "Seq.Seen = \"\"; var v = Shared.Value; return v + \"|\" + Seq.Seen;"),
        ("a static readonly field of a type with no static constructor, named before the argument it follows",
            "Seq.Seen = \"\"; var r = Calls.Pair(b: Steps.Small, a: Seq.Int(1)); return r + \"|\" + Seq.Seen;"),
        ("a static readonly field of a type with no static constructor, after an argument that runs",
            "Seq.Seen = \"\"; var r = Calls.Pair(b: Seq.Int(2), a: Steps.Small); return r + \"|\" + Seq.Seen;"),
        ("a static readonly text field named after an argument that runs, for a constructor with a params parameter",
            "Seq.Seen = \"\"; var p = new Packed(items: Seq.Int(2), tag: Steps.Name); return p.Value + \"|\" + Seq.Seen;"),
        // A conversion that can throw keeps its place among the arguments: it throws where it is written.
        ("a checked narrowing of a static readonly field, which throws before the argument written after it runs",
            "Seq.Seen = \"\"; try { checked { Calls.Pair(b: (byte)Steps.Big, a: Seq.Int(1)); } } catch (OverflowException) { } return \"caught|\" + Seq.Seen;"),
        ("a lazily initialized static readonly field, named before the argument it follows",
            "Seq.Seen = \"\"; var r = Calls.Pair(b: LazyFirst.Small, a: Seq.Int(1)); return r + \"|\" + Seq.Seen;"),
        ("a lazily initialized static readonly field, written after the argument it follows",
            "Seq.Seen = \"\"; var r = Calls.Pair(b: Seq.Int(1), a: LazySecond.Small); return r + \"|\" + Seq.Seen;"),
        ("a lazily initialized static readonly field, in the order of the signature",
            "Seq.Seen = \"\"; var r = Calls.Pair(a: LazyInOrder.Small, b: Seq.Int(1)); return r + \"|\" + Seq.Seen;"),
        ("a static readonly field whose initializer throws, named before the argument it follows",
            "Seq.Seen = \"\"; try { Calls.Pair(b: Throws.Small, a: Seq.Int(1)); } catch (Exception) { } return \"caught|\" + Seq.Seen;"),
        ("a static readonly field read, with a user-defined conversion at the parameter, named before the argument it follows",
            "Seq.Seen = \"\"; var r = Calls.Pay(b: Steps.Small, a: Seq.Int(1)); return r + \"|\" + Seq.Seen;"),
        ("a constant, with a user-defined conversion at the parameter, named before the argument it follows",
            "Seq.Seen = \"\"; var r = Calls.Pay(b: 5, a: Seq.Int(1)); return r + \"|\" + Seq.Seen;"),
        ("a static readonly field read in the type's own initializers, which a write further in the expression follows",
            "return Own.Label;"),
        ("a static readonly field of a type with a static constructor, named before the argument it follows",
            "Seq.Seen = \"\"; var r = Calls.Pair(b: GuardedFirst.Value, a: Seq.Int(1)); return r + \"|\" + Seq.Seen;"),
        ("a static readonly field of a type with a static constructor, after an argument that runs",
            "Seq.Seen = \"\"; var r = Calls.Pair(b: Seq.Int(2), a: GuardedSecond.Value); return r + \"|\" + Seq.Seen;"),
        ("a params element named before the parameter it follows",
            "Seq.Seen = \"\"; var r = Calls.Listed(rest: Seq.Int(2), head: Seq.Int(1)); return r + \"|\" + Seq.Seen;"),
        ("a constructor's params element named before the parameter it follows",
            "Seq.Seen = \"\"; var p = new Packed(items: Seq.Int(2), tag: Seq.Str(\"t\")); return p.Value + \"|\" + Seq.Seen;"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACallReadFromItsSyntax_EvaluatesItsArgumentsAsWritten(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations, Cases);
}
