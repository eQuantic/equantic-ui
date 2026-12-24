using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// An argument by reference names ONE place, taken where it is written (#2672): the element of the array the names said
/// then, whatever the method does to them, read and written through that one place. The call named it again to write the
/// value back, so a method that stepped the index wrote the next element, and one that replaced the array wrote the new
/// one. What is written before the place is evaluated before it, and what is written after it before the method reads it.
/// </summary>
public class ByReferenceArgumentConformanceTests
{
    private const string Types = """
        using System; using System.Collections.Generic; using System.Linq;
        public struct Dot { public int X; public int Y; }
        public struct Pen { public Dot At; public int Width; }
        public record Put(Dot At, int X);
        public record Pair(int X, int Y);
        public record struct Turn(int X, int Y) { public int X = X; public int Y = Y; }
        public struct Mover
        {
            public int X;
            public void In(in int by) { X += by; }
            public void Out(out int was, int by) { was = X; X += by; }
            public int Ref(ref int cell) { X += cell; cell = 0; return X; }
            public T Made<T>(in int by, T value) { X += by; return value; }
        }
        public class Yard
        {
            public int N; public int[] Line = { 1, 2, 3 }; public readonly Mover Kept; public Mover Own; public Mover[] All = new Mover[2];
            public Yard() { Kept.X = 1; }
            public Mover Current { get; set; } public Mover? Maybe { get; set; } = new Mover { X = 1 };
            public Mover Give() => Own;
            public string OfAProperty() { Current.In(in Line[N]); return Current.X.ToString(); }
            public string OfAPropertyStill() { Current.In(in Line[1]); return Current.X.ToString(); }
            public string OfAPropertyOut() { Current.Out(out var was, 4); return Current.X + "|" + was; }
            public string OfAPropertyOutHeld() { Current.Out(out Line[N], 4); return Current.X + "|" + Line[0]; }
            public string OfAPropertyRef() { var moved = Current.Ref(ref Line[N]); return Current.X + "|" + moved + "|" + Line[0]; }
            public string OfAPropertyGeneric() { var made = Current.Made(in Line[N], new Pair(1, 2)); return Current.X + "|" + made; }
            public string OfAReadonly() { Kept.In(in Line[N]); return Kept.X.ToString(); }
            public string OfACall() { Give().In(in Line[N]); return Own.X.ToString(); }
            public string OfEach() { foreach (var m in All) m.In(in Line[N]); return All[0].X + "|" + All[1].X; }
            public string OfAValue() { Maybe!.Value.In(in Line[N]); return Maybe!.Value.X.ToString(); }
            public string OfAnItem() { var list = new List<Mover> { new Mover() }; list[0].In(in Line[N]); return list[0].X.ToString(); }
            private void Reads(in Mover m) => m.In(in Line[N]);
            public string OfAnIn() { Reads(in Own); return Own.X.ToString(); }
            public string OfItsOwn() { var kept = Own; Own.In(in Line[N]); return Own.X + "|" + kept.X; }
        }
        public struct Ver
        {
            public string Text; private int _read;
            public Ver(string text) { Text = text; _read = 0; }
            public int Reads => _read;
            public override bool Equals(object? other) { _read++; return other is Ver ver && ver.Text == Text; }
            public override int GetHashCode() => 0;
        }
        public struct Mark : IEquatable<Mark>
        {
            private int _read;
            public int Reads => _read;
            public bool Equals(Mark other) { _read++; return true; }
            public override bool Equals(object? other) => other is Mark mark && Equals(mark);
            public override int GetHashCode() => 0;
        }
        public class Shelf
        {
            public Ver At { get; set; } = new Ver("a"); public readonly Ver Kept = new Ver("a"); public Ver Own = new Ver("a"); public Mark Mark { get; set; }
            public Ver Make() => Own;
            private static bool Asks(in Ver ver) => ver.Equals(new Ver("a"));
            public string OfAnIn() => Asks(in Own) + "|" + Own.Reads;
        }
        public struct Sel
        {
            public readonly int[] Cells;
            public Sel(int[] cells) { Cells = cells; }
            public void Step(ref int cell, int[] other) { this = new Sel(other); cell += 5; }
            public string Bare(int[] other) { var old = Cells; Step(ref Cells[0], other); return old[0] + "|" + Cells[0]; }
            public string This(int[] other) { var old = Cells; this.Step(ref this.Cells[0], other); return old[0] + "|" + Cells[0]; }
        }
        public class Made
        {
            public readonly int[] Cells = new int[2]; public int[] Old;
            public Made() { Old = Cells; Put(ref Cells[0], (Cells = new[] { 7, 7 }).Length); }
            private static void Put(ref int cell, int by) => cell = by;
            public string Show() => string.Join(",", Old) + "|" + string.Join(",", Cells);
        }
        public delegate void Act(int by, ref int cell);
        public class Cell { public int V; public int[] Items = { 1, 2, 3 }; }
        public class Desk
        {
            public int N; public int[] Line = new int[4]; public int[,] Grid = new int[4, 4]; public Dot[] Dots = new Dot[3];
            public Cell Cell = new Cell(); public string Log = ""; public int Asked;
            public readonly int[] Kept = new int[2];
            public (int A, int B)[] Pairs = new (int A, int B)[2]; public (int A, int B)[,] Board = new (int A, int B)[2, 2];
            public static void Adds(int by, ref int cell) => cell += by;
            public static void Sinks(int by, ref int cell) => cell = -1;
            public Act Handler = Adds; public Act Made { get; set; } = Adds;
            public int Swap() { Handler = Sinks; Made = Sinks; N++; Log += "w"; return N; }
            public string OwnHandler() { Handler(Swap(), ref Line[N]); return Show(); }
            public string OwnProperty() { this.Made(Swap(), ref Line[N]); return Show(); }
            public string ItemAfterCode() { Put(Next(), out Pairs[N].B); return Pairs[0].B + "|" + Pairs[1].B; }
            public string ItemOfTheMoved() { Step(ref Pairs[N].A); return Pairs[0].A + "|" + Pairs[1].A; }
            public string ItemOfACall() { Step(ref Self().Pairs[1].A); return Pairs[1].A + Log; }
            public string ItemOfABoard() { Put(4, out Board[Next() - 1, 0].B); Add(4, ref Board[Next() - 3, 1].A); return Board[0, 0].B + "|" + Board[0, 1].A + "|" + N; }
            public Cell Prop { get { Asked++; return Cell; } }
            public Cell Get() { Asked++; return Cell; }
            public int Next() { N++; Log += "n"; return N; }
            public Desk Self() { Log += "s"; return this; }
            public int[] Row() { Log += "r"; return Line; }
            public int Bump() { Line[1] = 7; N = 3; return 2; }
            public int Zero() { Line[0] = 9; return 1; }
            public void Step(ref int cell) { N++; cell += 5; }
            public void Replace(ref int cell) { Line = new int[4]; cell += 5; }
            public void ReplaceCell(ref int cell) { Cell = new Cell(); cell += 5; }
            public void Add(int by, ref int cell) { cell += by; }
            public void AddTo(ref int cell, int by) { cell = cell * 10 + by; }
            public void Put(int by, out int cell) { N += 2; cell = by; }
            public void Many(ref int cell, params int[] by) { foreach (var b in by) cell += b; }
            public void Sum(in int a, int b, ref int c) { c = a * 100 + b; }
            public string Show() => string.Join(",", Line) + "|" + Log + "|" + N + "|" + Asked;

            public string FieldIndex() { Step(ref Line[N]); return Show(); }
            public string FieldSum() { Step(ref Line[N + 1]); return Show(); }
            public string FieldGrid() { Step(ref Grid[N + 1, 0]); return Grid[1, 0] + "|" + Grid[2, 0]; }
            public string Replaced() { var old = Line; Replace(ref Line[1]); return old[1] + "|" + Line[1]; }
            public string InAStruct() { Step(ref Dots[N].X); return Dots[0].X + "|" + Dots[1].X; }
            public string InAReadonly() { Step(ref Kept[1]); return Kept[0] + "|" + Kept[1]; }
            public string FieldOfReplaced() { var old = Cell; ReplaceCell(ref Cell.V); return old.V + "|" + Cell.V; }
            public string FieldOfACall() { AddTo(ref Get().V, 4); return Cell.V + "|" + Asked; }
            public string FieldOfAProperty() { AddTo(ref Prop.V, 4); return Cell.V + "|" + Asked; }
            public string OutOfACall() { Put(4, out Get().V); return Cell.V + "|" + Asked; }
            public string AfterCode() { Add(Next(), ref Line[N]); return Show(); }
            public string OutAfterCode() { Put(Next(), out Line[N]); return Show(); }
            public string ReceiverRuns() { Self().Add(Next(), ref Row()[N]); return Show(); }
            public string CodeAfter() { Line[1] = 4; AddTo(ref Line[1], Bump()); return Show(); }
            public string CodeAfterAField() { AddTo(ref N, Next()); return Show(); }
            public string ParamsAfter() { Many(ref Line[N], Next(), Next()); return Show(); }
            public string ParamsWhole() { var by = new[] { 1, 2 }; Many(ref Line[N], by); return Show(); }
            public string ParamsNamed() { Many(by: new[] { Next(), 2 }, cell: ref Line[N]); return Show(); }
            public string InToo() { Line[0] = 5; Sum(in Line[0], Zero(), ref Line[2]); return Show(); }
            public Pair Moved() { N++; return new Pair(3, 4); }
            public string SharedAfterCode() { var b = Dots[1]; Add(Next(), ref Dots[N].X); return b.X + "|" + Dots[0].X + "|" + Dots[1].X; }
            public string SharedByCode() { var b = Dots[1]; Add(4, ref Dots[Next()].X); return b.X + "|" + Dots[1].X; }
            public string SharedAsItRuns() { Dot kept = default; void Keep(ref int x) { kept = Dots[N]; x += 5; } Keep(ref Dots[N].X); return kept.X + "|" + Dots[0].X; }
            public string SharedByAReceiver() { var b = Dots[1]; Moved().Deconstruct(out Dots[N].X, out Dots[N].Y); return b.X + "|" + b.Y + "|" + Dots[0].X + "|" + Dots[1].X + Dots[1].Y; }
            public int Puts(int by, out int cell) { N += 2; cell = by; return by; }
            public string InALambda() { Func<int> f = () => { Add(Next(), ref Line[N]); return 1; }; f(); return Show(); }
        }
        public static class Take
        {
            public static void Up(ref int v) => v++;
            public static void Two(ref int a, ref int b) { a++; b += 7; }
            public static void Out(out int a, out int b) { a = 2; b = 7; }
        }
        public static class Fixed
        {
            public static int[] A = { 1, 2 }; public static int I;
            public static int Step(ref int v) { I++; v += 5; return v; }
            public static int First = Step(ref A[I]);
            public static string Show => First + "|" + string.Join(",", A) + "|" + I;
        }
        public class Base { public int Got; public Base(int got) { Got = got; } }
        public class Derived : Base { public Derived() : base(Fixed.Step(ref Fixed.A[Fixed.I])) { } }
        """;

