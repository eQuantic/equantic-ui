using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A struct whose getter, indexer or event writes its own value is copied where C# copies it, as one whose method does
/// (#2963): <c>var b = a;</c> then <c>b.Next</c> changed <c>a</c> too.
/// </summary>
public class StructAccessorConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public interface ICounted { int Next { get; } }

        public struct Cell : ICounted
        {
            public int Value;
            private int? _kept;
            private int[]? _seen;
            private Action? _changed;
            public Cell(int value) { Value = value; }
            public int Next { get { Value++; return Value; } }
            public int Kept => _kept ??= Value * 10;
            public readonly int Plain => Value;
            public int Quiet => Value;
            public int Through => Next + 1;
            public int Both { get => Next; set => Value = value; }
            public int this[int by] { get { Value += by; return Value; } set { Value = by * value; } }
            public int Read(int by) => this[by];
            public event Action Changed { add { Value++; _changed += value; } remove { Value += 10; _changed -= value; } }
            public int Twice() => Next + Next;
            public readonly int OnItself() => Next * 100 + Value;
            public int Up() => ++Value;
            public void Listen(Action by) { Changed += by; }
            public static Cell operator +(Cell cell, int by) { cell.Value += by; return cell; }
        }

        public struct Slot
        {
            public int Value;
            public int this[int by] { get => Value * by; set { Value = by + value; } }
            public void Put(int by, int value) { this[by] = value; }
        }

        public struct Pair { public Cell Left; public Cell Right; public int Read() => Left.Next; }

        public struct Held : IDisposable { public int Value; public int Up() => ++Value; public int Next => ++Value; public void Dispose() { } }

        public class Box
        {
            public Cell? Maybe;
            public Cell At;
            public readonly Cell Fixed = new Cell(1);
            public static Cell Shared;
            public Cell Own { get; set; }
            public Cell[] All = { new Cell(1), new Cell(2) };
        }

        public static class Reads
        {
            public static int In(in Cell cell) => cell.Next * 100 + cell.Value;
            public static int InBy(in Cell cell) => cell[5] * 100 + cell.Value;
            public static int ByValue(Cell cell) => cell.Next;
            public static int Ref(ref Cell cell) => cell.Next;
            public static int Of<T>(T cell) where T : ICounted => cell.Next;
            public static int Asked<T>(this T cell) where T : ICounted => cell.Next;
            public static int Maybe<T>(T? cell) where T : struct, ICounted => cell!.Value.Next;
            public static int MaybeOf<T>(this T? cell) where T : struct, ICounted => cell is { } held ? held.Next : 0;
            public static int EveryMaybe<T>(params T?[] cells) where T : struct, ICounted { var n = 0; foreach (var cell in cells) n = n * 10 + (cell is { } held ? held.Next : 0); return n; }
            public static int Spanned<T>(params ReadOnlySpan<T> cells) where T : ICounted { var n = 0; foreach (var cell in cells) n = n * 10 + cell.Next; return n; }
            public static int Counted<T>(params IEnumerable<T> cells) where T : ICounted { var n = 0; foreach (var cell in cells) n = n * 10 + cell.Next; return n; }
            public static int InAList<T>(params List<T> cells) where T : ICounted { var n = 0; foreach (var cell in cells) n = n * 10 + cell.Next; return n; }
            extension<T>(T cell) where T : struct, ICounted { public int Seen() => cell.Next; public int Shown => cell.Next; }
            public static int Every<T>(params T[] cells) where T : ICounted => cells[0].Next + cells[1].Next;
        }
        public class Tray<T> where T : ICounted { public int Seen; public Tray(T one) { Seen = one.Next; } }
        public struct Still : ICounted { public int Value; public readonly int Next => Value + 1; }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AStructsAccessor_WritesTheValueItIsReadOn(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a getter of a copy", "var a = new Cell(1); var b = a; var n = b.Next; return $\"{a.Value} {b.Value} {n}\";"),
            ("a getter of the first", "var a = new Cell(1); var b = a; var n = a.Next; return $\"{a.Value} {b.Value} {n}\";"),
            ("a getter that keeps what it worked out", "var a = new Cell(1); var b = a; var n = b.Kept; a.Value = 5; return $\"{a.Kept} {b.Kept} {n}\";"),
            ("a getter that reads another", "var a = new Cell(1); var b = a; var n = b.Through; return $\"{a.Value} {b.Value} {n}\";"),
            ("a method that reads one", "var a = new Cell(1); var b = a; var n = b.Twice(); return $\"{a.Value} {b.Value} {n}\";"),
            ("a method that reads an indexer", "var a = new Cell(1); var b = a; var n = b.Read(4); return $\"{a.Value} {b.Value} {n}\";"),
            ("a method that writes by an indexer", "var a = new Slot { Value = 1 }; var b = a; b.Put(2, 3); return $\"{a.Value} {b.Value} {b[2]}\";"),
            ("a method that takes an event", "var a = new Cell(1); var b = a; b.Listen(() => { }); return $\"{a.Value} {b.Value}\";"),
            ("an indexer's getter", "var a = new Cell(1); var b = a; var n = b[3]; return $\"{a.Value} {b.Value} {n}\";"),
            ("an indexer's setter", "var a = new Cell(1); var b = a; b[3] = 4; return $\"{a.Value} {b.Value}\";"),
            ("a compound write through an indexer", "var a = new Cell(1); var b = a; b[3] += 4; return $\"{a.Value} {b.Value}\";"),
            ("a step through an indexer", "var a = new Cell(1); var b = a; var n = b[3]++; return $\"{a.Value} {b.Value} {n}\";"),
            ("a step of a property", "var a = new Cell(1); var b = a; var n = b.Both++; return $\"{a.Value} {b.Value} {n}\";"),
            ("an event taken and left", "var a = new Cell(1); var b = a; Action h = () => { }; b.Changed += h; b.Changed -= h; return $\"{a.Value} {b.Value}\";"),
            ("a getter of a field", "var box = new Box { At = new Cell(1) }; var b = box.At; var n = box.At.Next; return $\"{box.At.Value} {b.Value} {n}\";"),
            ("a getter of a static", "Box.Shared = new Cell(1); var b = Box.Shared; var n = Box.Shared.Next; return $\"{Box.Shared.Value} {b.Value} {n}\";"),
            ("a getter of an element", "var box = new Box(); var b = box.All[1]; var n = box.All[1].Next; return $\"{box.All[1].Value} {b.Value} {n}\";"),
            ("a getter of a value a value holds", "var p = new Pair { Left = new Cell(1) }; var q = p; var n = q.Left.Next; return $\"{p.Left.Value} {q.Left.Value} {n}\";"),
            ("a method that reads one of a value it holds", "var p = new Pair { Left = new Cell(1) }; var q = p; var n = q.Read(); return $\"{p.Left.Value} {q.Left.Value} {n}\";"),
            ("a getter of a readonly field", "var box = new Box(); var n = box.Fixed.Next + box.Fixed.Next; return $\"{box.Fixed.Value} {n}\";"),
            ("an indexer of a readonly field", "var box = new Box(); var n = box.Fixed[2] + box.Fixed[2]; return $\"{box.Fixed.Value} {n}\";"),
            ("a getter of what a property answers", "var box = new Box { Own = new Cell(1) }; var n = box.Own.Next + box.Own.Next; return $\"{box.Own.Value} {n}\";"),
            ("an indexer of what a property answers", "var box = new Box { Own = new Cell(1) }; var n = box.Own[2] + box.Own[2]; return $\"{box.Own.Value} {n}\";"),
            ("a getter of an in parameter", "var a = new Cell(1); return Reads.In(in a) * 10 + a.Value;"),
            ("an indexer of an in parameter", "var a = new Cell(1); return Reads.InBy(in a) * 10 + a.Value;"),
            ("a getter of a parameter by value", "var a = new Cell(1); return Reads.ByValue(a) * 10 + a.Value;"),
            ("a getter of a ref parameter", "var a = new Cell(1); var b = a; var n = Reads.Ref(ref a); return $\"{a.Value} {b.Value} {n}\";"),
            ("a getter of a foreach variable", "var sum = 0; var all = new[] { new Cell(1), new Cell(5) }; foreach (var one in all) sum += one.Next; return $\"{sum} {all[0].Value} {all[1].Value}\";"),
            ("a getter in a readonly member", "var a = new Cell(1); return a.OnItself() * 10 + a.Value;"),
            ("a getter of an element of a list", "var all = new List<Cell> { new Cell(1) }; var n = all[0].Next + all[0].Next; return $\"{all[0].Value} {n}\";"),
            ("a getter of a nullable's value", "Cell? a = new Cell(1); var n = a.Value.Next + a.Value.Next; return $\"{a.Value.Value} {n}\";"),
            ("a getter behind a guard", "Cell? a = new Cell(1); var n = a?.Next + a?.Next; return $\"{a!.Value.Value} {n}\";"),
            ("a getter of a value a guard reaches", "var box = new Box { At = new Cell(1) }; var b = box.At; Box? maybe = box; var n = maybe?.At.Next; return $\"{box.At.Value} {b.Value} {n}\";"),
            ("an indexer of a value a guard reaches", "var box = new Box { At = new Cell(1) }; var b = box.At; Box? maybe = box; var n = maybe?.At[4]; return $\"{box.At.Value} {b.Value} {n}\";"),
            ("a getter a pattern reads", "var a = new Cell(1); var b = a; var found = b is { Next: 2 }; return $\"{a.Value} {found}\";"),
            ("a getter a pattern over an element reads", "var box = new Box(); var b = box.All[0]; var found = box.All[0] is { Next: 2 }; return $\"{box.All[0].Value} {b.Value} {found}\";"),
            ("a getter a switch reads", "var a = new Cell(1); var b = a; var found = b switch { { Next: 2 } => \"two\", _ => \"other\" }; return $\"{a.Value} {found}\";"),
            ("a getter a switch's section reads", "var a = new Cell(1); var b = a; var found = \"\"; switch (b) { case { Next: 2 }: found = \"two\"; break; default: found = \"other\"; break; } return $\"{a.Value} {found}\";"),
            ("a getter in a lambda", "var a = new Cell(1); var b = a; Func<int> read = () => b.Next; var n = read() + read(); return $\"{a.Value} {b.Value} {n}\";"),
            ("a getter of what LINQ hands", "var all = new[] { new Cell(1), new Cell(2) }; var n = all.Select(one => one.Next).Sum(); return $\"{all[0].Value} {all[1].Value} {n}\";"),
            ("a getter handed out", "var a = new Cell(1); var b = a; var text = string.Join(\",\", b.Next, b.Next); return $\"{a.Value} {b.Value} {text}\";"),
            ("a getter in a text", "var a = new Cell(1); var b = a; var text = $\"{b.Next}-{b.Next}\"; return $\"{a.Value} {b.Value} {text}\";"),
            ("a getter that writes nothing", "var a = new Cell(1); var b = a; b.Value = 3; return a.Quiet * 10 + b.Plain;"),
            ("a getter of a boxed value", "ICounted a = new Cell(1); var b = a; var n = b.Next + a.Next; return n;"),
            ("a getter of a value of a type parameter", "var a = new Cell(1); return Reads.Of(a) * 10 + a.Value;"),
            ("two getters of a foreach variable", "var text = \"\"; foreach (var one in new[] { new Cell(1), new Cell(5) }) text += one.Next + \",\" + one.Next + \";\"; return text;"),
            ("two methods of a foreach variable", "var text = \"\"; var all = new[] { new Cell(1), new Cell(5) }; foreach (var one in all) text += one.Up() + \",\" + one.Up() + \";\"; return text + all[0].Value;"),
            ("two methods of a using variable", "using var one = new Held(); return $\"{one.Up()} {one.Up()} {one.Value}\";"),
            ("two getters of a using variable", "using var one = new Held(); return $\"{one.Next} {one.Next} {one.Value}\";"),
            ("a method behind a guard", "Cell? a = new Cell(1); var n = a?.Up() + a?.Up(); return $\"{a!.Value.Value} {n}\";"),
            ("a method of a value a guard reaches", "var box = new Box { At = new Cell(1) }; var b = box.At; Box? maybe = box; var n = maybe?.At.Up(); return $\"{box.At.Value} {b.Value} {n}\";"),
            ("an operator that writes its parameter", "var a = new Cell(1); var b = a + 5; return $\"{a.Value} {b.Value}\";"),
            ("a property handed to a generic body", "var box = new Box { Own = new Cell(1) }; var n = Reads.Of(box.Own); return $\"{box.Own.Value} {n}\";"),
            ("a list's element handed to a generic body", "var all = new List<Cell> { new Cell(1) }; var n = Reads.Of(all[0]); return $\"{all[0].Value} {n}\";"),
            ("a call's answer handed to a generic body", "var box = new Box { At = new Cell(1) }; Cell Give() => box.At; var n = Reads.Of(Give()); return $\"{box.At.Value} {n}\";"),
            ("a choice handed to a generic body", "var a = new Cell(1); var b = new Cell(5); var n = Reads.Of(a.Value == 1 ? a : b); return $\"{a.Value} {n}\";"),
            ("a nullable's value handed to a generic body", "Cell? a = new Cell(1); var n = Reads.Of(a.Value); return $\"{a.Value.Value} {n}\";"),
            ("an unboxed value handed to a generic body", "object a = new Cell(1); var n = Reads.Of((Cell)a); return $\"{((Cell)a).Value} {n}\";"),
            ("an assignment handed to a generic body", "var a = new Cell(1); Cell b; var n = Reads.Of(b = a); return $\"{a.Value} {b.Value} {n}\";"),
            ("a property handed to a generic extension", "var box = new Box { Own = new Cell(1) }; var n = box.Own.Asked(); return $\"{box.Own.Value} {n}\";"),
            ("a field handed to a generic body as a nullable", "var box = new Box { At = new Cell(1) }; var n = Reads.Maybe<Cell>(box.At); return $\"{box.At.Value} {n}\";"),
            ("a nullable handed to a generic body", "Cell? a = new Cell(1); var n = Reads.Maybe(a); var m = Reads.Maybe(a); return $\"{a.Value.Value} {n} {m}\";"),
            ("a nullable field handed to a generic body", "var box = new Box { Maybe = new Cell(1) }; var n = Reads.Maybe(box.Maybe); return $\"{box.Maybe!.Value.Value} {n}\";"),
            ("a guarded read handed to a generic body", "Box? box = new Box { At = new Cell(1) }; var n = Reads.Maybe(box?.At); return $\"{box!.At.Value} {n}\";"),
            ("a choice of a nullable handed to a generic body", "Cell? a = new Cell(1); var n = Reads.MaybeOf(a.HasValue ? a : null) * 10 + Reads.MaybeOf(a.HasValue ? null : a); return $\"{a.Value.Value} {n}\";"),
            ("a cast to a nullable handed to a generic body", "var a = new Cell(1); var n = Reads.Maybe((Cell?)a); return $\"{a.Value} {n}\";"),
            ("an unboxed nullable handed to a generic body", "object a = new Cell(1); var n = Reads.Maybe(a as Cell?); return $\"{((Cell)a).Value} {n}\";"),
            ("a nullable given to a member and handed to a generic body", "var box = new Box { At = new Cell(1) }; var n = Reads.Maybe(box.Maybe = box.At); return $\"{box.At.Value} {box.Maybe!.Value.Value} {n}\";"),
            ("a list's element, a nullable, handed to a generic body", "var all = new List<Cell> { new Cell(1) }; Cell? a = all[0]; var n = a.MaybeOf(); return $\"{all[0].Value} {n}\";"),
            ("no value handed to a generic body", "Cell? a = null; return a.MaybeOf();"),
            ("nullables handed to a generic body in its params", "Cell? a = new Cell(1); var b = new Cell(4); var n = Reads.EveryMaybe(a, null, a, b, b); return $\"{a.Value.Value} {b.Value} {n}\";"),
            ("values handed to a generic body in a span", "var a = new Cell(1); var n = Reads.Spanned(a, a); return $\"{a.Value} {n}\";"),
            ("values handed to a generic body in a sequence", "var a = new Cell(1); var n = Reads.Counted(a, a); return $\"{a.Value} {n}\";"),
            ("values handed to a generic body in a list", "var a = new Cell(1); var n = Reads.InAList(a, a); return $\"{a.Value} {n}\";"),
            ("a method of a generic extension block", "var a = new Cell(1); var n = a.Seen(); return $\"{a.Value} {n}\";"),
            ("a getter of a generic extension block", "var a = new Cell(1); var n = a.Shown; return $\"{a.Value} {n}\";"),
            ("a field handed to a generic body twice, in its params", "var box = new Box { At = new Cell(1) }; var n = Reads.Every(box.At, box.At); return $\"{box.At.Value} {n}\";"),
            ("what a method answers that writes a copy, handed to a generic body", "var a = new Pair { Left = new Cell(1) }; var b = a; var n = Reads.Of(b.Left = new Cell(5)); return $\"{a.Left.Value} {b.Left.Value} {n}\";"),
            ("what an operator answers over a copy, handed to a generic constructor", "var a = new Cell(1); var b = a; var tray = new Tray<Cell>(b += 4); return $\"{a.Value} {b.Value} {tray.Seen}\";"));
}
