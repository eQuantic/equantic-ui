using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// <c>Array.Clear</c> leaves an array as long as it was, each element of the range its type's default (#2666): it emptied the
/// array, whatever the range. <c>Array.Resize</c> gives the variable another array, and the one it held stays as it was
/// (#2693): it changed the length of that one, with holes for the new elements, for every other name of it.
/// </summary>
public class ArrayClearAndResizeConformanceTests
{
    private const string Types = """
        using System; using System.Collections.Generic; using static System.Array;
        public struct Dot { public int X; }
        public struct Pen { public int Width; public int[] Items; }
        public enum Tone { Low, High }
        public class Stack<T>
        {
            private T[] _items = new T[2]; private int _count;
            public void Push(T item) { if (_count == _items.Length) Array.Resize(ref _items, _items.Length * 2); _items[_count++] = item; }
            public void Drop() { Array.Clear(_items, 0, _count); _count = 0; }
            public string Show() => string.Join(",", _items) + "|" + _items.Length;
        }
        public class Bag
        {
            public int[] Items = { 1, 2, 3 }; public int[][] Rows = { new[] { 1 }, new[] { 2 } }; public int Asked;
            public Pen[] Pens = new Pen[2]; public (int[] A, int B)[] Pairs = { (new[] { 1 }, 1), (new[] { 2 }, 2) };
            public Bag Get() { Asked++; return this; }
            public int Next() => ++Asked;
            public string BareResize() { var b = Pens[1]; Resize(ref Pens[Next()].Items, 3); return (b.Items == null) + "|" + Pens[1].Items.Length + "|" + Asked; }
            public int[] All() { Asked++; return Items; }
            public int At(int v) { Asked = Asked * 10 + v; return v; }
            public int Replace(int v) { Items = new[] { 9 }; return v; }
        }
        """;

