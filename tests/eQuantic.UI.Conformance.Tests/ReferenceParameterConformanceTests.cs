using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What a call hands by reference, on both sides: the caller's variable. All the body writes, a member or the whole, is in
/// that variable at once, whatever body it is, a method's, a constructor's, a local function's, a lambda's or an
/// extension's over its receiver (#2653).
/// </summary>
public class ReferenceParameterConformanceTests
{
    private const string Types = """
        using System.Collections.Generic;
        public struct Cell { public int Value; }
        public struct Turn
        {
            public int X; public int Y;
            public Turn(int x, int y) { X = x; Y = y; }
            public void Trade(ref Turn other) => Refs.Swap(ref this, ref other);
            public void Whole(Turn other) { int n; (this, n) = (other, 1); }
            public void Flip() => (X, Y) = (Y, X);
            public void Inside(Turn other) { int n; ((this, n), n) = ((other, 1), 2); }
        }
        public struct Box { public Cell In; public int Size; public void Grow() { Refs.Raise(ref In, 3); Refs.Raise(ref this.In, 1); Refs.Mirror(ref Size, ref n); } private static int n; }
        public struct Count
        {
            public int N;
            public static implicit operator int(Count c) => c.N;
            public static Count operator +(Count c, int by) => new Count { N = c.N + by };
            public int Doubled() { int n = this; return n * 2; }
        }
        public record Put(Cell At, int Value);
        public static class Refs
        {
            public static void Swap<T>(ref T x, ref T y) { var held = x; x = y; y = held; }
            public static Cell Exchange(ref Cell x, Cell next) { var old = x; x = next; return old; }
            public static void Bump(ref Cell c) { c.Value += 5; }
            public static void Set(ref Cell c, Put put) { int n; (c, n) = (put.At, 1); c.Value = 5; }
            public static void Replace(ref Cell c, Cell next) { c = next; c.Value++; }
            public static void Seen(ref Cell c, out int n) { n = c.Value; c.Value += 5; }
            public static int Read(ref readonly Cell c) => c.Value;
            public static int Look(in Cell c) => c.Value;
            public static void Twice(ref Cell a, ref Cell b) { a.Value = 5; b.Value++; }
            public static void Mirror(ref int a, ref int b) { a = 3; b += 1; }
            public static int Raise(ref Cell c, int by) { c.Value += by; return c.Value; }
            public static void Over(ref Box b, ref Cell c) { c.Value = 5; b.Size = b.In.Value; }
            public static void Fail(ref Cell c) { c.Value = 5; throw new System.InvalidOperationException(); }
        }
        """;

