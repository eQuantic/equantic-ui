using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// An <c>in</c> or a <c>ref readonly</c> parameter, on both sides: another name for the variable it was handed, which its body
/// reads and something else may write while it runs, and a value of its own where it was handed none (#2960).
/// </summary>
public class InParameterConformanceTests
{
    private const string Types = """
        #nullable enable
        using System; using System.Collections; using System.Collections.Generic; using System.Linq;
        public interface IStep { int Up(); }
        public struct Cell : IStep { public int Value; public int Up() => ++Value; public int Asked(in Cell other) { Value = 7; return other.Value; } public int OnItself() => Asked(in this); }
        public struct Box { public Cell In; public int Size; }
        public enum Tone { Calm, Loud }
        public delegate int Reads(in Cell cell);
        public delegate int Lends(ref Cell cell);
        public class Holder { public static Cell At; public static int Seen; public static int N; public static readonly int Fixed = 6; public const int Max = 8;
            public Cell Own; public Cell Made { get; set; } public string? Name;
            public static void Read(in Cell cell) { At.Value = 40; Seen = cell.Value; }
            public int Reading(in Cell cell) { Own = new Cell { Value = 9 }; return cell.Value; } }
        public static class Refs
        {
            public static int Twice(ref int n, in int m) { n++; var was = m; n++; return was * 10 + m; }
            public static int Whole(ref Cell a, in Cell b) { a = new Cell { Value = 5 }; return b.Value; }
            public static int Part(ref Box a, in Cell b) { a.In.Value = 6; return b.Value; }
            public static void Next(ref Box a, in Cell b) { a.In.Value = b.Value + 1; a.Size = b.Value; a = new Box { In = new Cell { Value = b.Value + 4 }, Size = b.Value }; }
            public static int Both(in int a, int b) => a * 10 + b;
            public static int Either(ref readonly int a, int b) => a * 10 + b;
            public static int HandedOn(ref int n, in int m) => Twice(ref n, in m);
            public static int Lent(ref int n) => Twice(ref n, n) * 10 + Both(n, n = 3);
            public static int By(in int by = 5) => by * 2;
            public static int ByWhole(in Cell cell = default) => cell.Value + 1;
            public static T Kept<T>(in T value, Action change) { var kept = value; change(); return kept; }
            public static T Stepped<T>(ref T cell, in T same) where T : IStep { var kept = same; cell.Up(); return kept; }
            public static T After<T>(in T value, Action change) { change(); return value; }
            public static int OnACopy(in Cell cell) => cell.Up() * 10 + cell.Value;
            public static string Matched(in Cell cell) => cell is { Value: 1 } ? nameof(cell) : $"{cell.Value}";
            public static string Texts(in string text, Action change) { change(); return text; }
            public static int Length(in string text) => text.Length;
            public static string Named(in (int X, string Y) pair, Action change) { change(); return pair.X + pair.Y; }
            public static string Many(in Tone tone, in bool on, in long far, in decimal price, in int? maybe, Action change) { change(); return $"{tone}|{on}|{far}|{price}|{maybe}"; }
            public static Cell Copied(in Cell cell) => cell;
            public static int Mixed(in int a = 1, int b = 2, in int c = 3) => a * 100 + b * 10 + c;
            public static string Unsaid(in int? n = null, string text = "t", in string? s = null, in Cell cell = default, int last = 1) => $"{n is null}{text}{s is null}{cell.Value}{last}";
            public static int Hash(in int a, in int b) => a ^ b;
            public static int Later(in int a, Action change) { change(); return a; }
            public static int Called(in Func<int, int> f, Action change) { var before = f(1); change(); return before * 10 + f(1); }
            public static int Answered(ref readonly Reads f, in Cell cell) => f(in cell);
            public static bool Any(int[] items, in Func<int, bool> stop, int at = 0) => at < items.Length && (stop(items[at]) || Any(items, stop, at + 1));
            public static T Same<T>(in T value) => value;
            public static int Raised<T>(in T value) where T : IStep { var kept = value; kept.Up(); return kept.Up(); }
            public static int Inside(in Box box) => box.In.Up() * 10 + box.In.Value;
            public static int InsideATuple(in (Cell One, int Two) pair) => pair.One.Up() * 10 + pair.One.Value;
            public static int InsideAnObject(in Holder holder) => holder.Own.Up() * 10 + holder.Own.Value;
        }
        public static class Looks
        {
            public static int Asked(this in Cell cell, Action change) { change(); return cell.Value; }
            public static void Deconstruct(this in Cell cell, out int one, out int two) { one = cell.Value; two = cell.Value * 2; }
            public static void Add(this Bag bag, in string text) => bag.Items.Add(text.Length);
            public static int Times(this in Cell cell, in int by = 5, int more = 1) => cell.Value * by + more;
            extension(in Box box) { public int Later(Action change) { change(); return box.Size; } public int Twofold => box.Size * 2; }
        }
        public class Bag : IEnumerable<int> { public List<int> Items = new(); public void Add(in int item) => Items.Add(item * 2); public IEnumerator<int> GetEnumerator() { foreach (var item in Items) yield return item; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }
        public class Bagged { public Bag Held { get; } = new(); }
        public interface IReader { int Read(in Cell cell, Action change); int Plain(in int n = 4); }
        public abstract class Reader { public abstract int First(in int n, Action change); }
        public interface IDraw { string Draw(in Cell cell, in int wide = 2, string text = "a"); }
        public class Pen : IDraw { public virtual string Draw(in Cell cell, in int wide = 2, string text = "a") => $"{cell.Value}{wide}{text}"; }
        public class Quill : Pen { public override string Draw(in Cell cell, in int wide = 2, string text = "a") => base.Draw(cell, text: text + "b"); }
        public class Mine : Reader, IReader { int IReader.Read(in Cell cell, Action change) { change(); return cell.Value; } public int Plain(in int n = 4) => n; public override int First(in int n, Action change) { change(); return n; } }
        public readonly struct Money { public readonly int Value; public Money(in int value) { Value = value; } public static Money operator +(in Money a, in Money b) => new(a.Value + b.Value); public static implicit operator int(in Money m) => m.Value; }
        public record struct Spot(in int X, in Cell At);
        public class Shelf { private readonly Dictionary<int, int> _held = new(); public int this[in int at] { get => _held[at]; set => _held[at] = value; } }
        public class Seer { public int Seen; public Seer(in Cell cell, ref readonly int by) { Seen = cell.Value * by; } }
        """;

