using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A value writes what .NET writes for it wherever its static type stops saying what it is: held as an <c>object</c>, a
/// <c>dynamic</c>, an interface or the <c>T</c> of a generic body (#2883, #2987, #2992). The browser holds a tuple, an array and
/// a list as one JavaScript array and a color as a plain object, so it wrote <c>1,b</c> and <c>[object Object]</c>.
/// </summary>
public class AValueHeldAsAnObjectIsItsTextConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using eQuantic.UI.Primitives;
        public enum Tone { Warm, Cold }
        public class Pair { public (int A, string B) Held = (1, "b"); public (float F, bool G) Prop { get; } = (0.1f, true); public List<int> Items = new(); }
        public readonly record struct Money(decimal Amount);
        public record Named(IReadOnlyList<int> Items, IEnumerable<string> Others);
        public record Holds(object What);
        public record Kept { public IEnumerable<int> Items { get; set; } = new Queue<int>(); public IReadOnlyList<int> Field = new int[1]; }
        public record Sized(IList<int> Xs);
        public record Blank { public IReadOnlyList<int>? Items { get; set; } }
        public class Own : IReadOnlyList<int> { public int Count => 0; public int this[int i] => i; public IEnumerator<int> GetEnumerator() { yield break; } System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); public override string ToString() => "own"; }
        public class Plain : IEnumerable<int> { public IEnumerator<int> GetEnumerator() { yield return 1; } System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); }
        public class Loud : Plain { public override string ToString() => "loud"; }
        public class Bag<T> { public T At = default!; public T Kept { get; set; } = default!; public string Text() => "" + At + "|" + Kept; }
        public record Boxed<T>(T Value);
        public record Cart { private readonly List<int> _ids = [1]; private readonly bool _none = false; public IReadOnlyList<int> Ids => _ids; public IEnumerable<int>? Some { get { if (_none) return null; return _none ? new int[1] : _ids; } } public Func<IReadOnlyList<int>> Later() => () => _ids; }
        public record Filled { public IReadOnlyList<int> Items { get; private set; } public int N; public Filled(List<int> items, int n) => (Items, N) = (items, n); }
        public static class Shows
        {
            public static string Show<T>(this T value) => $"<{value}>";
            public static string Twice<T>(T value) => Show(value) + value;
            public static string Constrained<T>(T value) where T : IEnumerable<int> => Show(value);
            public static string AsAnObject<T>(T value) { object? held = value; return "" + held; }
            public static string Read<T>(in T value) => "" + value;
            public static string Lent<T>(T value, out T same) { same = value; return "" + same; }
            public static string Outer(in List<int> xs) => Read(in xs) + Read(xs);
            public static string OuterRef(ref int[] xs) => Read(in xs);
            public static string OuterColor(in Color color) => Read(in color) + Read(color);
            public static string OuterOfT<T>(in T value) => Read(in value);
            public static void Swap<T>(ref T a, ref T b) { var c = a; a = b; b = c; }
            public static T Same<T>(T value) => value;
            public static bool Grows<T>(T value) where T : ICollection<int> { try { value.Add(2); return true; } catch (NotSupportedException) { return false; } }
            public static string Listed<T>(params T[] values) => string.Join(";", values);
            public static string ListedTwo<T>(params List<T> values) => string.Join(";", values.Select(value => "" + value));
            extension<T>(T value) { public string Shown => "[" + value + "]"; public string Doubled() => value + "" + value; }
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void HeldAsAnObject_ItWritesTheTextOfItsType(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a tuple", "object o = (1, \"b\"); return o + \"a\";"),
            ("a tuple of floats and tuples", "object o = (0.1f, (true, 'c')); return $\"{o}\" + o.ToString();"),
            ("a tuple of everything", "object o = (new[] { 1 }, new List<int>(), (1, 0.1f), Tone.Cold, new Money(1.50m)); return \"\" + o;"),
            ("a tuple a field and a property hold", "var p = new Pair(); object a = p.Held; object b = p.Prop; object c = p.Items; return \"\" + a + b + c;"),
            ("a tuple, which a box copies", "var t = (A: 1, B: 0.5f); object o = t; t.A = 2; return \"\" + o + t;"),
            ("an array", "object o = new int[2]; return o + \"a\";"),
            ("a list", "object o = new List<int> { 1 }; return \"\" + o + o.ToString();"),
            ("what a split, a ToArray and a ToList answer", "object a = \"a b\".Split(' '); object b = new List<int> { 1 }.ToArray(); object c = new[] { 1, 2 }.Where(x => x > 1).ToList(); return \"\" + a + b + c;"),
            ("a dictionary, a set and a queue", "object a = new Dictionary<string, int>(); object b = new HashSet<string>(); object c = new Queue<string>(); return \"\" + a + b + c;"),
            ("an anonymous object", "object o = new { A = 1, B = \"x\", F = 0.1f }; return \"\" + o;"),
            ("a pair", "object o = new KeyValuePair<string, float>(\"a\", 0.1f); return \"\" + o;"),
            ("a delegate", "object o = (Func<int>)(() => 1); return \"\" + o;"),
            ("a nullable tuple", "(int, float)? t = (1, 0.1f); object? o = t; t = null; object? n = t; return \"\" + o + n + \"|\";"),
            ("what a conditional answers", "var yes = true; object o = yes ? (1, 0.1f) : new int[1]; return \"\" + o;"),
            ("an interface", "IComparable c = (1, 0.1f); IEquatable<Money> m = new Money(1.5m); return \"\" + c + m;"),
            ("an array of objects", "object[] xs = { (1, 2), (0.1f, 'c'), new[] { 1 } }; return \"\" + xs[0] + xs[1] + xs[2];"),
            ("a loop over tuples", "var s = \"\"; foreach (object o in new[] { (1, 0.1f), (3, 4f) }) s += o; return s;"),
            ("a join and a composite format", "object o = (1, 0.1f); return string.Join(\"|\", new object[] { o, new[] { 1 }, new List<int>() }) + string.Format(\"{0}|{1}\", o, new int[1]);"),
            ("a builder's", "var b = new System.Text.StringBuilder(); object o = new int[1]; b.Append((1, 0.1f)).Append(o).Append(new { A = 1 }).AppendFormat(\"{0}{1}\", (2, 0.2f), o); return b.ToString();"),
            ("a Convert.ToString and a Concat", "object o = (1, 0.1f); return Convert.ToString(o) + Convert.ToString((object)new int[1]) + string.Concat(o, new int[1], \"|\") + string.Concat(new object[] { o, 1 });"),
            ("an interface that is no collection's", "ICloneable a = new int[2]; System.Collections.IStructuralEquatable b = (1, 0.1f); ICloneable c = (Action)(() => { }); return \"\" + a + b + c;"),
            ("a collection of the app's, whose text a derived one writes", "Plain p = new Loud(); object o = p; object q = new Plain(); return \"\" + o + p + p.Show() + q;"),
            ("a lambda's answer", "Func<object> f = () => (1, 0.1f); Func<int, object> g = x => new List<int> { x }; return \"\" + f() + g(1);"),
            ("a dictionary's values", "var d = new Dictionary<string, object> { [\"a\"] = (1, 0.1f), [\"b\"] = new List<int>() }; return \"\" + d[\"a\"] + d[\"b\"] + string.Join(\",\", d);"),
            ("a cast", "return (object)(1, 0.1f) + \"a\" + ((object)new List<int>()).ToString() + ((IComparable)(2, 0.2f));"),
            ("a record's member", "return new Holds(new List<int> { 1 }).ToString() + new Holds((1, 0.1f)) + new Holds(new[] { 1 });"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void HeldAsAnObject_ItIsStillEqualAsItWas(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("two lists", "object a = new List<int> { 1 }; object b = new List<int> { 1 }; return a.Equals(b) + \"|\" + a.Equals(a);"),
            ("two tuples", "object a = (1, 2); object b = (1, 2); return a.Equals(b) + \"|\" + (a.GetHashCode() == b.GetHashCode());"),
            ("two anonymous objects", "object a = new { A = 1 }; object b = new { A = 1 }; return a.Equals(b) + \"|\" + a.Equals(1);"),
            ("two colors", "object a = Color.White; object b = Color.White; return a.Equals(b) + \"|\" + a.Equals(Color.Black);"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void KeptByARecordAsACollectionsInterface_ItIsItsTypesName(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a record's members", "return new Named(new List<int> { 1 }, new[] { \"a\" }).ToString();"),
            ("a member set by an initializer and by a with", "var a = new Kept { Items = new[] { 1 } }; return a.ToString() + (a with { Items = new List<int>() }) + new Kept();"),
            ("a member assigned", "var a = new Kept(); a.Items = new HashSet<int>(); return a.ToString();"),
            ("what a conditional and a ?? answer", "var yes = true; List<string>? none = null; return new Named(yes ? new List<int>() : new int[1], none ?? (IEnumerable<string>)new string[1]).ToString();"),
            ("an empty one", "return new Named(null!, null!).ToString();"),
            ("a tuple's element", "(IReadOnlyList<int> Items, int N) t = (new List<int>(), 1); return t.ToString();"),
            ("a collection of the app's", "return new Named(new Own(), new[] { \"a\" }).ToString();"),
            ("a member given one where it has none", "var a = new Blank(); a.Items ??= new List<int>(); return a.ToString();"),
            ("a tuple's element assigned", "(IReadOnlyList<int>? Items, int N) t = (new int[0], 1); t.Items = new List<int>(); var s = t.ToString(); t.Items = null; t.Items ??= new int[1]; return s + t;"));

    /// <summary>The places C# makes an <c>object</c> of a value without a conversion of its own in the source.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void HeldAsAnObjectWithNoConversionWritten_ItWritesTheTextOfItsType(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("the left of a ??", "List<int>? list = [1, 2]; List<int>? no = null; object fallback = \"none\"; object a = list ?? fallback; object b = no ?? fallback; return $\"{a}|{b}\";"),
            ("a nullable tuple on the left of a ??", "(int, float)? t = (1, 0.1f); (int, float)? no = null; object fallback = new int[1]; object a = t ?? fallback; object b = no ?? fallback; t = (2, 0.2f); return $\"{a}|{b}\";"),
            ("a member and a float on the left of a ??", "Tone? t = Tone.Cold; float? f = 0.1f; Tone? no = null; object fallback = \"none\"; object a = t ?? fallback; object b = f ?? fallback; object c = no ?? fallback; return $\"{a}|{b}|{c}|{a is Tone.Cold}|{b is 0.1f}\";"),
            ("a number on the left of a ?? of another", "int? n = 1; int? no = null; long big = 5; var a = n ?? big; var b = no ?? big; return a + 1L + \"|\" + (b + 1L);"),
            ("a left of a ?? a record keeps", "List<int>? list = [1]; IReadOnlyList<int> other = new int[1]; return new Named(list ?? other, null!).ToString();"),
            ("an as", "var a = new List<int> { 1, 2 } as object; var b = Color.White as object; var c = (1, 0.1f) as object; var d = \"x\" as object; return $\"{a}|{b}|{c}|{d}\";"),
            ("a type pattern", "var list = new List<int> { 1 }; return (list is object a ? $\"{a}\" : \"\") + (Color.White is object b ? $\"{b}\" : \"\") + ((1, 0.1f) is object c ? $\"{c}\" : \"\") + (new { A = 0.1f } is object d ? $\"{d}\" : \"\");"),
            ("a type pattern over a variable", "var t = (A: 1, B: 0.1f); var s = t is object o ? $\"{o}\" : \"\"; if (t is object p) { t.A = 3; s += p; } return s + t;"),
            ("a type pattern in a switch", "int[]? xs = { 1 }; var s = xs switch { object o => $\"{o}\", _ => \"\" }; switch (xs) { case object c: return s + c; default: return s; }"),
            ("a cast in a Concat and a Format", "return string.Concat((object)new List<int> { 1, 2 }, \"a\") + string.Concat((object)(1, 0.1f), \"b\", (IComparable)(2, 0.2f)) + string.Format(\"{0}|{1}\", (IComparable)(1, 0.1f), (object)new int[1]) + string.Format(\"{0}\", (ICloneable)new int[1]);"),
            ("a lambda and a method group", "object a = () => 1; object b = (int x) => x > 1; object d = () => { }; static int Two() => 2; object e = Two; return $\"{a}|{b}|{d}|{e}\";"),
            ("a lambda handed as a T", "return Shows.Show<Action>(() => { }) + Shows.Show<Func<int, int>>(x => x + 1) + new Bag<Action> { At = () => { }, Kept = () => { } }.Text() + new Boxed<Func<int>>(() => 1);"),
            ("a lambda held is still called", "object a = (int x) => x + 1; var bag = new Bag<Func<int, int>> { At = x => x * 2 }; return ((Func<int, int>)a)(1) + \"|\" + bag.At(4) + \"|\" + Shows.Same<Func<int, int>>(x => x - 1)(4);"),
            ("bytes the platform made", "var bytes = System.Text.Encoding.UTF8.GetBytes(\"ab\"); object o = bytes; object same = bytes; object other = System.Text.Encoding.UTF8.GetBytes(\"ab\"); return $\"{o}|{bytes.Show()}|{o.Equals(same)}|{o.Equals(other)}\" + new Holds(bytes);"));

    /// <summary>What writes its members keeps the type of a collection wherever C# hands it one.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void KeptByWhatWritesItsMembers_ACollectionIsItsTypesName(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a tuple converted to one of interfaces", "(List<int> Items, int N) a = (new() { 1 }, 1); (IReadOnlyList<int> Items, int N) b = a; ((IEnumerable<int> X, int Y) In, int N) c = (a, 2); (object O, long N) d = a; return b.ToString() + c + d;"),
            ("a tuple a method answers as one of interfaces", "(int[], List<string>) Make() => (new int[1], new()); (IEnumerable<int>, IReadOnlyCollection<string>) t = Make(); return t.ToString();"),
            ("a deconstruction into a T", "var bag = new Bag<int[]>(); (bag.At, var n) = (new[] { 1 }, 2); (bag.Kept, _) = (bag.At, 3); return bag.Text() + n;"),
            ("a deconstruction into a T that is an object or an interface", "(List<int>, (int, float)) Make() => (new() { 1 }, (1, 0.1f)); var bag = new Bag<object>(); (bag.At, bag.Kept) = Make(); var held = new Bag<IReadOnlyList<int>>(); (held.At, _) = Make(); held.Kept = new int[1]; return bag.Text() + held.Text();"),
            ("a deconstruction into a record's member", "(List<int>, int) Make() => (new() { 1 }, 2); var r = new Kept(); (r.Items, var n) = Make(); var s = r.ToString(); (r.Items, r.Field) = (new HashSet<int>(), new List<int>()); return s + r + n + new Filled(new List<int>(), 3);"),
            ("a deconstruction into a tuple's element", "(IReadOnlyList<int>? Items, int N) t = (null, 0); (t.Items, t.N) = (new List<int>(), 1); return t.ToString();"),
            ("a deconstruction whose value is read", "var r = new Kept(); var t = ((r.Items, r.Field) = (new HashSet<int>(), new List<int>())); return r.ToString() + t;"),
            ("a record's computed member", "var a = new Cart(); return a.ToString() + $\"{a.Ids}{a.Later()().Count}\";"),
            ("an anonymous object's member", "var yes = true; return new { Items = (IReadOnlyList<int>)new List<int> { 1 }, Others = yes ? (IEnumerable<int>)new int[1] : new List<int>() }.ToString() + new { A = (IReadOnlyList<int>)new int[1] };"),
            ("a pair's halves", "return new KeyValuePair<string, IReadOnlyList<int>>(\"a\", new List<int>()).ToString() + new KeyValuePair<IEnumerable<int>, int>(new int[1], 1) + KeyValuePair.Create<string, IReadOnlyList<int>>(\"b\", new int[1]);"),
            ("in an invariant hole", "var r = new Kept(); r.Items = new List<int> { 1 }; return FormattableString.Invariant($\"{r.Items}|{r}\") + string.Create(System.Globalization.CultureInfo.InvariantCulture, $\"{r.Items}\");"),
            ("what an in reads", "return Shows.Read<IReadOnlyList<int>>(new List<int>()) + Shows.Read<IEnumerable<int>>(new int[1]) + Shows.Read<object>((1, 0.1f)) + Shows.Read<IReadOnlyList<int>>(null!);"),
            ("an in handed on to an in", "var xs = new List<int> { 1, 2 }; var ys = new int[1]; var t = (1, 0.1f); return Shows.Outer(in xs) + Shows.OuterRef(ref ys) + Shows.OuterColor(Color.White) + Shows.OuterOfT(in xs) + Shows.OuterOfT(in t);"));

    /// <summary>What C# makes for a collection expression held as an interface is a type of its choice, whose name the text is.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACollectionExpression_IsTheNameOfWhatCSharpMakesForIt(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("none, one and more", "return new Named([], []).ToString() + new Named([1], [\"a\"]) + new Named([1, 2], [\"a\", \"b\"]);"),
            ("a list where one can be added to", "var r = new Sized([]); r.Xs.Add(3); (ICollection<int> A, int N) t = ([1], 1); return r.ToString() + r.Xs.Count + new Sized([1, 2]) + t;"),
            ("spread", "var xs = new List<int> { 1 }; IEnumerable<int> walked = xs.Where(x => x > 0); IReadOnlyList<int> held = xs; ICollection<int> face = xs; var arr = new int[2]; return new Named([.. xs], [.. walked.Select(x => \"\" + x)]).ToString() + new Named([1, .. arr], []) + new Named([1, .. walked], []) + new Named([.. held], []) + new Named([.. face], []) + new Named([.. walked], []);"),
            ("a member's first value and a with", "return new Kept { Items = [1] }.ToString() + (new Kept() with { Items = [], Field = [1, 2] }) + new Blank { Items = [] };"),
            ("in a tuple, a conditional, a cast and an anonymous object", "var yes = true; (IReadOnlyList<int> A, IList<string> B) t = ([1], []); return t.ToString() + new Named(yes ? [1, 2] : [], []) + new Named((IReadOnlyList<int>)[1], []) + new { A = (IEnumerable<int>)[1, 2] };"),
            ("handed as a T", "return Shows.Show<IReadOnlyList<int>>([]) + Shows.Show<IReadOnlyList<(int, string)>>([(1, \"a\")]) + new Bag<IReadOnlyList<int>> { At = [1], Kept = [] }.Text();"),
            ("cast on its way to an object", "object a = (IReadOnlyList<int>)new[] { 1, 2 }; object b = (IReadOnlyList<int>)[1, 2]; dynamic c = (IEnumerable<int>)new List<int>(); return a + \"|\" + b + \"|\" + c + string.Format(\"{0}{1}\", (IReadOnlyList<int>)new[] { 1 }, (IReadOnlyList<int>)[3]);"),
            ("the same collection after", "IReadOnlyList<int> xs = [1, 2]; var a = new Named([1, 2], []); return \"\" + a.Items.Count + a.Items[1] + (new Sized([1]).Xs is [1]) + xs.Count;"));

    /// <summary>A choice between two is told each side's type, wherever a T takes what it answers.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AChoiceHandedAsATypeParameter_IsTheTextOfTheOneChosen(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a conditional", "var yes = true; var arr = new int[1]; var list = new List<int>(); return Shows.Show<IReadOnlyList<int>>(yes ? arr : list) + Shows.Show<IReadOnlyList<int>>(!yes ? arr : list);"),
            ("a coalesce", "List<int>? none = null; return Shows.Show<IReadOnlyList<int>>((IReadOnlyList<int>?)none ?? new int[1]) + Shows.Show<IEnumerable<int>>(none ?? (IEnumerable<int>)new int[1]);"),
            ("a switch", "var n = 1; return Shows.Show<IReadOnlyList<int>>(n switch { 1 => new int[1], _ => new List<int>() }) + Shows.Show<IReadOnlyList<int>>(n switch { 2 => new int[1], _ => (new List<int>()) });"));

    /// <summary>A name told to an array takes nothing from what an array refuses: one behind an <c>IList</c> still has its size.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnArrayToldItsNameKeepsItsSize(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("in a record", "var r = new Sized(new int[1]); try { r.Xs.Add(2); return \"grew\" + r; } catch (NotSupportedException) { return \"kept\" + r; }"),
            ("in a with", "var r = new Sized(new List<int>()) with { Xs = new int[1] }; try { r.Xs.Add(2); return \"grew\"; } catch (NotSupportedException) { return \"kept\"; }"),
            ("in a tuple", "(IList<int> Xs, int N) t = (new int[1], 1); try { t.Xs.Add(2); return \"grew\" + t; } catch (NotSupportedException) { return \"kept\" + t; }"),
            ("handed as a T", "return \"\" + Shows.Grows<IList<int>>(new int[1]) + Shows.Grows<IList<int>>(new List<int>());"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void HeldAsATypeParameter_ItWritesTheTextOfItsType(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a field and a property", "return new Bag<int[]> { At = new[] { 1 }, Kept = new int[2] }.Text() + new Bag<(int, float)> { At = (1, 0.1f), Kept = (2, 0.2f) }.Text();"),
            ("an assignment", "var bag = new Bag<List<int>>(); bag.At = new List<int> { 1 }; bag.Kept = bag.At; return bag.Text();"),
            ("a constructor's parameter", "return new Boxed<int[]>(new[] { 1 }).ToString() + new Boxed<(int, float)>((1, 0.1f));"),
            ("a local function's", "string Show<T>(T v) => \"v=\" + v; return Show((1, 0.1f)) + Show(new List<int>()) + Show(new { A = 1 });"),
            ("an extension's receiver", "return (1, 0.1f).Show() + new[] { 1 }.Show() + new List<int> { 1 }.Show();"),
            ("an extension block's", "var t = (1, 0.1f); return t.Shown + new[] { 1 }.Shown + t.Doubled();"),
            ("handed on, constrained and held as an object", "return Shows.Twice(new List<int> { 1 }) + Shows.Twice((1, 0.1f)) + Shows.Constrained(new[] { 1 }) + Shows.AsAnObject(new { A = 0.1f }) + Shows.AsAnObject(new List<int>());"),
            ("a variable written after", "var t = (A: 1, B: 0.1f); var s = Shows.Show(t); t.A = 9; return s + t + Shows.Show(t);"),
            ("a nullable one", "(int, float)? t = (1, 0.1f); (int, float)? none = null; return t.Show() + none.Show();"),
            ("what an in reads", "var a = new[] { 1 }; var t = (1, 0.1f); var bag = new Bag<(int, float)> { At = (3, 0.3f), Kept = (4, 0.4f) }; return Shows.Read(in a) + Shows.Read(t) + Shows.Read(in t) + Shows.Read((2, 0.2f)) + Shows.Read(in bag.At) + Shows.Read(bag.Kept) + Shows.Read(Shows.Same(t));"),
            ("variables lent by ref and out", "var a = new[] { 1 }; var b = new[] { 2, 3 }; Shows.Swap(ref a, ref b); var t = (1, 2f); var u = (3, 4f); Shows.Swap(ref t, ref u); var s = Shows.Lent(new[] { 1 }, out var same); return a.Length + \"\" + b.Length + t + u + s + same[0];"),
            ("the values of a params", "return Shows.Listed((1, 0.1f), (2, 0.2f)) + Shows.Listed(new[] { 1 }, new[] { 2 }) + Shows.ListedTwo((1, 0.1f), (2, 0.2f));"),
            ("a type C# is told, and a new of it", "return Shows.Show<IReadOnlyList<int>>(new[] { 1 }) + Shows.Show<object>((1, 0.1f)) + Shows.Show<(long, float)>((1, 0.1f)) + Shows.Show<List<int>>(new());"),
            ("a member given one where it has none", "var bag = new Bag<int[]>(); bag.At ??= new[] { 1 }; bag.Kept ??= new int[2]; return bag.Text();"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void HeldAsADynamic_ItWritesTheTextOfItsType(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("nothing", "dynamic? d = null; return d + \"a\" + (\"b\" + d);"),
            ("nothing, added to", "dynamic? d = null; d += \"a\"; return d;"),
            ("a bool", "dynamic d = true; return d + \"a\" + (\"b\" + d);"),
            ("a number", "dynamic d = 1.5; return d + \"a\" + (\"b\" + d);"),
            ("a tuple and a list", "dynamic d = (1, 0.1f); dynamic e = new List<int>(); return d + \"a\" + (\"b\" + e);"),
            ("two numbers", "dynamic d = 1; return d + 2;"),
            ("a number and a text", "dynamic d = 1; dynamic e = \"x\"; return d + e;"),
            ("an object a text is added to", "object o = 1; o += \"a\"; o += \"b\"; return o;"),
            ("an object after a text, and before one", "dynamic d = 1; object o = (1, 0.1f); return d + \" \" + o + \"|\" + (o + (\"a\" + d));"),
            ("what is added after a text", "dynamic d = 1; return d + \"a\" + true + Tone.Cold + 0.1f + 1.50m + 5L + (int?)null + 'c' + new List<int>() + (true + (\"b\" + d));"),
            ("an object after a sum that added a text", "dynamic d = 1; object o = Tone.Cold; return (d += \"a\") + o + true + d;"),
            ("two numbers, and then a text", "dynamic d = 1; dynamic e = 2; object o = 3; return d + e + \"a\" + o + (d + e);"));

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AValueHeldAsData_WritesItsRecordsText(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations,
            ("a color", "object o = Color.White; return \"\" + o + $\"{o}\" + o.ToString();"),
            ("a curve", "object o = new Curve(0.2f, 0f, 0.1f, 1f); return \"\" + o + $\"{o}\" + o.ToString();"),
            ("joined and formatted", "object o = Color.White; return string.Join(\"|\", new object[] { o, Color.Black }) + string.Format(\"{0,5}|{1}\", o, Color.Black);"),
            ("in a list and a tuple", "var xs = new List<object> { Color.White }; object o = (Color.Black, 1); return \"\" + xs[0] + o;"),
            ("in a generic body", "return Color.White.Show() + new Boxed<Color>(Color.Black);"));
}
