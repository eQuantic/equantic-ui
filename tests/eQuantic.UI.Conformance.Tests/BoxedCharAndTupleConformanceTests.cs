using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A char held as <c>object</c> or as an interface, and a char, a float or an enum's member inside a tuple or a pair held
/// so, keep their .NET type (#3169). The browser holds a char as a string of one character, so a char held as an
/// <c>object</c> was that text: it equalled it, was found under it in a dictionary, was a <c>string</c> to a type test and
/// ordered as a text does. Inside a tuple nothing was boxed at all, so a member compared as the text of its key.
/// <para>
/// <c>Min</c>, <c>Max</c> and <c>Sort</c> over objects, <c>Comparer&lt;object&gt;.Default</c> and <c>IComparable.CompareTo</c> are
/// refused by the build, and the text of a tuple held as an object is #2883's: no row asks them. A text of one character cast
/// to a char passes where .NET refuses it, since a char boxed by code that knows no type of it, a type parameter's or the
/// server's, is that text; and a cast to a class asks nothing, as every downcast to one here.
/// </para>
/// </summary>
public class BoxedCharAndTupleConformanceTests
{
    /// <summary>The types the cases name, declared on both sides.</summary>
    private const string Types = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Globalization;
        using System.Linq;
        using System.Text;

        public enum Tone { Warm, Cool, Apt }
        public enum Other { Warm, Cool }
        public record Held(object Value, IComparable Order);
        public record Own { public object Made { get; init; } = 'd'; public object? Arrow => 'e'; }
        public static class Fixed
        {
            public static readonly object Letter = 'a';
            public static readonly object[] All = ['b', "b"];
            public static object Pair { get; } = (1, 'c');
        }
        public struct Slot { public object Value; public int At; }
        public interface IGives { object Get(); }
        public interface ITakes { string Take(char value); }
        public interface ITakesATone { string Take(Tone value); }
        public class Letter : IGives { public char Get() => 'a'; object IGives.Get() => Get(); }
        public class Mood : IGives { public Tone Get() => Tone.Cool; object IGives.Get() => Get(); }
        public interface IHolds { IEnumerable All(); IEnumerable Kinds(); }
        public interface ITakesAll { string Take(List<char> all); }
        public class Letters : IHolds
        {
            public char[] All() => ['a', 'b'];
            public List<(Tone, float)> Kinds() => [(Tone.Cool, 0.5f)];
            IEnumerable IHolds.All() => All();
            IEnumerable IHolds.Kinds() => Kinds();
        }
        public class AllTaker : ITakesAll
        {
            public string Take(IEnumerable all) { var said = ""; foreach (object? one in all) said += Through.Kind(one) + ","; return said; }
            string ITakesAll.Take(List<char> all) => Take(all);
        }
        public class Shelf : IEnumerable
        {
            private readonly List<object?> _all = new();
            public void Add(object? one) => _all.Add(one);
            public IEnumerator GetEnumerator() { foreach (var one in _all) yield return one; }
            public string Kinds() { var said = ""; foreach (var one in _all) said += Through.Kind(one) + ","; return said; }
        }
        public class Taker : ITakes { public string Take(object value) => Through.Kind(value); string ITakes.Take(char value) => Take((object)value); }
        public class ToneTaker : ITakesATone { public string Take(object value) => Through.Kind(value); string ITakesATone.Take(Tone value) => Take((object)value); }
        public class Vowel : IEquatable<char> { public bool Equals(char other) => other == 'a'; }
        public class Cool : IEquatable<Tone> { public bool Equals(Tone other) => other == Tone.Cool; }
        public class Half : IEquatable<float> { public bool Equals(float other) => other == 0.5f; }
        public class First : IEquatable<(int, char)> { public bool Equals((int, char) other) => other.Item1 == 1 && other.Item2 == 'a'; }
        public class Several : IEquatable<(int, char)>, IEquatable<string> { public bool Equals((int, char) other) => other.Item2 == 'a'; public bool Equals(string? other) => other == "a"; }
        public class Moods : IEquatable<(Tone, float)>, IEquatable<int> { public bool Equals((Tone, float) other) => other.Item1 == Tone.Cool; public bool Equals(int other) => other == 3; }
        public class Rank(int level) : IComparable { public int CompareTo(object? o) => o is char c ? c - level : o is string ? -1 : 1; }

        public class Shelved { public object Kept = 'a'; public dynamic Loose = "n"; public string Fill() => Lent.Fill(ref Kept) + Lent.Set(ref Loose) + (Loose is 'b' ? "b" : "none"); }
        public static class Lent
        {
            public static string Fill(ref dynamic d) { string was = Asked(d); d = "x"; return was + (d is string); }
            public static void Make(out dynamic d) { d = "y"; }
            public static string Read(in dynamic d) => Asked(d);
            public static string Pass(ref object o) => Fill(ref o) + Through.Kind(o);
            public static string Look(in object o) => Read(in o) + Through.Kind(o);
            public static string Set(ref object o) { var was = Through.Kind(o); o = 'b'; return was; }
            public static void Put(out object o) { o = 'b'; }
            public static string Asked(dynamic d) => (d is 'a' ? "a" : "none") + (d == 'a') + (d is char);
        }