    private static void Same(bool annotate, params (string Name, string Statements)[] cases) =>
        ModuleGraph.AssertSameAsDotNet(Types, annotate, cases);

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void Clear_LeavesEachElementItsTypesDefault(bool annotate) => Same(annotate,
        ("the whole array", "var a = new[] { 1, 2, 3 }; Array.Clear(a); return string.Join(\",\", a) + \"|\" + a.Length;"),
        ("a range", "var a = new[] { 1, 2, 3 }; Array.Clear(a, 1, 1); return string.Join(\",\", a);"),
        ("a range by name", "var a = new[] { 1, 2, 3 }; Array.Clear(length: 1, array: a, index: 2); return string.Join(\",\", a);"),
        ("evaluated as written", "var b = new Bag(); Array.Clear(length: b.At(1), array: b.Items, index: b.At(2)); return string.Join(\",\", b.Items) + b.Asked;"),
        ("an empty range at the end", "var a = new[] { 1, 2 }; Array.Clear(a, 2, 0); return a.Length + a[1];"),
        ("texts", "var a = new[] { \"x\", \"y\" }; Array.Clear(a); return (a[0] == null) + \"|\" + a.Length;"),
        ("structs, each its own", "var a = new Dot[2]; a[0].X = 4; Array.Clear(a); a[0].X = 1; return a[0].X + \"|\" + a[1].X;"),
        ("enums", "var a = new[] { Tone.High, Tone.High }; Array.Clear(a, 0, 1); return a[0] + \"|\" + a[1];"),
        ("bools", "var a = new[] { true, true }; Array.Clear(a); return a[0] + \"|\" + a.Length;"),
        ("longs and decimals", "var a = new[] { 5L }; var d = new[] { 1.5m }; Array.Clear(a); Array.Clear(d); return a[0] + \"|\" + d[0];"),
        ("dates", "var a = new[] { new DateTime(2020, 1, 2) }; Array.Clear(a); return a[0].Year;"),
        ("under a cast to Array", "var a = new[] { 1, 2 }; Array.Clear((Array)a); return string.Join(\",\", a);"),
        ("a call's answer, once", "var b = new Bag(); Array.Clear(b.All()); return b.Asked + \"|\" + string.Join(\",\", b.Items);"),
        ("a generic type's own", "var s = new Stack<string>(); s.Push(\"a\"); s.Push(\"b\"); s.Push(\"c\"); s.Drop(); s.Push(\"d\"); return s.Show();"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void Clear_RefusesWhatDotNetRefuses_WithNothingCleared(bool annotate) => Same(annotate,
        ("a null array", "int[] a = null; try { Array.Clear(a); return \"\"; } catch (ArgumentNullException e) { return e.Message; }"),
        ("a null array of two dimensions", "int[,] a = null; try { Array.Clear(a); return \"\"; } catch (ArgumentNullException e) { return e.Message; }"),
        ("a range of a null array", "int[] a = null; try { Array.Clear(a, 0, 1); return \"\"; } catch (ArgumentNullException e) { return e.ParamName; }"),
        ("past the end", "var a = new[] { 1, 2 }; try { Array.Clear(a, 1, 2); return \"\"; } catch (IndexOutOfRangeException e) { return e.Message + a[1]; }"),
        ("a negative index", "var a = new[] { 1, 2 }; try { Array.Clear(a, -1, 1); return \"\"; } catch (IndexOutOfRangeException e) { return e.Message + a[1]; }"),
        ("a negative length", "var a = new[] { 1, 2 }; try { Array.Clear(a, 0, -1); return \"\"; } catch (IndexOutOfRangeException e) { return e.Message + a[1]; }"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void Resize_GivesTheVariableAnotherArray(bool annotate) => Same(annotate,
        ("longer", "var a = new[] { 1, 2 }; Array.Resize(ref a, 4); return string.Join(\",\", a) + \"|\" + a.Length;"),
        ("shorter", "var a = new[] { 1, 2, 3 }; Array.Resize(ref a, 2); return string.Join(\",\", a);"),
        ("beside another name of the old one", "var a = new[] { 1, 2 }; var b = a; Array.Resize(ref a, 3); a[0] = 9; return b.Length + \"|\" + b[0] + \"|\" + a.Length;"),
        ("the same size", "var a = new[] { 1, 2 }; var b = a; Array.Resize(ref a, 2); a[0] = 9; return b[0];"),
        ("a null one", "int[] a = null; Array.Resize(ref a, 2); return a.Length + \"|\" + a[0];"),
        ("a negative size", "var a = new[] { 1 }; try { Array.Resize(ref a, -1); return \"\"; } catch (ArgumentOutOfRangeException e) { return e.Message; }"),
        ("structs, each its own", "var a = new Dot[1]; Array.Resize(ref a, 3); a[1].X = 2; return a[1].X + \"|\" + a[2].X;"),
        ("texts", "var a = new[] { \"a\" }; Array.Resize(ref a, 2); return a[1] == null;"),
        ("a field", "var b = new Bag(); var old = b.Items; Array.Resize(ref b.Items, 5); return b.Items.Length + \"|\" + old.Length + \"|\" + b.Items[4];"),
        ("an array in an array", "var b = new Bag(); Array.Resize(ref b.Rows[1], 2); return b.Rows[1].Length + \"|\" + b.Rows[1][1];"),
        ("a field of a call's answer, once", "var b = new Bag(); Array.Resize(ref b.Get().Items, 1); return b.Items.Length + \"|\" + b.Asked;"),
        ("a size that replaces it", "var b = new Bag(); Array.Resize(ref b.Items, b.Replace(2)); return string.Join(\",\", b.Items);"),
        ("by name, the size first", "var a = new[] { 1 }; Array.Resize(newSize: 2, array: ref a); return string.Join(\",\", a);"),
        ("a generic type's own", "var s = new Stack<string>(); s.Push(\"a\"); s.Push(\"b\"); s.Push(\"c\"); return s.Show();"),
        ("bytes the platform made", "var a = System.Text.Encoding.UTF8.GetBytes(\"abc\"); Array.Resize(ref a, 5); return a.Length + \"|\" + a[2] + \"|\" + a[4];"),
        ("one said not to be null", "var i = 0; var j = new int[]?[] { new[] { 1 }, null }; Array.Resize(ref j[i++]!, 3); Array.Resize(ref j[i++]!, 2); return j[0].Length + \"|\" + j[1].Length + \"|\" + i;"));

    /// <summary>A member of a value another name holds: the value is copied where the member is written, once the size was
    /// read, so the other name keeps the array it held.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void Resize_OfAValuesField_LeavesEveryOtherCopyOfTheValue(bool annotate) => Same(annotate,
        ("at an index its own code names", "var h = new Bag(); var b = h.Pens[1]; Array.Resize(ref h.Pens[h.Next()].Items, 3); return (b.Items == null) + \"|\" + h.Pens[1].Items.Length;"),
        ("at an index its own code names, without the type's name", "return new Bag().BareResize();"),
        ("at an index the size moves", "var h = new Bag(); var b = h.Pens[1]; Array.Resize(newSize: h.Next(), array: ref h.Pens[h.Asked].Items); return (b.Items == null) + \"|\" + (h.Pens[0].Items == null) + \"|\" + h.Pens[1].Items.Length;"),
        ("at an index nothing moves", "var h = new Bag(); var b = h.Pens[1]; Array.Resize(ref h.Pens[1].Items, 3); return (b.Items == null) + \"|\" + h.Pens[1].Items.Length;"),
        ("in a variable", "var a = new Pen(); var b = a; Array.Resize(ref a.Items, 3); return (b.Items == null) + \"|\" + a.Items.Length;"),
        ("in a variable the size shares", "var a = new Pen(); Pen kept = default; int Size() { kept = a; return 2; } Array.Resize(ref a.Items, Size()); return (kept.Items == null) + \"|\" + a.Items.Length;"),
        ("in a tuple", "var h = new Bag(); var b = h.Pairs[1]; Array.Resize(ref h.Pairs[h.Next()].A, 3); return b.A.Length + \"|\" + h.Pairs[0].A.Length + \"|\" + h.Pairs[1].A.Length;"),
        ("read where it stands", "var a = new Pen(); Array.Resize(ref a.Items, 2); a.Items[1] = 4; Array.Resize(ref a.Items, 3); return string.Join(\",\", a.Items);"));

    /// <summary>A value looked for can be an array of more than one dimension: it is the array looked in that .NET refuses.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AnArrayOfRectangularOnes_IsSearched(bool annotate) => Same(annotate,
        ("by the element", "var g = new[,] { { 1 } }; var gs = new[] { new[,] { { 2 } }, g }; return Array.IndexOf(gs, g) + \"|\" + Array.LastIndexOf(gs, g) + \"|\" + Array.IndexOf(gs, new[,] { { 1 } });"),
        ("by a condition", "var g = new[,] { { 1 } }; var gs = new[] { new[,] { { 2 } }, g }; return Array.FindIndex(gs, one => one == g) + \"|\" + Array.Exists(gs, one => one[0, 0] == 2);"));
}
