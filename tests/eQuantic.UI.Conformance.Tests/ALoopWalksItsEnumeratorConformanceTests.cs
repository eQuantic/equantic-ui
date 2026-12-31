using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A loop walks what the enumerator C# binds answers, on both sides: one an extension gives a type that has none (#3373), and the items
/// of an async iterator as each is yielded (#2889).
/// </summary>
public class ALoopWalksItsEnumeratorConformanceTests
{
    private const string Extended = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;
        public class Deck { public int Size = 3; public string Said = ""; }
        public class Marked : Deck { }
        public struct Case { public int Size; }
        public interface IHand { int Size { get; } }
        public class Hand : IHand { public int Size => 2; }
        public class Shelf { public int From = 1; }
        public class Pairs { public int Size = 2; }
        public class Open : IEnumerable<int> {
            IEnumerator<int> IEnumerable<int>.GetEnumerator() { yield return 7; }
            IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<int>)this).GetEnumerator();
        }
        public class Cursor(Deck deck) {
            private int _at;
            public int Current => _at * 10;
            public bool MoveNext() => ++_at <= deck.Size;
        }
        public class Closing(Shelf shelf) : IEnumerator<int> {
            public static string Said = "";
            private int _at;
            public int Current => shelf.From + _at;
            object IEnumerator.Current => Current;
            public bool MoveNext() => ++_at < 4;
            public void Reset() => _at = 0;
            public void Dispose() => Said += "closed";
        }
        public static class Decks { public static Cursor GetEnumerator(this Deck deck) { deck.Said += "asked"; return new Cursor(deck); } }
        public static class Cases { public static IEnumerator<int> GetEnumerator(this Case box) { for (var i = 0; i < box.Size; i++) yield return i; box.Size = 9; } }
        public static class Hands { public static IEnumerator<string> GetEnumerator(this IHand hand, string mark = "h") { for (var i = 0; i < hand.Size; i++) yield return mark + i; } }
        public static class Paired { public static IEnumerator<(int, string)> GetEnumerator(this Pairs pairs) { for (var i = 0; i < pairs.Size; i++) yield return (i, "p" + i); } }
        public static class Shelves { extension(Shelf shelf) { public Closing GetEnumerator() => new(shelf); } }
        public struct Pointer { private int _at; public int Current => _at; public bool MoveNext() => ++_at < 3; }
        public class Rack { public Pointer Start; public int Size = 1; }
        public static class Racks { public static Pointer GetEnumerator(this Rack rack) => rack.Start; }
        public class Rail { public Pointer Start; public Pointer GetEnumerator() => Start; }
        public class Turn { protected int At; public int Current => At; public bool MoveNext() => ++At < 5; }
        public class Short : Turn, IDisposable {
            public static string Said = "";
            public new bool MoveNext() => ++At < 3;
            public void Dispose() => Said += "own";
            void IDisposable.Dispose() => Said += "asked";
        }
        public class Turned { public Short GetEnumerator() => new(); }
        public struct Held { public int At; public string Loops() { var s = ""; foreach (var x in this) { At += 5; s += x + ","; } return s + At; } }
        public class Holding(Held held) { private int _step; public int Current => held.At + _step; public bool MoveNext() => ++_step < 3; }
        public static class Holds { public static Holding GetEnumerator(this Held held) => new(held); }
        public struct Read { public int At; public string Loops() { var s = ""; foreach (var x in this) { At += 5; s += x + ","; } return s + At; } }
        public static class Reads { public static IEnumerator<int> GetEnumerator(this Read read) { yield return read.At; yield return read.At + 1; } }
        public class Listed { }
        public static class Lists { public static IEnumerator<string> GetEnumerator(this Listed listed, string mark = "m", params int[] more) { yield return mark + more.Length; } }
        public struct Bag {
            public int Asked;
            public Cursor GetEnumerator() { Asked++; return new Cursor(new Deck { Size = 1 }); }
            public int Loops() { foreach (var x in this) { } return Asked; }
        }
        public class Holder { public Bag Field; public readonly Bag Kept; public Bag Prop { get; set; } }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AForeach_WalksWhatAnExtensionsGetEnumeratorAnswers(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Extended, typeAnnotations,
            ("a class, by a cursor of the app's", "var d = new Deck(); var n = 0; foreach (var x in d) n += x; return n + d.Said;"),
            ("a class below it", "var n = 0; foreach (var x in new Marked { Size = 2 }) n += x; return n.ToString();"),
            ("a struct", "var c = new Case { Size = 3 }; var n = \"\"; foreach (var x in c) n += x; return n + c.Size;"),
            ("an interface, with a parameter left out", "IHand h = new Hand(); var s = \"\"; foreach (var x in h) s += x; foreach (var x in new Hand()) s += x; return s;"),
            ("an item that converts", "long n = 0; foreach (long x in new Deck()) n += x; return n.ToString();"),
            ("items taken apart", "var s = \"\"; foreach (var (at, name) in new Pairs()) s += at + name; return s;"),
            ("an extension block's, disposed when the loop leaves", "var s = \"\"; foreach (var x in new Shelf()) { s += x; if (x == 3) break; } return s + Closing.Said;"),
            ("a type with one of its own is not asked", "var n = 0; foreach (var x in new Open()) n += x; return n.ToString();"),
            ("a struct cursor something else keeps, an extension's", "var r = new Rack(); var s = \"\"; foreach (var x in r) s += x; foreach (var x in r) s += x; return s;"),
            ("a struct cursor something else keeps, the type's own", "var r = new Rail(); var s = \"\"; foreach (var x in r) s += x; foreach (var x in r) s += x; return s;"),
            ("a cursor whose step hides its base's", "var s = \"\"; foreach (var x in new Turned()) s += x; return s + Short.Said;"),
            ("a list of nothing for the ones left out", "var s = \"\"; foreach (var x in new Listed()) s += x; return s;"),
            ("a struct its own method writes, held by two", "var a = new Bag(); var b = a; foreach (var x in b) { } return a.Asked + \"|\" + b.Asked;"),
            ("one in a field, one nothing may write and one a property answers", "var h = new Holder(); foreach (var x in h.Field) { } foreach (var x in h.Kept) { } foreach (var x in h.Prop) { } return h.Field.Asked + \"|\" + h.Kept.Asked + \"|\" + h.Prop.Asked;"),
            ("one in an array, and a loop's own variable", "var many = new Bag[1]; var s = \"\"; foreach (var x in many[0]) { } foreach (var each in many) { foreach (var x in each) { } foreach (var x in each) { } s += each.Asked; } return s + many[0].Asked;"),
            ("the struct itself, inside it", "var b = new Bag(); var n = b.Loops(); return n + \"|\" + b.Asked;"),
            ("the struct itself, inside it, kept by an extension's cursor", "var h = new Held { At = 1 }; return h.Loops() + \"|\" + h.At;"),
            ("the struct itself, inside it, read by an extension's iterator", "var h = new Read { At = 1 }; return h.Loops() + \"|\" + h.At;"));

    private const string Waiting = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;
        using System.Threading;
        using System.Threading.Tasks;
        public class Clock {
            public string Said = "";
            public async IAsyncEnumerable<int> Ticks(int n) { for (var i = 0; i < n; i++) { await Task.Yield(); Said += "y" + i; yield return i; } Said += "e"; }
            public async IAsyncEnumerable<int> Endless() { try { for (var i = 0; ; i++) { await Task.Yield(); yield return i; } } finally { await Task.Yield(); Said += "f"; } }
            public async IAsyncEnumerable<int> Down(int n) { while (n > 0) { await Task.Yield(); yield return n--; } }
            public async IAsyncEnumerable<string> Until(string stop) { foreach (var s in new[] { "a", "b", "c" }) { await Task.Yield(); if (s == stop) yield break; yield return s; } }
            public async IAsyncEnumerable<int> Failing() { yield return 1; await Task.Yield(); throw new InvalidOperationException("no"); }
            public static async IAsyncEnumerable<int> Twice(IAsyncEnumerable<int> of) { await foreach (var x in of) { yield return x; yield return x * 10; } }
            public async IAsyncEnumerable<Task<int>> Tasks() { await Task.Yield(); yield return Task.FromException<int>(new FormatException("late")); yield return Task.FromResult(4); }
            public async IAsyncEnumerable<(int, string)> Pairs() { await Task.Yield(); yield return (1, "a"); yield return (2, "b"); }
            public virtual async IAsyncEnumerable<int> Own() { await Task.Yield(); yield return 1; }
        }
        public class Under : Clock { public override async IAsyncEnumerable<int> Own() { await foreach (var x in base.Own()) yield return x + 1; yield return 5; } }
        public record Kept(int N) { public async IAsyncEnumerable<int> Up() { for (var i = 0; i < N; i++) { await Task.Yield(); yield return i; } } }
        public struct Step {
            public int At;
            public int Next() => ++At;
            public async IAsyncEnumerable<int> Up() { while (At < 3) { await Task.Yield(); yield return ++At; } }
            public async IAsyncEnumerable<int> Seen() { await Task.Yield(); yield return At; }
            public async Task<int> Shown() { await Task.Yield(); return At; }
            public IAsyncEnumerable<int> UpFirst() { var up = Up(); At = 2; return up; }
            public IAsyncEnumerable<int> SeenFirst() { var seen = Seen(); At = 2; return seen; }
            public Task<int> ShownFirst() { var shown = Shown(); At = 2; return shown; }
        }
        public struct Cell { public int N; public void Deconstruct(out int next, out int same) { next = ++N; same = N; } }
        public class Taking {
            public async IAsyncEnumerable<int> From(Step step) { while (step.At < 3) { await Task.Yield(); yield return step.Next(); } }
            public async IAsyncEnumerable<int> Of(Cell cell) { await Task.Yield(); yield return cell is (2, _) ? 7 : 0; yield return cell.N; }
        }
        public class Feed : IAsyncEnumerable<int> { public async IAsyncEnumerator<int> GetAsyncEnumerator(CancellationToken token = default) { await Task.Yield(); yield return 3; yield return 4; } }
        public class Both : IAsyncEnumerable<int> {
            public async IAsyncEnumerator<int> GetAsyncEnumerator() { await Task.Yield(); yield return 1; }
            async IAsyncEnumerator<int> IAsyncEnumerable<int>.GetAsyncEnumerator(CancellationToken token) { await Task.Yield(); yield return 2; }
        }
        public class Hand { public Turn GetAsyncEnumerator() => new(); }
        public class Turn {
            public static string Said = "";
            public int Current { get; private set; }
            public async ValueTask<bool> MoveNextAsync() { await Task.Yield(); return ++Current < 4; }
            public async ValueTask DisposeAsync() { await Task.Yield(); Said += "d"; }
        }
        public class Slow { public int Size = 2; }
        public static class Slows { public static async IAsyncEnumerator<int> GetAsyncEnumerator(this Slow slow) { for (var i = 1; i <= slow.Size; i++) { await Task.Yield(); yield return i; } } }
        public interface IStep { int At { get; } int Next(); }
        public struct Climb : IStep { public int At { get; set; } public int Next() => ++At; }
        public class Stair : IStep { public int At { get; set; } public int Next() => ++At; }
        public static class Climbs {
            public static async IAsyncEnumerable<int> Up<T>(T step) where T : IStep { while (step.At < 3) { await Task.Yield(); yield return step.Next(); } }
        }
        public static class Downs { extension(int n) { public async IAsyncEnumerable<int> Down(int by) { while (n > 0) { await Task.Yield(); yield return n; n -= by; } } } }
        public class Asking : IAsyncEnumerable<int> {
            async IAsyncEnumerator<int> IAsyncEnumerable<int>.GetAsyncEnumerator(CancellationToken token) { token.ThrowIfCancellationRequested(); await Task.Yield(); yield return token.CanBeCanceled ? 1 : 2; }
        }
        public class Told { public async IAsyncEnumerator<int> GetAsyncEnumerator(CancellationToken token = default, params int[] more) { token.ThrowIfCancellationRequested(); await Task.Yield(); yield return more.Length + 5; } }
        public class Marks { public virtual async IAsyncEnumerator<string> GetAsyncEnumerator(string mark = "base") { await Task.Yield(); yield return mark; } }
        public class Named : Marks { public override async IAsyncEnumerator<string> GetAsyncEnumerator(string mark = "own") { await Task.Yield(); yield return "n" + mark; } }
        public class Faster : Turn {
            public int Steps;
            public new async ValueTask<bool> MoveNextAsync() { await Task.Yield(); return ++Steps < 3; }
            public new async ValueTask DisposeAsync() { await Task.Yield(); Said += "f"; }
        }
        public class Fast { public Faster GetAsyncEnumerator() => new(); }
        public struct Counter { private int _at; public int Current => _at; public Task<bool> MoveNextAsync() => Task.FromResult(++_at < 3); }
        public class Rack { public Counter Start; public Counter GetAsyncEnumerator() => Start; }
        public struct Bag { public int Asked; public Counter GetAsyncEnumerator() { Asked++; return new Counter(); } }
        public struct Seen { public int At; public async Task<string> Loop() { var s = ""; await foreach (var x in this) { s += x; } return s; } public Task<string> First() { var loop = Loop(); At = 5; return loop; } }
        public static class Sees { public static async IAsyncEnumerator<int> GetAsyncEnumerator(this Seen seen) { await Task.Yield(); yield return seen.At; yield return ++seen.At; } }
        public static class All {
            public static async Task<string> Of<T>(IAsyncEnumerable<T> items) { var s = ""; await foreach (var x in items) s += x + ","; return s; }
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnAwaitForeach_HasEachItemAsItIsYielded(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Waiting, typeAnnotations,
            ("to the end", "async Task<string> Go() { var c = new Clock(); await foreach (var t in c.Ticks(3)) c.Said += \"h\" + t; return c.Said; } return Go();"),
            ("nothing runs before the loop", "async Task<string> Go() { var c = new Clock(); var t = c.Ticks(3); await Task.Yield(); return \"[\" + c.Said + \"]\"; } return Go();"),
            ("out of one that never ends", "async Task<string> Go() { var c = new Clock(); await foreach (var t in c.Endless()) { c.Said += t; if (t == 2) break; } return c.Said + \"!\"; } return Go();"),
            ("a yield break", "async Task<string> Go() => await All.Of(new Clock().Until(\"c\")) + await All.Of(new Clock().Until(\"a\")); return Go();"),
            ("each loop starts from the call's arguments", "async Task<string> Go() { var d = new Clock().Down(2); return await All.Of(d) + await All.Of(d); } return Go();"),
            ("one that throws between two items", "async Task<string> Go() { var s = \"\"; try { await foreach (var x in new Clock().Failing()) s += x; } catch (InvalidOperationException e) { s += e.Message; } return s; } return Go();"),
            ("a loop that throws closes it first", "async Task<string> Go() { var c = new Clock(); try { await foreach (var t in c.Endless()) throw new InvalidOperationException(\"x\"); } catch (InvalidOperationException e) { c.Said += e.Message; } return c.Said; } return Go();"),
            ("one inside another, and a static one", "async Task<string> Go() => await All.Of(Clock.Twice(new Clock().Down(2))); return Go();"),
            ("a task is handed on, and waited for by the loop", "async Task<string> Go() { var s = \"\"; await foreach (var t in new Clock().Tasks()) { try { s += await t; } catch (FormatException e) { s += e.Message; } } return s; } return Go();"),
            ("items taken apart", "async Task<string> Go() { var s = \"\"; await foreach (var (n, name) in new Clock().Pairs()) s += n + name; return s; } return Go();"),
            ("an item that converts", "async Task<string> Go() { long n = 0; await foreach (long x in new Clock().Down(3)) n += x; return n.ToString(); } return Go();"),
            ("an override that asks its base", "async Task<string> Go() => await All.Of(new Under().Own()); return Go();"),
            ("a record's", "async Task<string> Go() => await All.Of(new Kept(3).Up()); return Go();"),
            ("a struct's, on a copy each loop", "async Task<string> Go() { var p = new Step { At = 1 }; var up = p.Up(); p.At = 2; return await All.Of(up) + await All.Of(up) + p.At; } return Go();"),
            ("a struct's, before the member that asked it writes", "async Task<string> Go() { var p = new Step { At = 1 }; return await All.Of(p.UpFirst()) + p.At; } return Go();"),
            ("one that only reads it, before that member writes", "async Task<string> Go() { var p = new Step { At = 1 }; return await All.Of(p.SeenFirst()) + p.At; } return Go();"),
            ("a struct's async method, before that member writes", "async Task<string> Go() { var p = new Step { At = 1 }; return await p.ShownFirst() + \"|\" + p.At; } return Go();"),
            ("a struct a pattern writes, on a copy each loop", "async Task<string> Go() { var of = new Taking().Of(new Cell { N = 1 }); return await All.Of(of) + await All.Of(of); } return Go();"),
            ("a struct it is handed, written after the call", "async Task<string> Go() { var p = new Step { At = 1 }; var up = new Taking().From(p); p.At = 2; return await All.Of(up) + p.At; } return Go();"),
            ("a struct it is handed, on a copy each loop", "async Task<string> Go() { var up = new Taking().From(new Step { At = 1 }); return await All.Of(up) + await All.Of(up); } return Go();"),
            ("a local function's", "async Task<string> Go() { var most = 3; async IAsyncEnumerable<int> Upto(int n) { for (var i = 0; ; i++) { await Task.Yield(); if (i > n || i == most) yield break; yield return i; } } return await All.Of(Upto(10)) + await All.Of(Upto(1)); } return Go();"),
            ("a class of the app's, itself and as the interface", "async Task<string> Go() { var n = 0; await foreach (var x in new Feed()) n += x; return n + \"|\" + await All.Of(new Feed()); } return Go();"),
            ("the public one beside the interface's", "async Task<string> Go() { var n = 0; await foreach (var x in new Both()) n += x; return n + \"|\" + await All.Of(new Both()); } return Go();"),
            ("an enumerator of the app's, disposed once", "async Task<string> Go() { var n = 0; await foreach (var x in new Hand()) n += x; await foreach (var x in new Hand()) break; return n + Turn.Said; } return Go();"),
            ("an extension's", "async Task<string> Go() { var n = 0; await foreach (var x in new Slow { Size = 3 }) n += x; return n.ToString(); } return Go();"),
            ("the token C# hands one that declares no default", "async Task<string> Go() => await All.Of(new Asking()); return Go();"),
            ("the token and the list of nothing a loop hands", "async Task<string> Go() { var n = 0; await foreach (var x in new Told()) n += x; return n.ToString(); } return Go();"),
            ("the default of the method C# binds", "async Task<string> Go() { Marks m = new Named(); var s = \"\"; await foreach (var x in m) s += x; await foreach (var x in new Named()) s += x; return s; } return Go();"),
            ("an extension block's receiver, from the start each loop", "async Task<string> Go() { var d = 4.Down(2); return await All.Of(d) + await All.Of(d); } return Go();"),
            ("a struct held as a T, on a copy each loop", "async Task<string> Go() { var up = Climbs.Up(new Climb { At = 1 }); return await All.Of(up) + await All.Of(up); } return Go();"),
            ("an object held as a T, the one object", "async Task<string> Go() { var up = Climbs.Up(new Stair { At = 1 }); return await All.Of(up) + \"|\" + await All.Of(up); } return Go();"),
            ("a cursor whose step hides its base's", "async Task<string> Go() { var n = 0; await foreach (var x in new Fast()) n++; return n + Turn.Said; } return Go();"),
            ("a struct cursor something else keeps", "async Task<string> Go() { var r = new Rack(); var s = \"\"; await foreach (var x in r) s += x; await foreach (var x in r) s += x; return s; } return Go();"),
            ("a struct its own method writes, held by two", "async Task<string> Go() { var a = new Bag(); var b = a; await foreach (var x in b) { } return a.Asked + \"|\" + b.Asked; } return Go();"),
            ("a struct an extension walks from inside it", "async Task<string> Go() { var p = new Seen { At = 1 }; return await p.First() + p.At; } return Go();"));
}
