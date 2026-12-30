using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A local function called ahead of the declaration of a variable it names, both sides executed. C# refuses one that reads a
/// variable nothing has assigned, and lets through the two that do not: a function that reads a constant, which is assigned
/// before anything runs, and one that writes the variable. In JavaScript the name is in its temporal dead zone there, or in a
/// <c>try</c> the function stands outside of, and the call threw.
/// </summary>
public class ALocalFunctionCalledFirstConformanceTests
{
    private const string Source = """
        using System;
        using System.Linq;
        using System.Collections.Generic;
        public class Lease : IDisposable { public int N; public Lease(int n) { N = n; } public void Dispose() { N = 0; } public static Lease Of(int n, out int next) { next = n + 1; return new Lease(n); } }
        public struct Cell { public int V; public void Add() => V++; }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void OneThatReadsAConstant_HasIt(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("before a using and after it", "var early = Go(false); using Lease a = new Lease(1); const int K = 3; return early + Go(true); int Go(bool deep) => deep ? K : 0;"),
            ("read before a using", "var early = Go(); using Lease a = new Lease(1); const int K = 3; return early + a.N; int Go() => K;"),
            ("the name of a resource declared after it", "var early = Go(); using Lease a = new Lease(1), b = new Lease(2); return early + a.N + b.N; string Go() => nameof(b);"),
            ("with no using", "var early = Go(); const int K = 3; return early + K; int Go() => K;"),
            ("made of others", "const int J = 2; var early = Go(); const int K = J + 1, L = K * 2; return early * 10 + J; int Go() => L;"),
            ("through another function", "var early = Go(); using var a = new Lease(1); const string K = \"k\"; return early + a.N; string Go() => Deep() + 1; string Deep() => K;"),
            ("called after it alone", "using var a = new Lease(1); const int K = 3; var n = 5; return Go(); int Go() => K * 10 + n;"),
            ("in a lambda after a ?.", "var items = new[] { 3, 4 }; return items?.Select(x => { var early = Go(); using var a = new Lease(x); const int K = 3; return early + a.N; int Go() => K; }).Sum();"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void OneThatWritesAVariable_WritesTheOneTheBlockDeclares(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("before a using and after it", "Set(false); using Lease a = new(1); int n = 0; Set(true); return n + a.N; void Set(bool deep) { if (deep) n = 5; }"),
            ("one that writes nothing when it is called", "Set(false); using Lease a = new(1); int n = 0; Set(false); return n + a.N; void Set(bool deep) { if (deep) n = 5; }"),
            ("beside a resource it reads", "Set(); using Lease a = new(1); int n = 1; Set(); return Both(); void Set() => n = 5; int Both() => n * 10 + a.N;"),
            ("a delegate of it", "Action go = Set; using Lease a = new(1); int n = 1; go(); return n + a.N; void Set() => n = 5;"),
            ("through another function", "Go(); using Lease a = new(1); int n = 1; Go(); return n + a.N; void Go() => Set(); void Set() => n = 5;"),
            ("in a block before it", "{ Set(); } int n = 1; var kept = n; Set(); return kept * 10 + n; void Set() => n = 5;"),
            ("with no using", "Set(); int n = 1; Set(); return n; void Set() => n = 5;"),
            ("a variable with no value", "Set(); int n; Set(); return n; void Set() => n = 5;"),
            ("a struct", "Set(); Cell c = new Cell { V = 1 }; var kept = c; Set(); c.Add(); return kept.V * 10 + c.V; void Set() => c = new Cell { V = 5 };"),
            ("in its own initializer", "int n = Set(); return n; int Set() { n = 5; return n + 1; }"),
            ("beside a later variable of the statement", "int m = Set(), n = 3; return m + n; int Set() { n = 5; return n + 1; }"),
            ("an out variable", "Set(); Lease.Of(1, out var n); var kept = n; Set(); return kept * 10 + n; void Set() => n = 5;"),
            ("an out variable of a using", "Set(); using var a = Lease.Of(1, out var n); Set(); return n + a.N; void Set() => n = 5;"),
            ("a deconstruction's", "Set(); var (n, m) = (1, 2); var kept = n; Set(); return kept * 100 + n * 10 + m; void Set() => n = 5;"),
            ("a tuple of names", "Set(); (var n, int m) = (1, 2); Set(); return n * 10 + m; void Set() => n = 5;"),
            ("a pattern's", "object o = 1; Set(); if (o is not int n) return 0; Set(); return n; void Set() => n = 5;"),
            ("behind a label", "Set(); start: int n = 1; Set(); return n; void Set() => n = 5;"),
            ("one each time round a loop", "var log = \"\"; for (var i = 0; i < 2; i++) { Set(i); using Lease a = new(1); int n = i; log += n + a.N; void Set(int by) { n = by; log += n; } } return log;"),
            ("in a lambda after a ?.", "var items = new[] { 3, 4 }; return items?.Select(x => { Set(); using var a = new Lease(x); int n = 1; Set(); return n + a.N; void Set() => n = 5; }).Sum();"));
}
