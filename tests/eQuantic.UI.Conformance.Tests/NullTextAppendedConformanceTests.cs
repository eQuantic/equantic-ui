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
        public class Old { public string Field; public string Add() { string s = null; s += 1; Field += "a"; return s + Field; }
            public Old Next; public Version Of; public string Read() => "[" + Next + Of + $"{Next}{Of}" + "]"; public override string ToString() => "old"; }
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
            public string Bracketed() { (_none[0]) += "a"; ((_none[1])) += "b"; string[] n = new string[1]; return _none[0] + _none[1] + (n[0]) + n[0]! + $"{(n[0])}"; }
            public string FromTheEnd() { Span<string> s = new string[2]; s[^1] += "a"; ReadOnlySpan<string> r = new string[2]; return s[^1] + r[^1] + "b"; }
            public string Apart() { var parts = new string[2]; var (first, n) = (parts[0], 1); first += "a"; string second; (second, n) = (parts[1], 2); second += "b"; return first + second + n; }
            public string Nested() { var parts = new string[2]; var ((first, n), last) = ((parts[0], 1), parts[1]); return first + n + last + "a"; }
            public string Listed() { var parts = new string[2]; return parts is [var first, ..] ? first + "a" : "no"; }
            public string Caught() { var parts = new string[2]; return parts[0] is var t ? t + "a" : "no"; }
            public string Switched() { var parts = new string[2]; switch (parts[0]) { case var t: return t + "a"; } }
            public string Chosen() { var parts = new string[2]; return parts[0] switch { "x" => "x", var t => t + "a" }; }
            public string Both() { var parts = new string[2]; return parts[0] is var t and not "x" ? t + "a" : "no"; }
            public string InATuple() { var p = new string[2]; return (p[0], p[1]) switch { (var a, var b) => a + b + "." }; }
            public string OfATuple() { var p = new string[2]; return (p[0], 1) is (var a, 1) ? a + "a" : "no"; }
            public string CaseOfATuple() { var p = new string[2]; switch ((p[0], p[1])) { case (var a, var b): return a + b + "."; } }
            public string Filled() { var parts = new string[2]; string? t = null; var s = "x"; s += t ??= parts[0]; return s; }
            public string Loop() { var s = ""; foreach (var t in new List<string?> { "a", null, "b" }) s += t; return s; }
        }
        public class Replaced { private readonly string[] _words = { "a", "b" }; public Replaced(int n) { _words = new string[n]; } public string Of() { var s = "x"; foreach (var word in _words) s += word; return s; } }
        public class Held { public (string? Name, int N) Pair; public decimal Total = 1m; public int Asked; public Held Same { get { Asked++; return this; } } }
        public record Person { public string? Nick { get; init; } public readonly string? Kept; public Person(string? nick) { Nick = nick; Kept = nick; } }
        public class Holder
        {
            private Person _p = new("ana"); private readonly Person _kept = new("ana");
            private void Swap() => _p = new Person(null);
            public string Member() { if (_p.Nick is null) return "no"; Swap(); return _p.Nick + "a"; }
            public string Field() { if (_p.Kept is null) return "no"; Swap(); return _p.Kept + "a"; }
            public string Local() { var p = new Person("ana"); Action swap = () => p = new Person(null); if (p.Nick is null) return "no"; swap(); return p.Nick + "a"; }
            public string Given(Person p) { Action swap = () => p = new Person(null); if (p.Nick is null) return "no"; swap(); return p.Nick + "a"; }
            private static bool Get(out Person p) { p = new Person("ana"); return true; }
            public string Out() { if (!Get(out var p)) return "no"; Action swap = () => p = new Person(null); if (p.Nick is null) return "no"; swap(); return p.Nick + "a"; }
            public string Typed(object o) { if (o is not Person p) return "no"; Action swap = () => p = new Person(null); if (p.Nick is null) return "no"; swap(); return p.Nick + "a"; }
            public string There(Person? o) { if (o is not { } p) return "no"; Action swap = () => p = new Person(null); if (p.Nick is null) return "no"; swap(); return p.Nick + "a"; }
            public string Same() { if (_kept.Nick is null) return "no"; Swap(); return _kept.Nick + "a"; }
        }
        public struct Email { public string At; public Email(string at) { At = at; } public static implicit operator string(Email e) => e.At + "!"; public static string operator +(Email a, Email b) => a.At + "&" + b.At; }
        public readonly struct Phone { private readonly string _n; public Phone(string n) { _n = n; } public static implicit operator string(Phone p) => p._n + "#"; }
        public struct Point { public int X; public string? Name; }
        public struct Line { public Point From; public Point To; public (int A, string? B) Pair; }
        public class Shape
        {
            public Point P; public Line L; public (int N, string? Name) Pair = (1, null); public Shape? Next; public Shape? Held { get; set; } public int Asked;
            public Shape Same { get { Asked++; return this; } }
        }
        public class Shelf
        {
            private readonly Dictionary<string, Bag> _bags = new(); public int Asked;
            public Bag this[string name] { get { Asked++; if (!_bags.ContainsKey(name)) _bags[name] = new Bag(); return _bags[name]; } }
        }
        public class Two { public static implicit operator string(Two t) => "two"; }
        public class Nothing { public static implicit operator string?(Nothing n) => null; }
        public class Money { public long V; public Money(long v) { V = v; } public static implicit operator Money(long v) => new Money(v); }
        public class Price { public decimal V; public Price(decimal v) { V = v; } public static implicit operator Price(decimal v) => new Price(v); }
        public class Code { public int V; public Code(int v) { V = v; } public static implicit operator Code(int v) => new Code(v); }
        public struct Cents { public long V; public static implicit operator Cents(long v) => new Cents { V = v }; }
        public static class Given { public static (int? First, int Second) Of(int? n) => (n, 1); }
        """;

    /// <summary>A value of a class is read as a text is: null where nothing filled an array's place, it is no text (#3280).</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AValueOfAClass_ThatIsNull_IsNoText(bool annotate) => Same(annotate,
        ("added", "var none = new Person[1]; return \"a\" + none[0] + \"b\";"),
        ("in a hole", "var none = new Person[1]; return $\"a{none[0]}b\";"),
        ("appended", "var none = new Person[1]; var s = \"a\"; s += none[0]; return s;"),
        ("through a variable", "var none = new Person[1]; var one = none[0]; return \"a\" + one + \"b\";"),
        ("its own text", "var one = new Person[] { new(\"ana\") }; return \"a\" + one[0] + $\"b{one[0]}\";"));

    private static void Same(bool annotate, params (string Name, string Statements)[] cases) =>
        ModuleGraph.AssertSameAsDotNet(Types, annotate, cases);

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void EachTarget_StartsFromTheEmptyText(bool annotate) => Same(annotate,
        ("a local", "string s = null; s += \"a\"; return s;"),
        ("a local annotated", "return new Bag().Annotated();"),
        ("in code that annotates nothing", "return new Old().Add();"),
        ("a class read in code that annotates nothing", "return new Old().Read() + new Old { Next = new Old(), Of = new Version(1, 2) }.Read();"),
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
        ("a span's", "return new Elements().Spanned();"),
        ("in parentheses, or with a !", "return new Elements().Bracketed();"),
        ("a span's, from its end", "return new Elements().FromTheEnd();"),
        ("a variable taken apart", "return new Elements().Apart() + new Elements().Nested();"),
        ("a list pattern's variable", "return new Elements().Listed();"),
        ("a pattern's variable", "return new Elements().Caught() + new Elements().Switched() + new Elements().Chosen() + new Elements().Both();"),
        ("an element a pattern takes out of a tuple", "return new Elements().InATuple() + new Elements().OfATuple() + new Elements().CaseOfATuple();"),
        ("a variable filled where it was null", "return new Elements().Filled();"),
        ("a loop over texts that may be null", "return new Elements().Loop();"),
        ("a readonly array a constructor replaces", "return new Replaced(2).Of();"));

    /// <summary>A member nothing writes again is what flow says of it while the object it is read off is the same one.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AnObjectReplaced_TakesWhatFlowSaidOfItsMembers(bool annotate) => Same(annotate,
        ("a property of a field's", "return new Holder().Member();"),
        ("a field of a field's", "return new Holder().Field();"),
        ("a variable a lambda replaces", "return new Holder().Local();"),
        ("a parameter a lambda replaces", "return new Holder().Given(new Person(\"g\"));"),
        ("a variable an out gave and a lambda replaces", "return new Holder().Out();"),
        ("a variable a type pattern gave", "return new Holder().Typed(new Person(\"g\"));"),
        ("a variable a property pattern gave", "return new Holder().There(new Person(\"g\"));"),
        ("one nothing replaces", "return new Holder().Same();"));

    /// <summary>A type's own conversion to a text is what C# adds, a null one as nothing.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void ATypesOwnConversionToAText_IsAdded(bool annotate) => Same(annotate,
        ("in a sum", "var s = \"a\"; return s + new Two() + new Nothing() + \"b\";"),
        ("added", "var s = \"a\"; s += new Two(); s += new Nothing(); return s;"),
        ("a struct's", "var e = new Email(\"e\"); var p = new Phone(\"p\"); var s = \"a\" + e + p; s += e; s += p; return s + $\"{e}\".Length;"),
        ("a struct's, into a text", "string t = new Email(\"e\"); string u = new Phone(\"p\"); return t + u;"),
        ("a nullable struct's", "Email? e = new Email(\"e\"); Phone? p = new Phone(\"p\"); var s = \"a\" + e + p; s += e; s += p; string? t = e; return s + t;"),
        ("a null struct's", "Email? e = null; Phone? p = null; var s = \"a\" + e + p; s += e; s += p; string? t = e; return s + (t == null);"),
        ("a sum of the type's own", "var e = new Email(\"e\"); return e + e;"),
        ("the left of a ??", "Email? e = new Email(\"e\"); Two? t = new Two(); var s = \"a\" + (e ?? \"d\") + (t ?? \"d\"); s += e ?? \"d\"; string u = t ?? \"d\"; return s + u.Length;"),
        ("the left of a ??, once, and its right only for a null", "var k = 0; string K() { k++; return \"d\"; } Email? E() { k += 10; return new Email(\"e\"); } Email? none = null; return (E() ?? K()) + (none ?? K()) + k;"),
        ("a null the left's conversion answers", "Nothing? n = new Nothing(); string? s = n ?? \"d\"; return s == null;"));

    /// <summary>A type's own conversion of a nullable number runs over a value alone, converted first to what the operator takes.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void ANullableNumber_ReachesATypesConversionAsWhatItTakes(bool annotate) => Same(annotate,
        ("a loop's", "var s = \"\"; foreach (Money? m in new int?[] { 5, null, 6 }) s += m is null ? \"-\" : (m.V + 1L) + \";\"; return s;"),
        ("a loop's, compared", "var n = 0; foreach (Money? m in new int?[] { 5, 7 }) if (m!.V == 5L) n++; return n;"),
        ("into a decimal", "var s = \"\"; foreach (Price? m in new int?[] { 5, 6 }) s += (m!.V + 1.5m) + \";\"; return s;"),
        ("a char into a number", "var n = 0; foreach (Code? m in new char?[] { 'A' }) n += m!.V + 1; return n;"),
        ("into a struct", "var s = \"\"; foreach (Cents? m in new int?[] { 5, null }) s += (m?.V + 1L) + \";\"; return s;"),
        ("a tuple's", "(Money? M, int K) x = Given.Of(5); (Money? M, int K) y = Given.Of(null); return (x.M!.V + 1L) + \"|\" + (y.M is null);"),
        ("a deconstruction's", "Money? a; int b; (a, b) = Given.Of(5); return (a!.V + 1L) + \"\" + b;"),
        ("a spread's", "int?[] ns = { 5, 6 }; Money?[] ms = [.. ns]; return ms[1]!.V + 1L;"));

    /// <summary>A write behind <c>?.</c> leaves a copy of the value it writes in as it was, and reads its path once.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AValueWrittenBehindAGuard_IsNoOtherNames(bool annotate) => Same(annotate,
        ("a pair's text", "var b = new Shape(); var copy = b.Pair; b?.Pair.Name += \"a\"; return copy.Name + \"|\" + b.Pair.Name;"),
        ("a pair's number", "var b = new Shape(); var copy = b.Pair; b?.Pair.N = 2; b?.Pair.N += 3; return copy.N + \"|\" + b.Pair.N;"),
        ("a struct's", "var b = new Shape(); var copy = b.P; b?.P.X = 2; b?.P.Name += \"a\"; return copy.X + copy.Name + \"|\" + b.P.X + b.P.Name;"),
        ("a value inside a value", "var b = new Shape(); var copy = b.L; var from = b.L.From; b?.L.From.X = 2; b?.L.From.Name += \"b\"; b?.L.Pair.B += \"c\"; return copy.From.X + copy.From.Name + copy.Pair.B + from.X + \"|\" + b.L.From.X + b.L.From.Name + b.L.Pair.B;"),
        ("an array's element", "var ps = new Point[2]; var copy = ps[0]; ps?[0].X = 2; ps?[0].Name += \"a\"; return copy.X + copy.Name + \"|\" + ps[0].X + ps[0].Name;"),
        ("behind two guards", "var b = new Shape { Next = new Shape() }; var copy = b.Next.P; b?.Next?.P.X = 5; b?.Next.P.X += 1; return copy.X + \"|\" + b.Next.P.X;"),
        ("through a property", "var b = new Shape { Held = new Shape() }; var copy = b.Held.Pair; b?.Held.Pair.N = 5; b?.Held.Pair.Name += \"a\"; return copy.N + copy.Name + \"|\" + b.Held.Pair.N + b.Held.Pair.Name;"),
        ("an object of a list", "var l = new List<Shape> { new Shape() }; var copy = l[0].P; l?[0].P.X = 5; return copy.X + \"|\" + l[0].P.X;"),
        ("an object of a dictionary, once", "var d = new Dictionary<string, Shape> { [\"k\"] = new Shape() }; var k = 0; string K() { k++; return \"k\"; } var copy = d[\"k\"].L; d?[K()].L.From.Name += \"x\"; return copy.From.Name + \"|\" + d[\"k\"].L.From.Name + k;"),
        ("an index worked out", "var a = new Point[3]; var i = 1; var copy = a[2]; a?[i + 1].X = 5; a?[^1].X += 1; return copy.X + \"|\" + a[2].X;"),
        ("an index that steps", "var a = new Point[3]; var i = 1; var copy = a[1]; a?[i++].X = 5; a?[^(i++)].X += 1; return copy.X + \"|\" + a[1].X + i;"),
        ("a value that writes behind a guard of its own", "var b = new Shape { Held = new Shape() }; var d = new Shape { Held = new Shape() }; var copy = b.Held.Pair; b?.Held.Pair.N = (int)(d?.Held.Pair.N = 7)!; return copy.N + \"|\" + b.Held.Pair.N + d.Held.Pair.N;"),
        ("a path behind a getter, once", "var b = new Shape(); b?.Same.P.X = 5; b?.Same.P.X += 1; return b.P.X + \"|\" + b.Asked;"),
        ("the value it answers", "var b = new Shape(); var copy = b.P; var n = b?.P.X = 5; return copy.X + \"|\" + n + b.P.X;"),
        ("nothing behind it", "Shape? b = null; b?.P.X = 5; b?.Pair.Name += \"a\"; return b == null;"));

    /// <summary>A member of what a dictionary or an indexer holds, behind <c>?.</c>, is written on the object it holds.</summary>
    [SkippableTheory, InlineData(true), InlineData(false)]
    public void AnEntryBehindAGuard_IsWrittenThrough(bool annotate) => Same(annotate,
        ("a dictionary's", "var d = new Dictionary<string, Bag> { [\"k\"] = new Bag() }; d?[\"k\"].Field = \"x\"; d?[\"k\"].Field += \"a\"; return d[\"k\"].Field;"),
        ("a list's", "var l = new List<Bag> { new Bag() }; l?[0].Field += \"a\"; l?[0].Next = new Bag(); l?[0].Next.Field += \"b\"; return l[0].Field + l[0].Next.Field;"),
        ("an indexer's, once", "var s = new Shelf(); s?[\"k\"].Field += \"a\"; return s.Asked + s[\"k\"].Field;"),
        ("a key that is not there", "var d = new Dictionary<string, Bag>(); try { d?[\"k\"].Field = \"x\"; return \"no\"; } catch (KeyNotFoundException) { return \"threw\"; }"));

    [SkippableTheory, InlineData(true), InlineData(false)]
    public void ATextIsAddedToAsItWas(bool annotate) => Same(annotate,
        ("a local", "var s = \"x\"; s += 1; s += \"y\"; return s;"),
        ("a number beside it", "var n = 1; n += 2; return n;"),
        ("a delegate beside it", "var log = \"\"; Action add = null; add += () => log += \"a\"; add += () => log += \"b\"; add(); return log;"));
}
