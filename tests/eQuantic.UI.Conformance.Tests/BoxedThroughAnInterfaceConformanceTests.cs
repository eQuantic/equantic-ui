using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// An enum member and a float converted to an interface or to <c>Enum</c> keep their .NET type, as they do in
/// <c>object</c> (#2499). The browser holds a member as its key and a float as a number, so
/// <c>IFormattable f = Tone.Cool</c> printed <c>cool</c>, an <c>Enum</c> was every other enum, and an unboxing from
/// either was refused. The two are apart because a fix that boxes into an interface alone passes the first.
/// <para>
/// A value boxed through a type parameter is not here: it needs the type argument at run time (#755).
/// </para>
/// </summary>
public class BoxedThroughAnInterfaceConformanceTests
{
    /// <summary>The types the cases name, declared on both sides.</summary>
    private const string Types = """
        using System;
        using System.Collections.Generic;
        using System.Globalization;
        using System.Linq;

        public enum Tone { Warm, Cool }
        public enum Other { Small, Large }
        [Flags] public enum Perm { None = 0, Read = 1, Write = 2 }

        public static class Through
        {
            public static string Text(IFormattable value) => value.ToString("0.00", CultureInfo.InvariantCulture);
            public static object Face(IComparable value) => value;
        }
        [Flags] public enum Wide : ulong { None = 0, Low = 1, Top = 0x8000000000000000 }
        [Flags] public enum High : uint { None = 0, Low = 1, Top = 0x80000000 }
        public interface IShape { int Size { get; } }
        public readonly record struct Dot(int Size) : IShape;
        """;

