using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A struct's method runs on the variable it was called on, so what it writes there by the variable's own name is written to
/// its <c>this</c>, and the other way round (#2962). One of the two writes was lost.
/// </summary>
public class StructWritesItsStorageConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;

        public struct Cell
        {
            public int Value;
            public void Up() { Value++; }
            public void Shared() { Value++; Holder.At.Value += 10; Value++; }
            public int Read() { Value++; Holder.At.Value += 10; return Value * 100 + Holder.At.Value; }
            public void Called() { Value++; Holder.At.Up(); Holder.At.Up(); Value++; }
            public void Whole() { Value++; Holder.At = new Cell { Value = 50 }; Value++; }
            public int Answered() { Value++; var kept = Holder.At = new Cell { Value = 50 }; Value++; return kept.Value; }
            public int Kept() { Value++; var kept = Holder.At; Value += 5; return kept.Value; }
            public void Handed(List<Cell> all) { Value++; all.Add(Holder.At); Value++; }
            public void Field(Holder holder) { Value++; holder.Own.Value += 10; Value++; }
            public void Element(Cell[] cells, int at) { Value++; cells[at].Value += 10; Value++; }
            public void Inside() { Value++; Holder.Both.Left.Value += 10; Value++; }
            public int Next { get { Value++; Holder.At.Value += 10; Value++; return Value; } }
            public void Swapped(Holder holder) { Value++; holder.Own = holder.Other; Value++; }
            public void Stepped() { Value++; Holder.At.Value++; ++Holder.At.Value; Value++; }
            public void Parted() { Value++; int rest; (Holder.At.Value, rest) = (Holder.At.Value + 10, 1); Value += rest; }
            public void WholeParted() { Value++; int rest; (Holder.At, rest) = (new Cell { Value = 50 }, 1); Value += rest; }
            public void ByReference() { Value++; Add(ref Holder.At.Value); Value++; }
            public void WholeByReference() { Value++; Give(ref Holder.At); Value++; }
            public void Guarded(Holder? holder) { Value++; holder?.Own.Value += 10; Value++; }
            public void WholeGuarded(Holder? holder) { Value++; holder?.Own = new Cell { Value = 50 }; Value++; }
            public void Emptied() { Value++; Holder.At = default; Value++; }
            public void Itself() { Value++; Holder.At = this; Value++; }
            public void Replaced() { Value++; this = new Cell { Value = 70 }; Holder.At.Value += 10; Value++; }
            public int Compared() { Value++; return Holder.At.Value == Value ? 1 : 0; }
            public int OnlyByName() { Holder.At.Value += 10; return Value; }
            public readonly int ReadOnly() { Holder.At.Value += 10; return Value; }
            public void Cross(Cell[,] grid, int row, int column) { Value++; grid[row, column].Value += 10; Value++; }
            public void WholeCross(Cell[,] grid, int row, int column) { Value++; grid[row, column] = new Cell { Value = 50 }; Value++; }
            public void Compound(Holder holder) { Value++; holder.Own += 10; Value++; }
            public void CompoundGuarded(Holder? holder) { Value++; holder?.Own += 10; Value++; }
            public void OwnStep(Holder holder) { Value++; holder.Own++; Value++; }
            public int KeptStep(Holder holder) { Value++; var kept = holder.Own++; Value++; return kept.Value; }
            public int KeptCross(Cell[,] grid) { Value++; var kept = grid[1, 0]++; Value++; return kept.Value; }
            public void Found(Dictionary<string, Cell> known) { Value++; known.TryGetValue("a", out Holder.At); Value++; }
            public void Parsed(string text) { Value++; int.TryParse(text, out Holder.At.Value); Value++; }
            public int KeptGuarded(Holder? holder) { Value++; var kept = holder?.Own = new Cell { Value = 50 }; Value++; return kept?.Value ?? 0; }
            public void Along(Cell[] cells) { var at = 0; Value++; cells[at++].Value += 10; Value = Value * 10 + at; }
            public void WholeAlong(Cell[] cells) { var at = 0; Value++; cells[at++] = new Cell { Value = 50 }; Value = Value * 10 + at; }
            public static Cell operator +(Cell cell, int by) => new Cell { Value = cell.Value + by };
            public static Cell operator ++(Cell cell) => new Cell { Value = cell.Value + 100 };
            private static void Add(ref int value) { value += 10; }
            private static void Give(ref Cell cell) { cell = new Cell { Value = 50 }; }
            public void Later() { Value++; Holder.Then = () => Holder.At.Value += 10; Value++; }
        }

        public struct Pair { public Cell Left; public Cell Right; public void Through() { Left.Value++; Holder.Both.Left.Value += 10; Left.Value++; Holder.Both.Right.Value = 3; } }

        public class Holder
        {
            public static Cell At;
            public static Pair Both;
            public static Action? Then;
            public Cell Own;
            public Cell Other;
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AStructsMethod_AndItsVariablesName_WriteOneValue(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a static", "Holder.At = new Cell { Value = 1 }; Holder.At.Shared(); return Holder.At.Value;"),
            ("a static of another value", "Holder.At = new Cell { Value = 1 }; var own = new Cell { Value = 100 }; own.Shared(); return own.Value * 1000 + Holder.At.Value;"),
            ("a copy of the static", "Holder.At = new Cell { Value = 1 }; var own = Holder.At; own.Shared(); return own.Value * 1000 + Holder.At.Value;"),
            ("a static that another name keeps", "Holder.At = new Cell { Value = 1 }; var own = Holder.At; Holder.At.Shared(); return own.Value * 1000 + Holder.At.Value;"),
            ("a static that another name keeps, written by another value's method", "Holder.At = new Cell { Value = 1 }; var kept = Holder.At; var own = new Cell { Value = 100 }; own.Shared(); return kept.Value * 1000 + Holder.At.Value;"),
            ("what the method reads by both", "Holder.At = new Cell { Value = 1 }; return Holder.At.Read();"),
            ("what a call by the name writes", "Holder.At = new Cell { Value = 1 }; Holder.At.Called(); return Holder.At.Value;"),
            ("a whole value given to the name", "Holder.At = new Cell { Value = 1 }; Holder.At.Whole(); return Holder.At.Value;"),
            ("a whole value given to the name of another", "Holder.At = new Cell { Value = 1 }; var own = new Cell { Value = 100 }; own.Whole(); return own.Value * 1000 + Holder.At.Value;"),
            ("a whole value given and kept", "Holder.At = new Cell { Value = 1 }; return Holder.At.Answered() * 1000 + Holder.At.Value;"),
            ("what is kept by the name", "Holder.At = new Cell { Value = 1 }; return Holder.At.Kept() * 1000 + Holder.At.Value;"),
            ("what is handed by the name", "Holder.At = new Cell { Value = 1 }; var all = new List<Cell>(); Holder.At.Handed(all); return all[0].Value * 1000 + Holder.At.Value;"),
            ("a field of an object", "var holder = new Holder { Own = new Cell { Value = 1 } }; holder.Own.Field(holder); return holder.Own.Value;"),
            ("a field of another object", "var holder = new Holder { Own = new Cell { Value = 1 } }; var other = new Holder(); holder.Own.Field(other); return holder.Own.Value * 1000 + other.Own.Value;"),
            ("a field given another's value", "var holder = new Holder { Own = new Cell { Value = 1 }, Other = new Cell { Value = 7 } }; holder.Own.Swapped(holder); return holder.Own.Value * 1000 + holder.Other.Value;"),
            ("an element", "var cells = new[] { new Cell { Value = 1 }, new Cell { Value = 2 } }; cells[1].Element(cells, 1); return cells[0].Value * 1000 + cells[1].Value;"),
            ("another element", "var cells = new[] { new Cell { Value = 1 }, new Cell { Value = 2 } }; cells[1].Element(cells, 0); return cells[0].Value * 1000 + cells[1].Value;"),
            ("a value a static holds", "Holder.Both = new Pair { Left = new Cell { Value = 1 } }; Holder.Both.Left.Inside(); return Holder.Both.Left.Value;"),
            ("a value a static holds, through its holder", "Holder.Both = new Pair { Left = new Cell { Value = 1 } }; var kept = Holder.Both; Holder.Both.Through(); return $\"{Holder.Both.Left.Value} {Holder.Both.Right.Value} {kept.Left.Value} {kept.Right.Value}\";"),
            ("a getter", "Holder.At = new Cell { Value = 1 }; var read = Holder.At.Next; return read * 1000 + Holder.At.Value;"),
            ("a step by the name", "Holder.At = new Cell { Value = 1 }; Holder.At.Stepped(); return Holder.At.Value;"),
            ("a part of a deconstruction", "Holder.At = new Cell { Value = 1 }; Holder.At.Parted(); return Holder.At.Value;"),
            ("a whole value of a deconstruction", "Holder.At = new Cell { Value = 1 }; Holder.At.WholeParted(); return Holder.At.Value;"),
            ("a field handed by reference", "Holder.At = new Cell { Value = 1 }; Holder.At.ByReference(); return Holder.At.Value;"),
            ("the name handed by reference", "Holder.At = new Cell { Value = 1 }; Holder.At.WholeByReference(); return Holder.At.Value;"),
            ("a field behind a guard", "var holder = new Holder { Own = new Cell { Value = 1 } }; holder.Own.Guarded(holder); return holder.Own.Value;"),
            ("a whole value behind a guard", "var holder = new Holder { Own = new Cell { Value = 1 } }; holder.Own.WholeGuarded(holder); return holder.Own.Value;"),
            ("the default given to the name", "Holder.At = new Cell { Value = 1 }; Holder.At.Emptied(); return Holder.At.Value;"),
            ("itself given to the name", "Holder.At = new Cell { Value = 1 }; Holder.At.Itself(); return Holder.At.Value;"),
            ("itself given to the name of another", "Holder.At = new Cell { Value = 1 }; var own = new Cell { Value = 100 }; own.Itself(); return own.Value * 1000 + Holder.At.Value;"),
            ("a this given whole", "Holder.At = new Cell { Value = 1 }; Holder.At.Replaced(); return Holder.At.Value;"),
            ("a comparison of the two", "Holder.At = new Cell { Value = 1 }; return Holder.At.Compared();"),
            ("a member that writes by the name alone", "Holder.At = new Cell { Value = 1 }; var own = Holder.At; return Holder.At.OnlyByName() * 1000 + own.Value;"),
            ("a readonly member that does", "Holder.At = new Cell { Value = 1 }; var own = Holder.At; return Holder.At.ReadOnly() * 1000 + own.Value;"),
            ("an element of a rectangular array", "var grid = new Cell[2, 2]; grid[1, 0].Value = 1; grid[1, 0].Cross(grid, 1, 0); return grid[1, 0].Value;"),
            ("another element of a rectangular array", "var grid = new Cell[2, 2]; grid[1, 0].Value = 1; grid[1, 0].Cross(grid, 0, 1); return grid[1, 0].Value * 1000 + grid[0, 1].Value;"),
            ("a whole element of a rectangular array", "var grid = new Cell[2, 2]; grid[1, 0].Value = 1; grid[1, 0].WholeCross(grid, 1, 0); return grid[1, 0].Value;"),
            ("a compound of the type's own", "var holder = new Holder { Own = new Cell { Value = 1 } }; holder.Own.Compound(holder); return holder.Own.Value;"),
            ("a compound of the type's own behind a guard", "var holder = new Holder { Own = new Cell { Value = 1 } }; holder.Own.CompoundGuarded(holder); return holder.Own.Value;"),
            ("a step of the type's own", "var holder = new Holder { Own = new Cell { Value = 1 } }; holder.Own.OwnStep(holder); return holder.Own.Value;"),
            ("a step of the type's own whose old value is kept", "var holder = new Holder { Own = new Cell { Value = 1 } }; return holder.Own.KeptStep(holder) * 1000 + holder.Own.Value;"),
            ("a step of an element whose old value is kept", "var grid = new Cell[2, 2]; grid[1, 0].Value = 1; return grid[1, 0].KeptCross(grid) * 1000 + grid[1, 0].Value;"),
            ("what a dictionary fills", "Holder.At = new Cell { Value = 1 }; Holder.At.Found(new Dictionary<string, Cell> { [\"a\"] = new Cell { Value = 50 } }); return Holder.At.Value;"),
            ("what a dictionary does not find", "Holder.At = new Cell { Value = 1 }; Holder.At.Found(new Dictionary<string, Cell>()); return Holder.At.Value;"),
            ("a field a parse fills", "Holder.At = new Cell { Value = 1 }; Holder.At.Parsed(\"41\"); return Holder.At.Value;"),
            ("a whole value kept from behind a guard", "var holder = new Holder { Own = new Cell { Value = 1 } }; return holder.Own.KeptGuarded(holder) * 1000 + holder.Own.Value;"),
            ("an index that steps", "var cells = new[] { new Cell { Value = 1 } }; cells[0].Along(cells); return cells[0].Value;"),
            ("an index that steps, whole", "var cells = new[] { new Cell { Value = 1 } }; cells[0].WholeAlong(cells); return cells[0].Value;"),
            ("a lambda that runs after", "Holder.At = new Cell { Value = 1 }; Holder.At.Later(); var kept = Holder.At; Holder.Then!(); return kept.Value * 1000 + Holder.At.Value;"));

    private const string ByItsOwnName = """
        using System;
        using System.Collections.Generic;
        public struct Cell
        {
            public static Cell Zero;
            public int Value;
            public void Bare() { Value++; Zero.Value += 10; Value++; }
            public void BareWhole() { Value++; Zero = new Cell { Value = 50 }; Value++; }
            public void BareParted() { Value++; int rest; (Zero, rest) = (new Cell { Value = 50 }, 1); Value += rest; }
            public void BareStep() { Value++; int rest; (Zero.Value, rest) = (Zero.Value + 10, 1); Value += rest; }
            public int BareKept() { Value++; var kept = Zero; Value += 5; return kept.Value; }
            public Cell BareReturned() { Value++; return Zero; }
            public readonly int Outer() { Bump(); return Value; }
            public readonly void Bump() { Zero.Value += 10; }
            public int Mixed() { Bump(); Value++; return Value; }
            public void Local() { Value++; void Add() { Zero.Value += 10; } Add(); Value++; }
            public void Handed() { Value++; void Add() { Zero.Value += 10; } Holder.Then = Add; Value++; }
            public void LocalByAnother() { Value++; void Add() { Zero.Value += 10; } void Run() { Add(); } Run(); Value++; }
            public void LocalByItself() { Value++; void Add(int n) { Zero.Value += 10; if (n > 0) Add(n - 1); } Add(1); Value++; }
            public void LocalNamesake(List<int> all) { Value++; void Add() { Zero.Value += 10; } all.Add(1); if (nameof(Add) == "Add") Add(); Value++; }
            public void LocalGeneric() { Value++; void Add<T>(T n) { Zero.Value += 10; } Add(1); Add<string>("a"); Value++; }
            public void HandedGeneric() { Value++; void Add<T>() { Zero.Value += 10; } Holder.Then = Add<int>; Value++; }
            public void HandedByALambda() { Value++; void Add() { Zero.Value += 10; } Holder.Then = () => Add(); Value++; }
            public void HandedGenericByALambda() { Value++; void Add<T>(T n) { Zero.Value += 10; } Holder.Then = () => Add(1); Value++; }
            public void HandedByAnother() { Value++; void Add() { Zero.Value += 10; } void Run() { Add(); } Holder.Then = Run; Value++; }
            public void LocalByAnIterator() { Value++; void Add() { Zero.Value += 10; } IEnumerable<int> Run() { Add(); yield return 1; } foreach (var one in Run()) Value += one; }
            public void ByRef() { Value++; Add(ref Holder.Both.Left.Value); Value++; }
            public int KeptInside(Holder holder) { Value++; var kept = holder.Two.Left = new Cell { Value = 50 }; Value++; return kept.Value; }
            public Cell AnsweredInside(Holder holder) => holder.Two.Left = new Cell { Value = 50 };
            public int KeptAlong(Pair[] all) { var at = 0; Value++; var kept = all[at++].Left = new Cell { Value = 50 }; Value++; return kept.Value * 10 + at; }
            public void ByRefWhole() { Value++; Give(ref Holder.Both.Left); Value++; }
            private static void Add(ref int value) { value += 10; }
            private static void Give(ref Cell cell) { cell = new Cell { Value = 50 }; }
            public int Text { get => Value; set { Value = value; Zero.Value += 100; Value++; } }
            public int this[int by] { get { Zero.Value += by; return Value; } }
            public void LastParted(Cell[] cells) { Value++; int rest; (cells[^1], rest) = (new Cell { Value = 50 }, 1); Value += rest; }
            public void Sorted(Cell[] cells) { Value++; (cells[0], cells[1]) = (cells[1], cells[0]); Value++; }
            public void Chosen(bool own) { Value++; var kept = own ? Zero : new Cell { Value = 9 }; Value++; Zero.Value += kept.Value; }
            public string Written() { Value++; var text = $"{Zero.Value}"; Zero.Value += 10; return text + Value; }
            public void Coalesced(Holder holder) { Value++; holder.Own.Tags ??= new List<int>(); holder.Own.Value += 10; Value++; }
            public List<int>? Tags;
            public void Tagged(Holder holder) { Tags = new List<int> { 1 }; holder.Own.Tags!.Add(2); Tags.Add(3); }
        }
        public struct Slot<T>
        {
            public static Slot<T> At;
            public T Value;
            public int Count;
            public void Up(T next) { Count++; At.Value = next; At.Count += 10; Count++; }
            public void Of() { Count++; Slots.Ints.Count += 10; Count++; }
            public void ByRef() { Count++; Bump(ref Slots.Ints.Count); Count++; }
            private static void Bump(ref int count) { count += 10; }
        }
        public static class Slots { public static Slot<int> Ints; }
        public struct Pair { public Cell Left; public Cell Right; }
        public class Holder { public static Pair Both; public static Action? Then; public Cell Own; public Pair Two; }
        public static class Reads
        {
            public static int Outer(in Cell cell) => cell.Outer() * 1000 + Cell.Zero.Value;
        }
        public struct Coin
        {
            public static Coin Last;
            public int Value;
            public static Coin operator +(Coin one, int by) => new Coin { Value = one.Value + by };
            public static Coin operator ++(Coin one) => new Coin { Value = one.Value + 1 };
            public int Plus() { Value++; var kept = Last += 10; Value++; return kept.Value; }
            public int Before() { Value++; var kept = ++Last; Value++; return kept.Value; }
            public int After() { Value++; var kept = Last++; Value++; return kept.Value; }
            public void FromTheEnd(Coin[] coins) { Value++; coins[^1] += 10; Value++; }
        }
        """;
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AStructsMethod_AndAStaticOfItsOwn_AreOneValue(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(ByItsOwnName, typeAnnotations,
            ("a static named bare", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.Bare(); return Cell.Zero.Value;"),
            ("a static named bare, which another name keeps", "Cell.Zero = new Cell { Value = 1 }; var own = Cell.Zero; Cell.Zero.Bare(); return own.Value * 1000 + Cell.Zero.Value;"),
            ("a whole value given to it", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.BareWhole(); return Cell.Zero.Value;"),
            ("a whole value of a deconstruction", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.BareParted(); return Cell.Zero.Value;"),
            ("a part of a deconstruction", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.BareStep(); return Cell.Zero.Value;"),
            ("what is kept by it", "Cell.Zero = new Cell { Value = 1 }; return Cell.Zero.BareKept() * 1000 + Cell.Zero.Value;"),
            ("what is answered by it", "Cell.Zero = new Cell { Value = 1 }; var r = Cell.Zero.BareReturned(); r.Value += 5; Cell.Zero.Value += 7; return r.Value * 1000 + Cell.Zero.Value;"),
            ("a readonly member that calls one", "Cell.Zero = new Cell { Value = 1 }; var own = Cell.Zero; return Cell.Zero.Outer() * 1000 + own.Value * 100 + Cell.Zero.Value;"),
            ("a readonly member that calls one, of another value", "Cell.Zero = new Cell { Value = 1 }; var own = Cell.Zero; return own.Outer() * 1000 + own.Value * 100 + Cell.Zero.Value;"),
            ("a member that calls a readonly one", "Cell.Zero = new Cell { Value = 1 }; var own = Cell.Zero; return Cell.Zero.Mixed() * 1000 + own.Value * 100 + Cell.Zero.Value;"),
            ("a local function", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.Local(); return Cell.Zero.Value;"),
            ("a local function handed on", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.Handed(); var kept = Cell.Zero; Holder.Then!(); return kept.Value * 100 + Cell.Zero.Value;"),
            ("a member handed by reference, of a value a value holds", "Holder.Both = new Pair { Left = new Cell { Value = 1 } }; Holder.Both.Left.ByRef(); return Holder.Both.Left.Value;"),
            ("a value a value holds, handed by reference", "Holder.Both = new Pair { Left = new Cell { Value = 1 } }; Holder.Both.Left.ByRefWhole(); return Holder.Both.Left.Value;"),
            ("a static of a generic type", "Slot<int>.At = new Slot<int> { Count = 1 }; Slot<int>.At.Up(7); return Slot<int>.At.Count * 10 + Slot<int>.At.Value;"),
            ("a static of a generic type, closed", "Slots.Ints = new Slot<int> { Count = 1 }; Slots.Ints.Of(); return Slots.Ints.Count;"),
            ("a static of a generic type, handed by reference", "Slots.Ints = new Slot<int> { Count = 1 }; Slots.Ints.ByRef(); return Slots.Ints.Count;"),
            ("a setter", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.Text = 5; return Cell.Zero.Value;"),
            ("a setter, and another name", "Cell.Zero = new Cell { Value = 1 }; var own = Cell.Zero; Cell.Zero.Text = 5; return own.Value * 1000 + Cell.Zero.Value;"),
            ("an indexer", "Cell.Zero = new Cell { Value = 1 }; var own = Cell.Zero; var n = Cell.Zero[5]; return n * 10000 + own.Value * 1000 + Cell.Zero.Value;"),
            ("a last element of a deconstruction", "var cells = new[] { new Cell(), new Cell { Value = 1 } }; cells[1].LastParted(cells); return cells[1].Value;"),
            ("two elements swapped", "var cells = new[] { new Cell { Value = 1 }, new Cell { Value = 20 } }; cells[1].Sorted(cells); return cells[0].Value * 1000 + cells[1].Value;"),
            ("what a choice keeps", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.Chosen(true); return Cell.Zero.Value;"),
            ("a text of it", "Cell.Zero = new Cell { Value = 1 }; return Cell.Zero.Written();"),
            ("a member given where it is null", "var h = new Holder { Own = new Cell { Value = 1 } }; h.Own.Coalesced(h); return h.Own.Value * 10 + h.Own.Tags!.Count;"),
            ("a list it holds", "var h = new Holder(); h.Own.Tagged(h); return h.Own.Tags!.Count;"),
            ("a readonly member through an in parameter", "Cell.Zero = new Cell { Value = 1 }; var own = Cell.Zero; var n = Reads.Outer(in Cell.Zero); return $\"{own.Value} {Cell.Zero.Value}\";"),
            ("a local function another calls", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.LocalByAnother(); return Cell.Zero.Value;"),
            ("a local function that calls itself", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.LocalByItself(); return Cell.Zero.Value;"),
            ("a local function, and a list's method of its name", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.LocalNamesake(new List<int>()); return Cell.Zero.Value;"),
            ("a generic local function", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.LocalGeneric(); return Cell.Zero.Value;"),
            ("a generic local function handed on", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.HandedGeneric(); var kept = Cell.Zero; Holder.Then!(); return kept.Value * 100 + Cell.Zero.Value;"),
            ("a generic local function a lambda calls later", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.HandedGenericByALambda(); var kept = Cell.Zero; Holder.Then!(); return kept.Value * 100 + Cell.Zero.Value;"),
            ("a whole value given to a value's member and kept", "var holder = new Holder { Two = new Pair { Left = new Cell { Value = 1 } } }; var other = holder.Two; var own = new Cell { Value = 7 }; var kept = own.KeptInside(holder); return $\"{other.Left.Value} {holder.Two.Left.Value} {own.Value} {kept}\";"),
            ("a whole value given to a value's member and kept, by the one it is", "var holder = new Holder { Two = new Pair { Left = new Cell { Value = 1 } } }; var other = holder.Two; var kept = holder.Two.Left.KeptInside(holder); return $\"{other.Left.Value} {holder.Two.Left.Value} {kept}\";"),
            ("a whole value given to a value's member and answered", "var holder = new Holder { Two = new Pair { Left = new Cell { Value = 1 } } }; var other = holder.Two; var own = new Cell { Value = 7 }; var answered = own.AnsweredInside(holder); return $\"{other.Left.Value} {holder.Two.Left.Value} {answered.Value}\";"),
            ("a whole value given to an element's member and kept, by a step", "var all = new[] { new Pair { Left = new Cell { Value = 1 } } }; var other = all[0]; var own = new Cell { Value = 7 }; var kept = own.KeptAlong(all); return $\"{other.Left.Value} {all[0].Left.Value} {own.Value} {kept}\";"),
            ("a local function a lambda calls later", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.HandedByALambda(); var kept = Cell.Zero; Holder.Then!(); return kept.Value * 100 + Cell.Zero.Value;"),
            ("a local function another, handed on, calls", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.HandedByAnother(); var kept = Cell.Zero; Holder.Then!(); return kept.Value * 100 + Cell.Zero.Value;"),
            ("a local function an iterator calls", "Cell.Zero = new Cell { Value = 1 }; Cell.Zero.LocalByAnIterator(); return Cell.Zero.Value;"),
            ("what its own operator answers", "Coin.Last = new Coin { Value = 1 }; var kept = Coin.Last.Plus(); return kept + \" \" + Coin.Last.Value;"),
            ("what its own step in front answers", "Coin.Last = new Coin { Value = 1 }; var kept = Coin.Last.Before(); return kept + \" \" + Coin.Last.Value;"),
            ("what its own step after answers", "Coin.Last = new Coin { Value = 1 }; var kept = Coin.Last.After(); return kept + \" \" + Coin.Last.Value;"),
            ("its own operator over an element from the end", "var coins = new[] { new Coin(), new Coin { Value = 1 } }; coins[1].FromTheEnd(coins); return coins[1].Value;"));

    private const string WhatLeaves = """
        using System;
        using System.Collections.Generic;

        public class Told { public double Value; public Told(double value) { Value = value; } }
        public class Holds { public Deg At; public Holds(Deg at) { At = at; } }
        public struct Deg
        {
            public static Deg Last;
            public double Value;
            public static implicit operator double(Deg one) => one.Value;
            public static implicit operator string(Deg one) => "d" + one.Value;
            public static implicit operator bool(Deg one) => one.Value > 5;
            public static explicit operator Told(Deg one) => new Told(one.Value);
            public static explicit operator Holds(Deg one) => new Holds(one);
            public static Deg operator ++(Deg one) => new Deg { Value = one.Value + 1 };
            public double Save(Deg next) { return Last = next; }
            public double Half(Deg next) => (Last = next) / 2.0;
            public string Text(Deg next) { string text = Last = next; return text; }
            public string Written(Deg next) => $"{(double)(Last = next)} {(string)(Last = next)}";
            public Told Made(Deg next) => (Told)(Last = next);
            public double Handed(Deg next) => Math.Max(Last = next, 3.0);
            public void Added(List<double> all, Deg next) => all.Add(Last = next);
            public double Local(Deg next) { double Run() => Last = next; return Run(); }
            public int Asked(Deg next) { if (Last = next) return 1; return !(Last = next) ? 2 : 3; }
            public double Stepped() { double kept = ++Last; Value += 10; return kept; }
            public double Whole(Deg next) { double kept = this = next; Value += 10; return kept; }
            public double Held(Deg next) { var kept = (Holds)(Last = next); Value += 10; return kept.At.Value; }
        }
        public struct Cell
        {
            public int Value;
            public int ByCall(Cell next) { Holder.At = next; var kept = Holder.Current(); Value++; return kept.Value; }
            public int ByProperty(Cell next) { Holder.At = next; var kept = Holder.Now; Value++; return kept.Value; }
            public int ByAnObject(Holder holder, Cell next) { holder.Own = next; var kept = holder.Mine(); Value++; return kept.Value; }
            public int ByAnElement(Cell[] cells, Cell next) { cells[0] = next; var kept = Holder.First(cells); Value++; return kept.Value; }
            public int Saved(Cell next) { Holder.At = next; Holder.Save(); Value++; return Holder.Kept.Value; }
            public int Listed(Cell next) { Holder.At = next; Holder.Log(); Value++; return Holder.All[0].Value; }
            public int OfOneMember() { Holder.At.Value = 50; Holder.Save(); Value++; return Holder.Kept.Value; }
            public int ByALambda(Cell next) { Holder.At = next; Func<Cell> read = () => Holder.At; var kept = read(); Value++; return kept.Value; }
        }
        public class Holder
        {
            public static Cell At; public static Cell Kept; public static List<Cell> All = new(); public Cell Own;
            public static Cell Current() => At;
            public static Cell Now => At;
            public static Cell First(Cell[] cells) => cells[0];
            public static void Save() { Kept = At; }
            public static void Log() { All.Clear(); All.Add(At); }
            public Cell Mine() => Own;
        }
        """;
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatAStructsMethodWroteByName_LeavesItAsAValue(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(WhatLeaves, typeAnnotations,
            ("returned through its own conversion", "var d = new Deg { Value = 3 }; return d.Save(new Deg { Value = 8 }) + Deg.Last.Value;"),
            ("returned through its own conversion, by the one it is", "Deg.Last = new Deg { Value = 3 }; return Deg.Last.Save(new Deg { Value = 8 }) + Deg.Last.Value;"),
            ("added up through its own conversion", "var d = new Deg { Value = 3 }; return d.Half(new Deg { Value = 8 }) + Deg.Last.Value;"),
            ("a text of it", "var d = new Deg { Value = 3 }; return d.Text(new Deg { Value = 8 }) + Deg.Last.Value;"),
            ("a text it is written into", "var d = new Deg { Value = 3 }; return d.Written(new Deg { Value = 8 }) + Deg.Last.Value;"),
            ("an object its own conversion makes", "var d = new Deg { Value = 3 }; return d.Made(new Deg { Value = 8 }).Value + Deg.Last.Value;"),
            ("handed on through its own conversion", "var d = new Deg { Value = 3 }; return d.Handed(new Deg { Value = 8 }) + Deg.Last.Value;"),
            ("added to a list through its own conversion", "var d = new Deg { Value = 3 }; var all = new List<double>(); d.Added(all, new Deg { Value = 8 }); return all[0] + Deg.Last.Value;"),
            ("answered by a local function", "var d = new Deg { Value = 3 }; return d.Local(new Deg { Value = 8 }) + Deg.Last.Value;"),
            ("asked as a condition", "var d = new Deg { Value = 3 }; return d.Asked(new Deg { Value = 8 }) * 10 + d.Asked(new Deg { Value = 2 });"),
            ("a step in front, through its own conversion", "Deg.Last = new Deg { Value = 3 }; return Deg.Last.Stepped() * 100 + Deg.Last.Value;"),
            ("the whole of it, through its own conversion", "var d = new Deg { Value = 3 }; return d.Whole(new Deg { Value = 8 }) * 100 + d.Value;"),
            ("kept by an object its own conversion makes", "Deg.Last = new Deg { Value = 3 }; return Deg.Last.Held(new Deg { Value = 8 }) * 100 + Deg.Last.Value;"),
            ("answered by a method outside it", "Holder.At = new Cell { Value = 1 }; var kept = Holder.At.ByCall(new Cell { Value = 50 }); return kept * 100 + Holder.At.Value;"),
            ("answered by a getter outside it", "Holder.At = new Cell { Value = 1 }; var kept = Holder.At.ByProperty(new Cell { Value = 50 }); return kept * 100 + Holder.At.Value;"),
            ("answered by the object that holds it", "var h = new Holder(); var kept = h.Own.ByAnObject(h, new Cell { Value = 50 }); return kept * 100 + h.Own.Value;"),
            ("answered by a method over the array that holds it", "var cells = new[] { new Cell { Value = 1 } }; var kept = cells[0].ByAnElement(cells, new Cell { Value = 50 }); return kept * 100 + cells[0].Value;"),
            ("stored by a method outside it", "Holder.At = new Cell { Value = 1 }; var kept = Holder.At.Saved(new Cell { Value = 50 }); return kept * 100 + Holder.At.Value;"),
            ("listed by a method outside it", "Holder.At = new Cell { Value = 1 }; var kept = Holder.At.Listed(new Cell { Value = 50 }); return kept * 100 + Holder.At.Value;"),
            ("stored once one member was written", "Holder.At = new Cell { Value = 1 }; var kept = Holder.At.OfOneMember(); return kept * 100 + Holder.At.Value;"),
            ("answered by a lambda of its own", "Holder.At = new Cell { Value = 1 }; var kept = Holder.At.ByALambda(new Cell { Value = 50 }); return kept * 100 + Holder.At.Value;"));

    private const string WritesThis = """
        public struct Mark
        {
            public int X;
            public static Mark operator <<(Mark a, int n) => new() { X = a.X * n };
            public static Mark operator +(Mark a, int n) => new() { X = a.X + n };
            public static Mark operator ++(Mark a) => new() { X = a.X + 1 };
            public void Turn() { this <<= 5; this += 2; }
            public void Step() { ++this; this++; }
            public int Answered() => (this += 3).X * 10 + X;
            public void Reset() { this = new Mark { X = 7 }; }
            public void Swap(ref Mark other) { var kept = this; this = other; other = kept; }
        }
        """;

    /// <summary>A struct's method that writes its <c>this</c> by an operator, or steps it, writes the value it is called on
    /// and no other name of it (#2917).</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnOperatorThatWritesThis_WritesTheValueItIsCalledOn(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(WritesThis, typeAnnotations,
            ("compound assignments", "var m = new Mark { X = 1 }; var kept = m; m.Turn(); return m.X * 10 + kept.X;"),
            ("steps, in front and behind", "var m = new Mark { X = 1 }; var kept = m; m.Step(); return m.X * 10 + kept.X;"),
            ("what a compound assignment answers", "var m = new Mark { X = 1 }; return m.Answered();"),
            ("an assignment, and a swap", "var m = new Mark { X = 1 }; var kept = m; m.Reset(); var other = new Mark { X = 2 }; m.Swap(ref other); return m.X * 100 + other.X * 10 + kept.X;"));

    private const string CalledForTheApp = """
        public interface IMover { int Move(int by); }
        public struct Dot : IMover
        {
            public int X, Y;
            public int Move(int by) => X += by;
            public int Next => ++X;
        }
        public class Board { public Dot At; }
        public class Cell(Board board) { public void Deconstruct(out int a, out int b) { board.At.Y = 7; a = 5; b = 6; } }
        public static class Asks { public static int Moves<M>(M t) where M : struct, IMover { t.Move(4); return t.Move(1); } }
        """;

    /// <summary>What C# calls on the app's behalf writes the value it is called on, and what it is written into next is the
    /// value it left (#2982).</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACallCSharpMakesForTheApp_WritesNoOtherNameOfTheValue(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(CalledForTheApp, typeAnnotations,
            ("through a type parameter", "var d = new Dot { X = 1 }; var moved = Asks.Moves(d); return moved * 10 + d.X;"),
            ("a getter a pattern asks", "var d = new Dot { X = 1 }; var e = d; var found = d is { Next: 2 }; return $\"{found} {d.X} {e.X}\";"),
            ("a Deconstruct that replaces the value its target is in", "var board = new Board(); var kept = board.At; int z; (board.At.X, z) = new Cell(board); return board.At.X * 100 + board.At.Y * 10 + kept.X + kept.Y + z;"));
}
