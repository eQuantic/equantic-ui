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
        using System; using System.Collections.Generic;
        public struct Dot { public int X; }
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
            public Bag Get() { Asked++; return this; }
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
        ("a generic type's own", "var s = new Stack<string>(); s.Push(\"a\"); s.Push(\"b\"); s.Push(\"c\"); return s.Show();"));
}