    private static readonly (string Name, string Statements)[] ThroughAnInterface =
    [
        ("enum to int", """IComparable c = Tone.Cool; try { return "" + (int)c; } catch (InvalidCastException) { return "refused"; }"""),
        ("enum to itself", """IComparable c = Tone.Cool; try { return ((Tone)c).ToString(); } catch (InvalidCastException) { return "refused"; }"""),
        ("enum to another enum", """IComparable c = Tone.Cool; try { return ((Other)c).ToString(); } catch (InvalidCastException) { return "refused"; }"""),
        ("enum is itself, not another, not a string", """IComparable c = Tone.Cool; object o = c; return (o is Tone) + "|" + (o is Other) + "|" + (o is string) + "|" + (c is Tone);"""),
        ("enum prints", """IFormattable f = Tone.Cool; return f + "|" + $"{f}" + "|" + f.ToString() + "|" + f.ToString("D", null);"""),
        ("enum hashes as itself", """IComparable c = Tone.Cool; return (c.GetHashCode() == Tone.Cool.GetHashCode()).ToString();"""),
        ("enum passed to a method", """var o = Through.Face(Tone.Cool); try { return "" + (int)o; } catch (InvalidCastException) { return "refused"; }"""),
        ("float to a double", """IFormattable f = 0.1f; try { return "" + (double)f; } catch (InvalidCastException) { return "refused"; }"""),
        ("float to itself", """IFormattable f = 0.1f; return ((float)f).ToString(CultureInfo.InvariantCulture);"""),
        ("float prints", """IFormattable f = 0.1f; return f + "|" + $"{f}" + "|" + f.ToString();"""),
        ("float prints with a format", """return Through.Text(0.126f) + "|" + Through.Text(1.5) + "|" + Through.Text(2);"""),
        ("float is a float", """IComparable c = 0.5f; object o = c; return (o is float) + "|" + (o is double) + "|" + (c is float);"""),
        ("a switch over the interface", """IComparable c = Tone.Cool; return c switch { Tone t => "tone " + t, float f => "float", _ => "other" };"""),
        ("enum equals through the interface", """IComparable c = Tone.Warm; return c.Equals(Tone.Warm) + "|" + c.Equals(Other.Small);"""),
        ("enum in a list of the interface", """var all = new List<IFormattable> { Tone.Cool, 0.1f, 2 }; return string.Join(",", all.Select(x => x.ToString()));"""),
        ("enum tested in the interface", """IComparable c = Tone.Cool; return (c is Tone) + "|" + (c is Other);"""),
        ("enum is pattern over the interface", """IFormattable f = Tone.Cool; return f is Tone.Cool ? "cool" : "no";"""),
        ("float tested in the interface", """IComparable c = 0.5f; return (c is float) + "|" + (c is double);"""),
        ("float through IEquatable", """IEquatable<float> q = 0.5f; return q.Equals(0.5f) + "|" + q.Equals(0.25f) + "|" + q.Equals((object)0.5f) + "|" + q.Equals((object)0.5);"""),
        ("nullable enum", """Tone? some = Tone.Cool; Tone? none = null; IFormattable a = some; IFormattable b = none; return a + "|" + (b is null) + "|" + (a is Tone);"""),
        ("explicit cast", """var o = (IComparable)Tone.Cool; return o + "|" + (o is Tone t ? t.ToString() : "no") + "|" + (int)(Tone)o;"""),
        ("returned and passed", """IFormattable Pick(bool b) => b ? Tone.Cool : 0.1f; return Pick(true) + "|" + Pick(false) + "|" + string.Format(CultureInfo.InvariantCulture, "{0} {1}", Pick(true), Pick(false));"""),
        ("in a dictionary of the interface", """var all = new Dictionary<IComparable, string> { [Tone.Cool] = "tone", [Other.Large] = "other", ["cool"] = "text" }; return all.Count + "|" + all[Tone.Cool] + "|" + all[Other.Large] + "|" + all["cool"];"""),
        ("a switch with constants", """IComparable c = Tone.Cool; switch (c) { case Tone.Warm: return "warm"; case Tone.Cool: return "cool"; default: return "none"; }"""),
        ("array of the interface", """IFormattable[] all = { Tone.Cool, 0.1f, 1.5 }; return string.Join("|", all.Select(x => x.ToString(null, CultureInfo.InvariantCulture)));"""),
        ("an int stays a number", """IComparable c = 5; IFormattable f = 1.5; return c + "|" + f + "|" + (int)c + "|" + c.Equals(5) + "|" + (c is int);"""),
        ("a struct through its interface", """IShape s = new Dot(3); return ((Dot)s).Size + "|" + s.Size + "|" + (s is Dot) + "|" + s.Equals(new Dot(3));"""),
        ("an app's interface in a list", """var all = new List<IShape> { new Dot(1), new Dot(2) }; return all.Sum(x => x.Size) + "|" + all.Contains(new Dot(2));"""),
        ("grouped by the interface", """var all = new List<IFormattable> { Tone.Cool, Other.Large, Tone.Cool, 0.1f, 0.1f }; return all.Distinct().Count() + "|" + all.GroupBy(x => x).Count() + "|" + all.IndexOf(Other.Large);"""),
        ("a recursive pattern binds the member", """IComparable c = Tone.Cool; return (c is Tone { } t && t == Tone.Cool) + "|" + (c is float { } f ? "float" : "no") + "|" + (c is { } any ? any.ToString() : "none");"""),
        ("and after a type", """IComparable c = Tone.Cool; return (c is Tone and Tone.Cool) + "|" + (c is Tone and Tone.Warm) + "|" + (c is Tone and (Tone.Warm or Tone.Cool)) + "|" + (c is (Tone and not Tone.Warm) and var n ? n.ToString() : "no") + "|" + (c is Tone and var t ? t == Tone.Cool : false);"""),
        ("a relation", """IComparable c = Tone.Cool; IComparable f = 0.5f; return (c is > Tone.Warm) + "|" + (c is Tone and > Tone.Warm and <= Tone.Cool) + "|" + (f is > 0.25f and < 1f) + "|" + (f is > 0.5f) + "|" + (c is < 1f);"""),
        ("and in a switch", """string Of(IComparable c) => c switch { Tone and Tone.Cool => "cool", Tone { } t => "tone " + (int)t, float and > 1f => "big", float f => "float " + (f + 1).ToString(CultureInfo.InvariantCulture), _ => "other" }; return Of(Tone.Cool) + "|" + Of(Tone.Warm) + "|" + Of(2f) + "|" + Of(0.5f) + "|" + Of(3);"""),
        ("a sort by a float key", """var all = new List<float> { 10f, 9f, 100f, 0.5f }; Func<float, IComparable> key = x => x; return string.Join(",", all.OrderBy(key)) + "|" + string.Join(",", all.OrderByDescending(key)) + "|" + all.MaxBy(key);"""),
        ("a sort by a member key", """var all = new List<Tone> { Tone.Cool, Tone.Warm }; Func<Tone, IComparable> key = x => x; return string.Join(",", all.OrderBy(key)) + "|" + string.Join(",", all.OrderByDescending(key));"""),
        ("converted to a decimal", """IFormattable f = 0.1f; IComparable c = Tone.Cool; object o = Perm.Write; return Convert.ToDecimal(f).ToString(CultureInfo.InvariantCulture) + "|" + Convert.ToDecimal(c).ToString(CultureInfo.InvariantCulture) + "|" + Convert.ToDecimal(o).ToString(CultureInfo.InvariantCulture);"""),
        ("a float compared with one held in a box", """var a = 0.1f; IComparable same = 0.1f; object less = 0.05f; object nan = float.NaN; string Of(object x) { try { return "" + a.CompareTo(x); } catch (ArgumentException e) { return e.Message; } } return a.CompareTo(same) + "|" + a.CompareTo(less) + "|" + a.CompareTo((object)0.2f) + "|" + a.CompareTo((object)null) + "|" + a.CompareTo(nan) + "|" + float.NaN.CompareTo(nan) + "|" + float.NaN.CompareTo((object)1f) + "|" + Of(0.1);"""),
        ("spread into the interface", """Tone[] tones = [Tone.Cool]; List<float> floats = [0.1f]; List<IFormattable> all = [.. tones, .. floats, Tone.Warm]; return string.Join(",", all.Select(x => x.ToString())) + "|" + all.Count(x => x is Tone) + "|" + all.Count(x => x is float);"""),
        ("spread into another number", """int[] ints = [1, 2]; List<long> longs = [.. ints, 3]; long big = 1; foreach (var x in longs) big += x; int?[] some = [.. ints, null]; return big + "|" + some.Length + "|" + longs.Contains(2L);"""),
    ];

