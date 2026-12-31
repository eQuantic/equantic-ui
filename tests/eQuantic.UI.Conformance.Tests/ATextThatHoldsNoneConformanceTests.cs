using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A <c>string</c> C# says is never null holds none all the same (#2894): an array's element handed on, a <c>null!</c>, a
/// member nobody wrote, and a state a method replaced after flow analysis asked it. .NET adds nothing for it.
/// </summary>
public class ATextThatHoldsNoneConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Diagnostics.CodeAnalysis;
        using System.Linq;
        public class Unsaid { public string Name = null!; public override string ToString() => Name; }
        public class Shown { public override string ToString() => "shown"; }
        public class Hushed : Shown { public override string ToString() => null!; }
        public class Named { public virtual string Name => "n"; }
        public class Nameless : Named { public override string Name => null!; }
        public class Silent : Exception { public override string Message => null!; }
        public static class Late { public static readonly string First = Then + "x"; public static readonly string Then = "y"; }
        public struct Token { public string V; public static implicit operator string(Token t) => t.V; }
        public sealed class Cut { public int Length => 2; public string Slice(int start, int length) => null!; }
        public struct Mute { public static string operator +(string a, Mute m) => null!; }
        public class Tested
        {
            private string? _held = "x"; private void Let() => _held = null;
            private string Held(ref string? s) { if (s is null) return ""; Let(); return s + "a"; }
            public string Referred() => Held(ref _held);
            public string Compared() { string? s = None(); var parts = new string[1]; if (s == parts[0]) return s + "a"; return "other"; }
            public string Equalled() { string? s = None(); string other = null!; if (object.Equals(other, s)) return s + "a"; return "other"; }
            private static bool Has([NotNullWhen(true)] string? s) => true;
            public string Marked() { string? s = None(); return Has(s) ? s + "a" : "none"; }
            [DoesNotReturn] private static void Fail() { }
            public string Failed() { string? s = None(); if (s is null) Fail(); return s + "a"; }
            public string Looped()
            {
                var said = new List<Func<string>>(); string? last;
                foreach (var each in new List<string?> { "x", null }) { last = each; if (last is null) continue; said.Add(() => "a" + last); }
                return said[0]();
            }
            public string Muted() { var s = "x"; s += new Mute(); return s + "a"; }
            private string? _next = "n"; private string Next() { var was = _next; _next = null; return was!; }
            public string Twice() { string? s = Next(); if (s is null) return "none"; s = Next(); return s + "a"; }
            private static string? None() => null;
            public string Forgiven() { string? s = None(); return s! + "a" + ((s))!; }
            public string Itself() { string? s = None(); s = s!; return s + "a"; }
            public string Chosen(bool any) { string? s = None(); s = (any ? s : "x")!; return s + "a"; }
            public string Emptied() { string? s = "x"; if (s is null) return ""; void Empty() => s = null; Empty(); return s + "a"; }
        }
        public class Parts
        {
            private readonly string[] _v = new string[2]; private string _first = "";
            public string One => _v[0];
            public string this[int i] => _v[i];
            public string First() { _first = _v[0]; _first += "a"; return _first; }
        }
        public class Forgiven { public string N = null!; public string Add() { N += "a"; return N; } }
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
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatATypeSaysIsNeverNull(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("where nothing says so", "var x = new Unsaid(); object o = x; return x + \"a\" + x.ToString() + $\"{x}\" + o;"),
            ("a field given an element", "return new Parts().First();"),
            ("a property and an indexer", "var p = new Parts(); return p.One + \"a\" + p[1];"),
            ("an array of tuples", "var xs = new (string A, int N)[2]; return xs[0].A + \"a\" + xs[1].N;"),
            ("a tuple's item", "var parts = new string[1]; return (parts[0], 1).Item1 + \"a\";"),
            ("a null forgiven", "string s = null!; object o = s; return new Forgiven().Add() + s + o;"),
            ("a deconstruction in a loop", "var s = \"\"; foreach (var (a, i) in new[] { (\"x\", 1), (null!, 2) }) s += a + i; return s;"),
            ("a loop over a sequence", "IEnumerable<string> xs = new string[2]; var s = \"\"; foreach (var x in xs) s += x + \"a\"; return s;"),
            ("a lambda's parameter", "return string.Join(\"|\", new string[2].Select(x => x + \"a\"));"),
            ("an out a local function writes", "void Take(out string s) { var xs = new string[1]; s = xs[0]; } Take(out var t); return t + \"a\";"),
            ("a ref to an element", "void Add(ref string t) => t += \"a\"; var xs = new string[1]; Add(ref xs[0]); return xs[0];"));

    /// <summary>What looks like a proof, and hands on a null.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatIsNoProof(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a member another type overrides", "Named x = new Nameless(); return x.Name + \"a\" + new Named().Name;"),
            ("a ToString another type overrides", "Shown x = new Hushed(); return x + \"a\" + $\"{x}\" + new Shown();"),
            ("an exception's message", "try { throw new Silent(); } catch (Exception e) { return e.Message + \"a\"; }"),
            ("a static read before its line runs", "return Late.First + Late.Then;"),
            ("a conversion to a text", "Token t = default; return \"\" + t + \"a\" + (string)t + string.Concat(t, \"b\");"),
            ("a list's element", "var xs = new List<string>(new string[1]); return xs[0] + \"a\" + xs.First() + xs.Find(x => true);"),
            ("a delegate", "Func<string> f = () => null!; return f() + \"a\";"),
            ("a variable tested, then replaced", "return new Tested().Twice();"),
            ("a variable forgiven where it is read", "return new Tested().Forgiven();"),
            ("a variable given itself, forgiven", "return new Tested().Itself();"),
            ("a variable given itself in a choice", "return new Tested().Chosen(true) + new Tested().Chosen(false);"),
            ("a range over a text, and over a type of the app's", "var s = \"abc\"; s = s[1..]; return s[..1] + new Cut()[..1] + \"a\";"),
            ("an as over another object", "object o = 5; var s = o as string; return s + \"a\" + (o as string);"),
            ("a conversion before a ??", "Token? t = default(Token); return \"x\" + (t ?? \"d\");"),
            ("a variable compared with a null", "return new Tested().Compared() + new Tested().Equalled();"),
            ("a variable the app says is no null", "return new Tested().Marked() + new Tested().Failed();"),
            ("a variable the caller empties", "return new Tested().Referred();"),
            ("a variable a loop writes again", "return new Tested().Looped();"),
            ("an operator of the app's that answers none", "return new Tested().Muted();"),
            ("a variable a local function empties", "return new Tested().Emptied();"));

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
