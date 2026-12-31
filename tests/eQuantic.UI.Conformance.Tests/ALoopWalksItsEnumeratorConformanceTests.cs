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
            ("a type with one of its own is not asked", "var n = 0; foreach (var x in new Open()) n += x; return n.ToString();"));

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
            ("an extension's", "async Task<string> Go() { var n = 0; await foreach (var x in new Slow { Size = 3 }) n += x; return n.ToString(); } return Go();"));
}