    private static void Same(bool annotate, params (string Name, string Statements)[] cases) =>
        ModuleGraph.AssertSameAsDotNet(Types, annotate, cases);

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void WhatTheBodyChangesAnotherWay_IsReadByTheParameter(bool annotate) => Same(annotate,
        ("a local, by a ref of the call", "var n = 1; return Refs.Twice(ref n, in n);"),
        ("with no keyword", "var n = 1; return Refs.Twice(ref n, n);"),
        ("a static the body names", "Holder.At = new Cell { Value = 1 }; Holder.Read(in Holder.At); return Holder.Seen;"),
        ("a whole value replaced", "var a = new Cell { Value = 1 }; return Refs.Whole(ref a, in a) * 10 + a.Value;"),
        ("a member of the value written", "var a = new Box(); return Refs.Part(ref a, in a.In) * 10 + a.In.Value;"),
        ("a member of it, read as it is written", "var a = new Box(); a.In.Value = 1; var old = a; Refs.Next(ref a, in a.In); return a.In.Value * 100 + a.Size * 10 + old.In.Value;"),
        ("a field of its object", "var h = new Holder(); return h.Reading(in h.Own);"),
        ("an element", "var a = new[] { 1, 2 }; return Refs.Twice(ref a[0], in a[0]);"),
        ("another element", "var a = new[] { 1, 2 }; return Refs.Twice(ref a[0], in a[1]);"),
        ("an element, the index moved", "var i = 0; var a = new[] { 1, 2 }; int Read(in int v) { i++; a[0] = 5; return v; } return Read(in a[i]);"),
        ("an element of a grid", "var i = 0; var a = new int[2, 2]; int Read(in int v) { i++; a[0, 1] = 5; return v; } return Read(in a[i, 1]);"),
        ("a parameter handed on", "var n = 1; return Refs.HandedOn(ref n, in n);"),
        ("a ref parameter", "var n = 1; return Refs.Lent(ref n) + \"|\" + n;"),
        ("a struct's this", "var c = new Cell { Value = 1 }; return c.OnItself() * 10 + c.Value;"),
        ("a variable a function captures", "var n = 1; int Read(in int v) { n = 8; return v; } return Read(in n);"),
        ("a text", "var s = \"a\"; return Refs.Texts(in s, () => s = \"b\");"),
        ("a tuple", "var p = (X: 1, Y: \"a\"); return Refs.Named(in p, () => p.Y = \"b\") + Refs.Named((3, \"c\"), () => { });"),
        ("a variable in a checked", "var n = 1; return Refs.Later(checked(n), () => n = 5) * 10 + Refs.Later(unchecked((n)), () => n = 7);"),
        ("a delegate it calls", "Func<int, int> f = n => n; return Refs.Called(in f, () => f = n => n + 5);"),
        ("each kind of value", "var t = Tone.Calm; var on = false; var far = 1L; var price = 1.5m; int? maybe = null; return Refs.Many(in t, in on, in far, in price, in maybe, () => { t = Tone.Loud; on = true; far = 9_007_199_254_740_993L; price = 2.25m; maybe = 4; });"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void WhatAnotherArgumentChanges_IsReadByTheParameter(bool annotate) => Same(annotate,
        ("a step", "var i = 1; return Refs.Both(in i, ++i);"),
        ("a step, with no keyword", "var i = 1; return Refs.Both(i, ++i);"),
        ("a ref readonly, by in", "var i = 1; return Refs.Either(in i, ++i);"),
        ("a ref readonly, by ref", "var i = 1; return Refs.Either(ref i, ++i);"),
        ("the place another moves", "var i = 0; var a = new[] { 1, 2 }; return Refs.Both(in a[i], ++i);"),
        ("out of the parameters' order", "var i = 1; return Refs.Both(b: ++i, a: in i) * 100 + Refs.Both(b: i, a: ++i);"),
        ("a place run once", "var n = 0; var a = new[] { 1, 2 }; int[] All() { n++; return a; } return Refs.Both(in All()[n], n) + \"|\" + n;"));

    /// <summary>What names no variable is a value of the parameter's own, taken when the call is made.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void WhatNamesNoVariable_IsAValueOfItsOwn(bool annotate) => Same(annotate,
        ("a literal and a constant", "return Refs.Both(3, 4) + \"|\" + Refs.Both(Holder.Max, 1) + \"|\" + Refs.Both(in Holder.Fixed, 1);"),
        ("a sum", "var i = 1; return Refs.Both(i + 1, ++i);"),
        ("a call's answer", "var i = 1; int Get() => i; return Refs.Both(Get(), i = 5);"),
        ("a narrower number", "byte b = 1; return Refs.Both(b, ++b);"),
        ("a property", "var h = new Holder { Made = new Cell { Value = 2 } }; int Read(in Cell c) { h.Made = new Cell { Value = 9 }; return c.Value; } return Read(h.Made) * 10 + h.Made.Value;"),
        ("a list's item", "var all = new List<int> { 1 }; int Read(in int v) { all[0] = 5; return v; } return Read(all[0]);"),
        ("left out", "return Refs.By() + \"|\" + Refs.By(3) + \"|\" + Refs.ByWhole() + \"|\" + Refs.ByWhole(new Cell { Value = 4 });"),
        ("left out of a local function's", "int By(in int by = 7) => by; return By() * 10 + By(1);"),
        ("left out of a text's", "string By(in string? by = null) => by ?? \"none\"; return By() + By(\"a\");"),
        ("left out before one that is named", "return Refs.Mixed(b: 5) * 1000 + Refs.Mixed(c: 9, b: 5);"),
        ("left out, no value and a struct's zero", "return Refs.Unsaid(text: \"x\") + Refs.Unsaid(s: \"y\") + Refs.Unsaid(last: 4);"),
        ("left out of every kind of method", "IDraw one = new Pen(); return one.Draw(new Cell { Value = 1 }, text: \"z\") + new Quill().Draw(new Cell { Value = 1 }, text: \"z\") + new Cell { Value = 3 }.Times(more: 2);"),
        ("in a checked or an unchecked", "var h = 17; h = Refs.Hash(unchecked(h * 31), 5); h = Refs.Hash((unchecked(h * 31)), checked(h + 1)); return h;"),
        ("in a checked that overflows", "var top = int.MaxValue; try { return Refs.Hash(checked(top + 1), 0); } catch (OverflowException) { return -1; }"),
        ("a loop's variable", "var sum = 0; foreach (var n in new[] { 1, 2 }) sum += Refs.Both(in n, 1); return sum;"),
        ("a text that was found", "var h = new Holder { Name = \"abc\" }; string? s = h.Name; if (s is null || h.Name is null) return 0; return Refs.Length(in s) * 10 + Refs.Length(in h.Name);"));

    /// <summary>Nobody else's value changes, and the body's own copy is a copy.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void WhatTheBodyKeeps_IsItsOwn(bool annotate) => Same(annotate,
        ("generic, a value kept", "var c = new Cell { Value = 1 }; return Refs.Kept(in c, () => c.Value = 5).Value * 10 + c.Value;"),
        ("generic, a value kept beside a ref that steps", "var c = new Cell { Value = 1 }; return Refs.Stepped(ref c, in c).Value * 10 + c.Value;"),
        ("generic, a value read after", "var c = new Cell { Value = 1 }; return Refs.After(in c, () => c.Value = 5).Value * 10 + c.Value;"),
        ("generic, answered and written", "var c = new Cell { Value = 1 }; var other = Refs.After(in c, () => { }); other.Value = 8; return other.Value * 10 + c.Value;"),
        ("generic, a number", "var n = 1; return Refs.Kept(in n, () => n = 5) * 10 + Refs.After(in n, () => n = 7);"),
        ("answered whole", "var c = new Cell { Value = 1 }; var other = Refs.Copied(in c); other.Value = 8; return other.Value * 10 + c.Value;"),
        ("generic, what no variable holds", "var all = new List<Cell> { new Cell { Value = 1 } }; var h = new Holder { Made = new Cell { Value = 1 } }; var a = Refs.Same(all[0]); var b = Refs.Same(h.Made); var c = Refs.Same(all.First()); a.Up(); b.Up(); c.Up(); return $\"{a.Value}{b.Value}{c.Value}|{all[0].Value}{h.Made.Value}\";"),
        ("generic, a body that writes what it kept", "var all = new List<Cell> { new Cell { Value = 1 } }; var h = new Holder { Made = new Cell { Value = 1 } }; var a = new Cell { Value = 1 }; Cell? d = a; var n = Refs.Raised(all[0]) + Refs.Raised(h.Made) + Refs.Raised(all.First()) + Refs.Raised(all.Count == 1 ? a : default) + Refs.Raised(d.Value) + Refs.Raised(a); return $\"{n}|{all[0].Value}{h.Made.Value}{a.Value}{d.Value.Value}\";"),
        ("generic, what a choice answers", "var a = new Cell { Value = 1 }; var b = a; var c = Refs.Same(a.Value == 1 ? a : b); c.Up(); Cell? d = a; var e = Refs.Same(d.Value); e.Up(); var pairs = new List<(int A, int B)> { (1, 2) }; var g = Refs.Same(pairs[0]); g.A = 9; return $\"{c.Value}{e.Value}{g.A}|{a.Value}{b.Value}{d.Value.Value}{pairs[0].A}\";"),
        ("a method that writes a value inside it, on a copy", "var b = new Box(); b.In.Value = 1; var p = (One: new Cell { Value = 1 }, Two: 2); return Refs.Inside(in b) * 1000 + b.In.Value * 100 + Refs.InsideATuple(in p) + p.One.Value;"),
        ("a method that writes a value an object holds", "var h = new Holder(); h.Own.Value = 1; return Refs.InsideAnObject(in h) * 10 + h.Own.Value;"),
        ("a method that writes, on a copy", "var c = new Cell { Value = 1 }; return Refs.OnACopy(in c) * 10 + c.Value;"),
        ("matched and named", "return Refs.Matched(new Cell { Value = 1 }) + Refs.Matched(new Cell { Value = 2 });"));