        public static class Through
        {
            public static object Any(object value) => value;
            public static IComparable Face(IComparable value) => value;
            public static object Boxed<T>(T value) => value!;
            public static object Handed((int, char) value) => value;
            public static (int, char) Made() => (1, 'x');
            public static T First<T>(object held) => (((T, int))held).Item1;
            public static T Second<T>(object held) => ((KeyValuePair<string, T>)held).Value;
            public static T Deep<T>(object held) => (((int, (T, string)))held).Item2.Item1;
            public static T? Perhaps<T>(object? held) where T : struct => (((T, int)?)held)?.Item1;
            public static List<T> Firsts<T>(IEnumerable all) => all.Cast<(T, int)>().Select(t => t.Item1).ToList();
            public static T Get<T>(Dictionary<string, object> bag, string key) => (T)bag[key];
            public static void Put<T>(Dictionary<string, object> bag, string key, T value) => bag[key] = value!;
            public static bool Ask<T>(IEquatable<T> face, T value) => face.Equals(value);
            public static T? Maybe<T>(object? value) where T : struct => (T?)value;
            public static List<T> Kept<T>(IEnumerable<object> all) { var kept = new List<T>(); foreach (var one in all) kept.Add((T)one); return kept; }
            public static string Kind(object? value) => value switch
            {
                null => "null", char c => "char " + c, string s => "string " + s, int i => "int " + i, Tone t => "tone " + t,
                (int a, char b) => "int and char " + a + b, (int a, string b) => "int and string " + a + b, _ => "other",
            };
            public static string Params(params object[] all) => string.Join("|", all.Select(Kind));
            public static string Try(Func<object?> asked)
            {
                try { return "" + asked(); }
                catch (InvalidCastException e) { return e.Message; }
                catch (ArgumentException e) { return e.Message; }
                catch (InvalidOperationException e) { return e.Message; }
                catch (FormatException e) { return e.Message; }
                catch (NullReferenceException) { return "null"; }
            }
        }
        """;

    /// <summary>What a char held as an object is, and is not.</summary>
    private static readonly (string Name, string Statements)[] AChar =
    [
        ("equals its text", """object c = 'a'; object s = "a"; return c.Equals(s) + "|" + s.Equals(c) + "|" + Equals(c, s) + "|" + Equals(s, c) + "|" + c.Equals("a") + "|" + "a".Equals(c);"""),
        ("equals a char", """object c = 'a'; object d = 'a'; return c.Equals(d) + "|" + c.Equals('a') + "|" + 'a'.Equals(c) + "|" + 'b'.Equals(c) + "|" + Equals(c, 'a') + "|" + 'a'.Equals((object)"a");"""),
        ("equals a number", """object c = 'a'; return c.Equals(97) + "|" + ((object)97).Equals(c) + "|" + 'a'.Equals((object)97);"""),
        ("a nullable char", """char? some = 'a'; char? none = null; object o = some; object? n = none; return (o is char) + "|" + (n is null) + "|" + (char?)o + "|" + ((char?)n is null);"""),
        ("hashes as itself", """object c = 'a'; return (c.GetHashCode() == 'a'.GetHashCode()) + "|" + (c.GetHashCode() == ((object)'a').GetHashCode());"""),
        ("prints", """object c = 'a'; return c + "|" + $"{c}" + "|" + $"{c,3}" + "|" + c.ToString() + "|" + string.Format("{0}|{0,-3}|", c) + string.Concat(c, "b", c) + string.Join(",", c, 'b', "c") + new StringBuilder().Append(c).Append('b');"""),
        ("prints where it is boxed for the call", """var c = 'a'; return string.Format("{0}|{1}", c, 'b') + string.Concat(c, 1, 'b') + string.Join(",", c, 1, 'b') + $"{c,4}|{c,-2}|" + string.Format(CultureInfo.InvariantCulture, "{0}{1}{2}{3}", c, 'b', 1, 'd');"""),
        ("beside a text that holds none", """var parts = new string[2]; object c = 'a'; var b = 'b'; IComparable f = 'f'; return parts[0] + c + "|" + (parts[1] + b) + "|" + (b + parts[1]) + "|" + parts[0] + f + "|" + string.Concat(parts[0], c, b) + "|" + string.Concat(parts[0], b) + "|" + $"{parts[0]}{c}{b}" + "|" + string.Format("{0}{1}{2}", parts[0], c, b) + "|" + parts[1] + (1, 'x');"""),
        ("added to a text that holds none", """var parts = new string[3]; object c = 'a'; dynamic d = c; parts[0] += c; parts[1] += 'b'; parts[2] += d; string said = parts[0] + d; return said + "|" + parts[1] + "|" + parts[2];"""),
        ("no text of its own beside one", """object c = 'a'; var s = c as string; return s + c + "|" + (c is string x ? x + c : "none") + "|" + (c is char y ? s + y : "none") + "|" + (s ?? "") + 'z';"""),
        ("is a char and no text", """object c = 'a'; object s = "a"; return (c is char) + "|" + (c is string) + "|" + (s is char) + "|" + (s is string) + "|" + (c is 'a') + "|" + (s is 'a') + "|" + (c is "a") + "|" + (s is "a");"""),
        ("as", """object c = 'a'; object s = "a"; return (c as string ?? "none") + "|" + (c as char? ?? '-') + "|" + (s as char? ?? '-') + "|" + (s as string);"""),
        ("bound by a pattern", """object c = 'a'; return (c is char x && x == 'a') + "|" + (c is char { } y ? "" + y : "no") + "|" + (c is char and 'a') + "|" + (c is char and not 'a') + "|" + (c is >= 'a' and <= 'z') + "|" + (c is > 'a') + "|" + ((object)"a" is >= 'a');"""),
        ("taken apart by a var pattern", """object a = (1, 'x'); object b = "ab"; object? none = null; return (a is var (n, c) ? "" + n + c + (c is char) : "no") + "|" + (b is var (x, y) ? "yes" : "no") + "|" + (a is var (p, q, r) ? "yes" : "no") + "|" + (none is var (s, t) ? "yes" : "no");"""),
        ("in a switch", """return Through.Kind('a') + "|" + Through.Kind("a") + "|" + Through.Kind(97) + "|" + Through.Kind(null) + "|" + Through.Params('a', "a", 1, Tone.Cool);"""),
        ("in a switch of constants", """string Of(object o) { switch (o) { case 'a': return "char"; case "a": return "text"; case 1: return "one"; default: return "none"; } } return Of('a') + "|" + Of("a") + "|" + Of(1) + "|" + Of('b');"""),
        ("in a switch expression of constants", """string Of(object o) => o switch { 'a' => "char", "a" => "text", _ => "none" }; return Of('a') + "|" + Of("a") + "|" + Of('b');"""),
        ("unboxed", """object c = 'a'; return (char)c + "|" + ((char)c + 1) + "|" + Through.Try(() => (int)c) + "|" + Through.Try(() => (char)(object)97);"""),
        ("converted", """object c = '7'; return Through.Try(() => Convert.ToInt32(c)) + "|" + Through.Try(() => Convert.ToInt64(c)) + "|" + Through.Try(() => Convert.ToByte(c)) + "|" + Convert.ToString(c) + "|" + Convert.ToChar(c) + "|" + Through.Try(() => Convert.ToDouble(c)) + "|" + Through.Try(() => Convert.ToBoolean(c)) + "|" + Through.Try(() => Convert.ToDecimal(c)) + "|" + Through.Try(() => Convert.ToSingle(c));"""),
        ("a text converted", """object s = "7"; return Convert.ToInt32(s) + "|" + Convert.ToDouble(s) + "|" + Convert.ToChar(s) + "|" + Convert.ToDecimal(s);"""),
        ("compared with an object", """object c = 'a'; object s = "a"; string Of(char a, object? b) => Through.Try(() => a.CompareTo(b)); return Of('b', c) + "|" + Of('a', c) + "|" + Of('A', c) + "|" + Of('a', null) + "|" + Of('a', s) + "|" + Of('a', 97);"""),
        ("a comparable of the app's asked", """return new Rank(97).CompareTo('c') + "|" + new Rank(97).CompareTo("c");"""),
        ("held by a record and a struct", """var a = new Held('a', 'b'); var b = new Held("a", "b"); var c = new Slot { Value = 'a' }; var d = new Slot { Value = "a" }; return (a == b) + "|" + (a == new Held('a', 'b')) + "|" + a + "|" + c.Equals(d) + "|" + c.Equals(new Slot { Value = 'a' }) + "|" + (a.Value is char);"""),
        ("held by an anonymous object", """var a = new { V = (object)'a' }; var b = new { V = (object)"a" }; return a.Equals(b) + "|" + a.Equals(new { V = (object)'a' }) + "|" + a;"""),
        ("cast to a text", """object c = 'a'; object s = "a"; object? n = null; IComparable f = 'a'; var walked = ""; return Through.Try(() => (string)c) + "|" + (string)s + "|" + ((string?)n is null) + "|" + Through.Try(() => (string)f) + "|" + Through.Try(() => (string)(object)1) + "|" + Through.Try(() => (string)(object)Tone.Cool) + "|" + Through.Try(() => (string)(object)(1, 'a')) + "|" + Through.Try(() => { foreach (string one in new object[] { "a", 'b' }) walked += one; return walked; }) + "|" + walked + "|" + Through.Try(() => string.Concat(new object[] { "a", 'b' }.Cast<string>())) + "|" + string.Concat(new object[] { "a", "b" }.Cast<string>());"""),
        ("through an interface", """IComparable c = 'a'; IFormattable f = 'a'; IEquatable<char> q = 'a'; return (c is char) + "|" + (c is string) + "|" + c + "|" + (char)c + "|" + q.Equals('a') + "|" + q.Equals('b') + "|" + q.Equals((object)'a') + "|" + q.Equals((object)"a") + "|" + (f is char) + "|" + (f is 'a') + "|" + f;"""),
        ("held as a value type", """ValueType v = 'a'; return v.Equals("a") + "|" + v.Equals('a') + "|" + (v is char) + "|" + (char)v;"""),
        ("in a sequence of objects", """object[] all = { 'a', "a", 1, 'b' }; return all.OfType<char>().Count() + "|" + all.OfType<string>().Count() + "|" + string.Concat(all.OfType<char>()) + "|" + all.Count(x => x is char) + "|" + new object[] { 'a', 'b' }.Cast<char>().Max();"""),
        ("walked as chars", """var said = ""; foreach (char c in new object[] { 'a', 'b' }) said += (char)(c + 1); IEnumerable all = new List<object> { 'c' }; foreach (char c in all) said += c; return said;"""),
        ("a text walked as objects", """var said = ""; foreach (object c in "ab") said += c is char ? "c" : "s"; return said + "|" + "ab".Cast<object>().Count(x => x is char) + "|" + "ab".Select(x => (object)x).Contains("a") + "|" + "ab".Select(x => (object)x).Contains('a');"""),
        ("spread into objects", """char[] chars = ['a', 'b']; List<object> all = [.. chars, "a"]; return all.Count(x => x is char) + "|" + all.IndexOf("a") + "|" + all.IndexOf('b') + "|" + all.Contains('a');"""),
        ("in an array of objects", """object[] all = { 'a', "a" }; return Array.IndexOf(all, "a") + "|" + Array.IndexOf(all, 'a') + "|" + all.SequenceEqual(new object[] { 'a', "a" }) + "|" + all.SequenceEqual(new object[] { "a", 'a' });"""),
        ("a reference", """object c = 'a'; object d = 'a'; return (c == d) + "|" + ReferenceEquals(c, c) + "|" + (c != null);"""),
        ("a delegate of its Equals", """Func<object, bool> of = 'a'.Equals; Func<object, bool> tone = Tone.Cool.Equals; return of('a') + "|" + of("a") + "|" + tone(Tone.Cool) + "|" + tone(Other.Cool) + "|" + new object[] { 'a', "a" }.Count('a'.Equals);"""),
        ("a nullable one converted", """char? c = '7'; return Convert.ToInt32(c) + "|" + Convert.ToInt32((object)'7') + "|" + Convert.ToInt32('7');"""),
        ("a conditional", """string Of(bool b) { object o = b ? 'a' : "a"; return Through.Kind(o); } return Of(true) + "|" + Of(false);"""),
        ("a default", """object o = default(char); return (o is char) + "|" + ((char)o == '\0') + "|" + o.Equals('\0');"""),
        ("in an initializer", """return Through.Kind(Fixed.Letter) + "|" + Through.Kind(Fixed.All[0]) + "|" + Through.Kind(Fixed.All[1]) + "|" + Through.Kind(Fixed.Pair) + "|" + Through.Kind(new Own().Made) + "|" + Through.Kind(new Own { Made = 'f' }.Made) + "|" + Through.Kind(new Own().Arrow);"""),
        ("a char of a text", """var s = "abc"; object o = s[1]; return Through.Kind(o) + "|" + Through.Kind(s.First()) + "|" + Through.Kind(s.Max());"""),
    ];

    /// <summary>A char as a key, where its text is another.</summary>
    private static readonly (string Name, string Statements)[] ACharAsAKey =
    [
        ("of a dictionary", """var all = new Dictionary<object, int> { ['a'] = 1, ["a"] = 2 }; return all.Count + "|" + all['a'] + "|" + all["a"] + "|" + all.ContainsKey('b') + "|" + all.TryGetValue('a', out var n) + n + "|" + all.Remove('a') + "|" + all.Count + "|" + all.ContainsKey("a");"""),
        ("in a set", """var all = new HashSet<object> { 'a', "a", 'a' }; return all.Count + "|" + all.Contains('a') + "|" + all.Contains("a") + "|" + all.Add('a') + "|" + all.Remove("a") + "|" + all.Contains('a');"""),
        ("in Distinct", """return new object[] { 'a', "a", 'a' }.Distinct().Count() + "|" + new object[] { 'a', "a" }.Except(new object[] { "a" }).Count() + "|" + new object[] { 'a' }.Union(new object[] { "a", 'a' }).Count() + "|" + new object[] { 'a' }.Intersect(new object[] { "a" }).Count();"""),
        ("of a group", """return string.Join(",", new object[] { 'a', "a", 'a' }.GroupBy(x => x).Select(g => g.Count())) + "|" + new object[] { 'a', "a" }.ToLookup(x => x)['a'].Count() + "|" + new[] { 'a', 'b' }.ToDictionary(x => (object)x)['b'];"""),
        ("of an interface's dictionary", """var all = new Dictionary<IComparable, int> { ['a'] = 1, ["a"] = 2 }; return all.Count + "|" + all['a'] + "|" + all["a"];"""),
        ("in a list", """var all = new List<object> { "a", 'a' }; return all.IndexOf('a') + "|" + all.Contains('b') + "|" + all.Remove('a') + "|" + (all[0] is string);"""),
        ("joined", """return new[] { 'a', 'b' }.Join(new[] { "a", "b" }, x => (object)x, x => (object)x, (x, y) => x + y).Count() + "|" + new[] { 'a', 'b' }.Join(new[] { 'a' }, x => (object)x, x => (object)x, (x, y) => "" + x + y).First();"""),
    ];

    /// <summary>The order of a char held as an object: by its code, where a text orders in the culture.</summary>
    private static readonly (string Name, string Statements)[] ACharOrdered =
    [
        ("OrderBy", """return string.Concat(new[] { 'b', 'B', 'a', 'Z' }.OrderBy(x => (object)x)) + "|" + string.Concat(new[] { 'b', 'B', 'a', 'Z' }.OrderByDescending(x => (IComparable)x)) + "|" + string.Concat(new object[] { 'b', 'B', 'a' }.Order());"""),
        ("beside texts", """return string.Concat(new[] { "b", "B", "a", "Z" }.OrderBy(x => (object)x)) + "|" + string.Concat(new object[] { "b", "B", "a" }.Order());"""),
        ("ThenBy", """return string.Concat(new[] { "xb", "xB", "xa" }.OrderBy(x => x.Length).ThenBy(x => (object)x[1]));"""),
        ("MinBy and MaxBy", """return new[] { 'b', 'B', 'a' }.MinBy(x => (object)x) + "|" + new[] { 'b', 'B', 'a' }.MaxBy(x => (IComparable)x);"""),
        ("a sorted set", """var all = new SortedSet<object> { 'b', 'B', 'a', 'b' }; return string.Concat(all) + "|" + all.Count + "|" + all.Min + "|" + all.Contains('B');"""),
        ("a sorted dictionary", """var all = new SortedDictionary<IComparable, int> { ['b'] = 1, ['B'] = 2, ['a'] = 3 }; return string.Concat(all.Keys) + "|" + all['B'];"""),
        ("beside another type", """return Through.Try(() => new object[] { 'b', "a" }.Order().First()) + "|" + Through.Try(() => new object[] { "a", 'b' }.Order().First()) + "|" + Through.Try(() => new object[] { 'b', 1 }.Order().First());"""),
        ("a member alone", """return string.Join(",", new[] { Tone.Apt, Tone.Cool, Tone.Warm }.OrderBy(x => (object)x)) + "|" + new[] { Tone.Apt, Tone.Cool }.MaxBy(x => (IComparable)x);"""),
        ("CompareTo of an object", """object b = 'B'; object t = Tone.Cool; char? some = 'B'; return Math.Sign('a'.CompareTo(b)) + "|" + Math.Sign('a'.CompareTo(some)) + "|" + Math.Sign('a'.CompareTo((object)'B')) + "|" + Through.Try(() => 'a'.CompareTo(1)) + "|" + Through.Try(() => 'a'.CompareTo("a")) + "|" + Math.Sign(Tone.Apt.CompareTo(t)) + "|" + Through.Try(() => Tone.Apt.CompareTo('a')) + "|" + 'a'.CompareTo(null);"""),
    ];

    /// <summary>A tuple or a pair held as an object, whose items keep their types.</summary>
    private static readonly (string Name, string Statements)[] ATuple =
    [
        ("equals", """object a = (1, 'x'); object b = (1, 'x'); object c = (1, "x"); return a.Equals(b) + "|" + a.Equals(c) + "|" + Equals(a, b) + "|" + a.Equals((1, 'x')) + "|" + (1, 'x').Equals(a) + "|" + (1, 'x').Equals(c) + "|" + (1, "x").Equals(a) + "|" + (a.GetHashCode() == (1, 'x').GetHashCode());"""),
        ("equals with a member", """object a = (1, Tone.Cool); return a.Equals((1, Tone.Cool)) + "|" + a.Equals((1, Other.Cool)) + "|" + a.Equals((1, "cool")) + "|" + (1, Tone.Cool).Equals(a) + "|" + (1, Other.Cool).Equals(a) + "|" + Equals(a, (object)(1, Tone.Cool));"""),
        ("equals with a float", """object a = (1, 0.5f); return a.Equals((1, 0.5f)) + "|" + a.Equals((1, 0.5)) + "|" + (1, 0.5f).Equals(a) + "|" + (1, 0.5).Equals(a) + "|" + ((object)(1, float.NaN)).Equals((1, float.NaN));"""),
        ("is itself", """object a = (1, 'x'); return (a is (int, char)) + "|" + (a is (int, string)) + "|" + (a is ValueTuple<int, char>) + "|" + (a is ValueTuple<int, string>) + "|" + (a is ValueTuple<int, char, int>) + "|" + (a is string) + "|" + ((object)1 is (int, char));"""),
        ("is itself with a member", """object a = (Tone.Cool, 0.5f); return (a is (Tone, float)) + "|" + (a is (Other, float)) + "|" + (a is (Tone, double)) + "|" + (a is (string, float));"""),
        ("is no tuple", """object o = "ab"; object l = new List<int> { 1, 2 }; object r = new[] { 1, 2 }; return (o is (int, int)) + "|" + (l is (int, int)) + "|" + (r is (int, int)) + "|" + (l is ValueTuple<int, int>);"""),
        ("bound by a pattern", """object a = (1, 'x'); return (a is ValueTuple<int, char> t ? "" + t.Item1 + t.Item2 + (t.Item2 == 'x') : "no") + "|" + (a is (int n, char c) ? "" + n + c + (c == 'x') : "no") + "|" + (a is (1, 'x')) + "|" + (a is (1, "x")) + "|" + (a is (_, char and 'x'));"""),
        ("in a switch", """return Through.Kind((1, 'x')) + "|" + Through.Kind((1, "x")) + "|" + Through.Kind((1, 2));"""),
        ("in a switch of types", """string Of(object o) => o switch { ValueTuple<int, char> t => "char " + t.Item2, ValueTuple<int, string> t => "text " + t.Item2, ValueTuple<int, Tone> t => "tone " + t.Item2, _ => "none" }; return Of((1, 'x')) + "|" + Of((1, "x")) + "|" + Of((1, Tone.Cool)) + "|" + Of((1, Other.Cool)) + "|" + Of((1, 2));"""),
        ("unboxed", """object a = (1, 'x'); var t = ((int, char))a; var (n, c) = ((int, char))a; return t.Item2 + "|" + (t.Item2 == 'x') + "|" + n + c + "|" + (t == (1, 'x')) + "|" + (((int, char)?)a)!.Value.Item2 + "|" + t.Equals((1, 'x'));"""),
        ("unboxed with a member and a float", """object a = (Tone.Cool, 0.1f, 'x'); var t = ((Tone, float, char))a; return t.Item1 + "|" + (t.Item1 == Tone.Cool) + "|" + (t.Item2 + 1).ToString(CultureInfo.InvariantCulture) + "|" + (char)(t.Item3 + 1) + "|" + t;"""),
        ("as", """object a = (1, 'x'); var t = a as (int, char)?; var none = "x" as object as (int, char)?; return (t?.Item2 == 'x') + "|" + (none is null) + "|" + ((a as (int, string)?) is null);"""),
        ("unboxed from null", """object? a = null; return Through.Try(() => ((int, char))a!) + "|" + (((int, char)?)a is null);"""),
        ("prints", """object a = (1, 'x', Tone.Cool, 0.1f); return (((int, char, Tone, float))a) + "|" + string.Format("{0}", (Tone.Cool, 0.1f, 'x')) + "|" + (Tone.Cool, 'x').ToString();"""),
        ("one inside another", """object a = (1, (Tone.Cool, 'x')); var t = ((int, (Tone, char)))a; return a.Equals((1, (Tone.Cool, 'x'))) + "|" + a.Equals((1, (Tone.Cool, "x"))) + "|" + (t.Item2.Item1 == Tone.Cool) + "|" + (t.Item2.Item2 == 'x') + "|" + (a is (int, (Tone, char))) + "|" + (a is (int, (Other, char)));"""),
        ("a nullable item", """char? none = null; object a = (1, none); object b = (1, (char?)'x'); var t = ((int, char?))b; return a.Equals((1, (char?)null)) + "|" + b.Equals((1, (char?)'x')) + "|" + (t.Item2 == 'x') + "|" + (((int, char?))a).Item2.HasValue;"""),
        ("an item that is an object", """object a = (1, (object)'x'); object b = (1, (object)"x"); return a.Equals(b) + "|" + a.Equals((1, (object)'x')) + "|" + (((int, object))a).Item2.Equals('x');"""),
        ("a nullable tuple", """(int, char)? some = (1, 'x'); (int, char)? none = null; object? a = some; object? n = none; return (a is (int, char)) + "|" + (n is null) + "|" + some.Equals(a) + "|" + some.Equals((object)(1, "x"));"""),
        ("the source is left as it was", """var t = (1, 'x'); object a = t; t.Item2 = 'y'; return t + "|" + (t.Item2 == 'y') + "|" + a.Equals((1, 'x'));"""),
        ("a call read once", """var calls = 0; (int, char) Next() { calls++; return (calls, 'x'); } object a = Next(); var t = ((int, char))Through.Any(Next()); return (((int, char))a).Item1 + "|" + t + "|" + calls;"""),
        ("a pair", """object a = new KeyValuePair<string, char>("k", 'x'); object b = new KeyValuePair<string, string>("k", "x"); var p = (KeyValuePair<string, char>)a; return a.Equals(b) + "|" + a.Equals(new KeyValuePair<string, char>("k", 'x')) + "|" + (p.Value == 'x') + "|" + p.Key + "|" + a + "|" + string.Format("{0}", new KeyValuePair<string, Tone>("k", Tone.Cool)) + "|" + string.Format("{0}", new KeyValuePair<Tone, float>(Tone.Cool, 0.1f));"""),
        ("of a dictionary's walk", """var all = new Dictionary<string, Tone> { ["a"] = Tone.Cool }; return string.Join(",", all.Select(p => (object)p)) + "|" + all.Cast<object>().First() + "|" + all.Select(p => (object)p).Cast<KeyValuePair<string, Tone>>().First().Value;"""),
        ("in a sequence of objects", """object[] all = { (1, 'x'), (1, "x"), (2, 'y') }; return all.OfType<(int, char)>().Count() + "|" + string.Concat(all.OfType<(int, char)>().Select(t => t.Item2)) + "|" + all.OfType<(int, string)>().Count() + "|" + new object[] { (1, 'x') }.Cast<(int, char)>().First().Item2;"""),
        ("walked as tuples", """var said = ""; foreach ((int, char) t in new object[] { (1, 'x') }) said += (char)(t.Item2 + 1); return said;"""),
        ("boxed from a name, a parameter and a call", """var t = (1, 'x'); object a = t; object b = Through.Handed(t); object c = Through.Made(); IEquatable<(int, char)> q = t; IEquatable<(int, char)> r = Through.Made(); return a.Equals((1, 'x')) + "|" + b.Equals(a) + "|" + c.Equals((1, "x")) + "|" + q.Equals((1, 'x')) + "|" + q.Equals((1, 'y')) + "|" + r.Equals((1, 'x')) + "|" + (((int, char))a).Item2 + (((int, char))b).Item2 + (((int, char))c).Item2;"""),
        ("bound as an object by a pattern", """var t = (1, 'x'); var m = (Tone.Cool, 0.5f); return (t is object o && o.Equals((1, 'x'))) + "|" + (t is object p && p.Equals((1, "x"))) + "|" + (m is object c && c.Equals((Tone.Cool, 0.5f))) + "|" + (t is object k ? Through.Kind(k) : "none") + "|" + (Through.Made() is object g && g.Equals(t));"""),
        ("through its interfaces", """IEquatable<(int, char)> q = (1, 'x'); IComparable c = (1, 'x'); return q.Equals((1, 'x')) + "|" + q.Equals((1, 'y')) + "|" + q.Equals((object)(1, 'x')) + "|" + (c is ValueTuple<int, char>) + "|" + (c is ValueTuple<int, string>);"""),
        ("a delegate of its Equals", """Func<object, bool> of = (1, 'x').Equals; return of((1, 'x')) + "|" + of((1, "x")) + "|" + of(1);"""),
        ("converted to a tuple of objects", """(object, object) t = (1, 'x'); (object, IComparable) u = (Tone.Cool, 0.5f); return (t.Item2 is char) + "|" + (u.Item1 is Tone) + "|" + (u.Item2 is float) + "|" + t.Equals((1, (object)"x"));"""),
    ];

    /// <summary>A tuple as a key and in an order.</summary>
    private static readonly (string Name, string Statements)[] ATupleAsAKey =
    [
        ("of a dictionary", """var all = new Dictionary<object, int> { [(1, 'a')] = 1, [(1, "a")] = 2, [(1, Tone.Cool)] = 3, [(1, Other.Cool)] = 4, [(1, "cool")] = 5 }; return all.Count + "|" + all[(1, 'a')] + "|" + all[(1, "a")] + "|" + all[(1, Tone.Cool)] + "|" + all[(1, Other.Cool)] + "|" + all[(1, "cool")];"""),
        ("in a set", """var all = new HashSet<object> { (1, 'a'), (1, "a"), (1, 'a'), (1, 0.5f), (1, 0.5) }; return all.Count + "|" + all.Contains((1, 'a')) + "|" + all.Contains((1, 'b')) + "|" + all.Remove((1, 'a')) + "|" + all.Contains((1, "a"));"""),
        ("in Distinct", """return new object[] { (1, 'a'), (1, "a"), (1, 'a') }.Distinct().Count() + "|" + new[] { (1, 'a'), (1, 'a') }.Select(t => (object)t).Distinct().Count() + "|" + new object[] { (1, Tone.Cool), (1, Other.Cool) }.Distinct().Count();"""),
        ("of a group", """return string.Join(",", new[] { (1, 'a'), (1, 'b'), (1, 'a') }.GroupBy(t => (object)t).Select(g => (((int, char))g.Key).Item2 + ":" + g.Count()));"""),
        ("a member orders by its value", """return string.Join(",", new[] { Tone.Apt, Tone.Cool, Tone.Warm }.OrderBy(t => (object)(1, t))) + "|" + new[] { Tone.Apt, Tone.Cool }.MinBy(t => (IComparable)(1, t));"""),
        ("a char orders by its code", """return string.Concat(new[] { 'b', 'B', 'a' }.OrderBy(c => (object)(1, c))) + "|" + new[] { 'b', 'B', 'a' }.MaxBy(c => (object)(1, c)) + "|" + string.Concat(new[] { 'b', 'B', 'a' }.OrderByDescending(c => (IComparable)(1, (c, 2))));"""),
        ("a sorted set", """var all = new SortedSet<object> { (1, 'b'), (1, 'B'), (1, 'a'), (1, 'b') }; return string.Concat(all.Select(t => (((int, char))t).Item2)) + "|" + all.Count;"""),
        ("a float by its number", """return string.Join(",", new[] { 10f, 9f, 100f }.OrderBy(f => (object)(1, f)).Select(f => (int)f));"""),
        ("beside another type", """return Through.Try(() => new object[] { (1, 'b'), (1, "a") }.Order().First());"""),
    ];

    /// <summary>What generic code takes out of a box, and what it put in none.</summary>
    private static readonly (string Name, string Statements)[] ATypeParameter =
    [
        ("a cast to one", """var bag = new Dictionary<string, object> { ["c"] = ',', ["t"] = Tone.Cool, ["f"] = 0.5f, ["s"] = "ab", ["n"] = 3 }; return (Through.Get<char>(bag, "c") == ',') + "|" + (Through.Get<char>(bag, "c") + 1) + "|" + char.IsPunctuation(Through.Get<char>(bag, "c")) + "|" + (Through.Get<Tone>(bag, "t") == Tone.Cool) + "|" + (Through.Get<float>(bag, "f") + 1) + "|" + Through.Get<string>(bag, "s") + "|" + Through.Get<int>(bag, "n");"""),
        ("a cast of a tuple and a pair", """var bag = new Dictionary<string, object> { ["p"] = (1, 'x'), ["m"] = (Tone.Cool, 2), ["k"] = new KeyValuePair<string, char>("k", 'x'), ["n"] = (1, 2) }; return (Through.Get<(int, char)>(bag, "p").Item2 == 'x') + "|" + (Through.Get<(Tone, int)>(bag, "m").Item1 == Tone.Cool) + "|" + (Through.Get<KeyValuePair<string, char>>(bag, "k").Value == 'x') + "|" + Through.Get<KeyValuePair<string, char>>(bag, "k").Key + "|" + Through.Get<(int, int)>(bag, "n").Item2;"""),
        ("a cast of one boxed from a name, a parameter and a call", """var t = (1, 'x'); var m = (Tone.Cool, 0.5f); var k = new KeyValuePair<string, char>("k", 'x'); var bag = new Dictionary<string, object> { ["t"] = t, ["m"] = m, ["k"] = k, ["h"] = Through.Handed(t), ["c"] = Through.Made() }; return (Through.Get<(int, char)>(bag, "t").Item2 == 'x') + "|" + (Through.Get<(Tone, float)>(bag, "m").Item1 == Tone.Cool) + "|" + (Through.Get<(Tone, float)>(bag, "m").Item2 + 1) + "|" + (Through.Get<KeyValuePair<string, char>>(bag, "k").Value == 'x') + "|" + (Through.Get<(int, char)>(bag, "h").Item2 == 'x') + "|" + (Through.Get<(int, char)>(bag, "c").Item2 == 'x');"""),
        ("an item of one", """var t = ('x', 1); return (Through.First<char>(('x', 1)) == 'x') + "|" + (Through.First<char>(t) == 'x') + "|" + (Through.First<Tone>((Tone.Cool, 1)) == Tone.Cool) + "|" + (Through.First<float>((0.5f, 1)) + 1) + "|" + Through.First<int>((2, 1)) + "|" + Through.First<string>(("a", 1)) + "|" + (Through.Second<char>(new KeyValuePair<string, char>("k", 'x')) == 'x') + "|" + (Through.Deep<char>((1, ('x', "s"))) == 'x') + "|" + (Through.Perhaps<char>(('x', 1)) == 'x') + "|" + Through.Perhaps<char>(null).HasValue + "|" + (Through.First<(char, int)>((('x', 2), 1)).Item1 == 'x');"""),
        ("an item of each of a sequence", """var chars = Through.Firsts<char>(new object[] { ('b', 1), ('a', 2) }); var tones = Through.Firsts<Tone>(new[] { (Tone.Apt, 1), (Tone.Cool, 2) }); return chars.IndexOf('a') + "|" + chars.Contains('b') + "|" + tones.IndexOf(Tone.Cool) + "|" + tones.Contains(Tone.Warm);"""),
        ("a cast of a tuple in another", """var bag = new Dictionary<string, object> { ["t"] = ((1, 'x'), 2), ["p"] = (new KeyValuePair<char, Tone>('k', Tone.Cool), 0.5f), ["l"] = (1, new List<object> { 'a', "a" }) }; return (Through.Get<((int, char), int)>(bag, "t").Item1.Item2 == 'x') + "|" + (Through.Get<(KeyValuePair<char, Tone>, float)>(bag, "p").Item1.Key == 'k') + "|" + (Through.Get<(KeyValuePair<char, Tone>, float)>(bag, "p").Item1.Value == Tone.Cool) + "|" + Through.Kind(Through.Get<(int, List<object>)>(bag, "l").Item2[0]) + "|" + Through.Kind(Through.Get<(int, List<object>)>(bag, "l").Item2[1]);"""),
        ("a cast of a list, which holds objects", """var all = new List<object> { 'a', "a" }; var bag = new Dictionary<string, object> { ["l"] = all }; var back = Through.Get<List<object>>(bag, "l"); return ReferenceEquals(all, back) + "|" + (back[0] is char) + "|" + (back[1] is char);"""),
        ("a cast of a list generic code put there", """var all = new List<object> { 'a', Tone.Cool }; var bag = new Dictionary<string, object>(); Through.Put(bag, "l", all); var back = Through.Get<List<object>>(bag, "l"); back.Add('b'); return ReferenceEquals(all, back) + "|" + (back[0] is char) + "|" + back[1] + "|" + all.Count + "|" + (all[2] is char);"""),
        ("a cast of a tuple that holds an object", """var bag = new Dictionary<string, object> { ["t"] = (1, (object)'a', 'b') }; Through.Put(bag, "g", (1, (object)'a', 'b')); var t = Through.Get<(int, object, char)>(bag, "t"); var g = Through.Get<(int, object, char)>(bag, "g"); return (t.Item2 is char) + "|" + (t.Item2 is string) + "|" + (t.Item3 == 'b') + "|" + (g.Item2 is char) + "|" + (g.Item3 == 'b');"""),
        ("asked of a class of several", """return Through.Ask(new Several(), (1, 'a')) + "|" + Through.Ask(new Several(), (1, 'b')) + "|" + Through.Ask(new Several(), "a") + "|" + Through.Ask(new Several(), "b") + "|" + Through.Ask(new Moods(), (Tone.Cool, 0.5f)) + "|" + Through.Ask(new Moods(), (Tone.Warm, 0.5f)) + "|" + Through.Ask(new Moods(), 3);"""),
        ("a cast to a nullable one", """return (Through.Maybe<char>('a') == 'a') + "|" + Through.Maybe<char>(null).HasValue + "|" + (Through.Maybe<Tone>(Tone.Cool) == Tone.Cool) + "|" + (Through.Maybe<(int, char)>((1, 'x'))!.Value.Item2 == 'x');"""),
        ("kept in a list of its own", """var chars = Through.Kept<char>(new object[] { 'b', 'a' }); var tones = Through.Kept<Tone>(new object[] { Tone.Apt, Tone.Cool }); return chars.IndexOf('a') + "|" + chars.Contains('b') + "|" + string.Concat(chars.Order()) + "|" + tones.IndexOf(Tone.Cool) + "|" + string.Join(",", tones.Order());"""),
        ("a tuple it boxed", """var t = ((int, char))Through.Boxed((1, 'x')); var m = ((Tone, float))Through.Boxed((Tone.Cool, 0.5f)); var i = ((int, (int, char)))Through.Boxed((1, (2, 'y'))); return (t.Item2 == 'x') + "|" + (m.Item1 == Tone.Cool) + "|" + m.Item2 + "|" + (i.Item2.Item2 == 'y') + "|" + Through.Try(() => ((int, char))Through.Boxed((1, "xy"))) + "|" + Through.Try(() => ((int, char))Through.Boxed((1, 2)));"""),
        ("a tuple of another type it boxed", """return Through.Try(() => ((int, char))(object)(1, Tone.Cool)) + "|" + Through.Try(() => ((int, Other))(object)(1, Tone.Cool)) + "|" + Through.Try(() => ((int, char))(object)(1, 'x', 2)) + "|" + Through.Try(() => ((int, char))(object)"x");"""),
    ];

    /// <summary>A sequence held as a face that says nothing of what it holds, whose enumerator hands over objects.</summary>
    private static readonly (string Name, string Statements)[] ASequenceOfAnything =
    [
        ("walked", """IEnumerable array = new[] { 'a', 'b' }; IEnumerable list = new List<Tone> { Tone.Cool }; IEnumerable set = new HashSet<float> { 0.5f }; IEnumerable tuples = new[] { (1, 'x') }; IEnumerable text = "ab"; IEnumerable texts = new[] { "a" }; var said = new List<string>(); foreach (var each in new[] { array, list, set, tuples, text, texts }) foreach (object? one in each) said.Add(Through.Kind(one) + (one is float ? "float" : "") + (one is Other)); return string.Join(",", said);"""),
        ("spread", """IEnumerable letters = new List<char> { 'a' }; Array tones = new[] { Tone.Cool }; IEnumerable text = "ab"; ICollection pairs = new[] { (1, 'x') }; List<object?> all = [.. letters, .. tones, .. text, .. pairs, 'z']; HashSet<object?> set = [.. letters, 'a', "a"]; object?[] array = [.. letters]; return string.Concat(all.Select(Through.Kind)) + "|" + all.Contains('a') + "|" + set.Count + "|" + Through.Kind(array[0]);"""),
        ("into a collection of the app's", """char[] chars = ['b']; IEnumerable letters = new List<char> { 'c' }; IEnumerable text = "d"; Shelf made = ['a', Tone.Cool, .. chars, .. letters, .. text, "e"]; var written = new Shelf { 'f', Tone.Warm, (1, 'x') }; return made.Kinds() + "|" + written.Kinds();"""),
        ("cast to a text", """IEnumerable letters = new List<char> { 'a' }; IEnumerable texts = new List<string> { "a", "b" }; return Through.Try(() => string.Concat(letters.Cast<string>())) + "|" + string.Concat(texts.Cast<string>());"""),
        ("walked as what it holds", """IEnumerable array = new[] { 'a', 'b' }; IEnumerable list = new List<Tone> { Tone.Cool }; IEnumerable tuples = new List<(int, char)> { (1, 'x') }; var said = ""; foreach (char c in array) said += (char)(c + 1); foreach (Tone t in list) said += t == Tone.Cool; foreach ((int, char) t in tuples) said += t.Item2 == 'x'; return said;"""),
        ("held as a list and as an array", """IList list = new List<char> { 'a' }; ICollection all = new[] { Tone.Cool }; Array array = new[] { 'b' }; var said = ""; foreach (object? one in list) said += Through.Kind(one); foreach (object? one in all) said += Through.Kind(one); foreach (object? one in array) said += Through.Kind(one); foreach (char one in list) said += one == 'a'; return said;"""),
        ("read and written by its index", """var chars = new List<char> { 'a', 'b' }; IList list = chars; IList objects = new List<object> { 'a', "a" }; IList tones = new[] { Tone.Warm }; list[0] = 'c'; objects[1] = 'b'; tones[0] = Tone.Cool; return Through.Kind(list[1]) + (char)list[1]! + "|" + (chars[0] == 'c') + "|" + Through.Kind(objects[0]) + Through.Kind(objects[1]) + "|" + Through.Kind(tones[0]) + "|" + ((Tone[])tones)[0];"""),
        ("held as an object first", """object held = new[] { 'a' }; var said = ""; foreach (object? one in (IEnumerable)held) said += Through.Kind(one); foreach (object? one in (IEnumerable)new List<Tone> { Tone.Cool }) said += Through.Kind(one); return said + "|" + ((char[])held)[0];"""),
        ("a dictionary", """IEnumerable all = new Dictionary<char, int> { ['a'] = 1 }; var said = ""; foreach (object? one in all) said += (one is KeyValuePair<char, int>) + "|" + (one is KeyValuePair<string, int>) + "|" + ((KeyValuePair<char, int>)one!).Key; return said;"""),
        ("cast to what it holds", """IEnumerable objects = new List<object> { 'a', 'b' }; IEnumerable chars = new[] { 'a', 'b' }; IEnumerable tones = new[] { Tone.Cool }; IEnumerable tuples = new object[] { (1, 'x') }; var cast = objects.Cast<char>(); return cast.Count(c => c == 'a') + "|" + cast.Count(c => c == 'b') + "|" + chars.Cast<char>().Count(c => c == 'a') + "|" + tones.Cast<Tone>().Count(t => t == Tone.Cool) + "|" + tuples.Cast<(int, char)>().Count(t => t.Item2 == 'x') + "|" + "ab".Cast<char>().Count(c => c == 'a');"""),
        ("cast to an object", """IEnumerable chars = new[] { 'a', 'b' }; return ((IEnumerable)"ab").Cast<object>().Count(x => x is char) + "|" + chars.Cast<object>().Count(x => x is char) + "|" + chars.Cast<IComparable>().Count(x => x is char) + "|" + chars.OfType<object>().Count(x => x is char) + "|" + ((IEnumerable)"ab").OfType<object>().Count(x => x is char) + "|" + new[] { 'a' }.Cast<object>().Count(x => x is char);"""),
        ("searched", """Array all = new[] { 'a', 'b', 'a' }; Array tones = new[] { Tone.Warm, Tone.Cool }; Array texts = new[] { "a" }; Array mixed = new object[] { "b", 'b' }; return Array.IndexOf(all, 'b') + "|" + Array.LastIndexOf(all, 'a') + "|" + Array.IndexOf(all, "b") + "|" + Array.IndexOf(tones, Tone.Cool) + "|" + Array.IndexOf(tones, Other.Cool) + "|" + Array.IndexOf(texts, 'a') + "|" + Array.IndexOf(mixed, 'b') + "|" + Array.IndexOf(all, 'a', 1);"""),
    ];

    /// <summary>What boxes a value, or hands it to a member of the app's, with no conversion written where it does.</summary>
    private static readonly (string Name, string Statements)[] AValueHandedOn =
    [
        ("the left of a ??", """char? c = 'a'; char? none = null; Tone? t = Tone.Cool; float? f = 0.5f; (int, char)? p = (1, 'x'); object a = c ?? (object)"none"; object b = none ?? (object)"none"; object d = t ?? (object)"none"; object e = f ?? (object)"none"; object g = p ?? (object)"none"; return Through.Kind(a) + "|" + Through.Kind(b) + "|" + Through.Kind(d) + "|" + (e is float) + "|" + Through.Kind(g);"""),
        ("the left of a ?? that is another number", """int? some = 2; int? none = null; char? c = 'a'; long a = some ?? 5L; long b = none ?? 5L; var d = c ?? 5; decimal m = some ?? 5m; return (a + 1) + "|" + (b + 1) + "|" + (d + 1) + "|" + (m + 0.5m);"""),
        ("the left of a ?? that is a list", """List<int>? list = [1]; object a = list ?? (object)"none"; return a.Equals(new List<int> { 1 }) + "|" + ReferenceEquals(a, list) + "|" + (a is ValueTuple<int>);"""),
        ("the left of a ?? read once", """var calls = 0; char? Next() { calls++; return 'a'; } string Other() { calls += 10; return "none"; } object a = Next() ?? (object)Other(); return Through.Kind(a) + "|" + calls;"""),
        ("an implementation that boxes", """return Through.Kind(((IGives)new Letter()).Get()) + "|" + Through.Kind(((IGives)new Mood()).Get()) + "|" + (new Letter().Get() == 'a') + "|" + ((ITakes)new Taker()).Take('a') + "|" + ((ITakesATone)new ToneTaker()).Take(Tone.Cool);"""),
        ("an implementation that hands a sequence on", """IHolds held = new Letters(); var said = ""; foreach (object? one in held.All()) said += Through.Kind(one) + ","; foreach (object? one in held.Kinds()) said += (one is ValueTuple<Tone, float>) + ","; foreach (var one in new Letters().All()) said += (char)(one + 1); return said + ((ITakesAll)new AllTaker()).Take(['c']);"""),
        ("cast to a type a box is held as", """object c = 'a'; object t = (1, 'x'); object m = Tone.Cool; object l = new List<char> { 'b' }; var v = (ValueType)c; var face = (IComparable)c; var pair = (ValueType)t; var e = (Enum)m; var all = (IEnumerable)l; var said = ""; foreach (object? one in all) said += Through.Kind(one); return Through.Kind(v) + "|" + Through.Kind(face) + "|" + Through.Kind(pair) + "|" + Through.Kind(e) + "|" + said + "|" + Through.Try(() => (string)t);"""),
        ("cast to a class from a sequence that says nothing", """IEnumerable all = new object[] { new Letter(), new Mood() }; IEnumerable letters = new[] { new Letter() }; return Through.Try(() => all.Cast<Letter>().ToList().Count) + "|" + letters.Cast<Letter>().First().Get() + "|" + letters.Cast<IGives>().Count();"""),
        ("an object read as a dynamic", """object o = 'a'; IComparable face = 'b'; object pair = (1, 'x'); object text = "a"; dynamic d = o; dynamic f = face; dynamic p = pair; dynamic t = text; string One(char c) => c + "!"; char back = d; return (d is char ? "char" : "none") + "|" + (d is 'a' ? "a" : "none") + "|" + (d == 'a' ? "a" : "none") + "|" + (d switch { 'a' => "a", _ => "none" }) + "|" + (char)(back + 1) + "|" + (char)((char)d + 1) + "|" + One(d) + "|" + (f is 'b' ? "b" : "none") + "|" + ((((int, char))p).Item2 == 'x' ? "x" : "none") + "|" + (t == "a" ? "text" : "none") + "|" + Through.Kind(o) + "|" + Through.Kind(pair);"""),
        ("an object read as a dynamic by a loop, a cast and a parameter", """var said = ""; foreach (dynamic one in new object[] { 'a', "ab", 3 }) said += (one is 'a' ? "a" : "none") + ","; string Asked(dynamic one) => one is 'a' ? "a" : "none"; object o = 'a'; dynamic none = (object?)null; return said + Asked(o) + "|" + ((dynamic)o is 'a' ? "a" : "none") + "|" + (none is null ? "null" : "none");"""),
        ("a member and a float read as a dynamic", """object m = Tone.Cool; object f = 0.1f; dynamic a = m; dynamic b = f; return $"{a}|{b}";"""),
        ("a typed Equals of the app's", """IEquatable<char> c = new Vowel(); IEquatable<Tone> t = new Cool(); IEquatable<float> f = new Half(); IEquatable<(int, char)> p = new First(); return c.Equals('a') + "|" + c.Equals('b') + "|" + t.Equals(Tone.Cool) + "|" + f.Equals(0.5f) + "|" + p.Equals((1, 'a')) + "|" + p.Equals((1, 'b'));"""),
        ("a delegate of one", """IEquatable<char> c = new Vowel(); IEquatable<(int, char)> p = new First(); IEquatable<(int, char)> own = (1, 'x'); IEquatable<char> held = 'x'; Func<char, bool> a = c.Equals; Func<(int, char), bool> b = p.Equals; Func<(int, char), bool> d = own.Equals; Func<char, bool> e = held.Equals; return a('a') + "|" + b((1, 'a')) + "|" + d((1, 'x')) + "|" + d((1, 'y')) + "|" + e('x') + "|" + e('y');"""),
        ("two tuples of one count through their interfaces", """IEquatable<(int, char)> a = (1, 'x'); IEquatable<(Tone, int)> b = (Tone.Cool, 1); (int, object) one = (1, 'x'); IEquatable<(int, object)> c = one; return a.Equals((1, 'x')) + "|" + b.Equals((Tone.Cool, 1)) + "|" + b.Equals((Tone.Warm, 1)) + "|" + c.Equals((1, 'x')) + "|" + c.Equals((1, "x"));"""),
        ("a list handed to an operator as one object", """var list = new List<int> { 1 }; var same = new List<int> { 1 }; var all = new object[0].Append(list).Append(same); return all.Distinct().Count() + "|" + new object[] { 1 }.Prepend(list).First().Equals(same) + "|" + (new object[0].Append(new[] { 1, 2 }).First() is (int, int)) + "|" + new object[0].DefaultIfEmpty(list).First()!.Equals(same) + "|" + Enumerable.Repeat<object>(list, 2).Contains(same) + "|" + new[] { 1 }.Aggregate<int, object>(list, (held, _) => held).Equals(same) + "|" + new object[] { list }.Contains(same) + "|" + all.Contains(list);"""),
        ("an array of chars handed to an operator as one object", """var said = ""; foreach (object? one in (IEnumerable)new object[0].Append(new[] { 'a' }).First()) said += Through.Kind(one); foreach (object? one in (IEnumerable)new object[0].DefaultIfEmpty(new List<Tone> { Tone.Cool }).First()!) said += Through.Kind(one); return said;"""),
        ("the value a guard refused", """object? held = null; try { ArgumentOutOfRangeException.ThrowIfEqual('a', 'a'); } catch (ArgumentOutOfRangeException e) { held = e.ActualValue; } return Through.Kind(held);"""),
    ];

    /// <summary>A variable of an object lent to a dynamic, and one of a dynamic lent to an object: C# has them for one type, and
    /// shows no conversion.</summary>
    private static readonly (string Name, string Statements)[] AVariableLent =
    [
        ("a local, by ref, out and in", """object o = 'a'; object p = 'a'; object q; var said = Lent.Fill(ref o) + "|" + Lent.Read(in p) + Lent.Read(p); Lent.Make(out q); return said + "|" + o + q + "|" + Through.Kind(p);"""),
        ("an element and a field", """object[] all = ['a', 'a']; var at = 0; var held = new Shelved(); var said = Lent.Fill(ref all[at++]) + Lent.Read(in all[1]); Lent.Make(out all[1]); return said + "|" + all[0] + all[1] + at + "|" + Lent.Read(in held.Kept) + held.Fill() + held.Kept;"""),
        ("a tuple and a member of an enum", """object t = (1, 'x'); object m = Tone.Cool; string Item(ref dynamic d) { var was = (((int, char))d).Item2 == 'x' ? "x" : "none"; d = "t"; return was; } string Text(ref dynamic d) { var was = $"{d}"; d = 1; return was; } return Item(ref t) + t + "|" + Text(ref m) + m;"""),
        ("one that was lent already", """object o = 'a'; object p = 'a'; return Lent.Pass(ref o) + "|" + o + "|" + Lent.Look(in p);"""),
        ("the one a choice names", """object a = 'a'; object b = 'b'; var first = true; return Lent.Fill(ref (first ? ref a : ref b)) + a + b;"""),
        ("a dynamic lent to an object", """dynamic d = "n"; dynamic e; dynamic[] all = ["n", "n"]; var said = Lent.Set(ref d) + (d is 'b' ? "b" : "none") + (d == 'b'); Lent.Put(out e); Lent.Put(out dynamic f); Lent.Set(ref all[0]); Lent.Put(out all[1]); return said + "|" + (e is 'b') + (f is 'b') + "|" + (all[0] is 'b') + (all[1] is 'b');"""),
        ("what a dictionary finds", """var bag = new Dictionary<string, object> { ["k"] = 'a' }; dynamic e; var found = bag.TryGetValue("k", out dynamic d); string said = Lent.Asked(d); bag.TryGetValue("k", out e); said += Lent.Asked(e); var removed = bag.Remove("k", out d); said += Lent.Asked(d); return said + found + removed + bag.TryGetValue("k", out d) + (d is null);"""),
        ("what a dictionary of dynamics finds", """var bag = new Dictionary<string, dynamic> { ["k"] = "a" }; object o; var found = bag.TryGetValue("k", out o); return found + "" + o;"""),
        ("what a queue and a stack take", """var queue = new Queue<object>(); queue.Enqueue('a'); var stack = new Stack<object>(); stack.Push('a'); queue.TryDequeue(out dynamic a); stack.TryPop(out dynamic b); return Lent.Asked(a) + Lent.Asked(b);"""),
        ("taken apart", """object o = 'a'; dynamic d; int n; (d, n) = (o, 1); (dynamic e, var m) = (o, 2); var said = Lent.Asked(d) + Lent.Asked(e); foreach ((dynamic f, int i) in new (object, int)[] { ('a', 1) }) said += Lent.Asked(f); (dynamic g, dynamic h) = new Held('a', 'a'); return said + n + m + "|" + Lent.Asked(g) + Lent.Asked(h);"""),
    ];

    /// <summary>An order by tuples whose items are objects, of one type each or not.</summary>
    private static readonly (string Name, string Statements)[] ATupleOfObjects =
    [
        ("ordered by the first that differs", """return string.Join(",", new object[] { (2, (object)5), (1, (object)"x"), (3, (object)'c') }.Order().Select(t => (((int, object))t).Item1));"""),
        ("with a list no order meets", """return string.Join(",", new[] { 3, 1, 2 }.OrderBy(n => (object)(n, new List<int>(Enumerable.Range(0, n)))));"""),
        ("each boxing of one that holds a list", """var t = (new List<int> { 1 }, 1); object a = t; return ReferenceEquals(t, t) + "|" + ReferenceEquals(a, a) + "|" + ReferenceEquals(t, a) + "|" + Equals(t, t) + "|" + ReferenceEquals(t.Item1, t.Item1);"""),
        ("each boxing of one as a dynamic", """var t = (1, 'x'); dynamic a = t; dynamic b = t; return ReferenceEquals((object)a, (object)b) + "|" + ReferenceEquals((object)a, (object)a);"""),
        ("holding a list, which is itself alone", """var list = new List<int> { 1 }; var same = new List<int> { 1 }; object a = (1, list); object b = (1, same); var set = new HashSet<object> { (1, list), (1, same), (1, list), (2, new[] { 'a' }) }; IEnumerable all = new[] { (1, list) }; var walked = ""; foreach (object? one in all) walked += one!.Equals(a) + "" + one.Equals(b); return a.Equals(b) + "|" + a.Equals((1, list)) + "|" + (1, list).Equals(b) + "|" + (1, list).Equals(a) + "|" + set.Count + "|" + set.Contains((1, list)) + "|" + set.Contains((1, new List<int> { 1 })) + "|" + walked + "|" + (((int, List<int>))a).Item2.Count + "|" + ReferenceEquals(((ValueTuple<int, List<int>>)a).Item2, list);"""),
        ("holding lists, which have no order", """return Through.Try(() => new object[] { (1, new List<int> { 1 }), (1, new List<int> { 2 }) }.Order().First()) + "|" + ((ValueTuple<int, List<int>>)new object[] { (2, new List<int>()), (1, new List<int>()) }.Order().First()).Item1;"""),
    ];

    public static TheoryData<string, bool> Groups()
    {
        var groups = new TheoryData<string, bool>();
        foreach (var name in new[] { nameof(AChar), nameof(ACharAsAKey), nameof(ACharOrdered), nameof(ATuple), nameof(ATupleAsAKey),
                     nameof(ATypeParameter), nameof(ASequenceOfAnything), nameof(AValueHandedOn), nameof(AVariableLent), nameof(ATupleOfObjects) })
            foreach (var typed in new[] { false, true })
                groups.Add(name, typed);
        return groups;
    }

    /// <summary>The rows of a group, by its name.</summary>
    internal static (string Name, string Statements)[] Of(string group) => group switch
    {
        nameof(AChar) => AChar,
        nameof(ACharAsAKey) => ACharAsAKey,
        nameof(ACharOrdered) => ACharOrdered,
        nameof(ATuple) => ATuple,
        nameof(ATupleAsAKey) => ATupleAsAKey,
        nameof(ATypeParameter) => ATypeParameter,
        nameof(ASequenceOfAnything) => ASequenceOfAnything,
        nameof(AValueHandedOn) => AValueHandedOn,
        nameof(AVariableLent) => AVariableLent,
        nameof(ATupleOfObjects) => ATupleOfObjects,
        _ => throw new ArgumentOutOfRangeException(nameof(group), group, null),
    };

    /// <summary>The C# the rows are written over.</summary>
    internal static string Source => Types;

    [SkippableTheory]
    [MemberData(nameof(Groups))]
    public void AValueHeldAsAnObject_KeepsItsType(string group, bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types, typeAnnotations, Of(group));
    }
}
