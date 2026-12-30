using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A <c>using</c> holds a value of its own and disposes that one, and each of the variables one statement declares, both
/// sides executed through the module graph an app's build writes. The twin held the object it was handed, so a struct whose
/// <c>Dispose</c> writes it wrote the one the <c>using</c> was given (#2982), and the statement declared its first variable
/// alone, so the body threw on the second's name (#2983).
/// </summary>
public class UsingConformanceTests
{
    private const string Values = """
        using System;
        using System.Collections.Generic;
        public struct Guard : IDisposable { public int N; public void Dispose() { N = 9; } }
        public struct Explicit : IDisposable { public int N; void IDisposable.Dispose() { N = 9; } }
        public struct Turn : IDisposable { public static string Said = ""; public int N; public Turn Next() { N++; return new Turn { N = N * 10 }; } public readonly void Dispose() { Said += "t" + N; } }
        public ref struct ByName { public int N; public void Dispose() { N = 9; } }
        public struct Own : IDisposable
        {
            public static int Seen;
            public int N, D;
            public void Dispose() { Seen = N; D = 9; }
            public int Go() { using (this) { N = 5; } return N * 100 + D * 10 + Seen; }
        }
        public class Desk
        {
            public Guard G = new() { N = 1 };
            public Guard Get() => G;
            public Guard Kept => G;
            public int Statement() { using (G) { } return G.N; }
            public int Named() { using (var g = G) { } return G.N; }
            public int Rest() { using var g = G; return Get().N; }
        }
        public static class Asks
        {
            public static int Of(Guard g) { using (var h = g) { return h.N; } }
            public static void Any<T>(T g) where T : IDisposable { using (g) { } }
            public static void In(in Guard g) { using (g) { } }
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AUsingOverAStruct_DisposesTheValueItHolds(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Values, typeAnnotations,
            ("a variable named by the statement", "var kept = new Guard { N = 1 }; using (var g = kept) { } return kept.N;"),
            ("a variable named by the declaration", "var kept = new Guard { N = 1 }; { using var g = kept; } return kept.N;"),
            ("an expression", "var kept = new Guard { N = 1 }; using (kept) { } return kept.N;"),
            ("a field", "var d = new Desk(); return d.Statement() * 10 + d.Named();"),
            ("a field, by the declaration", "var d = new Desk(); return d.Rest() * 10 + d.G.N;"),
            ("what a method and a getter answer", "var d = new Desk(); using (d.Get()) { } using (d.Kept) { } return d.G.N;"),
            ("a parameter", "var g = new Guard { N = 1 }; return Asks.Of(g) * 10 + g.N;"),
            ("a parameter by in", "var g = new Guard { N = 1 }; Asks.In(in g); return g.N;"),
            ("an argument of a generic method", "var g = new Guard { N = 1 }; Asks.Any(g); return g.N;"),
            ("a list's item and an array's element", "var l = new List<Guard> { new() { N = 1 } }; var a = new[] { new Guard { N = 2 } }; using (l[0]) { } using (var g = a[0]) { } return l[0].N * 10 + a[0].N;"),
            ("a choice between two", "var kept = new Guard { N = 1 }; using (kept.N == 1 ? kept : default) { } return kept.N;"),
            ("an object that holds one", "object o = new Guard { N = 1 }; using ((Guard)o) { } return ((Guard)o).N;"),
            ("one held as the interface", "var kept = new Guard { N = 1 }; using (IDisposable g = kept) { } return kept.N;"),
            ("one that may be null", "Guard? kept = new Guard { N = 1 }; Guard? none = null; using (kept) { } using (Guard? g = kept) { } using (none) { } return kept.Value.N;"),
            ("one the struct is", "var o = new Own { N = 1 }; return o.Go() * 100 + o.N * 10 + o.D;"),
            ("an explicit Dispose", "var e = new Explicit { N = 1 }; using (e) { } return e.N;"),
            ("a Dispose found by its name", "var p = new ByName { N = 1 }; using (p) { } return p.N;"),
            ("one a later resource is made by writing", "Turn.Said = \"\"; using (Turn a = new Turn { N = 1 }, b = a.Next()) { Turn.Said += a.N + \"-\" + b.N; } return Turn.Said;"),
            ("one a later resource of a declaration is made by writing", "Turn.Said = \"\"; { using Turn a = new Turn { N = 1 }, b = a.Next(); Turn.Said += a.N + \"-\" + b.N; } return Turn.Said;"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatTheBodyTookFromAUsing_IsNotDisposedWithIt(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Values, typeAnnotations,
            ("added to a list", "var l = new List<Guard>(); using (var g = new Guard { N = 1 }) { l.Add(g); } return l[0].N;"),
            ("assigned to a variable", "Guard kept = default; using (var g = new Guard { N = 1 }) { kept = g; } return kept.N;"),
            ("the variable itself, in a closure", "Func<int> read; using (var g = new Guard { N = 1 }) { read = () => g.N; } return read();"),
            ("the variable it was made from, written meanwhile", "var kept = new Guard { N = 1 }; var r = 0; using (var g = kept) { kept.N = 5; r = g.N; } return r * 10 + kept.N;"));

    private const string Resources = """
        using System;
        using System.Linq;
        public static class Log { public static string Said = ""; }
        public class Lease : IDisposable
        {
            public int N;
            public Lease(int n) { if (n == 2) throw new InvalidOperationException("no two"); N = n; }
            public static Lease Of(int n, out int next) { next = n * 10; return new Lease(n); }
            public void Dispose() { Log.Said += "d" + N; if (N > 6) throw new InvalidOperationException("no " + N); }
        }
        public struct Slot : IDisposable { public int N; public void Dispose() { Log.Said += "s" + N; N = 0; } }
        public static class Asks
        {
            public static void Declared() { using Lease a = new Lease(1), b = new Lease(3); Log.Said += a.N + b.N; }
            public static void Throwing() { using Lease a = new Lease(1), b = new Lease(2); Log.Said += "in"; }
            public static int Answered() { using (Lease a = new Lease(1), b = new Lease(3)) return a.N + b.N; }
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void EveryVariableOfAUsing_IsHeldForTheOnesAfterIt(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Resources, typeAnnotations,
            ("two, disposed from the last", "Log.Said = \"\"; using (Lease a = new Lease(1), b = new Lease(3)) { Log.Said += a.N + b.N; } return Log.Said;"),
            ("two structs", "Log.Said = \"\"; using (Slot a = new Slot { N = 1 }, b = new Slot { N = 2 }) { Log.Said += a.N + b.N; } return Log.Said;"),
            ("two of a declaration", "Log.Said = \"\"; Asks.Declared(); return Log.Said;"),
            ("one that reads the one before it", "Log.Said = \"\"; using (Lease a = new Lease(1), b = new Lease(a.N + 3)) Log.Said += b.N; return Log.Said;"),
            ("one that is null between two", "Log.Said = \"\"; using (Lease? a = new Lease(1), b = null, c = new Lease(3)) { Log.Said += b is null; } return Log.Said;"),
            ("one that throws where it is made", "Log.Said = \"\"; try { using (Lease a = new Lease(1), b = new Lease(2)) { Log.Said += \"in\"; } } catch (InvalidOperationException e) { Log.Said += e.Message; } return Log.Said;"),
            ("one of a declaration that throws where it is made", "Log.Said = \"\"; try { Asks.Throwing(); } catch (InvalidOperationException e) { Log.Said += e.Message; } return Log.Said;"),
            ("one that throws where it is disposed", "Log.Said = \"\"; try { using (Lease a = new Lease(1), b = new Lease(7), c = new Lease(8)) { Log.Said += \"in\"; } } catch (InvalidOperationException e) { Log.Said += e.Message; } return Log.Said;"),
            ("what each declares", "Log.Said = \"\"; using (Lease a = Lease.Of(1, out var x), b = Lease.Of(x - 5, out var y)) { Log.Said += x + \"-\" + y; } return Log.Said;"),
            ("a loop left and gone on with", "Log.Said = \"\"; foreach (var i in new[] { 1, 3, 4 }) { using Lease a = new Lease(i), b = new Lease(i + 2); if (i == 1) continue; if (i == 3) break; } return Log.Said;"),
            ("a local function declared after it, called before", "Log.Said = \"\"; var n = Go(); using var a = new Lease(1); int Go() => 5; return n + Log.Said;"),
            ("a body that returns", "Log.Said = \"\"; return Asks.Answered() + Log.Said;"));

