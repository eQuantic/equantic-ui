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
}
