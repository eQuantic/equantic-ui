using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A struct's method writes its variable by name, runs code of another type, and goes on writing its value: what that code
/// read of the variable and kept is a copy, whatever kept it (#2962). Each member called here ends with <c>Value++</c>, which
/// showed through what the other type held.
/// </summary>
public class StructReadMeanwhileConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public struct Cell
        {
            public int Value;
            public Cell(int value) { Value = value; }
            public int Initialized(Cell next) { Holder.At = next; var kept = new Snapshot(); Value++; return kept.Field.Value * 100 + kept.Property.Value; }
            public int InARecord(Cell next) { Holder.At = next; var kept = new Shot(3); Value++; return kept.Kept.Value; }
            public int InAPrimaryConstructor(Cell next) { Holder.At = next; var kept = new Taken(in Holder.At); Value++; return kept.Kept.Value; }
            public int Operated(Cell next) { Holder.At = next; Holder.Top(); Value++; return Holder.Kept.Value; }
            public int Signed(Cell next) { Holder.At = next; Holder.Sign(); Value++; return Holder.Kept.Value; }
            public int Compounded(Cell next) { Holder.At = next; Holder.Raise(); Value++; return Holder.Kept.Value; }
            public int ByThis(Cell next) { var kept = this | next; Value++; return kept.Value; }
            public int Matched(Holder holder, Cell next) { holder.Own = next; var kept = holder.Matched(); Value++; return kept.Value; }
            public int Nested(Holder holder, Cell next) { holder.Own = next; var kept = holder.Nested(); Value++; return kept.Value; }
            public int Listed(Cell[] cells, Cell next) { cells[0] = next; var kept = Holder.First(cells); Value++; return kept.Value; }
            public int Last(Cell[] cells, Cell next) { cells[^1] = next; var kept = Holder.Last(cells); Value++; return kept.Value; }
            public int Generic(Cell next) { Holder.Boxed.At = next; var kept = Holder.Boxed.Current(); Value++; return kept.Value; }
            public int GenericProperty(Cell next) { Holder.Boxed.At = next; var kept = Holder.Boxed.Now; Value++; return kept.Value; }
            public int GenericArray(Cell[] cells, Cell next) { cells[0] = next; var kept = Holder.FirstOf(cells); Value++; return kept.Value; }
            public int Queried(Cell[] cells, Cell next) { cells[0] = next; var kept = cells.First(); Value++; return kept.Value; }
            public static Cell operator |(Cell a, Cell b) => a.Value > b.Value ? a : b;
            public static Cell operator +(Cell a) => a;
        }

        public class Snapshot { public Cell Field = Holder.At; public Cell Property { get; } = Holder.At; }
        public record Shot(int N) { public Cell Kept = Holder.At; }
        public class Taken(in Cell cell) { public Cell Kept = cell; }

        public class Box<T> { public T At = default!; public T Current() => At; public T Now => At; }

        public class Holder
        {
            public static Box<Cell> Boxed = new() { At = new Cell(1) };
            public static T FirstOf<T>(T[] all) => all[0];
            public static Cell At;
            public static Cell Kept;
            public Cell Own;
            public Holder? Inner;
            public static void Top() { Kept = At | new Cell(2); }
            public static void Sign() { Kept = +At; }
            public static void Raise() { Kept = new Cell(2); Kept |= At; }
            public Cell Matched() => this is { Own: var own } ? own : default;
            public Cell Nested() => new Holder { Inner = this } switch { { Inner: { Own: { Value: > 3 } own } } => own, _ => default };
            public static Cell First(Cell[] cells) => cells is [var first, ..] ? first : default;
            public static Cell Last(Cell[] cells) => cells is [.., var last] ? last : default;
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatAnotherTypeKeeps_IsACopy(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a field's and a property's initializer", "return Holder.At.Initialized(new Cell(50));"),
            ("a record's initializer", "return Holder.At.InARecord(new Cell(50));"),
            ("a primary constructor's parameter", "return Holder.At.InAPrimaryConstructor(new Cell(50));"),
            ("an operand an operator answers", "return Holder.At.Operated(new Cell(50));"),
            ("a unary one's", "return Holder.At.Signed(new Cell(50));"),
            ("a compound one's", "return Holder.At.Compounded(new Cell(50));"),
            ("this as an operand", "return new Cell(50).ByThis(new Cell(2));"),
            ("what a property pattern names", "var h = new Holder(); return h.Own.Matched(h, new Cell(50));"),
            ("what a nested one names", "var h = new Holder(); return h.Own.Nested(h, new Cell(50));"),
            ("what a list pattern names", "var c = new Cell[2]; return c[0].Listed(c, new Cell(50));"),
            ("what one names from the end", "var c = new Cell[2]; return c[1].Last(c, new Cell(50));"),
            ("what a generic class answers of its field", "return Holder.Boxed.At.Generic(new Cell(50));"),
            ("what its property does", "return Holder.Boxed.At.GenericProperty(new Cell(50));"),
            ("what a generic method answers of an array", "var c = new Cell[2]; return c[0].GenericArray(c, new Cell(50));"),
            ("what a query answers of one", "var c = new Cell[2]; return c[0].Queried(c, new Cell(50));"));

    private const string Containers = """
        using System;

        public struct Vec
        {
            public static Slot<Vec> Slot = new();
            public int X;
            public Vec(int x) { X = x; }
            public void Put(Vec next) { Slot.Value = next; X++; }
            public void PutFirst(Vec next) { Slot.Items[0] = next; X++; }
            public int PutBack(Vec next) { var was = Slot.Value; Slot.Value = next; X++; return Slot.Has ? was.X : X; }
        }

        public class Slot<T> { public T Value = default!; public bool Has; public T[] Items = new T[4]; public int Count; }

        public class Use
        {
            public Slot<Vec> Slot = new();
            public bool TryGet(out Vec found) { found = Slot.Value; return Slot.Has; }
            public Vec Or(Vec fallback) { var held = Slot.Value; return Slot.Has ? held : fallback; }
            public Vec? Pop() { var top = Slot.Items[Slot.Count]; return Slot.Count > 0 ? top : null; }
            public (bool, Vec) Both() => (Slot.Has, Slot.Value);
            public int Matched() => Slot is { Has: var has, Value: var held } && has ? held.X : -1;
        }
        """;

    /// <summary>A container generic over the struct holds none until it is given one, which its users ask first or not at
    /// all.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AContainerThatWasGivenNone_IsReadAllTheSame(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Containers, typeAnnotations,
            ("an out", "var u = new Use(); return u.TryGet(out _) ? \"some\" : \"none\";"),
            ("a variable", "var u = new Use(); return u.Or(new Vec(7)).X;"),
            ("an element", "var u = new Use(); return u.Pop() is null ? \"none\" : \"some\";"),
            ("a tuple", "var u = new Use(); return u.Both().Item1 ? \"some\" : \"none\";"),
            ("a pattern", "var u = new Use(); return u.Matched();"),
            ("the member's own read", "Vec.Slot = new(); var v = new Vec(1); return v.PutBack(new Vec(5)) * 10 + Vec.Slot.Value.X;"),
            ("one given", "var u = new Use(); u.Slot.Value = new Vec(3); u.Slot.Has = true; return u.Or(new Vec(7)).X * 10 + u.Matched();"));

    private const string Constructors = """
        using System;

        public struct Cell
        {
            public int Value;
            public Cell(int value) { Value = value; }
            public string Own() { var kept = new Then<Cell>(this, ref this, new Cell(9)); return $"{kept.Kept.Value} {Value}"; }
        }

        public class Then<T> { public T Kept; public Then(in T one, ref T two, T next) { two = next; Kept = one; } }
        public struct ThenStruct<T> { public T Kept; public ThenStruct(in T one, ref T two, T next) { two = next; Kept = one; } }
        public class ThenOut<T> { public T Kept; public ThenOut(in T one, out T two, T next) { two = next; Kept = one; } }

        public class Holder
        {
            public static Cell At;
            public Cell Own;
            public static string ByRef(ref Cell cell) { var kept = new Then<Cell>(in cell, ref cell, new Cell(9)); return $"{kept.Kept.Value} {cell.Value}"; }
        }
        """;

    /// <summary>An <c>in</c> argument and a reference to the same variable, handed to a generic type's constructor: the
    /// constructor reads through the one what it writes through the other.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AGenericConstructorHandedAVariableTwice_ReadsWhatItWrites(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Constructors, typeAnnotations,
            ("a static", "Holder.At = new Cell(1); var t = new Then<Cell>(in Holder.At, ref Holder.At, new Cell(9)); return $\"{t.Kept.Value} {Holder.At.Value}\";"),
            ("a struct's constructor", "Holder.At = new Cell(1); var t = new ThenStruct<Cell>(in Holder.At, ref Holder.At, new Cell(9)); return $\"{t.Kept.Value} {Holder.At.Value}\";"),
            ("an out", "Holder.At = new Cell(1); var t = new ThenOut<Cell>(in Holder.At, out Holder.At, new Cell(9)); return $\"{t.Kept.Value} {Holder.At.Value}\";"),
            ("an element", "var c = new[] { new Cell(1) }; var t = new Then<Cell>(in c[0], ref c[0], new Cell(9)); return $\"{t.Kept.Value} {c[0].Value}\";"),
            ("two objects' fields", "var h = new Holder { Own = new Cell(1) }; var g = new Holder { Own = new Cell(2) }; var t = new Then<Cell>(in h.Own, ref g.Own, new Cell(9)); return $\"{t.Kept.Value} {h.Own.Value} {g.Own.Value}\";"),
            ("a parameter by reference", "var c = new Cell(1); return $\"{Holder.ByRef(ref c)} {c.Value}\";"),
            ("this", "return new Cell(1).Own();"));

    private const string Handed = """
        using System;

        public interface ICounted { int Next { get; } }

        public struct Cell : ICounted
        {
            public int Value;
            public Cell(int value) { Value = value; }
            public int Next { get { Value++; return Value; } }
            public int Seen() { var n = this.Counted(); return n * 10 + Value; }
            public int Shown() { var n = this.Count; return n * 10 + Value; }
            public int Indexed() { var n = this[3, 1]; return n * 10 + Value; }
            public readonly int Peeked() { var n = this.Counted(); return n * 10 + Value; }
            public int Itself() { var kept = this.Same; Value++; return kept.Value * 10 + Value; }
            public void Take(Cell next) { Holder.At = next; Value++; }
        }

        public static class Reads
        {
            public static int Of<T>(T cell) where T : ICounted => cell.Next;
            extension<T>(T cell) where T : struct, ICounted { public int Counted() => cell.Next; public int Count => cell.Next; public int this[int i, int j] => cell.Next + i + j; }
            extension(Cell cell) { public Cell Same => cell; }
        }

        public class Holder
        {
            public static Cell At;
            public int N;
            public bool AreOne;
            public Cell Boxed { get { object a = field; object b = field; AreOne = ReferenceEquals(a, b); return field; } set => field = value; }
            public Cell Asked { get { N = Reads.Of(field); return field; } set => field = value; }
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatABodyIsHanded_IsItsOwn(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Handed, typeAnnotations,
            ("this, by a generic extension block's method", "return new Cell(1).Seen();"),
            ("by its property", "return new Cell(1).Shown();"),
            ("by its indexer", "return new Cell(1).Indexed();"),
            ("in a readonly member", "return new Cell(1).Peeked();"),
            ("by one that answers it", "return new Cell(1).Itself();"),
            ("a property's field, boxed twice", "var h = new Holder { Boxed = new Cell(1) }; var c = h.Boxed; return $\"{h.AreOne} {c.Value}\";"),
            ("a property's field, by a generic body", "var h = new Holder { Asked = new Cell(1) }; var c = h.Asked; c = h.Asked; return $\"{h.N} {c.Value}\";"));
}