    private static void Same(bool annotate, params (string Name, string Statements)[] cases) =>
        ModuleGraph.AssertSameAsDotNet(Types, annotate, cases);

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void APlaceTheMethodMoves_IsTheOneTheCallNamed(bool annotate) => Same(annotate,
        ("a field for its index", "return new Desk().FieldIndex();"),
        ("a sum of a field", "return new Desk().FieldSum();"),
        ("a rectangular array's", "return new Desk().FieldGrid();"),
        ("the array replaced", "return new Desk().Replaced();"),
        ("a struct's field in an array", "return new Desk().InAStruct();"),
        ("an array nothing replaces", "return new Desk().InAReadonly();"),
        ("a field of an object replaced", "return new Desk().FieldOfReplaced();"),
        ("a field of a call's answer", "return new Desk().FieldOfACall();"),
        ("a field of a property's", "return new Desk().FieldOfAProperty();"),
        ("an out field of a call's", "return new Desk().OutOfACall();"),
        ("a variable a local function steps", "var i = 0; var g = new int[3]; void Add(ref int c) { i++; c += 5; } Add(ref g[i]); return string.Join(\",\", g);"),
        ("an array a local function replaces", "var g = new int[3]; void Add(ref int c) { g = new int[2]; c += 5; } var h = g; Add(ref g[g.Length - 1]); return string.Join(\",\", h) + \"|\" + string.Join(\",\", g);"),
        ("an array in an array", "var i = 0; var a = new[] { new int[2], new int[2] }; void Up(ref int v) { i++; a[0] = new int[2]; v++; } var old = a[0]; Up(ref a[i][i]); return old[0] + \"|\" + a[0][0] + a[1][1];"),
        ("a byte for its index", "byte b = 1; var a = new int[3]; void Up(ref int v) { b++; v++; } Up(ref a[b]); return string.Join(\",\", a);"),
        ("a long for its index", "long b = 1; var a = new int[3]; void Up(ref int v) { b++; v++; } Up(ref a[b]); return string.Join(\",\", a);"),
        ("a char's distance", "var c = 'a'; var a = new int[3]; void Up(ref int v) { c++; v++; } Up(ref a[c - 'a']); return string.Join(\",\", a);"),
        ("a static's initializer", "return Fixed.Show;"),
        ("a constructor's base call", "return new Derived().Got + \"|\" + string.Join(\",\", Fixed.A);"),
        ("a variable a query steps", "var i = 0; var a = new int[3]; var q = from x in new[] { 1, 2 } select i++; void Walk(IEnumerable<int> all, ref int v) { foreach (var one in all) v += 5; } Walk(q, ref a[i]); return string.Join(\",\", a);"),
        ("a variable a query's clause steps", "var i = 0; var a = new int[3]; var q = from x in new[] { 1, 2 } where i++ >= 0 select x; void Walk(IEnumerable<int> all, ref int v) { foreach (var one in all) v += one; } Walk(q, ref a[i]); return string.Join(\",\", a);"),
        ("a struct's readonly field, this replaced", "return new Sel(new int[1]).Bare(new int[1]);"),
        ("a struct's readonly field on this, this replaced", "return new Sel(new int[1]).This(new int[1]);"),
        ("a struct variable's readonly field, the variable replaced", "var old = new int[1]; var s = new Sel(old); s.Step(ref s.Cells[0], new int[1]); return old[0] + \"|\" + s.Cells[0];"),
        ("a readonly field its constructor replaces", "return new Made().Show();"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void APlaceAnotherArgumentMoves_IsTakenWhereItIsWritten(bool annotate) => Same(annotate,
        ("a ref to its index", "var i = 0; var g = new int[3]; Take.Two(ref i, ref g[i]); return string.Join(\",\", g);"),
        ("an out to its index", "var i = 0; var g = new int[3]; Take.Out(out i, out g[i]); return string.Join(\",\", g);"),
        ("a step after it", "var i = 0; var d = new Desk(); d.AddTo(ref d.Line[i], i++); d.AddTo(ref d.Line[i], ++i); return d.Show();"),
        ("two that step", "var i = 0; var d = new Desk(); Take.Two(ref d.Line[i++], ref d.Line[i++]); return d.Show() + i;"),
        ("a value its own step changes", "var i = 1; var d = new Desk(); d.Add(i, ref d.Line[i--]); return d.Show() + i;"),
        ("a value its own code changes", "var i = 1; var d = new Desk(); int Next() => ++i; d.Add(i, ref d.Line[Next()]); return d.Show() + i;"),
        ("a call before it", "return new Desk().AfterCode();"),
        ("a call before an out", "return new Desk().OutAfterCode();"),
        ("a call that gives the receiver", "return new Desk().ReceiverRuns();"),
        ("a call by reference before it", "var d = new Desk(); int Twice(ref int v) { v *= 2; return v; } d.Line[0] = 3; d.Add(Twice(ref d.Line[d.N]), ref d.Line[d.Next()]); return d.Show();"),
        ("params listed after it", "return new Desk().ParamsAfter();"),
        ("params handed whole", "return new Desk().ParamsWhole();"),
        ("params named before it", "return new Desk().ParamsNamed();"),
        ("in a lambda", "return new Desk().InALambda();"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void WhatIsWrittenAfterAReference_RunsBeforeTheMethodReadsIt(bool annotate) => Same(annotate,
        ("an element", "return new Desk().CodeAfter();"),
        ("a field", "return new Desk().CodeAfterAField();"),
        ("a variable", "var i = 1; new Desk().AddTo(ref i, i++); return i;"),
        ("a variable a query steps", "var i = 1; var q = from x in new[] { 1, 2 } select i++; int Of(ref int a, int b) => a * 10 + b; return Of(ref i, q.Count(x => x > 0));"),
        ("an in", "return new Desk().InToo();"));

    /// <summary>The delegate a call names is read before the arguments, as every receiver is: one of them can give the name
    /// another.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void ADelegateAnArgumentReplaces_IsTheOneTheCallNamed(bool annotate) => Same(annotate,
        ("a variable", "var a = new int[2]; var i = 0; Act step = Desk.Adds; int Next() { step = Desk.Sinks; return ++i; } step(Next(), ref a[i]); return string.Join(\",\", a);"),
        ("a variable, after the reference", "var a = new int[2]; Act step = Desk.Adds; int Next() { step = Desk.Sinks; return 3; } step(cell: ref a[0], by: Next()); return string.Join(\",\", a);"),
        ("a field by its name", "return new Desk().OwnHandler();"),
        ("a property of this", "return new Desk().OwnProperty();"),
        ("a field of another object", "var d = new Desk(); d.Handler(d.Swap(), ref d.Line[d.N]); return d.Show();"),
        ("a property of another object", "var d = new Desk(); d.Made(d.Swap(), ref d.Line[d.N]); return d.Show();"),
        ("its Invoke", "var d = new Desk(); d.Handler.Invoke(d.Swap(), ref d.Line[d.N]); return d.Show();"),
        ("its Invoke, where there is one", "var d = new Desk(); d.Handler?.Invoke(d.Swap(), ref d.Line[d.N]); return d.Show();"),
        ("a call's answer", "var d = new Desk(); Act Get() { d.Log += \"g\"; return d.Handler; } Get()(d.Swap(), ref d.Line[d.N]); return d.Show();"),
        ("one nothing replaces", "var d = new Desk(); Act step = Desk.Adds; step(d.Next(), ref d.Line[d.N]); return d.Show();"));

    /// <summary>A <c>!</c> says nothing of the place it follows, so it is taken as one without it is.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void APlaceSaidNotToBeNull_IsTakenAsItIs(bool annotate) => Same(annotate,
        ("a rectangular array's, by an out", "var named = new Dictionary<string, string> { [\"a\"] = \"z\" }; var ns = new string[,] { { \"a\", \"b\" } }; named.TryGetValue(\"a\", out ns[0, 1]!); return ns[0, 1];"),
        ("a rectangular array's, by a ref", "var ns = new string[,] { { \"a\", \"b\" } }; void X(ref string s) { s += \"x\"; } X(ref ns[0, 1]!); X(ref (ns[0, 0]!)); return ns[0, 1] + ns[0, 0];"),
        ("an array's, moved", "var i = 0; var ns = new[] { \"a\", \"b\" }; void X(ref string s) { i++; s += \"x\"; } X(ref ns[i]!); return string.Join(\",\", ns);"),
        ("an array that is not null", "var i = 0; int[]? line = new int[2]; void Up(ref int v) { i++; v++; } Up(ref line![i]); return string.Join(\",\", line);"));

    /// <summary>An item of a tuple is a place inside the one the tuple is in, as a struct's field is.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void ATuplesItem_IsAPlaceInTheTuplesOwn(bool annotate) => Same(annotate,
        ("the method moves", "return new Desk().ItemOfTheMoved();"),
        ("an argument moves", "return new Desk().ItemAfterCode();"),
        ("of a call's answer, once", "return new Desk().ItemOfACall();"),
        ("of a rectangular array's", "return new Desk().ItemOfABoard();"),
        ("shared by another name", "var d = new Desk(); var b = d.Pairs[1]; d.Add(4, ref d.Pairs[d.Next()].A); return b.A + \"|\" + d.Pairs[1].A;"),
        ("nothing moves", "var pair = (A: 1, B: 2); Take.Up(ref pair.B); return pair.A + \"|\" + pair.B;"),
        ("written with an operator", "var i = 0; var a = new (int A, int B)[2, 2]; a[i++, 0].A = 3; a[i++, 0].B += 4; return a[0, 0].A + \"|\" + a[1, 0].B + \"|\" + i;"),
        ("written with an operator, in one dimension", "var i = 0; var a = new (int A, int B)[2]; a[i++].B += 4; a[i++].B++; return a[0].B + \"|\" + a[1].B + \"|\" + i;"));

    /// <summary>
    /// A method that writes its own value runs on a copy where C# gives it one: what a property, a call or an indexer
    /// answers, and what no write goes through. A call that hands a place by reference is written as more than a call, and
    /// ran on the property's own value.
    /// </summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void ACallOnATemporary_LeavesWhatItWasReadFrom(bool annotate) => Same(annotate,
        ("a property's, by in", "return new Yard().OfAProperty();"),
        ("a property's, by in at an index nothing moves", "return new Yard().OfAPropertyStill();"),
        ("a property's, by out", "return new Yard().OfAPropertyOut();"),
        ("a property's, by out into a place", "return new Yard().OfAPropertyOutHeld();"),
        ("a property's, by ref", "return new Yard().OfAPropertyRef();"),
        ("a property's, closed by its type arguments", "return new Yard().OfAPropertyGeneric();"),
        ("a readonly field's", "return new Yard().OfAReadonly();"),
        ("a call's", "return new Yard().OfACall();"),
        ("a foreach variable's", "return new Yard().OfEach();"),
        ("a nullable's", "return new Yard().OfAValue();"),
        ("a list's item", "return new Yard().OfAnItem();"),
        ("an in parameter's", "return new Yard().OfAnIn();"),
        ("a field's own", "return new Yard().OfItsOwn();"));

