using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// An array of more than one dimension, <c>T[,]</c> and up, on .NET and in the module eqc writes for it (#2651).
/// The form with sizes was built from the first of them alone, so the first write to it threw; the form with
/// values was an array of arrays, whose <c>Length</c> is its rows' and whose <c>foreach</c> hands a row; and a
/// member or a parameter of the type wrote <c>int[,]</c> into the TypeScript, which does not parse.
/// <para>
/// Each case runs with the module's TypeScript annotations and without them, since the last of those was seen
/// only with them.
/// </para>
/// </summary>
public class RectangularArrayConformanceTests
{
    private const string Types = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;

        public struct Dot { public int X; public Dot(int x) { X = x; } public void Move(int by) { X += by; } }
        public struct Line { public Dot From; public Dot To; }
        public enum Hue { Red, Blue }
        [Flags] public enum Side { None = 0, Left = 1, Right = 2 }
        public record Cell(int Row, int Column);
        public record Sheet(string Name, int[,] Cells);

        public class Board
        {
            private static readonly int[,] Start = { { 1, 2, 3 }, { 4, 5, 6 } };
            public int[,] Cells { get; } = { { 7, 8 }, { 9, 10 } };
            public int[,]? Late;
            public int Asked;
            public static int Of(int row, int column) => Start[row, column];
            public int[,] Get() { Asked++; return Cells; }
            public int this[int row, int column] { get => Cells[row, column]; set => Cells[row, column] = value; }
        }

        public class Pen
        {
            public int Row;
            public int[,] Cells = new int[3, 1];
            public void Fill(out int value) => value = 5;
            public void Add(ref int value) => value += 5;
            public void AddOf(int by, ref int value) => value += by;
            public void Two(out int first, ref int second) { first = 1; second += 2; }
            public void Step(ref int value) { Row++; Cells = new int[3, 1]; value += 5; }
            public string Stepped() { var held = Cells; Step(ref Cells[Row + 1, 0]); return held[1, 0] + "|" + Cells[2, 0] + "|" + Row; }
        }