    /// <summary>Each resource opens a scope of its own in JavaScript, where C# has the block's alone, and a local function
    /// written at the block's top read a name that only the scope below it has.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALocalFunction_ReadsWhatAUsingHoldsAndWhatFollowsIt(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Resources, typeAnnotations,
            ("the second resource", "using Lease a = new Lease(1), b = new Lease(3); return Go(); int Go() => b.N;"),
            ("the first of two", "using Lease a = new Lease(1), b = new Lease(3); return Go(); int Go() => a.N;"),
            ("a resource made by a function that reads the one before it", "using Lease a = new Lease(1), b = Next(); return b.N; Lease Next() => new Lease(a.N + 3);"),
            ("a variable after it", "using var a = new Lease(1); var n = 5; return Go(); int Go() => n + a.N;"),
            ("a variable after it, written", "using var a = new Lease(1); var n = 5; Go(); Go(); return n; void Go() => n += a.N;"),
            ("a variable between two", "using var a = new Lease(1); var n = 5; using var b = new Lease(3); return Go(); int Go() => n;"),
            ("what a resource's value declares", "using Lease a = new Lease(1), b = Lease.Of(3, out var y); return Go(); int Go() => y;"),
            ("through another function, declared after it", "using Lease a = new Lease(1), b = new Lease(3); return Go(); int Go() => Deep() + 1; int Deep() => b.N;"),
            ("through two that call each other", "using Lease a = new Lease(1), b = new Lease(3); return Even(4) ? 1 : 0; bool Even(int n) => n == 0 || Odd(n - 1); bool Odd(int n) => n != 0 && (n < b.N ? Even(n - 1) : Even(n - 1));"),
            ("a generic one", "using Lease a = new Lease(1), b = new Lease(3); return Go<int>(4); string Go<T>(T more) => b.N + \"\" + more;"),
            ("a method group of one", "using Lease a = new Lease(1), b = new Lease(3); Func<int> read = Go; return read(); int Go() => b.N;"),
            ("in a lambda of its own", "using Lease a = new Lease(1), b = new Lease(3); return Go()(); Func<int> Go() => () => b.N;"),
            ("one named alone, called before it", "var said = Go(); using var a = new Lease(1); return said; string Go() => nameof(a);"),
            ("a block inside the one that holds it", "using Lease a = new Lease(1), b = new Lease(3); { using var c = new Lease(4); return Go(); int Go() => b.N * 10 + c.N; }"),
            ("in a lambda after a ?.", "var items = new[] { 3, 4 }; return items?.Select(x => { using Lease a = new Lease(x), b = new Lease(x + 1); return Go(); int Go() => a.N * 10 + b.N; }).Sum();"),
            ("in a lambda of a query's", "return (from x in new[] { 3, 4 } select new Func<int>(() => { using Lease a = new Lease(x), b = new Lease(x + 1); return Go(); int Go() => a.N * 10 + b.N; })()).Sum();"));