    private static readonly (string Name, string Statements)[] ThroughEnum =
    [
        ("Enum to int", """Enum e = Tone.Cool; return ((int)(object)e) + "|" + (e is Tone) + "|" + e + "|" + e.Equals(Tone.Cool) + "|" + Convert.ToInt32(e);"""),
        ("Enum flags", """Enum e = Perm.Read | Perm.Write; return e.HasFlag(Perm.Write) + "|" + e + "|" + (Perm)e;"""),
        ("Enum has a flag as Enum", """Enum flag = Perm.Write; return (Perm.Read | Perm.Write).HasFlag(flag) + "|" + Perm.Read.HasFlag(flag);"""),
        ("Enum equals", """Enum e = Tone.Cool; return e.Equals(Tone.Cool) + "|" + e.Equals(Other.Large) + "|" + (e == (Enum)Tone.Cool);"""),
        ("Enum tested", """Enum e = Tone.Cool; return (e is Tone) + "|" + (e is Other) + "|" + (e is Tone.Cool);"""),
        ("Enum prints", """Enum e = Tone.Cool; return e + "|" + $"{e}" + "|" + e.ToString() + "|" + e.ToString("D");"""),
        ("Enum converts", """Enum e = Tone.Cool; return Convert.ToInt32(e) + "|" + Convert.ToString(e);"""),
        ("Enum to another enum", """Enum e = Tone.Cool; try { return ((Other)e).ToString(); } catch (InvalidCastException) { return "refused"; }"""),
        ("Enum compares", """Enum e = Tone.Cool; string Of(object o) { try { return "" + Math.Sign(e.CompareTo(o)); } catch (ArgumentException) { return "argument"; } } return e.CompareTo(Tone.Warm) + "|" + Of(Tone.Cool) + "|" + Of(null) + "|" + Of(Other.Large) + "|" + Of("cool") + "|" + Of(1);"""),
        ("Enum has flags of another enum", """Enum e = Perm.Read; try { return "" + e.HasFlag(Tone.Cool); } catch (ArgumentException x) { return x.Message; }"""),
        ("Enum has a null flag", """Enum e = Perm.Read; try { return "" + e.HasFlag(null); } catch (ArgumentNullException x) { return x.Message; }"""),
        ("Enum has a high flag", """Enum h = High.Top | High.Low; Enum w = Wide.Top | Wide.Low; return h.HasFlag(High.Top) + "|" + h.HasFlag(High.None) + "|" + w.HasFlag(Wide.Top) + "|" + ((Enum)Wide.Low).HasFlag(Wide.Top) + "|" + ((Enum)High.Low).HasFlag(High.Top);"""),
        ("Enum hashes and is a key", """Enum e = Tone.Cool; var seen = new HashSet<Enum> { Tone.Cool, Other.Large, Tone.Cool }; return (e.GetHashCode() == Tone.Cool.GetHashCode()) + "|" + seen.Count + "|" + seen.Contains(e);"""),
        ("typed calls stay as they were", """var p = Perm.Read | Perm.Write; return p.HasFlag(Perm.Write) + "|" + Tone.Warm.CompareTo(Tone.Cool) + "|" + Tone.Cool.Equals(Tone.Cool) + "|" + Tone.Cool.CompareTo(null);"""),
        ("ValueType equals", """ValueType v = Tone.Cool; ValueType f = 0.1f; return v.Equals(Tone.Cool) + "|" + v.Equals(Other.Large) + "|" + f.Equals(0.1f) + "|" + f.Equals(0.1);"""),
        ("flag given by a cast", """var p = Perm.Read | Perm.Write; return p.HasFlag((Enum)Perm.Write) + "|" + Perm.Read.HasFlag((Enum)Perm.Write);"""),
        ("flag held as Enum", """Enum f = Perm.Write; var p = Perm.Read | Perm.Write; try { return p.HasFlag(f) + "|" + Perm.Read.HasFlag(f) + "|" + Tone.Cool.HasFlag(f); } catch (ArgumentException x) { return x.Message; }"""),
        ("flag of a conditional", """var p = Perm.Read; string Of(bool b) { try { return "" + p.HasFlag(b ? Perm.Read : Tone.Cool); } catch (ArgumentException x) { return x.Message; } } return Of(true) + "|" + Of(false);"""),
        ("null flag of a typed value", """var p = Perm.Read; try { return "" + p.HasFlag(null); } catch (ArgumentNullException x) { return x.Message; }"""),
        ("conditional access", """Enum e = Tone.Cool; Enum none = null; return e?.CompareTo(Tone.Warm) + "|" + none?.CompareTo(Tone.Warm) + "|" + e?.HasFlag(Tone.Warm) + "|" + none?.HasFlag(Tone.Warm) + "|" + e?.Equals(Tone.Cool) + "|" + e?.ToString() + "|" + (none?.ToString() ?? "null");"""),
        ("calls through null", """Enum none = null; string Of(Func<object> call) { try { return "" + call(); } catch (NullReferenceException) { return "null"; } } return Of(() => none.HasFlag(Tone.Cool)) + "|" + Of(() => none.CompareTo(Tone.Cool)) + "|" + Of(() => none.Equals(Tone.Cool));"""),
        ("method groups", """Enum e = Tone.Cool; Func<Enum, bool> has = e.HasFlag; Func<object, int> against = e.CompareTo; Func<object, bool> same = e.Equals; return has(Tone.Cool) + "|" + against(Tone.Warm) + "|" + same(Tone.Cool) + "|" + same(Other.Large);"""),
        ("a member compared with one held as Enum", """Enum e = Tone.Cool; object o = Tone.Warm; string Of(object x) { try { return "" + Tone.Cool.CompareTo(x); } catch (ArgumentException a) { return a.Message; } } return Tone.Cool.CompareTo(e) + "|" + Tone.Warm.CompareTo(e) + "|" + Tone.Cool.CompareTo(o) + "|" + Tone.Cool.CompareTo((object)Tone.Cool) + "|" + Tone.Cool.CompareTo((object)null) + "|" + Of(Other.Small);"""),
        ("a typed value read as object", """var t = Tone.Cool; var f = 0.1f; return (t is object o && o is Tone) + "|" + (t is Enum e && e.HasFlag(Tone.Cool)) + "|" + ((f as object) is float) + "|" + (f as object);"""),
        ("Enum bound and narrowed", """Enum e = Tone.Cool; return (e is Tone { } t && t == Tone.Cool) + "|" + (e is Tone and Tone.Cool) + "|" + (e is > Tone.Warm) + "|" + (e is Perm { } p ? "perm" : "no");"""),
        ("spread into Enum", """Tone[] tones = [Tone.Cool]; List<Enum> all = [.. tones, Other.Large]; return string.Join(",", all.Select(x => x.ToString())) + "|" + all[0].Equals(Tone.Cool);"""),
    ];

    [SkippableTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void AValueHeldAsAnInterface_KeepsItsType(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types, typeAnnotations, ThroughAnInterface);
    }

    [SkippableTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void AMemberHeldAsEnum_KeepsItsType(bool typeAnnotations)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Types, typeAnnotations, ThroughEnum);
    }
}
