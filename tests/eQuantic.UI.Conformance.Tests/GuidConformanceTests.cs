using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A Guid is its canonical text in the browser. Written in a format of its own it kept its hyphens, since the formatter was handed a
/// text and gave it back (#3339), and held as an <c>object</c> or an interface it was that text: a <c>string</c> to a type test, equal
/// to it and its key in a dictionary (#3382).
/// <para>
/// A text written as .NET writes a Guid passes a cast to one where .NET refuses it, since a Guid boxed by code that knows no type of it,
/// a type parameter's or the server's, is that text, as a char's is: <see cref="ATextOfAGuid_PassesACast"/> lists it.
/// </para>
/// </summary>
public class GuidConformanceTests
{
    private const string Types = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Globalization;
        using System.Linq;
        using System.Text;

        public enum Tone { Warm, Cool }
        public record Held(object Value, IComparable Order);
        public record struct Order(Guid Id, int Count);
        public interface IGives { object Get(); }
        public class Ticket : IGives { public Guid Get() => Ids.One; object IGives.Get() => Get(); }
        public class Known : IEquatable<Guid> { public bool Equals(Guid other) => other == Ids.One; }
        public class Rank : IComparable { public int CompareTo(object? o) => o is Guid ? 1 : o is string ? -1 : 0; }
        public static class Fixed { public static readonly object Id = Ids.One; public static object Pair { get; } = (1, Ids.Two); }

        public static class Ids
        {
            public const string Text = "0f8fad5b-d9cb-469f-a165-70867728950e";
            public static readonly Guid One = Guid.Parse(Text);
            public static readonly Guid Two = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae7");
        }