    /// <summary>C# assigns a constant before anything runs, so a function that reads one is called ahead of its declaration.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALocalFunction_ReadsAConstantDeclaredAfterItsCall(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Resources, typeAnnotations,
            ("called before a using and after it", "var early = Go(false); using Lease a = new Lease(1); const int K = 3; return early + Go(true); int Go(bool deep) => deep ? K : 0;"),
            ("read before a using", "var early = Go(); using Lease a = new Lease(1); const int K = 3; return early + a.N; int Go() => K;"),
            ("with no using", "var early = Go(); const int K = 3; return early + K; int Go() => K;"),
            ("made of another", "const int J = 2; var early = Go(); const int K = J + 1, L = K * 2; return early * 10 + J; int Go() => L;"),
            ("through another function", "var early = Go(); using var a = new Lease(1); const string K = \"k\"; return early + a.N; string Go() => Deep() + 1; string Deep() => K;"),
            ("beside a variable after it", "using var a = new Lease(1); const int K = 3; var n = 5; return Go(); int Go() => K * 10 + n;"),
            ("in a lambda after a ?.", "var items = new[] { 3, 4 }; return items?.Select(x => { var early = Go(); using var a = new Lease(x); const int K = 3; return early + a.N; int Go() => K; }).Sum();"));

    /// <summary>A label stands in front of a declaration too, and names nothing the browser can go to.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADeclarationBehindALabel_IsTheBlocks(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Resources, typeAnnotations,
            ("a using", "Log.Said = \"\"; { open: using var a = new Lease(1); Log.Said += a.N; } return Log.Said;"),
            ("a using of two, behind two", "Log.Said = \"\"; { open: again: using Lease a = new Lease(1), b = new Lease(3); Log.Said += Go(); int Go() => a.N * 10 + b.N; } return Log.Said;"),
            ("a variable", "start: var n = 5; n++; return n;"),
            ("a variable a call declares", "start: int n = Lease.Of(1, out var next).N; return n + next;"),
            ("a variable a statement's call declares", "start: Lease.Of(1, out var next); return next;"),
            ("a constant", "start: const int K = 5; return K;"),
            ("a local function", "var n = Go(); start: int Go() => 5; return n + Go();"));
}
