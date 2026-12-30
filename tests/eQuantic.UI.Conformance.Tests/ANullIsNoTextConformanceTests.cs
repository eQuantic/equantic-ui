using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A null is no text wherever it comes from (#2883, #2894). C#'s types say a <c>string</c> is never null in places where one
/// arrives all the same, so the build believed it and the browser wrote <c>null</c>: an array's element handed on by a field, a
/// property or an indexer, a member of a default struct, a <c>null!</c>, a <c>ToString</c> that answers one, and a state a
/// method replaced after flow analysis asked it.
/// </summary>
public class ANullIsNoTextConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        public class Quiet { public override string? ToString() => null; }
        public class Unsaid { public string Name = null!; public override string ToString() => Name; }
        public class Quieter : Quiet { }
        public class Loud : Quiet { public override string ToString() => "loud"; }
        public struct Hushed { public override string? ToString() => null; }
        public class Parts
        {
            private readonly string[] _v = new string[2]; private string _first = "";
            public string One => _v[0];
            public string this[int i] => _v[i];
            public string First() { _first = _v[0]; _first += "a"; return _first; }
        }
        public struct Zero { public string N; }
        public class Forgiven { public string N = null!; public string Add() { N += "a"; return N; } }
        public struct Rtl { public string? V; public static implicit operator string?(Rtl r) => r.V; public static implicit operator Rtl(string? s) => new Rtl { V = "x" + s }; }
        public class Kid { public int N; }
        public record State(string? Error, int Count);
        public class Screen
        {
            private State _state = new("e", 1); private (string? A, int B) _pair = ("x", 1);
            private void Load() { _state = new(null, 2); _pair = (null, 2); }
            public string Alias() { if (_state.Error is null) return ""; Load(); var s = _state; return "E:" + s.Error; }
            public string Copied() { if (_state.Error is null) return ""; Load(); var s = _state with { Count = 3 }; return "E:" + s.Error; }
            public string Tested() { if (_state.Error is null) return ""; Load(); return _state is State s ? "E:" + s.Error : ""; }
            public string Taken() { if (_state.Error is null) return ""; Load(); var (a, b) = (_state, 1); return "E:" + a.Error + b; }
            public string InATuple() { if (_state.Error is null) return ""; Load(); var t = (_state.Error, _state.Count); return t.Error + "a"; }
            public string Pattern() { if (_pair.A is null) return ""; Load(); return _pair is (var a, _) ? a + "a" : ""; }
            public string Split() { if (_pair.A is null) return ""; Load(); var (n, i) = _pair; return n + "a" + i; }
        }
        public class InitBox { public string? A { get; init; } public string B { init { A = null; } } }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatAToStringAnswers(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("added to", "var x = new Quiet(); return x + \"a\" + x;"),
            ("in a hole", "var x = new Quiet(); return $\"{x}a{x,3}|\";"),
            ("held as an object", "object x = new Quiet(); return x + \"a\" + $\"{x}\";"),
            ("held as a base", "Quiet x = new Loud(); return x + \"a\" + new Quieter();"),
            ("where nothing says so", "var x = new Unsaid(); return x + \"a\";"),
            ("called", "var x = new Quiet(); return x.ToString() + \"a\" + (x.ToString() is null);"),
            ("called through its group", "var x = new Quiet(); Func<string?> f = x.ToString; object o = x; Func<string?> g = o.ToString; return f() + \"a\" + g();"),
            ("called on what may be none", "Quiet? x = new Quiet(); Quiet? y = null; return x?.ToString() + \"a\" + y?.ToString();"),
            ("called on an object", "object x = new Quiet(); return x.ToString() + \"a\";"),
            ("a struct's", "var x = new Hushed(); object o = x; return x + \"a\" + o + $\"{x}\";"),
            ("joined and formatted", "return string.Join(\"|\", new object[] { new Quiet(), 1 }) + string.Format(\"[{0}]\", new Quiet()) + string.Concat(new Quiet(), \"b\");"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatATypeSaysIsNeverNull(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a field given an element", "return new Parts().First();"),
            ("a property and an indexer", "var p = new Parts(); return p.One + \"a\" + p[1];"),
            ("a default struct's member", "return default(Zero).N + \"a\" + new Zero().N;"),
            ("an array of tuples", "var xs = new (string A, int N)[2]; return xs[0].A + \"a\" + xs[1].N;"),
            ("a tuple's item", "var parts = new string[1]; return (parts[0], 1).Item1 + \"a\";"),
            ("a null forgiven", "string s = null!; object o = s; return new Forgiven().Add() + s + o;"),
            ("a deconstruction in a loop", "var s = \"\"; foreach (var (a, i) in new[] { (\"x\", 1), (null!, 2) }) s += a + i; return s;"),
            ("a loop over a sequence", "IEnumerable<string> xs = new string[2]; var s = \"\"; foreach (var x in xs) s += x + \"a\"; return s;"),
            ("a lambda's parameter", "return string.Join(\"|\", new string[2].Select(x => x + \"a\"));"),
            ("an out a local function writes", "void Take(out string s) { var xs = new string[1]; s = xs[0]; } Take(out var t); return t + \"a\";"),
            ("a ref to an element", "void Add(ref string t) => t += \"a\"; var xs = new string[1]; Add(ref xs[0]); return xs[0];"),
            ("an interface a text is added to", "IComparable? c = null; c += \"a\"; return c;"),
            ("a conversion in a Concat", "Rtl x = default; return string.Concat(\"a\", x) + string.Concat(x, \"b\", x);"),
            ("a class's default", "return \"\" + default(Kid) + \"b\" + default(global::Kid);"),
            ("an init accessor that empties another", "return new InitBox { A = \"x\", B = \"y\" }.A + \"a\";"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatWasReplacedAfterItWasAsked(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("an alias", "return new Screen().Alias();"),
            ("a copy", "return new Screen().Copied();"),
            ("a pattern's variable", "return new Screen().Tested();"),
            ("a deconstruction", "return new Screen().Taken();"),
            ("a tuple", "return new Screen().InATuple();"),
            ("a positional pattern", "return new Screen().Pattern();"),
            ("a tuple's deconstruction", "return new Screen().Split();"));
}