    /// <summary>One parameter, whatever body it is of and however it is called.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void EveryBodyThatTakesOne_ReadsTheVariable(bool annotate) => Same(annotate,
        ("a lambda", "var c = new Cell { Value = 1 }; Reads f = (in Cell x) => { c.Value = 4; return x.Value; }; return f(in c) * 10 + f(new Cell { Value = 6 });"),
        ("a method's delegate", "Reads f = Refs.OnACopy; var c = new Cell { Value = 1 }; return f(in c) * 10 + c.Value;"),
        ("a delegate over ref", "Lends f = Refs.OnACopy; var c = new Cell { Value = 1 }; return f(ref c) * 10 + c.Value;"),
        ("a body that calls the delegate it was handed", "Reads f = (in Cell x) => x.Value * 2; return Refs.Answered(in f, new Cell { Value = 3 }) + \"|\" + Refs.Any(new[] { 1, 2, 3 }, n => n == 2) + Refs.Any(new[] { 1 }, n => n == 2);"),
        ("a local function that calls one", "int Twice(in Func<int, int> f) => f(f(2)); return Twice(n => n + 3);"),
        ("a delegate read once", "Reads f = new Holder().Reading; return f(new Cell { Value = 3 });"),
        ("an extension", "var c = new Cell { Value = 1 }; return c.Asked(() => c.Value = 4) * 10 + new Cell { Value = 2 }.Asked(() => { });"),
        ("an extension over an element", "var i = 0; var a = new Cell[2]; return a[i].Asked(() => { i++; a[0].Value = 4; });"),
        ("an extension by its name", "var c = new Cell { Value = 1 }; return Looks.Asked(in c, () => c.Value = 4);"),
        ("an extension block's", "var b = new Box { Size = 1 }; return b.Later(() => b.Size = 3) * 100 + b.Twofold * 10 + new Box { Size = 4 }.Twofold;"),
        ("a deconstruction", "var (a, b) = new Cell { Value = 3 }; var c = new Cell { Value = 1 }; (var d, _) = c; return a * 100 + b * 10 + d;"),
        ("a deconstruction matched", "return new Cell { Value = 3 } is (3, var two) ? two : 0;"),
        ("a collection's Add", "var bag = new Bag { 1, 2 }; bag.Add(4); bag.Add(\"abc\"); var one = new Bagged { Held = { 5, \"ab\" } }; return string.Join(\",\", bag.Items) + \"|\" + string.Join(\",\", one.Held.Items);"),
        ("an interface's", "var c = new Cell { Value = 1 }; IReader it = new Mine(); return it.Read(in c, () => c.Value = 4) * 100 + it.Plain() * 10 + it.Plain(2);"),
        ("an override's", "var n = 1; Reader it = new Mine(); return it.First(in n, () => n = 4);"));

    /// <summary>What the build does not call alone, a constructor, an operator, a conversion and an indexer, takes the value.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AConstructorsAnOperatorsAndAnIndexers_TakeTheValue(bool annotate) => Same(annotate,
        ("a constructor's", "var c = new Cell { Value = 2 }; var by = 3; return new Seer(in c, in by).Seen * 10 + new Seer(c, ref by).Seen;"),
        ("a record's", "var c = new Cell { Value = 2 }; var spot = new Spot(1, c); c.Value = 5; return spot.X * 10 + spot.At.Value;"),
        ("an operator's and a conversion's", "int n = new Money(2) + new Money(3); return n;"),
        ("an indexer's", "var s = new Shelf(); var at = 2; s[in at] = 5; s[3] = 6; return s[2] * 10 + s[3];"));
}
