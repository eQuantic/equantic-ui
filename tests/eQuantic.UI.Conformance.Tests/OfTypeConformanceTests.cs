using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// <c>OfType&lt;T&gt;()</c> keeps an element exactly when <c>x is T</c> holds for it, on both sides (#2626). It had a
/// test of its own, by the type's spelling, so <c>OfType&lt;long&gt;()</c> kept the ints and left the longs, a decimal
/// was any number, and an exception, a char and an interface were names no module declares.
/// <para>
/// An int and a double of one whole value, and a char and a string of one character, are one value in the browser held
/// as <c>object</c>, for <c>is</c> as for <c>OfType</c>: the arrays below hold none of them side by side, and the one that holds a char is its own.
/// </para>
/// <para><c>Cast&lt;T&gt;()</c> is here beside it: it reads the same element, and refuses where <c>OfType</c> leaves out.</para>
/// </summary>
public class OfTypeConformanceTests
{
    private const string Types = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Globalization;
        using System.Linq;

        public enum Tone { Warm, Cool }
        public enum Other { Small, Large }
        [Flags] public enum Perm { None = 0, Read = 1, Write = 2 }
        public interface IShape { int Size { get; } }
        public readonly record struct Dot(int Size) : IShape;
        public class Square(int size) : IShape { public int Size { get; } = size; }
        public sealed class Tile(int size) : Square(size), IDisposable { public void Dispose() { } }
        public record Named(string Name);
        public class Page<TKey>(TKey key) : IEnumerable<string>
        {
            public TKey Key { get; } = key;
            public IEnumerator<string> GetEnumerator() { yield return "a"; yield return "b"; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public enum Bare : uint { None = 0, One = 1 }
        public enum Small : sbyte { Under = -1, Zero = 0 }
        public class Amount(int size) { public int Size { get; } = size; public static implicit operator int(Amount amount) => amount.Size; }
        public static class Open
        {
            public static int Ints<T>(IEnumerable<T> items) where T : struct => items.OfType<int>().Count();
            public static int Texts<T>(IEnumerable<T> items) => items.OfType<string>().Count();
            public static int Lists<T>(IEnumerable<List<T>> items) => items.OfType<List<int>>().Count();
            public static int Same<T>(IEnumerable<T> items) => items.OfType<T>().Count();
        }

        public static class All
        {
            public static object[] Kinds() =>
            [
                1L, 2, "text", 2.5, 1.5m, true, Tone.Cool, Other.Large, Perm.Read | Perm.Write, 0.1f,
                new Dot(3), new Square(4), new Tile(5), new Named("n"),
                new InvalidOperationException("a"), new ArgumentException("b"), new ArgumentNullException("c"),
                new DateTime(2026, 1, 2), new DateOnly(2026, 1, 2), new TimeOnly(3, 4), TimeSpan.FromHours(1),
                null!,
            ];
        }
        """;

    /// <summary>The types <c>is</c> is proved with, each asked of one array that holds every kind.</summary>
    [Theory]
    [InlineData("long")]
    [InlineData("int")]
    [InlineData("string")]
    [InlineData("decimal")]
    [InlineData("bool")]
    [InlineData("float")]
    [InlineData("Tone")]
    [InlineData("Other")]
    [InlineData("Perm")]
    [InlineData("Dot")]
    [InlineData("Square")]
    [InlineData("Tile")]
    [InlineData("Named")]
    [InlineData("IShape")]
    [InlineData("IDisposable")]
    [InlineData("Exception")]
    [InlineData("ArgumentException")]
    [InlineData("InvalidOperationException")]
    [InlineData("DateTime")]
    [InlineData("DateOnly")]
    [InlineData("TimeOnly")]
    [InlineData("TimeSpan")]
    [InlineData("object")]
    [InlineData("int?")]
    [InlineData("long?")]
    [InlineData("Tone?")]
    [InlineData("float?")]
    [InlineData("System.Int64")]
    public void OfType_KeepsWhatIsAccepts(string type) => Same(
        ("as many", $"""var all = All.Kinds(); return all.OfType<{type}>().Count() + "|" + all.Count(x => x is {type});"""),
        ("the same ones", $"""var all = All.Kinds(); return string.Join(",", all.Select((x, i) => (x, i)).Where(p => p.x is {type}).Select(p => p.i)) + "|" + all.OfType<{type}>().Cast<object?>().Count(x => x == null);"""));

    /// <summary>What it answers is a <c>T</c>: a member and a float leave the box <c>object</c> held them in.</summary>
    [Fact]
    public void OfType_HandsEachElementOnAsAT() => Same(
        ("a member compared", """var t = All.Kinds().OfType<Tone>().First(); return (t == Tone.Cool) + "|" + (int)t + "|" + t;"""),
        ("a member in a switch", """return All.Kinds().OfType<Other>().First() switch { Other.Small => "small", Other.Large => "large", _ => "none" };"""),
        ("flags", """var p = All.Kinds().OfType<Perm>().First(); return p.HasFlag(Perm.Write) + "|" + (int)p + "|" + (p & Perm.Read);"""),
        ("a float added", """var f = All.Kinds().OfType<float>().First(); return (f + 1).ToString(CultureInfo.InvariantCulture) + "|" + (double)f;"""),
        ("a nullable member", """var t = All.Kinds().OfType<Tone?>().First(); return t.HasValue + "|" + (t == Tone.Cool) + "|" + t;"""),
        ("a long added", """return "" + All.Kinds().OfType<long>().Sum(n => n + 1);"""),
        ("a decimal added", """return All.Kinds().OfType<decimal>().Sum().ToString(CultureInfo.InvariantCulture);"""),
        ("an exception read", """return string.Join(",", All.Kinds().OfType<ArgumentException>().Select(e => e is ArgumentNullException));"""),
        ("a char, with no text of one character beside it", """object[] all = { 'x', "text", 1, Tone.Cool, null! }; return string.Join(",", all.OfType<char>()) + "|" + all.Count(x => x is char);"""),
        ("a class read", """return string.Join(",", All.Kinds().OfType<Square>().Select(s => s.Size));"""),
        ("an interface read", """return string.Join(",", All.Kinds().OfType<IShape>().Select(s => s.Size));"""));

    /// <summary>A source whose own type says what its elements are answers from it: a list of ints holds no double,
    /// which no value could say in the browser.</summary>
    [Fact]
    public void OfType_OverATypedSource_AnswersFromItsType() => Same(
        ("ints as doubles", """var all = new List<int> { 1, 2 }; return "" + all.OfType<double>().Count() + all.OfType<long>().Count() + all.OfType<int>().Count();"""),
        ("ints that may be null", """int?[] all = { 1, null, 3 }; return string.Join(",", all.OfType<int>()) + "|" + all.OfType<int?>().Count() + "|" + all.OfType<object>().Count();"""),
        ("members as themselves", """var all = new List<Tone> { Tone.Cool, Tone.Warm }; return string.Join(",", all.OfType<Tone>()) + "|" + all.OfType<Other>().Count();"""),
        ("members as objects", """var all = new List<Tone> { Tone.Cool }; object o = all.OfType<object>().First(); return o + "|" + (o is Tone) + "|" + (o is Other);"""),
        ("members through an interface", """var all = new List<IFormattable> { Tone.Cool, 0.5f, 3 }; return all.OfType<Tone>().Count() + "|" + all.OfType<float>().First() + "|" + all.OfType<int>().First();"""),
        ("texts, one missing", """var all = new List<string?> { "a", null, "b" }; return string.Join(",", all.OfType<string>()) + "|" + all.OfType<IComparable>().Count();"""),
        ("chars of a text", """return string.Join(",", "abc".OfType<char>()) + "|" + "abc".OfType<string>().Count();"""),
        ("a class as its base", """var all = new List<Tile> { new(1), new(2) }; return "" + all.OfType<Square>().Sum(s => s.Size) + all.OfType<IDisposable>().Count();"""),
        ("a sequence with a type argument of its own", """var page = new Page<int>(1); return page.OfType<string>().Count() + "|" + page.OfType<int>().Count();"""),
        ("a base as its class", """var all = new List<Square> { new(1), new Tile(2) }; return "" + all.OfType<Tile>().Sum(s => s.Size);"""));

    /// <summary>A type C# converts to the one asked for in no way holds none of them, which the browser could not say of
    /// a text of one character asked for as a char.</summary>
    [Fact]
    public void OfType_OfAnUnrelatedType_KeepsNone() => Same(
        ("texts as chars", """var all = new List<string> { "a", "bc" }; return all.OfType<char>().Count() + "|" + all.OfType<int>().Count();"""),
        ("arrays as lists", """var all = new List<int[]> { new[] { 1 } }; return all.OfType<List<int>>().Count() + "|" + all.OfType<int[]>().Count() + "|" + all.OfType<string[]>().Count();"""),
        ("lists as other lists", """var all = new List<List<string>> { new() { "a" } }; return all.OfType<List<int>>().Count() + "|" + all.OfType<List<string>>().Count();"""),
        ("a type with an operator", """var all = new List<Amount> { new(1) }; return all.OfType<int>().Count() + "|" + all.OfType<Amount>().Count();"""),
        ("a sealed class as an interface", """var all = new List<string> { "a" }; return all.OfType<IDisposable>().Count() + "|" + all.OfType<IShape>().Count();"""));

    /// <summary>To the CLR an array of an integer is one of the other sign and of every enum over either, and a list is not.</summary>
    [Fact]
    public void OfType_OverAnArrayOfAnInteger_ReadsItAsTheClrDoes() => Same(
        ("ints as members", """var a = new[] { 1, 0 }; return string.Join(",", a.OfType<Tone>()) + "|" + a.OfType<Tone>().Count(t => t == Tone.Cool) + "|" + string.Join(",", a.OfType<Bare>());"""),
        ("ints as uints", """var a = new[] { -1, 1 }; return string.Join(",", a.OfType<uint>()) + "|" + string.Join(",", a.Cast<uint>()) + "|" + a.OfType<int>().Sum();"""),
        ("bytes as sbytes", """var a = new byte[] { 255, 0 }; return string.Join(",", a.OfType<sbyte>()) + "|" + string.Join(",", a.OfType<Small>()) + "|" + a.OfType<short>().Count();"""),
        ("longs as ulongs", """var a = new long[] { -1 }; return a.OfType<ulong>().First() + "|" + a.OfType<int>().Count();"""),
        ("members as uints", """Tone[] a = { Tone.Cool }; return string.Join(",", a.OfType<uint>()) + "|" + string.Join(",", a.Cast<uint>()) + "|" + string.Join(",", a.OfType<Bare>());"""),
        ("members by typeof, as uints", """return string.Join(",", Enum.GetValues(typeof(Tone)).OfType<uint>()) + "|" + string.Join(",", Enum.GetValues(typeof(Tone)).Cast<uint>()) + "|" + Enum.GetValues(typeof(Tone)).OfType<long>().Count();"""),
        ("a list of ints", """var a = new List<int> { 1, 0 }; return a.OfType<Tone>().Count() + "|" + a.OfType<uint>().Count();"""),
        ("chars and bools", """return new[] { 'a' }.OfType<ushort>().Count() + "|" + new[] { true }.OfType<byte>().Count() + "|" + new[] { 1 }.OfType<uint?>().Count();"""));

    /// <summary>In generic code the element's type is what the call gives it, so the element is asked.</summary>
    [Fact]
    public void OfType_OverElementsOfATypeParameter_AsksTheElement() => Same(
        ("ints in it", """return Open.Ints(new[] { 1, 2 }) + "|" + Open.Ints(new[] { 1L }) + "|" + Open.Ints(new[] { true });"""),
        ("texts in it", """return Open.Texts(new object[] { "a", 1 }) + "|" + Open.Texts(new List<string> { "a" }) + "|" + Open.Texts(new[] { 1 });"""),
        ("lists in it", """return "" + Open.Lists(new List<List<int>> { new() { 1 } });"""),
        ("itself", """return Open.Same(new List<int> { 1 }) + "|" + Open.Same(new List<string?> { "a", null });"""));

    /// <summary>An array is told from what is none where the type it is held as says what it holds. Over an
    /// <c>object</c> the build refuses the test, since no array in the browser says it.</summary>
    [Fact]
    public void AnArray_IsTestedAsOne_WhereItsElementsAreSaid() => Same(
        ("is and as", """IEnumerable<int> o = new[] { 1, 2 }; IEnumerable<int> s = new HashSet<int> { 1 }; return (o is int[]) + "|" + (s is int[]) + "|" + (o as int[])!.Length + "|" + (s as int[] is null);"""),
        ("in a switch", """string Of(IEnumerable<string>? o) => o switch { string[] a => "texts " + a.Length, null => "none", _ => "other" }; return Of(new[] { "a", "b" }) + "|" + Of(new HashSet<string>()) + "|" + Of(null);"""),
        ("as an array of its base", """IEnumerable<string> o = new[] { "a" }; return (o is object[]) + "|" + (o is string[]);"""),
        ("of bytes", """IEnumerable<byte> o = new byte[] { 1 }; IEnumerable<byte> s = new HashSet<byte> { 1 }; return (o is byte[]) + "|" + (s is byte[]);"""),
        ("one that is missing", """int[]? a = null; int[]? b = { 1 }; return (a is int[]) + "|" + (b is int[] c ? c.Length : -1);"""),
        ("kept", """var all = new List<IEnumerable<int>> { new[] { 1 }, new HashSet<int> { 2 } }; return "" + all.OfType<int[]>().Count();"""),
        ("of what the list says it holds", """var all = new List<int[]?> { new[] { 1 }, null }; return all.OfType<int[]>().Count() + "|" + all.OfType<IEnumerable<int>>().Count() + "|" + all.OfType<object>().Count();"""));

    /// <summary>It is still .NET's iterator: walked when it is read, one element at a time.</summary>
    [Fact]
    public void OfType_IsWalkedAsItIsRead() => Same(
        ("one at a time", """var seen = 0; object[] all = { 1, 2, 3 }; var first = all.Select(x => { seen++; return x; }).OfType<int>().First(); return first + "|" + seen;"""),
        ("over the source as it is then", """var all = new List<object> { 1L, "a" }; var longs = all.OfType<long>(); all.Add(2L); return "" + longs.Sum();"""),
        ("a null source", """object[]? all = null; try { return "" + all!.OfType<int>().Count(); } catch (ArgumentNullException e) { return e.ParamName!; }"""),
        ("a null array of numbers, refused by the call", """int[]? a = null; string Of(Func<object> call) { try { call(); return "kept"; } catch (ArgumentNullException e) { return e.ParamName!; } } return Of(() => a!.OfType<int>()) + "|" + Of(() => a!.OfType<uint>()) + "|" + Of(() => a!.OfType<Tone>()) + "|" + Of(() => a!.OfType<Perm>()) + "|" + Of(() => a!.OfType<string>());"""),
        ("a null array of members, refused by the call", """Perm[]? a = null; Tone[]? b = null; string Of(Func<object> call) { try { call(); return "kept"; } catch (ArgumentNullException e) { return e.ParamName!; } } return Of(() => a!.OfType<Perm>()) + "|" + Of(() => a!.OfType<int>()) + "|" + Of(() => a!.OfType<uint>()) + "|" + Of(() => b!.OfType<Tone>()) + "|" + Of(() => b!.OfType<int>());"""),
        ("an array of its own type, as it is then", """var a = new[] { 1, 2 }; var q = a.OfType<int>(); a[0] = 5; return string.Join(",", q);"""),
        ("under a null-conditional", """object[]? all = All.Kinds(); object[]? none = null; return all?.OfType<long>().Count() + "|" + none?.OfType<long>().Count();"""),
        ("in a query", """var q = from t in All.Kinds().OfType<Tone>() where t == Tone.Cool select t.ToString(); return string.Join(",", q);"""));

    /// <summary>What an array of values is asked for as its own enum, both ways an app writes it.</summary>
    [Fact]
    public void AnEnumsValues_AreReadAsMembersAndAsNumbers() => Same(
        ("typed, as numbers", """return string.Join(",", Enum.GetValues<Tone>().Cast<int>());"""),
        ("by typeof, as members", """return string.Join(",", Enum.GetValues(typeof(Tone)).Cast<Tone>()) + "|" + Enum.GetValues(typeof(Tone)).Cast<Tone>().Count(t => t == Tone.Cool);"""),
        ("by typeof, as numbers", """return string.Join(",", Enum.GetValues(typeof(Perm)).Cast<int>());"""),
        ("by typeof, kept", """return string.Join(",", Enum.GetValues(typeof(Tone)).OfType<Tone>()) + "|" + Enum.GetValues(typeof(Tone)).OfType<Tone>().Count(t => t == Tone.Cool) + "|" + Enum.GetValues(typeof(Tone)).OfType<string>().Count();"""),
        ("by typeof, as objects", """return "" + Enum.GetValues(typeof(Tone)).Cast<object>().Count(x => x is Tone) + Enum.GetValues(typeof(Tone)).OfType<object>().Count(x => x is Other);"""),
        ("an array is its numbers too", """Tone[] all = { Tone.Cool, Tone.Warm }; return string.Join(",", all.OfType<int>()) + "|" + string.Join(",", all.OfType<Other>()) + "|" + all.OfType<long>().Count() + "|" + all.OfType<int?>().Count() + "|" + string.Join(",", Enum.GetValues(typeof(Tone)).OfType<int>());"""),
        ("numbers as members", """var a = new List<int> { 1, 0 }; return string.Join(",", a.Cast<Tone>()) + "|" + (a.Cast<Tone>().First() == Tone.Cool);"""));

    /// <summary><c>Cast&lt;T&gt;()</c> hands each element on as <c>(T)(object)x</c> reads it. It handed its source back,
    /// a member and a float still in the box <c>object</c> held them in.</summary>
    [Fact]
    public void Cast_ReadsAnElementAsACastDoes() => Same(
        ("a member", """object[] a = { Tone.Cool }; return string.Join(",", a.Cast<Tone>()) + "|" + (a.Cast<Tone>().First() == Tone.Cool);"""),
        ("a float", """object[] a = { 0.1f }; return a.Cast<float>().Sum(f => f + 1).ToString(CultureInfo.InvariantCulture);"""),
        ("one it refuses", """object[] a = { 1, "x" }; try { return "" + a.Cast<int>().ToList().Count; } catch (InvalidCastException) { return "refused"; }"""),
        ("into object", """var a = new List<Tone> { Tone.Cool }; object o = a.Cast<object>().First(); return o + "|" + (o is Tone) + "|" + (o is Other);"""),
        ("a missing member, into object", """var a = new List<Tone?> { Tone.Cool, null }; return a.Cast<object?>().Count(x => x is Tone) + "|" + a.Cast<object?>().First();"""),
        ("strings", """var a = new List<object> { "b", "a" }; return string.Join(",", a.Cast<string>().OrderBy(x => x)) + a.Cast<string>().ToList().Count + a.Cast<string>().ToArray()[0];"""),
        ("a set", """var a = new HashSet<string> { "b", "a" }; return a.Cast<object>().Count() + "|" + a.Cast<object>().First();"""),
        ("a value held as data", """object[] a = { new Dot(3) }; return "" + a.Cast<Dot>().First().Size;"""),
        ("a list, by reference", """var l = new List<int> { 1 }; var a = new List<List<int>> { l }; return a.Cast<object>().First().Equals(l) + "|" + a.Cast<object>().First().Equals(new List<int> { 1 });"""),
        ("over the source as it is then", """var a = new List<object> { Tone.Cool }; var q = a.Cast<Tone>(); a.Add(Tone.Warm); return "" + q.Count();"""),
        ("under a null-conditional", """List<object>? a = new() { Tone.Cool, 1 }; return (a?.OfType<Tone>().First() == Tone.Cool) + "|" + a?.Cast<object>().Count();"""));

    private static void Same(params (string Name, string Statements)[] cases) =>
        ModuleGraph.AssertSameAsDotNet(Types, false, cases);
}
