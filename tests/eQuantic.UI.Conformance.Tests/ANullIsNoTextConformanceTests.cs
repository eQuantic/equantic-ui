using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A null a value answers is no text (#2883): what a <c>ToString</c> declared to answer one answers, a value held as an interface that
/// holds none, a conversion of a type's own that answers none. A <c>string</c> declared to hold a text and given none is
/// <see cref="ATextThatHoldsNoneConformanceTests"/>'.
/// </summary>
public class ANullIsNoTextConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        public class Quiet { public override string? ToString() => null; }
        public class Quieter : Quiet { }
        public class Loud : Quiet { public override string ToString() => "loud"; }
        public class Plain { }
        public class Mute : Plain { public override string? ToString() => null; }
        public class Said { public override string ToString() => "said"; }
        public abstract class Unsaid : Said { public override string? ToString() => null; }
        public class Hidden : Unsaid { }
        public struct Hushed { public override string? ToString() => null; }
        public struct Zero { public string N; }
        public struct Rtl { public string? V; public static implicit operator string?(Rtl r) => r.V; public static implicit operator Rtl(string? s) => new Rtl { V = "x" + s }; }
        public class Kid { public int N; }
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
            ("held as what it derives from", "Plain x = new Mute(); return x + \"a\" + $\"{x}\" + (x.ToString() is null) + new Plain();"),
            ("held as a base two classes up", "Said x = new Hidden(); Unsaid y = new Hidden(); return x + \"a\" + y + (x.ToString() is null) + string.Join(\"|\", new List<Said> { x, new Said() });"),
            ("called", "var x = new Quiet(); return x.ToString() + \"a\" + (x.ToString() is null);"),
            ("called through its group", "var x = new Quiet(); Func<string?> f = x.ToString; object o = x; Func<string?> g = o.ToString; return f() + \"a\" + g();"),
            ("called on what may be none", "Quiet? x = new Quiet(); Quiet? y = null; return x?.ToString() + \"a\" + y?.ToString();"),
            ("called on an object", "object x = new Quiet(); return x.ToString() + \"a\";"),
            ("a struct's", "var x = new Hushed(); object o = x; return x + \"a\" + o + $\"{x}\";"),
            ("joined and formatted", "return string.Join(\"|\", new object[] { new Quiet(), 1 }) + string.Format(\"[{0}]\", new Quiet()) + string.Concat(new Quiet(), \"b\");"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatHoldsNone(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a default struct's member", "return default(Zero).N + \"a\" + new Zero().N;"),
            ("an interface a text is added to", "IComparable? c = null; c += \"a\"; return c;"),
            ("a conversion in a Concat", "Rtl x = default; return string.Concat(\"a\", x) + string.Concat(x, \"b\", x);"),
            ("a class's default", "return \"\" + default(Kid) + \"b\" + default(global::Kid);"),
            ("an init accessor that empties another", "return new InitBox { A = \"x\", B = \"y\" }.A + \"a\";"));
}