        public static class Through
        {
            public static object Any(object value) => value;
            public static object Boxed<T>(T value) => value!;
            public static T First<T>(object held) => ((ValueTuple<T, int>)held).Item1;
            public static T To<T>(object held) => (T)held;
            public static string Kind(object? value) => value switch
            {
                null => "null", Guid g => "guid " + g, string s => "string " + s, char c => "char " + c, int i => "int " + i, _ => "other",
            };
            public static string Params(params object[] all) => string.Join("|", all.Select(Kind));
            public static string Try(Func<object?> asked)
            {
                try { return "" + asked(); }
                catch (InvalidCastException e) { return e.Message; }
                catch (ArgumentException e) { return e.Message; }
                catch (FormatException e) { return e.Message; }
                catch (NullReferenceException) { return "null"; }
            }
        }
        """;

    /// <summary>A Guid written in each of its formats, by each way C# writes one.</summary>
    private static readonly (string Name, string Statements)[] InAFormat =
    [
        ("by ToString", """var id = Ids.One; return string.Join(" ", new[] { "N", "D", "B", "P", "X", "n", "d", "b", "p", "x" }.Select(f => id.ToString(f)));"""),
        ("by a constant format", """var id = Ids.One; return id.ToString("N") + " " + id.ToString("D") + " " + id.ToString("B") + " " + id.ToString("P") + " " + id.ToString("X") + " " + Guid.Empty.ToString("x");"""),
        ("by a null and an empty format", """var id = Ids.One; string? none = null; return id.ToString(none) + " " + id.ToString("") + " " + id.ToString((string?)null);"""),
        ("with a provider", """var id = Ids.One; return id.ToString("N", null) + " " + id.ToString("B", CultureInfo.InvariantCulture) + " " + id.ToString("P", CultureInfo.CurrentCulture);"""),
        ("of a nullable one", """Guid? some = Ids.One; Guid? none = null; return some?.ToString("N") + "|" + (none?.ToString("N") ?? "none") + "|" + some.Value.ToString("B") + "|" + $"{some:N}|{none:N}|{none,3:N}|";"""),
        ("in an interpolation", """var id = Ids.One; return $"{id:N} {id:D} {id:B} {id:P} {id:X} {id:n}|{id,40:N}|{id,-40:N}|{id}|{id,40}";"""),
        ("in an interpolation in a culture", """var id = Ids.One; return string.Create(CultureInfo.InvariantCulture, $"{id:N}|{id,34:N}|{id}");"""),
        ("in a composite format", """var id = Ids.One; return string.Format("{0:N}|{0}|{0,38}|{1:B}|{0:x}", id, Ids.Two) + string.Format(CultureInfo.InvariantCulture, "{0:P}", id) + string.Format("{0:N}", (Guid?)null);"""),
        ("in a composite format over an array", """var all = new object[] { Ids.One, Ids.Two }; return string.Format("{0:N}|{1:B}|{0}", all);"""),
        ("in a composite format a variable holds", """var format = "{0:N}|{1}"; return string.Format(format, Ids.One, Ids.Two);"""),
        ("appended", """return new StringBuilder().AppendFormat("{0:N}", Ids.One).Append(Ids.Two).Append($"{Ids.One:B}").ToString();"""),
        ("over a sequence", """return string.Join(",", new[] { Ids.One, Ids.Two }.Select(id => id.ToString("N")));"""),
        ("made once", """var calls = 0; Guid Next() { calls++; return Ids.One; } var text = Next().ToString("X") + $"{Next():B}" + string.Format("{0:P}{0:N}", Next()); return text + calls;"""),
        ("by one .NET refuses", """var id = Ids.One; return Through.Try(() => id.ToString("Q")) + "|" + Through.Try(() => id.ToString("NN")) + "|" + Through.Try(() => id.ToString(" ")) + "|" + Through.Try(() => $"{id:G}") + "|" + Through.Try(() => string.Format("{0:0}", id));"""),
    ];

    /// <summary>What a Guid held as an object is, and is not.</summary>
    private static readonly (string Name, string Statements)[] HeldAsAnObject =
    [
        ("is a Guid and no text", """object o = Ids.One; object s = Ids.Text; return (o is string) + "|" + (o is Guid) + "|" + (s is Guid) + "|" + (s is string) + "|" + (o is Guid g && g == Ids.One) + "|" + (o is not Guid) + "|" + (o is Tone);"""),
        ("in a switch", """return Through.Kind(Ids.One) + "|" + Through.Kind(Ids.Text) + "|" + Through.Kind(null) + "|" + Through.Params(Ids.One, "a", 'a', 1, Ids.Two);"""),
        ("as", """object o = Ids.One; object s = Ids.Text; return (o as string ?? "none") + "|" + (o as Guid?) + "|" + ((s as Guid?) is null) + "|" + (o as Guid? ?? Guid.Empty);"""),
        ("cast", """object o = Ids.One; object s = "x"; object n = 1; return Through.Try(() => (string)o) + "|" + (Guid)o + "|" + ((Guid)o == Ids.One) + "|" + Through.Try(() => (Guid)s) + "|" + Through.Try(() => (Guid)n) + "|" + (Guid?)o + "|" + Through.Try(() => (int)o);"""),
        ("equals", """object o = Ids.One; object s = Ids.Text; return o.Equals(Ids.One.ToString()) + "|" + s.Equals(o) + "|" + o.Equals(Ids.One) + "|" + o.Equals(Ids.Two) + "|" + Equals(o, s) + "|" + Equals(o, Ids.One) + "|" + Ids.One.Equals(o) + "|" + Ids.One.Equals(s) + "|" + Ids.One.Equals(null) + "|" + Ids.One.Equals(Ids.One);"""),
        ("a nullable one", """Guid? some = Ids.One; Guid? none = null; object o = some; object? n = none; return (o is Guid) + "|" + (n is null) + "|" + ((Guid?)n is null) + "|" + some.Equals(Ids.One) + "|" + some.Equals(Ids.Text) + "|" + none.Equals(null);"""),
        ("printed", """object o = Ids.One; return o + "|" + $"{o}|{o:N}|{o,40:B}|" + o.ToString() + "|" + string.Format("{0}|{0:N}", o) + string.Concat(o, 1, o) + string.Join(",", o, Ids.Two) + new StringBuilder().Append(o);"""),
        ("printed where it is boxed for the call", """var id = Ids.One; return string.Format("{0}|{1}", id, 1) + string.Concat(id, 1) + string.Join(",", id, 1) + $"{id,40}|" + ("a" + id) + new StringBuilder().Append(id);"""),
        ("through an interface", """IFormattable f = Ids.One; IComparable c = Ids.One; IEquatable<Guid> q = Ids.One; return f.ToString("N", null) + "|" + f + "|" + (f is Guid) + "|" + (c is Guid) + "|" + (c is string) + "|" + q.Equals(Ids.One) + "|" + q.Equals(Ids.Two) + "|" + q.Equals((object)Ids.Text);"""),
        ("held as a value type", """ValueType v = Ids.One; return (v is Guid) + "|" + v.Equals(Ids.One) + "|" + v.Equals(Ids.Text) + "|" + (Guid)v;"""),
        ("compared with an object", """object o = Ids.One; string Of(Guid a, object? b) => Through.Try(() => a.CompareTo(b)); return Of(Ids.Two, o) + "|" + Of(Ids.One, o) + "|" + Of(Guid.Empty, o) + "|" + Of(Ids.One, null) + "|" + Of(Ids.One, Ids.Text) + "|" + Of(Ids.One, 1);"""),
        ("a comparable of the app's asked", """return new Rank().CompareTo(Ids.One) + "|" + new Rank().CompareTo(Ids.Text);"""),
        ("as a key", """var bag = new Dictionary<object, string> { [Ids.One] = "guid", [Ids.Text] = "text" }; return bag.Count + "|" + bag[Ids.One] + "|" + bag[Ids.Text] + "|" + bag.ContainsKey(Ids.Two) + "|" + bag.TryGetValue(Guid.Parse(Ids.Text), out var found) + found;"""),
        ("in a set", """var set = new HashSet<object> { Ids.One, Ids.Text, Guid.Parse(Ids.Text), Ids.Two }; return set.Count + "|" + set.Contains(Ids.One) + "|" + new object[] { Ids.One, Ids.Text, Ids.One }.Distinct().Count() + "|" + new List<object> { Ids.Text, Ids.One }.IndexOf(Ids.One);"""),
        ("ordered", """return string.Join(",", new object[] { Ids.Two, Ids.One, Guid.Empty }.OrderBy(o => o)) + "|" + string.Join(",", new[] { Ids.Two, Ids.One }.OrderBy(id => (object)id)) + "|" + new[] { Ids.One, Ids.Two }.MaxBy(id => (IComparable)id);"""),
        ("held by a record and a struct", """var a = new Held(Ids.One, Ids.Two); var b = new Held(Ids.Text, Ids.Two); return (a == b) + "|" + (a == new Held(Ids.One, Ids.Two)) + "|" + a + "|" + (a.Value is Guid) + "|" + new Order(Ids.One, 1).Equals((object)new Order(Ids.One, 1));"""),
        ("held by an anonymous object", """var a = new { V = (object)Ids.One }; return a.Equals(new { V = (object)Ids.Text }) + "|" + a.Equals(new { V = (object)Ids.One }) + "|" + a;"""),
        ("in a static", """return (Fixed.Id is Guid) + "|" + (Fixed.Id is string) + "|" + Fixed.Id + "|" + (((int, Guid))Fixed.Pair).Item2;"""),
        ("handed on by an implementation", """return Through.Kind(((IGives)new Ticket()).Get()) + "|" + (new Ticket().Get() == Ids.One);"""),
        ("a typed Equals of the app's", """IEquatable<Guid> known = new Known(); return known.Equals(Ids.One) + "|" + known.Equals(Ids.Two);"""),
        ("the left of a ??", """Guid? some = Ids.One; Guid? none = null; return Through.Kind(some ?? (object)"none") + "|" + Through.Kind(none ?? (object)"none");"""),
        ("one arm of a conditional", """object Of(bool on) => on ? Ids.One : "none"; return Through.Kind(Of(true)) + "|" + Through.Kind(Of(false));"""),
        ("in a sequence of objects", """object[] all = { Ids.One, Ids.Text, 1, Ids.Two }; return all.OfType<Guid>().Count() + "|" + all.OfType<string>().Count() + "|" + string.Join(",", all.OfType<Guid>()) + "|" + all.Count(x => x is Guid) + "|" + new object[] { Ids.One }.Cast<Guid>().First();"""),
        ("a list of them held as a sequence of objects", """IEnumerable ids = new List<Guid> { Ids.One, Ids.Two }; var said = ""; foreach (object one in ids) said += Through.Kind(one) + ";"; return said + ids.Cast<object>().Count(o => o is Guid) + "|" + ids.Cast<Guid>().Count();"""),
        ("through a type parameter", """return Through.To<Guid>(Through.Boxed(Ids.One)) + "|" + ((Guid)Through.Boxed(Ids.One) == Ids.One) + "|" + Through.Boxed(Ids.One);"""),
        ("as a dynamic", """dynamic d = Ids.One; object o = d; return (string)("" + d) + "|" + o;"""),
    ];

    /// <summary>A Guid inside a tuple or a pair held as an object.</summary>
    private static readonly (string Name, string Statements)[] InsideATuple =
    [
        ("is a Guid and no text", """object t = (Ids.One, 1); return (t is ValueTuple<Guid, int>) + "|" + (t is ValueTuple<string, int>) + "|" + (t is (Guid a, int b) ? "guid " + a + b : "no") + "|" + (t is (string c, int d) ? "text " + c + d : "no");"""),
        ("cast", """object t = (Ids.One, 1); object s = ("x", 1); return (((Guid, int))t).Item1 + "|" + ((((Guid, int))t).Item1 == Ids.One) + "|" + Through.First<Guid>(t);"""),
        ("equals", """object t = (Ids.One, 1); object s = (Ids.Text, 1); return t.Equals(s) + "|" + t.Equals((Ids.One, 1)) + "|" + (Ids.One, 1).Equals(t) + "|" + (Ids.One, 1).Equals(s) + "|" + Equals(t, s);"""),
        ("as a key", """var bag = new Dictionary<object, string> { [(Ids.One, 1)] = "guid", [(Ids.Text, 1)] = "text" }; return bag.Count + "|" + bag[(Ids.One, 1)] + "|" + bag[(Ids.Text, 1)];"""),
        ("ordered", """return string.Join(",", new[] { Ids.Two, Ids.One }.OrderBy(id => (object)(id, 1)));"""),
        ("in a pair", """object p = KeyValuePair.Create(Ids.One, 1); return (p is KeyValuePair<Guid, int>) + "|" + ((KeyValuePair<Guid, int>)p).Key + "|" + p.Equals(KeyValuePair.Create(Ids.One, 1));"""),
        ("held by itself", """var t = (Ids.One, 1); return t.Item1.ToString("N") + "|" + (t == (Ids.One, 1)) + "|" + $"{t.Item1:B}";"""),
    ];

    public static TheoryData<string, bool> Groups()
    {
        var groups = new TheoryData<string, bool>();
        foreach (var name in new[] { nameof(InAFormat), nameof(HeldAsAnObject), nameof(InsideATuple) })
            foreach (var typed in new[] { false, true })
                groups.Add(name, typed);
        return groups;
    }

    [SkippableTheory]
    [MemberData(nameof(Groups))]
    public void AGuid_IsWhatDotNetHasOfOne(string group, bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types, typeAnnotations, group switch
        {
            nameof(InAFormat) => InAFormat,
            nameof(HeldAsAnObject) => HeldAsAnObject,
            nameof(InsideATuple) => InsideATuple,
            _ => throw new ArgumentOutOfRangeException(nameof(group), group, null),
        });
    }

    [SkippableFact]
    public void ATextOfAGuid_PassesACast()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsDivergeAsListed(
            """object s = "0f8fad5b-d9cb-469f-a165-70867728950e"; try { return "" + (Guid)s; } catch (InvalidCastException) { return "refused"; }""",
            "0f8fad5b-d9cb-469f-a165-70867728950e",
            "a Guid boxed by code that knows no type of it, a type parameter's or the server's, is its text");
    }
}