        public static class Take
        {
            public static int Sum(int[,] grid) { var sum = 0; foreach (var value in grid) sum += value; return sum; }
            public static void Set(int[,] grid) => grid[1, 1] = 9;
            public static void Twice(ref int value) => value *= 2;
            public static void Fill(out int value) => value = 9;
            public static bool Try(out string value) { value = "x"; return true; }
            public static void Swap(ref int a, ref int b) => (a, b) = (b, a);
            public static int Rows(Func<int[,], int> of, int[,] grid) => of(grid);
            public static T[,] Turned<T>(T[,] grid)
            {
                var turned = new T[grid.GetLength(1), grid.GetLength(0)];
                for (var i = 0; i < grid.GetLength(0); i++)
                    for (var j = 0; j < grid.GetLength(1); j++)
                        turned[j, i] = grid[i, j];
                return turned;
            }
        }
        """;

    /// <summary>What <c>new T[a, b]</c> holds: every element its type's default, and each one its own.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void ASizedOne_HoldsEveryElementAtItsDefault(bool annotate) => Same(annotate,
        ("int", "return (new int[2, 3])[1, 2];"),
        ("written, then read", "var g = new int[2, 3]; g[1, 2] = 5; return g[1, 2] + \"|\" + g[0, 2];"),
        ("bool", "var g = new bool[2, 2]; g[1, 0] = true; return g[1, 0] && !g[1, 1];"),
        ("char", "var g = new char[1, 2]; g[0, 1] = 'a'; g[0, 1]++; return g[0, 1].ToString() + (int)g[0, 0];"),
        ("long", "return (new long[1, 2])[0, 1] + 1L;"),
        ("decimal", "var g = new decimal[1, 2]; g[0, 1] += 1.5m; return g[0, 1];"),
        ("string", "return (new string[2, 2])[0, 0] == null;"),
        ("nullable", "var g = new int?[1, 2]; g[0, 1] ??= 4; return g[0, 0] == null && g[0, 1] == 4;"),
        ("enum", "var g = new Hue[1, 2]; g[0, 1] = Hue.Blue; return g[0, 0] + \"|\" + g[0, 1];"),
        ("flags", "var g = new Side[1, 2]; g[0, 1] |= Side.Left | Side.Right; return (int)g[0, 1] + (int)g[0, 0];"),
        ("DateTime", "return (new DateTime[1, 2])[0, 1] == default;"),
        ("record", "var g = new Cell[1, 2]; g[0, 1] = new Cell(1, 2); return g[0, 0] is null ? g[0, 1].Column : 0;"),
        ("tuple", "var g = new (int Row, string Name)[1, 2]; g[0, 1].Row = 4; g[0, 1].Name = \"n\"; return g[0, 1].Row + g[0, 1].Name + g[0, 0].Row;"),
        ("array", "var g = new int[1, 2][]; g[0, 1] = new[] { 4, 5 }; g[0, 1][1]++; return g[0, 1][1] + (g[0, 0] == null ? 10 : 0);"),
        ("rectangular array", "var g = new int[1, 2][,]; g[0, 1] = new int[2, 2]; g[0, 1][1, 1] = 5; return g[0, 1][1, 1];"),
        ("delegate", "var g = new Func<int, int>[1, 2]; g[0, 1] = x => x + 1; return g[0, 1](4);"),
        ("a type parameter's", "var t = Take.Turned(new int[2, 3]); return t[2, 1];"),
        ("rank 3", "var g = new int[2, 2, 2]; g[1, 1, 1] = 3; return g[1, 1, 1] + g[1, 1, 0];"),
        ("rank 4", "var g = new int[2, 2, 2, 2]; g[1, 0, 1, 0] = 7; var s = \"\"; foreach (var v in g) s += v; return s;"),
        ("sizes in the order written", "var n = 1; var g = new int[n++, n++, n++]; return g.GetLength(0) + \"\" + g.GetLength(1) + g.GetLength(2) + n;"),
        ("long sizes", "long n = 2; return new int[n, n + 1].Length;"),
        ("no rows", "var g = new int[0, 3]; return g.Length + \"|\" + g.GetLength(1);"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AStructsElement_IsItsOwnValue(bool annotate) => Same(annotate,
        ("a member written", "var g = new Dot[2, 2]; g[0, 0].X = 4; return g[0, 0].X + \"|\" + g[0, 1].X;"),
        ("a member stepped", "var g = new Dot[2, 2]; var kept = g[0, 0]; g[0, 0].X += 4; g[0, 0].X++; return g[0, 0].X + \"|\" + kept.X;"),
        ("a member written behind a guard", "Dot[,]? g = new Dot[2, 2]; var d = g[1, 1]; g?[1, 1].X = 4; g?[1, 1].X += 1; return d.X + \"|\" + g![1, 1].X;"),
        ("a member behind a guard, by an index that runs code", "Dot[,]? g = new Dot[2, 2]; var n = 0; g?[n++, 0].X = 4; return n + \"|\" + g![0, 0].X + \"|\" + g[1, 0].X;"),
        ("a member of a member", "var g = new Line[1, 2]; g[0, 1].To.X = 4; return g[0, 1].To.X + \"|\" + g[0, 0].To.X;"),
        ("a method that writes", "var g = new Dot[2, 2]; g[1, 0].Move(3); return g[1, 0].X + \"|\" + g[0, 1].X;"),
        ("copied out", "var g = new Dot[2, 2]; var d = g[1, 0]; d.X = 8; return g[1, 0].X + \"|\" + d.X;"),
        ("copied in", "var g = new Dot[2, 2]; var d = new Dot(3); g[1, 0] = d; d.X = 8; return g[1, 0].X + \"|\" + d.X;"),
        ("members deconstructed into", "var g = new Dot[1, 2]; (g[0, 0].X, g[0, 1].X) = (4, 5); return g[0, 0].X + \"|\" + g[0, 1].X;"),
        ("through a generic method", "var t = Take.Turned(new Dot[1, 2]); t[0, 0].X = 3; return t[0, 0].X + \"|\" + t[1, 0].X;"),
        ("cleared", "var g = new Dot[1, 2]; g[0, 0].X = 3; Array.Clear(g); g[0, 1].X = 2; return g[0, 0].X + \"|\" + g[0, 1].X;"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void OneWrittenWithItsValues_HoldsThemInTheirPlaces(bool annotate) => Same(annotate,
        ("typed", "var g = new int[,] { { 1, 2, 3 }, { 4, 5, 6 } }; return g[1, 2] + \"|\" + g.Length;"),
        ("sized too", "var g = new int[2, 2] { { 1, 2 }, { 3, 4 } }; return g[1, 0];"),
        ("bare", "int[,] g = { { 1, 2 }, { 3, 4 } }; return g[1, 0];"),
        ("implicitly typed", "var g = new[,] { { 1, 2 }, { 3, 4 } }; return g[0, 1];"),
        ("rank 3", "var g = new[,,] { { { 1, 2, 3 }, { 4, 5, 6 } } }; return g.GetLength(0) + \"\" + g.GetLength(1) + g.GetLength(2) + g[0, 1, 0];"),
        ("enums", "var g = new[,] { { Hue.Red, Hue.Blue } }; return g[0, 1];"),
        ("empty rows", "var g = new int[,] { { }, { } }; return g.GetLength(0) + \"|\" + g.GetLength(1) + \"|\" + g.Length;"),
        ("empty", "int[,] g = { }; return g.GetLength(0) + \"|\" + g.GetLength(1);"),
        ("no row, sized", "var g = new int[0, 3] { }; return g.GetLength(0) + \"|\" + g.GetLength(1) + \"|\" + g.GetUpperBound(1) + \"|\" + g.Length;"),
        ("no row of rank 3, sized", "var g = new int[0, 3, 2] { }; return g.GetLength(0) + \"|\" + g.GetLength(1) + \"|\" + g.GetLength(2);"),
        ("empty rows of rank 3, sized", "const int Deep = 3; var g = new int[2, 0, Deep] { { }, { } }; return g.GetLength(0) + \"|\" + g.GetLength(1) + \"|\" + g.GetLength(2);"),
        ("sized by a char", "var g = new int['\\u0001', 2] { { 4, 5 } }; return g.GetLength(0) + \"|\" + g[0, 1];"),
        ("rows of arrays", "var g = new int[2][,]; g[1] = new[,] { { 4, 5 } }; return g[1][0, 1] + (g[0] == null ? 10 : 0);"),
        ("a static field", "return Board.Of(1, 2) + Board.Of(0, 0);"),
        ("a property", "var b = new Board(); b.Cells[1, 1]++; return b.Cells[1, 1];"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AnElement_IsReadAndWrittenAsAnyPlace(bool annotate) => Same(annotate,
        ("compound", "var g = new[,] { { 1, 2 }, { 3, 4 } }; g[1, 0] += 7; g[0, 1]++; return g[1, 0] + \"|\" + g[0, 1];"),
        ("the value of an assignment", "var g = new int[1, 2]; var x = g[0, 1] = 4; return x + (g[0, 0] = 5);"),
        ("the value of a step", "var g = new int[1, 2]; return g[0, 1]++ + \"|\" + ++g[0, 1] + \"|\" + g[0, 1]--;"),
        ("a byte wraps", "var g = new byte[1, 2]; g[0, 1] = 250; g[0, 1] += 10; g[0, 0]--; return g[0, 1] + \"|\" + g[0, 0];"),
        ("a checked step", "var g = new[,] { { int.MaxValue } }; try { checked { g[0, 0]++; } return \"\"; } catch (OverflowException) { return \"o\" + g[0, 0]; }"),
        ("??=", "var g = new string?[1, 2]; g[0, 1] ??= \"x\"; return g[0, 1];"),
        ("swapped", "var g = new[,] { { 1, 2 } }; (g[0, 0], g[0, 1]) = (g[0, 1], g[0, 0]); return g[0, 0] + \"|\" + g[0, 1];"),
        ("deconstructed into", "var g = new int[1, 2]; (g[0, 0], g[0, 1]) = Two(); return g[0, 0] + g[0, 1]; static (int, int) Two() => (4, 5);"),
        ("indexes evaluated once", "var n = 0; int Next() => n++; var g = new[,] { { 1, 2, 3 }, { 4, 5, 6 } }; g[Next(), Next()] += 10; return g[0, 1] + \"|\" + n;"),
        ("the receiver evaluated once", "var b = new Board(); b.Get()[0, 0] += 1; b.Get()[0, 1]++; return b.Asked + \"|\" + b.Cells[0, 0];"),
        ("a long index", "var g = new[,] { { 1, 2 } }; long at = 1; return g[0, at];"),
        ("a char index", "var g = new int[1, 100]; g[0, 'a'] = 3; return g[0, 97];"),
        ("parenthesized", "var g = new[,] { { 1, 2 } }; (g)[0, 1] = 3; (g[0, 1])++; return (g[0, 1]);"),
        ("behind an indexer", "var b = new Board(); b[0, 1] = 30; b[0, 1] += 2; return b[0, 1] + b.Cells[0, 1];"),
        ("null-conditional read", "var b = new Board(); var none = b.Late?[0, 0] ?? 100; b.Late = new int[1, 1]; return none + (b.Late?[0, 0] ?? 7);"),
        ("null-conditional write", "var b = new Board(); b.Late?[0, 0] = 4; b.Late = new int[1, 1]; b.Late?[0, 0] = 4; return b.Late[0, 0];"),
        ("null-conditional compound", "int[,]? g = null; var n = 0; g?[n++, 0] += 4; g = new int[2, 1]; g?[n++, 0] += 4; g?[n++, 0] += int.MaxValue; g?[1, 0] += 1; return n + \"|\" + g[0, 0] + \"|\" + g[1, 0];"),
        ("null-conditional compound of each kind", "string?[,]? s = new string?[1, 1]; s?[0, 0] += \"a\"; decimal[,]? m = new decimal[1, 1]; m?[0, 0] += 1.5m; float[,]? f = new float[1, 1]; f?[0, 0] += 0.1f; bool[,]? b = new bool[1, 1]; b?[0, 0] |= true; byte[,]? y = { { 250 } }; y?[0, 0] += 10; return s![0, 0] + \"|\" + m![0, 0] + \"|\" + f![0, 0] + \"|\" + b![0, 0] + \"|\" + y![0, 0];"),
        ("null-conditional compound of an entry", "Dictionary<string, int>? d = null; var n = 0; int Next() => ++n; d?[\"a\"] += Next(); d = new() { [\"a\"] = 1 }; d?[\"a\"] += Next(); return n + \"|\" + d[\"a\"];"),
        ("spread", "var g = new[,] { { 3, 1 }, { 2, 4 } }; List<int> l = [0, .. g]; return l.Count + \"|\" + l[4];"),
        ("in a list", "var l = new List<int[,]> { new int[1, 2], new[,] { { 5 } } }; return l[1][0, 0] + l[0].Length;"),
        ("in a dictionary", "var d = new Dictionary<string, int[,]>(); d[\"a\"] = new int[2, 2]; d[\"a\"][1, 1] = 6; return d[\"a\"][1, 1];"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AnElementHandedByReference_IsWrittenInItsPlace(bool annotate) => Same(annotate,
        ("ref", "var g = new[,] { { 1, 2 } }; Take.Twice(ref g[0, 1]); return g[0, 1];"),
        ("two refs", "var g = new[,] { { 1, 2 } }; Take.Swap(ref g[0, 0], ref g[0, 1]); return g[0, 0] + \"|\" + g[0, 1];"),
        ("out", "var g = new int[1, 2]; Take.Fill(out g[0, 1]); return g[0, 1];"),
        ("out of a call whose answer is used", "var g = new string[1, 2]; return Take.Try(out g[0, 1]) ? g[0, 1] : \"\";"),
        ("TryParse", "var g = new int[1, 2]; var ok = int.TryParse(\"12\", out g[0, 1]); return ok + \"|\" + g[0, 1];"),
        ("a TryParse that misses", "var g = new[,] { { 1, 2 } }; var ok = int.TryParse(\"x\", out g[0, 1]); return ok + \"|\" + g[0, 1];"),
        ("TryGetValue", "var g = new int[1, 2]; var d = new Dictionary<string, int> { [\"a\"] = 5 }; d.TryGetValue(\"a\", out g[0, 1]); return g[0, 1];"),
        ("out of range", "var g = new int[1, 2]; try { Take.Twice(ref g[0, 2]); return \"\"; } catch (IndexOutOfRangeException e) { return e.Message; }"));

    /// <summary>The element is taken before the call, once what is written before it is taken: the variable the call is
    /// made on, an argument, another element. Its indexes may be sums and steps of what those do not read.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AnElementHandedAfterWhatOnlyReads_IsTakenInItsTurn(bool annotate) => Same(annotate,
        ("a sum", "var p = new Pen(); var g = new int[2, 2]; var i = 0; p.Fill(out g[i + 1, 0]); p.Add(ref g[i + 1, -i]); return g[1, 0];"),
        ("a length", "var p = new Pen(); var g = new int[2, 2]; var a = new int[2]; p.Add(ref g[a.Length - 1, 0]); return g[1, 0];"),
        ("the array's own lengths", "var p = new Pen(); var g = new int[2, 3]; p.Add(ref g[g.GetLength(0) - 1, g.GetUpperBound(1)]); return g[1, 2];"),
        ("a cast", "var p = new Pen(); var g = new int[2, 2]; var d = 1.5; p.Add(ref g[(int)d, 0]); return g[1, 0];"),
        ("an out that steps", "var p = new Pen(); var g = new int[2, 2]; var i = 0; p.Fill(out g[i++, 0]); return g[0, 0] * 10 + i;"),
        ("a ref that steps", "var p = new Pen(); var g = new int[2, 2]; var i = 1; p.Add(ref g[--i, 0]); return g[0, 0] * 10 + i;"),
        ("two that step", "var p = new Pen(); var g = new int[2, 2]; var i = 0; p.Two(out g[0, i++], ref g[0, i++]); return g[0, 0] * 100 + g[0, 1] * 10 + i;"),
        ("after an argument it does not step", "var p = new Pen(); var g = new int[2, 2]; var by = 3; var i = 1; p.AddOf(by, ref g[0, i--]); return g[0, 1] * 10 + i;"),
        ("after a variable the call declares", "var p = new Pen(); var g = new int[2, 2]; var i = 0; p.Two(out var first, ref g[0, i++]); return g[0, 0] * 100 + first * 10 + i;"),
        ("a call that moves what names it", "return new Pen().Stepped();"),
        ("after a value its index steps", "var i = 1; var g = new int[2, 2]; void Add(int by, ref int v) => v += by; Add(i, ref g[0, i--]); return g[0, 1] * 10 + i;"),
        ("after a call", "var i = 0; var g = new int[2, 2]; int Next() => i++; void Add(int by, ref int v) => v += by + 5; Add(Next(), ref g[0, i]); return g[0, 1];"),
        ("after a value its index's call steps", "var i = 1; var g = new int[2, 2]; int Next() => --i; void Add(int by, ref int v) => v += by; Add(i, ref g[0, Next()]); return g[0, 0];"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void TheWholeArray_CountsAndWalksEveryElement(bool annotate) => Same(annotate,
        ("Length", "return new int[2, 3].Length;"),
        ("Length as an Array's", "Array g = new int[2, 3]; return g.Length;"),
        ("Count", "ICollection g = new int[2, 3]; return g.Count;"),
        ("Rank", "return new int[2, 3, 4].Rank;"),
        ("the dimensions", "var g = new int[2, 3]; return g.GetLength(1) + \"|\" + g.GetLowerBound(1) + \"|\" + g.GetUpperBound(0) + \"|\" + g.GetUpperBound(1);"),
        ("null-conditional", "var b = new Board(); var none = (b.Late?.Length ?? 1) + \"|\" + (b.Late?.GetLength(0) ?? 2) + \"|\" + (b.Late?.Rank ?? 3); b.Late = new int[3, 4]; return none + \"|\" + b.Late?.Length + \"|\" + b.Late?.GetLength(0) + \"|\" + b.Late?.Rank;"),
        ("matched by its Length", "return new int[2, 3] is { Length: 6 };"),
        ("matched by its Rank", "return new int[2, 3] is { Rank: 2 };"),
        ("foreach", "var g = new[,] { { 1, 2, 3 }, { 4, 5, 6 } }; var s = \"\"; foreach (var v in g) s += v + \",\"; return s;"),
        ("foreach sees a write", "var g = new[,] { { 1, 2 }, { 3, 4 } }; var s = 0; foreach (var v in g) { g[1, 1] = 10; s += v; } return s;"),
        ("foreach of structs", "var g = new[,] { { new Dot(1), new Dot(2) } }; var s = 0; foreach (Dot d in g) s += d.X; return s;"),
        ("foreach through an interface", "IEnumerable g = new[,] { { 1, 2 }, { 3, 4 } }; var n = 0; foreach (var x in g) n++; return n;"),
        ("for over its lengths", "var g = new int[2, 3]; for (var i = 0; i < g.GetLength(0); i++) for (var j = 0; j < g.GetLength(1); j++) g[i, j] = i * j; return g[1, 2];"),
        ("LINQ", "var g = new[,] { { 3, 1 }, { 2, 4 } }; return string.Join(\",\", g.Cast<int>().Where(v => v > 1).OrderBy(v => v)) + g.Cast<int>().Sum() + g.Cast<int>().Any(v => v == 4);"),
        ("OfType", "var g = new object[,] { { 3, \"a\" }, { \"b\", 4 } }; return string.Join(\",\", g.OfType<string>());"),
        ("copied to an array", "var g = new[,] { { 3, 1 } }; var a = g.Cast<int>().ToArray(); a[0] = 9; return g[0, 0] + \"|\" + a.Length;"),
        ("cleared", "var g = new[,] { { 1, 2 }, { 3, 4 } }; Array.Clear(g); return g.Length + \"|\" + g[1, 1];"),
        ("cleared by a cast", "var g = new[,] { { 1, 2 }, { 3, 4 } }; Array a = g; Array.Clear((int[,])a); return g.Length + \"|\" + g[1, 1];"),
        ("ToString", "var g = new int[1, 1]; return g.ToString() + $\"{g}\";"));

    /// <summary>What a value is held as says its elements' type, so a test over one built, and answers whether it is
    /// null. Asked for a JavaScript array, as an array of one dimension is, it answered false for every one.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void ATypeTest_OverAValueHeldAsOne(bool annotate) => Same(annotate,
        ("is", "var b = new Board(); var none = b.Late is int[,]; b.Late = new int[1, 2]; return none + \"|\" + (b.Late is int[,]);"),
        ("a declaration", "var b = new Board { Late = new[,] { { 1, 2 } } }; return b.Late is int[,] grid ? grid[0, 1] : 9;"),
        ("as", "var b = new Board(); var none = b.Late as int[,]; b.Late = new int[1, 2]; return (none == null) + \"|\" + (b.Late as int[,])!.Length;"),
        ("a base element", "var g = new[,] { { \"a\", \"b\" } }; return g is object[,] held ? held[0, 1] : \"none\";"),
        ("OfType", "var l = new List<int[,]?> { new int[1, 2], null, new int[3, 1] }; return string.Join(\",\", l.OfType<int[,]>().Select(g => g.Length));"),
        ("an array of them", "IEnumerable<int[,]> l = new[] { new int[1, 2] }; return l is int[][,] held ? held[0].Length : 0;"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void ItCrossesAMethodAndAMember_AsTheReferenceItIs(bool annotate) => Same(annotate,
        ("read by a method", "return Take.Sum(new[,] { { 1, 2 }, { 3, 4 } });"),
        ("written by a method", "var g = new[,] { { 1, 2 }, { 3, 4 } }; Take.Set(g); return g[1, 1];"),
        ("a generic method", "var t = Take.Turned(new[,] { { \"a\", \"b\", \"c\" }, { \"d\", \"e\", \"f\" } }); return t.GetLength(0) + \"x\" + t.GetLength(1) + t[2, 0] + t[0, 1];"),
        ("a lambda", "return Take.Rows(g => g.GetLength(0) * 10 + g.GetLength(1), new int[3, 4]);"),
        ("a local function", "int Sum(int[,] g) { var s = 0; foreach (var v in g) s += v; return s; } return Sum(new[,] { { 1, 2 }, { 3, 4 } });"),
        ("a member not assigned", "return new Board().Late == null;"),
        ("==", "var g = new[,] { { 1 } }; var h = g; return (g == h) + \"|\" + (g == new[,] { { 1 } });"),
        ("Equals", "var g = new[,] { { 1 } }; return g.Equals(new[,] { { 1 } }) + \"|\" + g.Equals(g) + \"|\" + Equals(g, new[,] { { 1 } });"),
        ("held as an object", "var g = new[,] { { 1, 2 } }; object o = g; return ((int[,])o)[0, 1] + \"|\" + o.Equals(g) + \"|\" + (o == (object)new[,] { { 1, 2 } });"),
        ("in a tuple", "(int[,] Grid, int Count) t = (new[,] { { 1, 2 } }, 3); return t.Grid[0, 1] + t.Count;"),
        ("in a set", "var g = new[,] { { 1 } }; var s = new HashSet<int[,]> { g, new[,] { { 1 } } }; return s.Count + \"|\" + s.Contains(g);"),
        ("awaited", "static async System.Threading.Tasks.Task<int[,]> Load() { await System.Threading.Tasks.Task.Yield(); return new int[1, 2]; } var t = Load(); return t != null;"),
        ("a record's member", "var g = new[,] { { 1 } }; return (new Sheet(\"a\", g) == new Sheet(\"a\", g)) + \"|\" + (new Sheet(\"a\", g) == new Sheet(\"a\", new[,] { { 1 } }));"),
        ("a record's copy", "var a = new Sheet(\"a\", new[,] { { 1 } }); var b = a with { Name = \"b\" }; b.Cells[0, 0] = 5; return a.Cells[0, 0];"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void WhatDotNetRefuses_IsRefusedInItsWords(bool annotate) => Same(annotate,
        ("a column past its row", "var g = new int[2, 3]; try { return g[0, 3].ToString(); } catch (IndexOutOfRangeException e) { return e.Message; }"),
        ("a row past the last", "var g = new int[2, 3]; try { return g[2, 0].ToString(); } catch (IndexOutOfRangeException e) { return e.Message; }"),
        ("a negative index", "var g = new int[2, 3]; try { return g[1, -1].ToString(); } catch (IndexOutOfRangeException e) { return e.Message; }"),
        ("a write", "var g = new int[2, 3]; try { g[0, 3] = 1; return \"\"; } catch (IndexOutOfRangeException e) { return e.Message + g[1, 0]; }"),
        ("a dimension it has not", "var g = new int[2, 3]; try { return g.GetLength(2).ToString(); } catch (IndexOutOfRangeException e) { return e.Message; }"),
        ("a negative size", "var n = -1; try { return new int[3, n].Length.ToString(); } catch (OverflowException e) { return e.Message; }"),
        ("too many elements", "var n = 100000; try { return new int[n, n].Length.ToString(); } catch (OutOfMemoryException e) { return e.Message; }"));

    private static void Same(bool annotate, params (string Name, string Statements)[] cases)
    {
        Skip.IfNot(JsExecutor.IsAvailable);
        ModuleGraph.AssertSameAsDotNet(Types, annotate, cases);
    }
}