    /// <summary>A value's own <c>Equals(object)</c> is a method that can write it too, and another strategy writes its
    /// call.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AnEqualsThatWrites_LeavesWhatItWasReadFrom(bool annotate) => Same(annotate,
        ("a property's", "var s = new Shelf(); return s.At.Equals(new Ver(\"a\")) + \"|\" + s.At.Reads;"),
        ("a readonly field's", "var s = new Shelf(); return s.Kept.Equals(new Ver(\"b\")) + \"|\" + s.Kept.Reads;"),
        ("a call's", "var s = new Shelf(); return s.Make().Equals(new Ver(\"a\")) + \"|\" + s.Own.Reads;"),
        ("a foreach variable's", "var all = new[] { new Ver(\"a\") }; var same = false; foreach (var ver in all) same = ver.Equals(new Ver(\"a\")); return same + \"|\" + all[0].Reads;"),
        ("an in parameter's", "return new Shelf().OfAnIn();"),
        ("through a typed one that writes", "var s = new Shelf(); return s.Mark.Equals((object)s.Mark) + \"|\" + s.Mark.Reads;"),
        ("a field's own", "var s = new Shelf(); var held = s.Own; return s.Own.Equals(new Ver(\"a\")) + \"|\" + s.Own.Reads + \"|\" + held.Reads;"));

    /// <summary>What nothing moves is as it was.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void APlaceNothingMoves_IsNamedAgain(bool annotate) => Same(annotate,
        ("in a loop", "var d = new Desk(); for (var i = 0; i < 4; i++) d.Add(i, ref d.Line[i]); return d.Show();"),
        ("read by a lambda", "var i = 1; var d = new Desk(); Func<int> f = () => i; d.Add(f(), ref d.Line[i]); return d.Show();"),
        ("a constant for its index", "const int At = 2; var a = new int[3]; Take.Up(ref a[At]); return string.Join(\",\", a);"),
        ("two elements swapped", "var a = new[] { 1, 2 }; var i = 0; var j = 1; void Swap(ref int x, ref int y) { var t = x; x = y; y = t; } Swap(ref a[i], ref a[j]); return a[0] + \"|\" + a[1];"));

    /// <summary>
    /// A member of a value another name holds: the value the place holds is copied where the member is written, by the
    /// place as it was taken, so the other name keeps what it held (#2561), an element of a rectangular array's included.
    /// </summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AMemberOfAValueTwoNamesHold_IsWrittenInThePlaceAlone(bool annotate) => Same(annotate,
        ("an element an argument before it moves", "return new Desk().SharedAfterCode();"),
        ("an element its own code names", "return new Desk().SharedByCode();"),
        ("one the method itself takes", "return new Desk().SharedAsItRuns();"),
        ("one the receiver of a Deconstruct moves", "return new Desk().SharedByAReceiver();"),
        ("one a call that may not run names", "var a = new Dot[2]; var b = a[1]; Desk? d = new Desk(); d?.Put(4, out a[1].X); Desk? none = null; none?.Add(3, ref a[0].X); return b.X + \"|\" + a[1].X + \"|\" + a[0].X;"),
        ("one a call that may not run moves", "Desk? d = new Desk(); var b = d.Dots[0]; d?.Step(ref d.Dots[d.N].X); return b.X + \"|\" + d!.Dots[0].X + \"|\" + d.Dots[1].X;"),
        ("the last one a call that may not run moves", "Desk? d = new Desk { N = 2 }; var b = d.Dots[2]; d?.Step(ref d.Dots[d.N].X); return b.X + \"|\" + d!.Dots[2].X;"),
        ("a tuple's item a call that may not run moves", "Desk? d = new Desk(); var b = d.Pairs[0]; d?.Step(ref d.Pairs[d.N].B); return b.B + \"|\" + d!.Pairs[0].B + \"|\" + d.Pairs[1].B;"),
        ("a rectangular array's, a call that may not run moves", "Desk? d = new Desk(); var b = d.Board[0, 0]; d?.Step(ref d.Board[d.N, 0].A); return b.A + \"|\" + d!.Board[0, 0].A + \"|\" + d.Board[1, 0].A;"),
        ("one a query's clause moves", "var d = new Desk(); var b = d.Dots[0]; var r = (from i in Enumerable.Range(1, 1) where d.Puts(i, out d.Dots[d.N].X) > 0 orderby i select i).ToList(); return r[0] + \"|\" + b.X + \"|\" + d.Dots[0].X;"),
        ("one a Deconstruct that may not run names", "var a = new Dot[2]; var b = a[1]; Pair? p = new Pair(3, 4); p?.Deconstruct(out a[1].X, out a[1].Y); return b.X + \"|\" + b.Y + \"|\" + a[1].X + a[1].Y;"),
        ("a rectangular array's, by ref", "var g = new Dot[2, 2]; g[0, 1].X = 3; var b = g[0, 1]; Take.Up(ref g[0, 1].X); return b.X + \"|\" + g[0, 1].X + \"|\" + g[0, 0].X;"),
        ("a rectangular array's, by a parse", "var g = new Dot[2, 2]; g[0, 1].X = 3; var b = g[0, 1]; int.TryParse(\"7\", out g[0, 1].X); return b.X + \"|\" + g[0, 1].X;"),
        ("a rectangular array's, twice", "var g = new Dot[2, 2]; var b = g[1, 1]; Take.Out(out g[1, 1].X, out g[1, 1].Y); return b.X + \"|\" + b.Y + \"|\" + g[1, 1].X + g[1, 1].Y;"),
        ("an element an earlier out replaced", "var s = new Dot { X = 9 }; void Both(out Dot d, out int x) { d = s; x = 4; } var i = 0; int At() => i++ * 0; var a = new Dot[1]; Both(out a[At()], out a[At()].X); return s.X + \"|\" + a[0].X + \"|\" + i;"),
        ("a value inside one an earlier out replaced", "var s = new Pen { At = new Dot { X = 9 } }; void Both(out Pen p, out int x) { p = s; x = 4; } Pen a; Both(out a, out a.At.X); return s.At.X + \"|\" + a.At.X;"),
        ("a value an earlier out replaced inside one", "var s = new Dot { X = 9 }; void Both(out int w, out Dot d, out int x) { w = 1; d = s; x = 4; } var a = new Pen(); var b = a; Both(out a.Width, out a.At, out a.At.X); return s.X + \"|\" + a.At.X + \"|\" + b.Width + a.Width;"),
        ("a value's own Deconstruct, into itself in an array", "var turns = new[] { new Turn(1, 2), new Turn(3, 4) }; var i = 0; var old = turns[1]; turns[++i].Deconstruct(Y: out turns[i].X, X: out turns[i].Y); return old + \"|\" + turns[0] + \"|\" + turns[1];"),
        ("a Deconstruct into a rectangular array", "var put = new Put(new Dot { X = 9 }, 4); var g = new Dot[2, 2]; put.Deconstruct(out g[0, 1], out g[0, 1].X); return put.At.X + \"|\" + g[0, 1].X;"));
}