    /// <summary>A constructor's <c>ref</c> parameter handed on, read, kept and written.</summary>
    [SkippableTheory]
    [InlineData("var a = new Cell { Value = 1 }; var b = new Cell { Value = 2 }; new Swapper(ref a, ref b); return a.Value * 10 + b.Value;")] // 21: handed on to a method that swaps the two
    [InlineData("var cell = new Cell { Value = 1 }; var kept = new Exchanger(ref cell, new Cell { Value = 9 }).Kept; return kept.Value * 10 + cell.Value;")] // 19: the old one kept by what the method answers
    [InlineData("var a = new Turn(1, 2); var b = new Turn(3, 4); a.Trade(ref b); return a.X * 1000 + a.Y * 100 + b.X * 10 + b.Y;")] // 3412: this, handed on
    [InlineData("var pair = (A: 1, B: 2); var told = new Told(ref pair); return told.Joined + told.Woven;")] // read into a text, and into a hole
    [InlineData("var count = new Count { N = 3 }; return new Counted(ref count).Total * 10 + count.Doubled();")] // 36: read through a conversion of its own
    [InlineData("var turn = new Turn(1, 2); var old = turn; new Whole(ref turn, new Turn(3, 4)); return old.X * 10 + turn.X;")] // 13: another name that held the value
    [InlineData("var cell = new Cell { Value = 1 }; var old = cell; new Filler(ref cell); return old.Value * 10 + cell.Value;")] // 15
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cell = put.At; new Filler(ref cell); return put.At.Value * 10 + cell.Value;")] // 15
    [InlineData("var box = new Box { In = new Cell { Value = 1 } }; var old = box; new Filler(ref box.In); return old.In.Value * 10 + box.In.Value;")] // 15: a member of a value another name holds
    [InlineData("var cells = new[] { new Cell { Value = 1 } }; var old = cells[0]; new Filler(ref cells[0]); return old.Value * 10 + cells[0].Value;")] // 15: an element
    [InlineData("var cell = new Cell { Value = 1 }; var old = cell; new Filler(ref (cell)); return old.Value * 10 + cell.Value;")] // 15: in parentheses
    [InlineData("var cell = new Cell { Value = 1 }; new Derived(cell); return cell.Value;")] // 1: a base's, given a parameter that is a value of the constructor's own
    [InlineData("var cell = new Cell { Value = 1 }; new Primary(cell); return cell.Value;")] // 1: by a primary constructor's base clause
    [InlineData("var cell = new Cell { Value = 1 }; var old = cell; new Chained(ref cell); return old.Value * 10 + cell.Value;")] // 15: handed on by a constructor to another of the type
    [InlineData("var cell = new Cell { Value = 1 }; var other = new Cell { Value = 2 }; var k = new Keepers(ref cell, other, true); return k.Picked.Value * 1000 + k.Switched.Value * 100 + k.Listed.Value * 10 + k.Named.Value;")] // 1111: kept through a conditional, a switch, a collection and a pattern
    [InlineData("var cell = new Cell { Value = 1 }; var other = new Cell { Value = 2 }; var k = new Keepers(ref cell, other, false); return k.Picked.Value * 1000 + k.Switched.Value * 100 + k.Listed.Value * 10 + cell.Value;")] // 2217
    [InlineData("var cell = new Cell { Value = 1 }; var next = new Cell { Value = 9 }; new Plain(ref cell, next); return next.Value * 100 + cell.Value;")] // 910: the whole, by a plain assignment, and a step after it
    [InlineData("var count = new Count { N = 3 }; new Adder(ref count, 4); return count.N;")] // 7: by an operator of its own
    [InlineData("var cell = new Cell { Value = 1 }; new Looker(ref cell, new Dictionary<string, Cell> { [\"a\"] = new Cell { Value = 4 } }, \"a\"); return cell.Value;")] // 4: as a lookup's out
    [InlineData("var held = new Dictionary<string, Cell> { [\"a\"] = new Cell { Value = 4 } }; var cell = new Cell { Value = 1 }; new Looker(ref cell, held, \"a\"); cell.Value = 8; return held[\"a\"].Value;")] // 4: and the entry is no part of it
    [InlineData("var cell = new Cell { Value = 1 }; new Looker(ref cell, new Dictionary<string, Cell>(), \"a\"); return cell.Value;")] // 0: a miss
    [InlineData("var cell = new Cell { Value = 1 }; var q = new Queue<Cell>(); q.Enqueue(new Cell { Value = 6 }); new Taker(ref cell, q); return cell.Value;")] // 6: as a queue's
    [InlineData("var box = new Box { In = new Cell { Value = 1 }, Size = 3 }; var whole = new Box { In = new Cell { Value = 2 }, Size = 4 }; new Nested(ref box, whole); return whole.In.Value * 100 + box.In.Value * 10 + box.Size;")] // 254: a value inside the whole it was given
    [InlineData("var at = 1; new Stepper(ref at, 4); return at;")] // 6: a number
    [InlineData("var text = \"a\"; new Joiner(ref text, \"b\"); return text;")] // ab
    [InlineData("var at = 1; new Mirror(ref at, ref at); return at;")] // 4: one variable by two names
    [InlineData("var cell = new Cell { Value = 1 }; new Twice(ref cell, ref cell); return cell.Value;")] // 6
    [InlineData("var cells = new[] { new Cell { Value = 1 }, new Cell { Value = 2 } }; var i = 0; new Filler(ref cells[i++]); return i * 100 + cells[0].Value * 10 + cells[1].Value;")] // 152: its place taken once
    [InlineData("var cell = new Cell { Value = 1 }; return new Rooted(cell).Seen * 10 + cell.Value;")] // 551: a value's parameter handed to another of the type
    [InlineData("return new Ranked(3).Seen;")] // one the chain steps, and the body reads
    [InlineData("var n = 3; return new Ranked(n).Seen * 10 + new Ranked(n, 1).Seen + n;")] // and the caller keeps its own
    [InlineData("var cell = new Cell { Value = 1 }; new Extended(ref cell); return cell.Value;")] // 5: the receiver of an extension
    [InlineData("var cell = new Cell { Value = 1 }; return new Seer(ref cell).Seen * 10 + new Seer(in cell).Seen;")] // 11: one that is only read
    [InlineData("var self = new Self { X = 1 }; var old = self; self.Go(); return old.X * 10 + self.X;")] // 14: this, by ref
    [InlineData("var self = new Self { X = 1 }; self.Again(); return self.X;")] // 4: and by out
    [InlineData("return new Looked(new Cell { Value = 3 }).Seen;")] // 63: an extension's receiver, among the arguments of the base
    [InlineData("return new LookedPrimary(new Cell { Value = 3 }).Seen;")] // 6: of a primary constructor's base clause
    [InlineData("return new Rooked(new Cell { Value = 3 }).Seen;")] // 613: and of another constructor of the type
    public void AConstructorsRef_IsTheCallersValue(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types + """

            public class Filler { public Filler(ref Cell c) { c.Value = 5; } }
            public class Derived : Filler { public Derived(Cell c) : base(ref c) { } }
            public class Primary(Cell c) : Filler(ref c) { }
            public class Chained { public Chained(ref Cell c, int to) { c.Value = to; } public Chained(ref Cell c) : this(ref c, 5) { } }
            public class Swapper { public Swapper(ref Cell a, ref Cell b) { Refs.Swap(ref a, ref b); } }
            public class Exchanger { public Cell Kept; public Exchanger(ref Cell c, Cell next) { Kept = Refs.Exchange(ref c, next); } }
            public class Told { public string Joined; public string Woven; public Told(ref (int A, int B) p) { Joined = "at " + p; Woven = $"at {p}"; } }
            public class Counted { public int Total; public Counted(ref Count c) { int n = c; Total = n; } }
            public class Whole { public Whole(ref Turn t, Turn next) { t = next; } }
            public class Keepers
            {
                public Cell Picked; public Cell Switched; public Cell Listed; public Cell Named;
                public Keepers(ref Cell c, Cell next, bool own)
                {
                    Picked = own ? c : next;
                    Switched = own switch { true => c, _ => next };
                    Cell[] all = [own ? c : next];
                    if (c is var held) Named = held;
                    c.Value = 7;
                    Listed = all[0];
                }
            }
            public class Plain { public Plain(ref Cell c, Cell next) { c = next; c.Value++; } }
            public class Adder { public Adder(ref Count c, int by) { c += by; } }
            public class Looker { public Looker(ref Cell c, Dictionary<string, Cell> all, string key) { all.TryGetValue(key, out c); } }
            public class Taker { public Taker(ref Cell c, Queue<Cell> all) { all.TryDequeue(out c); } }
            public class Nested { public Nested(ref Box b, Box whole) { b = whole; b.In.Value = 5; } }
            public class Stepper { public Stepper(ref int n, int by) { n += by; n++; } }
            public class Joiner { public Joiner(ref string text, string more) { text += more; } }
            public class Mirror { public Mirror(ref int a, ref int b) { a = 3; b += 1; } }
            public class Twice { public Twice(ref Cell a, ref Cell b) { a.Value = 5; b.Value++; } }
            public class Rooted { public int Seen; public Rooted(ref Cell c, int to) { c.Value = to; Seen = c.Value; } public Rooted(Cell c) : this(ref c, 5) { Seen = Seen * 10 + c.Value; } }
            public class Ranked { public int Seen; public Ranked(int a, int b) { Seen = a * 10 + b; } public Ranked(int n) : this(n++, n++) { Seen = Seen * 100 + n * 10 + n; n++; Seen += n; } }
            public class Extended { public Extended(ref Cell c) { c.More(4); } }
            public static class Mores { public static void More(this ref Cell c, int by) { c.Value += by; } }
            public class Seer { public int Seen; public Seer(ref readonly Cell c) { Seen = c.Value; } }
            public struct Self { public int X; public void Go() { new Wrote(ref this); } public void Again() { new Began(out this); } }
            public class Wrote { public Wrote(ref Self s) { s.X = 4; } }
            public class Began { public Began(out Self s) { s = default; s.X = 4; } }
            public static class Looks { extension(ref Cell c) { public int Twofold() => c.Value * 2; } }
            public class Seen1 { public int Seen; public Seen1(int seen) { Seen = seen; } }
            public class Looked : Seen1 { public Looked(Cell c) : base(c.Twofold()) { Seen = Seen * 10 + c.Value; } }
            public class LookedPrimary(Cell c) : Seen1(c.Twofold()) { public int Own = 1; }
            public class Rooked { public int Seen; public Rooked(int a, int b) { Seen = a * 10 + b; } public Rooked(Cell c) : this(c.Twofold(), 1) { Seen = Seen * 10 + c.Value; } }
            """, typeAnnotations: false, ("it", statements));
    }

    /// <summary>What a <c>: this(…)</c> writes, holds in a lambda or declares is the variable the constructor's own body
    /// has.</summary>
    [SkippableTheory]
    [InlineData("return new Held(1).Seen;")] // 19: a lambda of the chain, over a parameter the chain steps
    [InlineData("return new Kept(1).Seen;")] // 9: over one the body alone writes
    [InlineData("var cell = new Cell { Value = 1 }; return new KeptCell(cell).Seen * 10 + cell.Value;")] // 91: a member of one, and the caller keeps its own
    [InlineData("return new Outs(\"a\").Seen;")] // 105: a variable the chain declares
    [InlineData("return new Outs(\"a\", true, 3).Seen;")] // 8: and with a body that returns early
    public void AChainAndItsBody_HaveOneVariable(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types + """

            public class Held
            {
                public int Seen; public System.Func<int> Read;
                public Held(System.Func<int> read, int seen) { Read = read; Seen = seen; }
                public Held(int n) : this(() => n, n++) { n = 9; Seen = Seen * 10 + Read(); }
            }
            public class Kept
            {
                public int Seen; public System.Func<int> Read;
                public Kept(System.Func<int> read, bool now) { Read = read; }
                public Kept(int n) : this(() => n, true) { n = 9; Seen = Read(); }
            }
            public class KeptCell
            {
                public int Seen; public System.Func<int> Read;
                public KeptCell(System.Func<int> read, bool now) { Read = read; }
                public KeptCell(Cell c) : this(() => c.Value, true) { c.Value = 9; Seen = Read(); }
            }
            public class Outs
            {
                public int Seen;
                public Outs(out int n, int to) { n = to; Seen = 100; }
                public Outs(string text) : this(out var q, 5) { Seen += q; }
                public Outs(string text, bool now, int by) : this(out var own, by) { Seen = own + 5; if (now) return; Seen = 0; }
            }
            """, typeAnnotations: false, ("it", statements));
    }

    /// <summary>A constructor's <c>out</c>, which starts as its type's zero whatever the caller's variable held.</summary>
    [SkippableTheory]
    [InlineData("Cell cell; new Maker(out cell); return cell.Value;")] // 3
    [InlineData("new Maker(out Cell cell); return cell.Value;")] // 3
    [InlineData("new Maker(out var cell); return cell.Value;")] // 3
    [InlineData("var cell = new Cell { Value = 1 }; var old = cell; new Maker(out cell); return old.Value * 10 + cell.Value;")] // 13: another name that held the value
    [InlineData("var next = new Cell { Value = 1 }; new Given(out var cell, next); return next.Value * 10 + cell.Value;")] // 12: assigned whole, and stepped after it
    [InlineData("var box = new Box { In = new Cell { Value = 1 } }; var old = box; new Maker(out box.In); return old.In.Value * 10 + box.In.Value;")] // 13
    [InlineData("var cells = new Cell[2]; new Maker(out cells[1]); return cells[0].Value * 10 + cells[1].Value;")] // 3
    [InlineData("return new Maker(out _).Done;")] // 1: a discard
    [InlineData("new PairMaker(out var pair); return pair.A * 10 + pair.B;")] // 12
    [InlineData("new Passing(out var cell); return cell.Value;")] // 3: handed on by a constructor to its base's
    [InlineData("new Reused(out var cell); return cell.Value;")] // 3: and to a method, which hands it back
    [InlineData("new Reader(\"abc\", out var length); return length;")] // 3: a number
    [InlineData("var at = 7; new Reader(\"abc\", out at); return at;")] // 3
    [InlineData("var cell = new Cell { Value = 4 }; return new Both(out cell, ref cell).Seen * 10 + cell.Value;")] // 77: one variable, by out and by ref
    [InlineData("var pair = (A: 0, B: 0); return new Pairs(out pair, ref pair).Seen * 10 + pair.A;")] // 77
    [InlineData("return new Reached(out Reached.At).Seen * 10 + Reached.At.Value;")] // 77: a static the body reaches by its name too
    public void AConstructorsOut_FillsTheCallersVariable(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types + """

            public class Maker { public int Done = 1; public Maker(out Cell c) { c.Value = 3; } }
            public class Given { public Given(out Cell c, Cell next) { c = next; c.Value++; } }
            public class PairMaker { public PairMaker(out (int A, int B) p) { p.A = 1; p.B = 2; } }
            public class Passing : Maker { public Passing(out Cell c) : base(out c) { } }
            public class Reused { public Reused(out Cell c) { Fill(out c); } static void Fill(out Cell x) { x.Value = 3; } }
            public class Reader { public Reader(string text, out int length) { length = text.Length; } }
            public class Both { public int Seen; public Both(out Cell a, ref Cell b) { a = default; b.Value = 7; Seen = a.Value; } }
            public class Pairs { public int Seen; public Pairs(out (int A, int B) a, ref (int A, int B) b) { a = (1, 2); b.A = 7; Seen = a.A; } }
            public class Reached { public static Cell At; public int Seen; public Reached(out Cell c) { c = default; At.Value = 7; Seen = c.Value; } }
            """, typeAnnotations: false, ("it", statements));
    }

    /// <summary>A method's <c>ref</c> and <c>out</c>, and those of a local function, a lambda and a delegate: the caller's
    /// variable, whichever name it is reached by while the body runs, and no part of the value another name holds.</summary>
    [SkippableTheory]
    [InlineData("var cell = new Cell { Value = 1 }; var old = cell; Refs.Bump(ref cell); return old.Value * 10 + cell.Value;")] // 16
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cell = new Cell(); Refs.Set(ref cell, put); return put.At.Value * 10 + cell.Value;")] // 15: written after a deconstruction gave it another's
    [InlineData("var next = new Cell { Value = 1 }; var cell = new Cell(); Refs.Replace(ref cell, next); return next.Value * 10 + cell.Value;")] // 12: after an assignment did
    [InlineData("var cells = new[] { new Cell { Value = 1 } }; var old = cells[0]; Refs.Bump(ref cells[0]); return old.Value * 10 + cells[0].Value;")] // 16
    [InlineData("var put = new Put(new Cell { Value = 1 }, 5); var cell = new Cell(); put.Deconstruct(out cell, out (cell.Value)); return put.At.Value * 10 + cell.Value;")] // 15: an out in parentheses
    [InlineData("var bump = (ref Cell c) => { c.Value += 5; }; var cell = new Cell { Value = 1 }; var old = cell; bump(ref cell); return old.Value * 10 + cell.Value;")] // 16: a lambda's
    [InlineData("void Bump(ref Cell c) { c.Value += 5; } var cell = new Cell { Value = 1 }; var old = cell; Bump(ref cell); return old.Value * 10 + cell.Value;")] // 16: a local function's
    [InlineData("Handed f = (ref Cell x, out int seen) => { seen = x.Value; x.Value += 5; }; var cell = new Cell { Value = 1 }; f(ref cell, out var n); return n * 10 + cell.Value;")] // 16: a lambda's, whose parameters are not named as the delegate's
    [InlineData("Handed f = Refs.Seen; var cell = new Cell { Value = 1 }; f(ref cell, out var n); return n * 10 + cell.Value;")] // 16: nor a method's a delegate is made from
    [InlineData("Base it = new Over(); var cell = new Cell { Value = 1 }; it.Move(ref cell, out var n); return n * 10 + cell.Value;")] // 16: nor an override's
    [InlineData("IMover it = new Mover(); var cell = new Cell { Value = 1 }; it.Move(ref cell, out var n); return n * 10 + cell.Value;")] // 16: nor an interface's
    [InlineData("var it = new Mover(); var cell = new Cell { Value = 1 }; it.Move(ref cell, out var n); return n * 10 + cell.Value;")] // 16
    [InlineData("Handed f = new Over().Move; var cell = new Cell { Value = 1 }; f(ref cell, out var n); return n * 10 + cell.Value;")] // 16: a delegate made from an override with names of its own
    [InlineData("var cell = new Cell { Value = 1 }; return Refs.Read(ref cell) * 10 + Refs.Read(in cell);")] // 11: one that is only read
    [InlineData("var cell = new Cell { Value = 1 }; Refs.Twice(ref cell, ref cell); return cell.Value;")] // 6: one variable by two names
    [InlineData("var n = 1; Refs.Mirror(ref n, ref n); return n;")] // 4: a number
    [InlineData("var box = new Box { In = new Cell { Value = 1 } }; Refs.Over(ref box, ref box.In); return box.Size * 10 + box.In.Value;")] // 55: a value, and a member of it
    [InlineData("Shared.At = new Cell { Value = 1 }; Shared.Bump(ref Shared.At); return Shared.Seen * 10 + Shared.At.Value;")] // 66: a static the body reads by its own name
    [InlineData("var kept = new Cell { Value = 4 }; int Add(ref Cell c) { c.Value++; return kept.Value; } return Add(ref kept) * 10 + kept.Value;")] // 55: a local the function captures
    [InlineData("var cell = new Cell { Value = 1 }; Refs.Raise(ref cell, Refs.Raise(ref cell, 2)); return cell.Value;")] // 6: handed again by a later argument
    [InlineData("var cell = new Cell { Value = 1 }; Refs.Raise(ref cell, cell.Value = 5); return cell.Value;")] // 10: and written by one
    [InlineData("var cell = new Cell { Value = 1 }; try { Refs.Fail(ref cell); } catch (System.InvalidOperationException) { } return cell.Value;")] // 5: by a body that throws after it
    [InlineData("var cell = new Cell { Value = 3 }; return Refs.Look(ref cell) * 10 + cell.Value;")] // 33: handed by ref to an in
    [InlineData("Raised f = Refs.Read; var cell = new Cell { Value = 3 }; return f(ref cell) * 10 + cell.Value;")] // 33: a method that only reads it, held by a delegate over ref
    [InlineData("Handed g = Refs.Seen; var f = new Handed(g); var cell = new Cell { Value = 1 }; f(ref cell, out var n); return n * 10 + cell.Value;")] // 16: a delegate made over another
    [InlineData("Handed g = null!; try { var f = new Handed(g); return \"made\"; } catch (System.ArgumentException) { return \"null\"; }")] // null: over a null one
    [InlineData("Pairing f = (ref int _, ref int _) => { }; int a = 1, b = 2; f(ref a, ref b); return a * 10 + b;")] // 12: two discards
    [InlineData("Reading read = int.TryParse; return (read(\"42\", out var n) ? n : 0) + (read(\"x\", out var m) ? 1 : m);")] // 42: a method of the platform's
    [InlineData("var box = new Box { In = new Cell { Value = 1 } }; var old = box; box.Grow(); return old.In.Value * 100 + box.In.Value * 10 + box.Size;")] // 153: members of this, named with it and without
    [InlineData("IMover it = new Inherits(); var cell = new Cell { Value = 1 }; it.Move(ref cell, out var n); return n * 10 + cell.Value;")] // 16: an interface answered by an inherited method
    [InlineData("SpanReading read = System.TimeSpan.TryParse; return (read(\"00:00:05\", out var t) ? t.TotalSeconds : 0) + (read(\"x\", out var u) ? 100 : u.TotalSeconds);")] // 5: one the browser has no name for
    [InlineData("var q = new Queue<int>(); q.Enqueue(7); Taking take = q.TryDequeue; return (take(out var n) ? n : 0) * 100 + (take(out var m) ? 10 : m) + q.Count;")] // 700: a collection's
    [InlineData("Parts take = new Pair(1, 2).Deconstruct; take(out var a, out var b); return a * 10 + b;")] // 12: the one a record is given
    [InlineData("Ordered it = new Swapped(); it.Read(out var a, out var b); return a * 10 + b;")] // 12: an override that names one as the base names the other
    [InlineData("var cell = new Cell { Value = 1 }; var old = cell; IBumps.Bump(ref cell, out var n); return n * 100 + old.Value * 10 + cell.Value;")] // 116: a static of an interface
    public void AMethodsRef_IsTheCallersVariable(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types + """

            public delegate void Handed(ref Cell cell, out int before);
            public delegate int Raised(ref Cell cell);
            public delegate void Pairing(ref int a, ref int b);
            public delegate bool Reading(string text, out int value);
            public delegate bool SpanReading(string text, out System.TimeSpan value);
            public delegate bool Taking(out int value);
            public delegate void Parts(out int a, out int b);
            public record Pair(int A, int B);
            public abstract class Ordered { public abstract void Read(out int first, out int second); }
            public class Swapped : Ordered { public override void Read(out int second, out int first) { second = 1; first = 2; } }
            public static class Shared { public static Cell At; public static int Seen; public static void Bump(ref Cell c) { c.Value += 5; Seen = At.Value; } }
            public class Moves { public void Move(ref Cell x, out int y) { y = x.Value; x.Value += 5; } }
            public class Inherits : Moves, IMover { }
            public interface IBumps { static void Bump(ref Cell c, out int before) { before = c.Value; c.Value += 5; } }
            public abstract class Base { public abstract void Move(ref Cell c, out int n); }
            public class Over : Base { public override void Move(ref Cell cell, out int seen) { seen = cell.Value; cell.Value += 5; } }
            public interface IMover { void Move(ref Cell c, out int n); }
            public class Mover : IMover { public void Move(ref Cell cell, out int seen) { seen = cell.Value; cell.Value += 5; } }
            """, typeAnnotations: false, ("it", statements));
    }

    /// <summary>A method of a struct that writes the value it is called on by a deconstruction, or by a lookup's out, which
    /// the variable is given a copy for as for any other write.</summary>
    [SkippableTheory]
    [InlineData("var a = new Turn(1, 2); var old = a; a.Whole(new Turn(3, 4)); return old.X * 10 + a.X;")] // 13
    [InlineData("var a = new Turn(1, 2); var old = a; a.Flip(); return old.X * 1000 + old.Y * 100 + a.X * 10 + a.Y;")] // 1221
    [InlineData("var a = new Turn(1, 2); var old = a; a.Inside(new Turn(3, 4)); return old.X * 10 + a.X;")] // 13: nested
    [InlineData("var a = new Seat { At = 1 }; var old = a; a.Found(new Dictionary<string, Seat> { [\"k\"] = new Seat { At = 5 } }, \"k\"); return old.At * 10 + a.At;")] // 15
    [InlineData("var all = new Dictionary<string, Seat> { [\"k\"] = new Seat { At = 5 } }; var a = new Seat { At = 1 }; a.Found(all, \"k\"); a.At = 9; return all[\"k\"].At * 10 + a.At;")] // 59
    public void AStructsMethodThatWritesItWhole_ChangesNoOtherName(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types + """

            public struct Seat { public int At; public bool Found(Dictionary<string, Seat> all, string key) => all.TryGetValue(key, out this); }
            """, typeAnnotations: false, ("it", statements));
    }

    /// <summary>The receiver of an extension over <c>ref</c>, written as an argument of the call or before its name.</summary>
    [SkippableTheory]
    [InlineData("var cell = put.At; cell.Take(new Cell { Value = 9 }); return put.At.Value * 10 + cell.Value;")] // 19: another name that held the value
    [InlineData("var cell = put.At; cell.Add(4); return put.At.Value * 10 + cell.Value;")] // 15
    [InlineData("var cell = put.At; var before = cell.Bump(); return before * 100 + put.At.Value * 10 + cell.Value;")] // 116: one that answers
    [InlineData("var cell = put.At; var before = Cells.Bump(ref cell); return before * 100 + put.At.Value * 10 + cell.Value;")] // 116: called by its class's name
    [InlineData("var cell = put.At; cell.Read(out var n); return n * 100 + put.At.Value * 10 + cell.Value;")] // 116: beside an out
    [InlineData("var n = 1; var before = n.Step(); return before * 10 + n;")] // 12: over a number
    [InlineData("var cell = put.At; cell.Given(new Cell { Value = 9 }); return put.At.Value * 10 + cell.Value;")] // 19: an extension block's
    [InlineData("var cell = put.At; var before = cell.Taken(); return before * 100 + put.At.Value * 10 + cell.Value;")] // 116
    [InlineData("var box = new Box { In = put.At }; var old = box; box.In.Add(4); return old.In.Value * 100 + put.At.Value * 10 + box.In.Value;")] // 115: over a member of a value
    [InlineData("var cells = new[] { put.At }; cells[0].Add(4); return put.At.Value * 10 + cells[0].Value;")] // 15
    [InlineData("var cell = put.At; (cell).Add(4); return put.At.Value * 10 + cell.Value;")] // 15: in parentheses
    [InlineData("var cells = new[] { put.At, new Cell { Value = 2 } }; var i = 0; cells[i++].Add(4); return i * 1000 + put.At.Value * 100 + cells[0].Value * 10 + cells[1].Value;")] // 1152: its place taken once
    [InlineData("var turn = new Turned { X = 1 }; var old = turn; turn.Grow(); return old.X * 10 + turn.X;")] // 13: over this
    [InlineData("var cell = put.At; var steps = new List<int> { 1, 2 }; steps.ForEach(by => cell.Add(by)); return put.At.Value * 10 + cell.Value;")] // 14: in a lambda
    [InlineData("var cell = put.At; return cell.Bump() + cell.Bump() * 10 + cell.Value * 100;")] // 1161: twice in an expression
    [InlineData("var cell = put.At; return cell.Doubled * 10 + cell.Value;")] // 21: a property of the block that only reads
    [InlineData("var cell = put.At; return cell.Stepped * 100 + put.At.Value * 10 + cell.Value;")] // 212: and one that writes
    [InlineData("var cell = put.At; return cell[3] * 100 + put.At.Value * 10 + cell.Value;")] // 414: and an indexer
    [InlineData("return Cell.One() * 10 + Cell.Made().Value + Cell.Two;")] // 48: static members of the block, which take none
    [InlineData("var cell = put.At; cell.Merge(ref cell); return cell.Value;")] // 12: the receiver, handed as an argument too
    [InlineData("var cell = put.At; cell.Add(cell.Bump()); return cell.Value;")] // 7: called again by an argument
    [InlineData("var n = 1; n.Plus(n.Step()); return n;")] // 3
    public void TheReceiverOfAnExtensionOverRef_IsTheCallersVariable(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types + """

            public static class Cells
            {
                public static void Take(this ref Cell c, Cell next) { c = next; }
                public static void Add(this ref Cell c, int by) { c.Value += by; }
                public static int Bump(this ref Cell c) { var before = c.Value; c.Value += 5; return before; }
                public static void Read(this ref Cell c, out int n) { n = c.Value; c.Value += 5; }
                public static int Step(this ref int n) => n++;
                extension(ref Cell c)
                {
                    public void Given(Cell next) { c = next; }
                    public int Taken() { var before = c.Value; c.Value += 5; return before; }
                    public int Doubled => c.Value * 2;
                    public int Stepped { get { c.Value++; return c.Value; } }
                    public int this[int by] { get { c.Value += by; return c.Value; } }
                    public static int One() => 4;
                    public static Cell Made() => new Cell { Value = 6 };
                    public static int Two => 2;
                }
                public static void Grown(this ref Turned t, int by) { t.X += by; }
                public static void Merge(this ref Cell c, ref Cell d) { c.Value += 1; d.Value += 10; }
                public static int Plus(this ref int n, int by) => n += by;
            }
            public struct Turned { public int X; public void Grow() { this.Grown(2); } }
            """, typeAnnotations: false, ("it", "var put = new Put(new Cell { Value = 1 }, 5); " + statements));
    }

    /// <summary>A text added to a variable a reference names, which starts from the empty text where that holds none (#2665),
    /// and a write behind a guard over one, whose value is given a copy first.</summary>
    [SkippableTheory]
    [InlineData("string? s = null; Lent.Add(ref s); Lent.Add(ref s); return s;")] // aa
    [InlineData("string? s = \"x\"; Lent.Clear(ref s); s += \"a\"; return s;")] // a
    [InlineData("string? s = \"x\"; Action clear = () => Lent.Clear(ref s); clear(); s += \"a\"; return s;")] // a: by a lambda that keeps it
    [InlineData("var held = new Held(); Lent.Add(ref held.Name); held.Name += 1; return held.Name;")] // a1
    [InlineData("var names = new string?[1]; Lent.Add(ref names[0]); return names[0] + names.Length;")] // a1
    [InlineData("Held? held = new Held { In = new Cell { Value = 1 } }; var old = held.In; Lent.Set(ref held, 5); return old.Value * 10 + held!.In.Value;")] // 15
    [InlineData("Held? held = null; Lent.Set(ref held, 5); return held is null ? 1 : 2;")] // 1
    [InlineData("Cell[]? cells = new[] { new Cell { Value = 1 }, new Cell { Value = 2 } }; var old = cells[0]; var at = 0; Lent.Step(ref cells, ref at); return old.Value * 1000 + cells![0].Value * 100 + cells[1].Value * 10 + at;")] // 1521: an index read once
    public void ATextAddedToAReference_AndAWriteBehindAGuardOverOne_AreReached(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet("using System;\n" + Types + """

            public class Held { public string? Name; public Cell In; }
            public static class Lent
            {
                public static void Add(ref string? text) { text += "a"; }
                public static void Clear(ref string? text) { text = null; }
                public static void Set(ref Held? held, int value) { held?.In.Value = value; }
                public static void Step(ref Cell[]? cells, ref int at) { cells?[at++].Value = 5; }
            }
            """, typeAnnotations: false, ("it", statements));
    }

    /// <summary>Two reads that threw beside these: a property of the base's, whose value this object keeps, and a local a
    /// section of a switch declares and another fills.</summary>
    [SkippableTheory]
    [InlineData("return new Low().Up();")] // 45
    [InlineData("int At(int n) { switch (n) { case 1: Cell c; c.Value = 1; return c.Value; case 2: c.Value = 5; return c.Value; default: return 0; } } return At(1) * 10 + At(2);")] // 15
    [InlineData("int At(int n) { switch (n) { case 1: int c = 1; return c; case 2: c = 5; return c; default: return 0; } } return At(1) * 10 + At(2);")] // 15
    [InlineData("int At(object n) { switch (n) { case int: int c = 1; return c; case string s: c = s.Length; return c; default: return 0; } } return At(1) * 10 + At(\"abc\");")] // 13: of a switch over patterns
    [InlineData("int At(int n) { switch (n) { case 1: var (a, b) = (3, 4); return a * 10 + b; case 2: a = 5; b = 6; return a * 10 + b; default: return 0; } } return At(1) * 100 + At(2);")] // 3456: two a deconstruction declares
    [InlineData("int At(object n) { switch (n) { case int: var (a, b) = new Put(new Cell { Value = 3 }, 4); return a.Value * 10 + b; case string s: a = new Cell { Value = s.Length }; b = 6; return a.Value * 10 + b; default: return 0; } } return At(1) * 100 + At(\"abc\");")] // 3436: of a record
    [InlineData("int At(int n) { switch (n) { case 1: const int c = 4; return c; case 2: return c + 1; default: return 0; } } return At(1) * 10 + At(2);")] // 45: a constant
    [InlineData("int At(int n) { switch (n) { case 1: int by = n; return Up(); int Up() => by + 1; case 2: by = 7; return Up(); default: return 0; } } return At(1) * 10 + At(2);")] // 28: a function, and the local it names
    public void AMemberOfTheBaseAndALocalOfASwitch_AreReached(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types + """

            public class High { public int Level { get; set; } = 4; }
            public class Low : High { public int Up() { var before = base.Level; base.Level = 5; return before * 10 + base.Level; } }
            """, typeAnnotations: false, ("it", statements));
    }

    /// <summary>
    /// A component's constructor, where the one it chains to or its base takes a reference: the chain is read before the
    /// instance is made (#2772), where the caller's own variable is what the reference names, and what an initializer hands
    /// is the parameter the instance holds.
    /// </summary>
    private const string Components = """
        using System;
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Web;

        public struct Cell { public int Value; public void Up() => Value++; }
        public static class Shared { public static int At = 1; public static int Bump(ref int n) => n += 10; public static int Seen(in int n) => n; }

        public sealed class Counted : StatelessComponent
        {
            public string Shown = "";
            private Counted(ref int at, int by) { at += by; Shown = "r" + at; }
            public Counted(int by, string end, bool _) : this(ref Shared.At, by) { Shown += "|" + by + end; }
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }
        public sealed class Worded : StatelessComponent
        {
            public string Shown = "";
            private Worded(ref string text) { text += "!"; Shown = text; }
            public Worded(string text, int n) : this(ref text) { Shown += "|" + text + n; }
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }
        public sealed class Rooted : StatefulComponent
        {
            public string Shown = "";
            private int _seen = Shared.At;
            private Rooted(ref Cell cell, int by) { cell.Value += by; cell.Up(); Shown += "c" + cell.Value + _seen; }
            public Rooted(Cell cell, int by, bool deep) : this(ref cell, 5) { Shown += "|" + cell.Value + by; }
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }
        public sealed class Handed : StatelessComponent
        {
            public string Shown = "";
            private Handed(ref int at, in Cell cell) { at += cell.Value; Shown = "h" + at + cell.Value; }
            public Handed(ref int at, in Cell cell, string end) : this(ref at, in cell) { at++; Shown += end + at + cell.Value; }
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }
        public sealed class Given : StatelessComponent
        {
            public string Shown = "";
            private Given(out int given) { given = 7; Shown = "o" + given; }
            public Given(out int given, string end) : this(out given) { given++; Shown += end + given; }
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }
        public sealed class Local : StatelessComponent
        {
            public string Shown = "";
            private Local(out int given, int by) { given = by * 2; Shown = "l" + given; }
            public Local(int by, string end, int more) : this(out var given, by) { Shown += end + given + more; given++; Shown += given; }
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }

        public abstract class Based : StatelessComponent
        {
            public string Shown = "";
            protected Based(ref int at) { at++; Shown = "b" + at; }
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }
        public sealed class Derived : Based { public Derived(int n) : base(ref n) { Shown += "|" + n; } }
        public sealed class Below : Based { private int _n = Shared.At; public Below(int n, string end) : base(ref n) { Shown += end + n + _n; } }
        public sealed class Primary(int n) : Based(ref Shared.At) { public string All => Shown + n; }
        public sealed class Own(int n) : Based(ref n) { public string All => Shown + n; }
        public sealed class Bumped(int n) : StatelessComponent
        {
            private readonly int _at = Shared.Bump(ref n);
            private readonly int _seen = Shared.Seen(in n);
            public string Shown => _at + "|" + n + _seen;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }
        public sealed class Once(int n) : StatelessComponent
        {
            private readonly int _at = Shared.Bump(ref n);
            private readonly int _after = n;
            public string Shown => _at + "|" + _after;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }
        public sealed class ByRef(ref int n) : StatelessComponent
        {
            private readonly int _at = Shared.Bump(ref n);
            private readonly int _after = n++;
            public string Shown => _at + "|" + _after;
            public override VisualNode Build(ComponentContext context) => new Text(Shown);
        }
        public sealed class Tagged(ref string id) : HtmlElement
        {
            public int Length { get; } = id.Length;
            public override HtmlNode Render() => new HtmlNode { Tag = "div" };
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AComponentsConstructor_HandsAReferenceOn(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Components, typeAnnotations,
            ("a static by reference through a chain", "Shared.At = 1; var c = new Counted(4, \"e\", true); return c.Shown + Shared.At;"),
            ("a parameter by reference through a chain", "var s = \"a\"; var c = new Worded(s, 2); return c.Shown + s;"),
            ("a value by reference through a chain", "Shared.At = 1; var a = new Cell { Value = 2 }; var c = new Rooted(a, 3, true); return c.Shown + a.Value;"),
            ("a caller's references handed on", "var n = 3; var cell = new Cell { Value = 4 }; var c = new Handed(ref n, in cell, \"e\"); return c.Shown + n;"),
            ("an out handed on", "var c = new Given(out var given, \"e\"); return c.Shown + given;"),
            ("an out of its own", "return new Local(3, \"e\", 4).Shown;"),
            ("a parameter by reference to a base", "var n = 3; var c = new Derived(n); return c.Shown + n;"),
            ("a parameter by reference to a base over an initializer", "Shared.At = 1; var n = 3; var c = new Below(n, \"e\"); return c.Shown + n;"),
            ("a static by reference to a base's clause", "Shared.At = 1; var c = new Primary(4); return c.All + Shared.At;"),
            ("a primary parameter by reference to a base's clause", "var n = 4; var c = new Own(n); return c.All + n;"),
            ("a primary parameter an initializer hands by reference", "var n = 3; var c = new Bumped(n); return c.Shown + n;"),
            ("one only initializers read", "var n = 3; var c = new Once(n); return c.Shown + n;"),
            ("a primary parameter by reference", "var n = 3; var c = new ByRef(ref n); return c.Shown + n;"),
            ("an element's, of the name of a member it inherits", "var s = \"abc\"; var c = new Tagged(ref s); return c.Length + (c.Id ?? \"none\");"));
}
