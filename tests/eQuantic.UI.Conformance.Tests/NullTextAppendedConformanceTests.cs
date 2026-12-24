using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A text added to a target that holds none starts from the empty text (#2665): <c>s += "a"</c> over a null one is
/// <c>a</c>, where the browser wrote <c>nulla</c>, and <c>n += 1</c> the text <c>1</c>, where it held the number. Whatever the
/// target is, and whatever is added, the target holds a text afterwards.
/// </summary>
public class NullTextAppendedConformanceTests
{
    private const string Types = """
        using System; using System.Collections.Generic;
        #nullable disable
        public class Old { public string Field; public string Add() { string s = null; s += 1; Field += "a"; return s + Field; } }
        #nullable enable
        public class Bag
        {
            public string? Field; public string? Prop { get; set; } public static string? Shared; public Bag? Next; public int Asked;
            public string?[] Items = new string?[2]; public string[] Texts = new string[2];
            public Dictionary<string, string?> Named = new() { ["k"] = null }; public List<string?> Listed = new() { null };
            private string? _held; public string? this[int at] { get => _held; set => _held = value; }
            public Bag Get() { Asked++; return this; }
            public string Own() { Field += "a"; Prop += 1; Texts[0] += 'c'; return Field + Prop + Texts[0]; }
            public string Read() => Texts[0] + "a" + $"{Texts[1]}";
            public string Annotated() { string? s = null; s += 1; s += 2; return s; }
            public (string? Name, int N)[] Pairs = { ("x", 1), ("y", 2) }; public Bag Current { get { Asked++; return Next!; } }
            public Bag Fresh { get { Asked++; return new Bag { Field = "x" + Asked }; } }
        }
        public class Page
        {
            private string? _log; private string? _named; private readonly string? _kept = "k"; public string? Set { get; init; } = "i";
            private string? Named { get => _named; set => _named = string.IsNullOrEmpty(value) ? null : value; }
            private string? Auto { get; set; }
            [System.Diagnostics.CodeAnalysis.AllowNull] public string Allowed = "";
            private void Clear() { _log = null; Auto = null; }
            public string Field() { _log = "x"; Clear(); _log += "a"; return _log; }
            public string Read() { _log = "x"; Clear(); return _log + "a" + $"{_log}"; }
            public string Checked() { if (_log is null) _log = "s"; Clear(); _log += "a"; return _log; }
            public string Prop() { Auto = "x"; Clear(); Auto += "a"; return Auto; }
            public string Normal() { Named = ""; Named += "a"; return Named; }
            public string Two() { var other = this; _log = "x"; other._log = null; _log += "a"; return _log; }
            public string Allow() { Allowed = null; Allowed += "a"; return Allowed; }
            public string Lambda() { string? s = "x"; Action add = () => s += "a"; s = null; add(); return s; }
            public string Inferred() { var s = "x"; Action add = () => s += "a"; s = null; add(); return s; }
            public string Local() { string? s = "x"; void Clear() { s = null; } Clear(); s += "a"; return s; }
            public string Lent() { string? s = "x"; void Take(out string? t) { t = null; } Action clear = () => Take(out s); clear(); s += "a"; return s; }
            public string Taken() { string? s = "x"; Action clear = () => (s, _) = (null, 1); clear(); s += "a"; return s; }
            public string Given(string? s) { s = "x"; Action clear = () => s = null; clear(); s += "a"; return s; }
            public string Kept() => _kept + Set;
        }
        public class Primary(string? text) { public void Clear() => text = null; public string Add() { text = "x"; Clear(); text += "a"; return text; } }
        public class Elements
        {
            private readonly string[] _none = new string[2];
            public string Each() { var s = ""; foreach (var t in _none) s += t; return s; }
            public string Arm(bool first) { var s = "x"; s += first ? _none[0] : ""; return s; }
            public string Cast() => (string)_none[0] + "a" + (1 switch { 1 => _none[1], _ => "" }) + (Missing() ?? _none[0]);
            public string Kept() { var t = _none[0]; var u = t; t += "a"; return t + u + "b"; }
            public string Assigned() { var t = "x"; t = _none[0]; return t + "a"; }
            public string Spanned() { Span<string> s = new string[2]; s[0] += "a"; ReadOnlySpan<string> r = new string[2]; return s[0] + r[1] + "b"; }
            private static string? Missing() => null;
        }
        public class Held { public (string? Name, int N) Pair; public decimal Total = 1m; public int Asked; public Held Same { get { Asked++; return this; } } }
        public class Two { public static implicit operator string(Two t) => "two"; }
        public class Nothing { public static implicit operator string?(Nothing n) => null; }
        """;

    private static void Same(bool annotate, params (string Name, string Statements)[] cases) =>
        ModuleGraph.AssertSameAsDotNet(Types, annotate, cases);

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void EachTarget_StartsFromTheEmptyText(bool annotate) => Same(annotate,
        ("a local", "string s = null; s += \"a\"; return s;"),
        ("a local annotated", "return new Bag().Annotated();"),
        ("in code that annotates nothing", "return new Old().Add();"),
        ("a field", "var b = new Bag(); b.Field += \"a\"; return b.Field;"),
        ("a property", "var b = new Bag(); b.Prop += \"a\"; return b.Prop;"),
        ("a static", "Bag.Shared = null; Bag.Shared += \"a\"; return Bag.Shared;"),
        ("its own members", "return new Bag().Own();"),
        ("an array's element", "var b = new Bag(); b.Items[0] += \"a\"; return b.Items[0];"),
        ("an array's element of texts", "var b = new Bag(); b.Texts[0] += \"a\"; return b.Texts[0];"),
        ("an element from the end", "var b = new Bag(); b.Items[^1] += \"a\"; return b.Items[1];"),
        ("a list's element", "var b = new Bag(); b.Listed[0] += \"a\"; return b.Listed[0];"),
        ("a dictionary's entry", "var b = new Bag(); b.Named[\"k\"] += \"a\"; return b.Named[\"k\"];"),
        ("an indexer's", "var b = new Bag(); b[3] += \"a\"; return b[3];"),
        ("a ref", "void Up(ref string? t) { t += \"a\"; } string s = null; Up(ref s); return s;"),
        ("a variable a lambda holds", "string s = null; Action add = () => s += \"a\"; add(); add(); return s;"),
        ("behind a guard", "var b = new Bag(); b?.Field += \"a\"; return b.Field;"),
        ("behind two guards", "var b = new Bag { Next = new Bag() }; b?.Next?.Field += \"a\"; return b.Next.Field;"),
        ("a path behind a guard", "var b = new Bag { Next = new Bag() }; b?.Next.Field += \"a\"; return b.Next.Field;"),
        ("an element behind a guard", "var i = 0; var a = new string[2]; a?[i++] += \"a\"; return a[0] + i;"),
        ("an object", "object o = null; o += \"a\"; string t = null; o += t; return (string)o;"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void WhateverIsAdded_LeavesAText(bool annotate) => Same(annotate,
        ("a number", "string s = null; s += 1; s += 2; return s;"),
        ("a char", "string s = null; s += 'c'; return s;"),
        ("a bool", "string s = null; s += true; return s;"),
        ("a null", "string s = null; string t = null; s += t; return s == \"\";"),
        ("a sum", "string s = null; s += 1 + 2; return s;"),
        ("the value it answers", "string s = null; var t = (s += \"a\") + \"b\"; return t + s;"),
        ("a target of a call, once", "var b = new Bag(); b.Get().Field += \"a\"; b.Get().Items[b.Asked - 2] += \"b\"; return b.Field + b.Items[0] + b.Asked;"),
        ("an element of a pair, once", "var p = new Bag().Pairs; var i = 0; p[i++].Name += \"a\"; return p[0].Name + p[1].Name + i;"),
        ("in parentheses, once", "var p = new[] { \"x\", \"y\" }; var i = 0; (p[i++]) += \"a\"; return p[0] + p[1] + i;"),
        ("a call in parentheses, once", "var b = new Bag { Field = \"x\" }; (b.Get().Field) += \"a\"; return b.Field + b.Asked;"),
        ("a number in a pair, once", "var p = new Bag().Pairs; var i = 0; p[i++].N += 5; return p[0].N + \"|\" + p[1].N + i;"),
        ("a getter behind a guard, once", "var b = new Bag { Next = new Bag { Field = \"x\" } }; b?.Current.Field += \"a\"; return b.Next.Field + b.Asked;"),
        ("a new object behind a guard, once", "var b = new Bag(); b?.Fresh.Field += \"a\"; return b.Asked;"),
        ("a pair's element behind a guard", "var h = new Held(); h?.Pair.Name += \"a\"; h?.Pair.N = 4; return h.Pair.Name + h.Pair.N;"),
        ("a decimal behind a guard, once", "var h = new Held(); h?.Same.Total += 1.5m; h?.Same.Total *= 2m; return h.Total + \"|\" + h.Asked;"),
        ("a value that writes the target", "string s = null; string Next() { s = \"x\"; return \"a\"; } s += Next(); return s;"));

    [SkippableFact]
    public void AValueThatAwaits_IsAddedToWhatTheTargetHeldBefore()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(
            "string s = null; async Task<string> Next() { await Task.Yield(); s = \"x\"; return \"a\"; } s += await Next(); return s;");
    }

    /// <summary>The elements a new array starts with are null, whatever their type is annotated, read as text too.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AnElementNothingWasWrittenTo_ReadsAsNoText(bool annotate) => Same(annotate,
        ("a concatenation and a hole", "return new Bag().Read();"));

    /// <summary>A target C#'s flow analysis takes for a text and that holds none: a method, a setter, another name of the
    /// object, a lambda or a local function wrote the null, and C# warns of none of them.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void ANullWrittenWhereFlowDoesNotLook_IsNoText(bool annotate) => Same(annotate,
        ("a field", "return new Page().Field();"),
        ("a field, read", "return new Page().Read();"),
        ("a field it checked", "return new Page().Checked();"),
        ("a property", "return new Page().Prop();"),
        ("a setter that makes an empty text null", "return new Page().Normal();"),
        ("another name of the object", "return new Page().Two();"),
        ("a member that allows null", "return new Page().Allow();"),
        ("a variable a lambda shares", "return new Page().Lambda();"),
        ("one whose type is inferred", "return new Page().Inferred();"),
        ("a variable a local function shares", "return new Page().Local();"),
        ("one lent by a lambda", "return new Page().Lent();"),
        ("one a lambda takes apart", "return new Page().Taken();"),
        ("a parameter", "return new Page().Given(\"g\");"),
        ("a primary constructor's parameter", "return new Primary(\"g\").Add();"),
        ("what nothing writes again", "return new Page().Kept();"));

    /// <summary>An array's element is null until it is written, and is read through an arm, a cast, a loop or a variable.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AnElementHandedOn_ReadsAsNoText(bool annotate) => Same(annotate,
        ("in a loop", "return new Elements().Each();"),
        ("an arm", "return new Elements().Arm(true) + new Elements().Arm(false);"),
        ("a cast, a switch and a second choice", "return new Elements().Cast();"),
        ("a variable, and one it was written to", "return new Elements().Kept();"),
        ("a variable written later", "return new Elements().Assigned();"),
        ("a span's", "return new Elements().Spanned();"));

    /// <summary>A type's own conversion to a text is what C# adds, a null one as nothing.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void ATypesOwnConversionToAText_IsAdded(bool annotate) => Same(annotate,
        ("in a sum", "var s = \"a\"; return s + new Two() + new Nothing() + \"b\";"),
        ("added", "var s = \"a\"; s += new Two(); s += new Nothing(); return s;"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void ATextIsAddedToAsItWas(bool annotate) => Same(annotate,
        ("a local", "var s = \"x\"; s += 1; s += \"y\"; return s;"),
        ("a number beside it", "var n = 1; n += 2; return n;"),
        ("a delegate beside it", "var log = \"\"; Action add = null; add += () => log += \"a\"; add += () => log += \"b\"; add(); return log;"));
}
