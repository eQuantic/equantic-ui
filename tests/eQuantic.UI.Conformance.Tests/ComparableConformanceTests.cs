using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// <c>CompareTo</c> through <c>IComparable&lt;T&gt;</c>, the interface or a type parameter held to it, executed on both sides (#3290).
/// The build refused each.
/// </summary>
public class ComparableConformanceTests
{
    private const string Types = """
        #nullable enable
        using System;
        using System.Collections.Generic;
        using System.Linq;

        public enum Rank { Low, High, Average }

        public sealed class Weight(int given) : IComparable<Weight>
        {
            public int Grams => given;
            public int CompareTo(Weight? other) => other is null ? 1 : Grams.CompareTo(other.Grams);
        }

        public sealed record Told(int N) : IComparable<Told>
        {
            int IComparable<Told>.CompareTo(Told? other) => other is null ? 7 : N - other.N;
        }

        public readonly record struct Step(int N) : IComparable<Step>
        {
            public int CompareTo(Step other) => N.CompareTo(other.N);
        }

        public interface IShape : IComparable<IShape>
        {
            int Area { get; }
            bool IsAbove(IShape other) => CompareTo(other) > 0;
        }

        public sealed record Square(int Side) : IShape
        {
            public int Area => Side * Side;
            public int CompareTo(IShape? other) => Area.CompareTo(other?.Area ?? 0);
        }

        public sealed class Letters(char given) : IComparable<char> { public int CompareTo(char other) => given - other; }

        // It compares with a rank and with a char, which it is handed as they are.
        public sealed class Holder(Rank rank, char letter) : IComparable<Rank>, IEquatable<char>
        {
            public int CompareTo(Rank other) => (int)rank - (int)other;
            public bool Equals(char other) => letter == other;
        }

        // One that writes IComparable<T> alone, and one that compares with nothing.
        public sealed class Bare(int given) : IComparable<Bare> { public int N => given; public int CompareTo(Bare? other) => other is null ? 1 : N.CompareTo(other.N); }
        public sealed class Loose(int given) { public int N => given; }
        public readonly record struct Spot(int X);

        // It is made from a value by a conversion, and takes another by an operator.
        public sealed class Top<T> where T : IComparable<T>
        {
            public T Most { get; init; } = default!;
            public static implicit operator Top<T>(T value) => new() { Most = value };
            public static Top<T> operator +(Top<T> a, T b) => a.Most.CompareTo(b) > 0 ? a : b;
        }

        public interface IRanged<T> where T : IComparable<T>
        {
            T Low { get; }
            bool Holds(T item) => Low.CompareTo(item) <= 0;
        }
        public sealed record From(int Low) : IRanged<int>;
        public sealed record Only(char Low) : IRanged<char> { public bool Holds(char item) => Low == item; }

        // It is handed an ordering and holds it as a value, and one of its members never compares.
        public sealed class Sorter<T> where T : IComparable<T>
        {
            public static Func<T, T, int> Ascending => (a, b) => a.CompareTo(b);
            public static string Named(T item) => $"<{item}>";
        }

        public abstract class Chooser { public abstract T Of<T>(T a, T b) where T : IComparable<T>; }
        public sealed class First : Chooser { public override T Of<T>(T a, T b) => a; }

        public static class Pick
        {
            public static int Cast<T>(T a, T b) => ((IComparable<T>)a!).CompareTo(b);
            public static int With<T>(T a, char b) where T : IComparable<char> => a.CompareTo(b);
            public static int WithRank<T>(T a, Rank b) where T : IComparable<Rank> => a.CompareTo(b);
            public static int WithBare<T>(T a) where T : IComparable<Bare> => a.CompareTo(new Bare(2));
            public static int Named<T>(T a) where T : IComparable<(int, char)> => a.CompareTo((1, 'B'));
            public static int Ranked<T>(T a) where T : IComparable<(Rank, int)> => a.CompareTo((Rank.High, 1));
            public static int Held<T>(IComparable<T> a, T b) => a.CompareTo(b);
            public static int Deep<T>(T a, T b, bool again) where T : IComparable<T> => again ? Deep((a, 0), (b, 0), false) : a.CompareTo(b);
            public static T Most<T>(T a, T b) where T : IComparable<T> => a.CompareTo(b) > 0 ? a : b;
            public static T Least<T>(this IEnumerable<T> source) where T : IComparable<T> => source.Aggregate((a, b) => b.CompareTo(a) < 0 ? b : a);
            public static T Through<T>(T a, T b) where T : IComparable<T> => Most(a, b);
            public static int Order<T>(T? a, T b) where T : class, IComparable<T> => a?.CompareTo(b) ?? -9;
        }

        public sealed class Heap<T> where T : IComparable<T>
        {
            private readonly List<T> _items = [];
            public void Add(T item)
            {
                var at = _items.FindIndex(held => held.CompareTo(item) > 0);
                _items.Insert(at < 0 ? _items.Count : at, item);
            }
            public string Text => string.Join(",", _items);
        }
        """;

    private static void SameAsDotNet(params (string Name, string Statements)[] cases) => ModuleGraph.AssertSameAsDotNet(Types, false, cases);

    /// <summary>The shape an app writes, over each type whose order the value itself says.</summary>
    [SkippableFact]
    public void ThroughATypeParameter_TheValueComparesItself() => SameAsDotNet([.. new[]
    {
        ("an int", "3", "5"), ("an int, ten and nine", "10", "9"), ("a negative", "-1", "0"), ("a long", "9007199254740993L", "9007199254740992L"),
        ("a double", "1.5", "double.NaN"), ("a double, turned round", "double.NaN", "1.5"), ("a float", "1.5f", "2.5f"), ("a byte", "(byte)200", "(byte)3"),
        ("a decimal", "10.5m", "9.75m"), ("a text", "\"a\"", "\"B\""), ("a text, turned round", "\"B\"", "\"a\""), ("a bool", "true", "false"),
        ("a date", "new DateTime(2026, 1, 2)", "new DateTime(2025, 12, 31)"), ("a day", "new DateOnly(2026, 1, 2)", "new DateOnly(2025, 12, 31)"),
        ("a time", "new TimeOnly(9, 0)", "new TimeOnly(10, 0)"), ("a span of time", "TimeSpan.FromHours(2)", "TimeSpan.FromMinutes(90)"),
        ("a tuple", "(1, \"b\")", "(1, \"a\")"), ("a tuple of ints", "(2, 9)", "(10, 1)"), ("a struct", "new Step(4)", "new Step(11)"),
        ("an explicit member", "new Told(3)", "new Told(20)"), ("a uint", "4000000000u", "7u"), ("a ulong", "18446744073709551615ul", "2ul"),
        ("a short", "(short)-5", "(short)3"), ("an sbyte", "(sbyte)-5", "(sbyte)3"), ("an nint", "(nint)5", "(nint)30"),
        ("a date with an offset", "new DateTimeOffset(2026, 1, 2, 10, 0, 0, TimeSpan.FromHours(3))", "new DateTimeOffset(2026, 1, 2, 9, 0, 0, TimeSpan.Zero)"),
    }.Select(row => (row.Item1, $"return Pick.Most({row.Item2}, {row.Item3}) + \"|\" + Pick.Through({row.Item3}, {row.Item2});"))]);

    [SkippableFact]
    public void ThroughATypeParameter_InEachPlaceItIsWritten() => SameAsDotNet(
        ("an extension over a sequence", "return new[] { 10, 9, 11 }.Least() + \"|\" + new List<string> { \"b\", \"A\", \"a\" }.Least();"),
        ("a class of its own", "var heap = new Heap<int>(); foreach (var n in new[] { 10, 9, 100, 1 }) heap.Add(n); return heap.Text;"),
        ("a class over a type of the app's", "var heap = new Heap<Step>(); foreach (var n in new[] { 10, 9, 1 }) heap.Add(new Step(n)); return heap.Text;"),
        ("a class of the app's", "return Pick.Most(new Weight(3), new Weight(20)).Grams.ToString();"),
        ("behind a ?.", "return Pick.Order<string>(null, \"a\") + \"|\" + Pick.Order(\"b\", \"a\") + \"|\" + Pick.Order(new Told(1), null!);"),
        ("a method group", "Func<int, int, int> most = Pick.Most; return most(10, 9).ToString();"),
        ("a local function", "static bool Above<T>(T a, T b) where T : IComparable<T> => a.CompareTo(b) > 0; return Above(10, 9) + \"|\" + Above(\"a\", \"B\");"),
        ("a method group named through its class", "Func<int, int, int> most = Pick.Most; return new[] { 3, 10, 9 }.Aggregate(Pick.Most) + \"|\" + most(3, 10);"),
        ("a property of a generic class", "return Sorter<int>.Ascending(10, 9) + \"|\" + Sorter<string>.Ascending(\"a\", \"B\");"),
        ("a member that compares nothing, over a char", "return Sorter<char>.Named('a');"),
        ("a virtual method nobody writes with a comparison, over a char", "Chooser chooser = new First(); return chooser.Of('a', 'B').ToString();"),
        ("a cast to the interface", "return Pick.Cast(10, 9) + \"|\" + Pick.Cast(\"a\", \"B\") + \"|\" + Pick.Cast(new Bare(1), new Bare(2));"),
        ("a value held as the interface", "return Pick.Held(10, 9) + \"|\" + Pick.Held(\"a\", \"B\") + \"|\" + Pick.Held(new Bare(1), new Bare(2));"),
        ("a call of itself, in a tuple", "return Pick.Deep(10, 9, true) + \"|\" + Pick.Deep(\"a\", \"B\", true);"),
        ("a conversion and an operator", "Top<int> top = 9; top += 10; top += 3; Top<string> last = \"a\"; last += \"B\"; return top.Most + \"|\" + last.Most;"),
        ("a default member of an interface", "IRanged<int> held = new From(10); IRanged<char> only = new Only('a'); return held.Holds(9) + \"|\" + held.Holds(11) + \"|\" + only.Holds('a') + \"|\" + only.Holds('b');"),
        ("a type of the app's it is compared with", "return Pick.WithRank(new Holder(Rank.Average, 'a'), Rank.High) + \"|\" + Pick.WithBare(new Bare(5));"),
        ("a char it is compared with", "return (Pick.With('a', 'B') > 0) + \"|\" + Pick.With(new Letters('c'), 'a');"),
        ("one that is null", "try { return Pick.Most<string>(null!, \"a\"); } catch (NullReferenceException e) { return e.Message; }"));

    /// <summary>Each item of a tuple orders by the default comparer of its own type, which asks one that is IComparable of itself alone.</summary>
    [SkippableFact]
    public void ATuple_OrdersByEachOfItsItems() => SameAsDotNet(
        ("a class of the app's among them", "return Pick.Most((1, new Bare(3)), (1, new Bare(20))).Item2.N + \"|\" + Pick.Cast((new Bare(3), 1), (new Bare(3), 2));"),
        ("a null among them", "return Pick.Cast<(string?, int)>((null, 1), (\"a\", 1)) + \"|\" + Pick.Cast<(string?, int)>((\"a\", 1), (null, 1)) + \"|\" + Pick.Cast<(string?, int)>((null, 1), (null, 2));"),
        ("a tuple among them", "return Pick.Cast((1, (2, \"a\")), (1, (2, \"B\"))).ToString();"),
        ("one that does not compare, not reached", "IComparable<(int, Loose)> held = (1, new Loose(1)); return held.CompareTo((2, new Loose(1))).ToString();"),
        ("one that does not compare", "IComparable<(int, Loose)> held = (1, new Loose(1)); try { return held.CompareTo((1, new Loose(2))).ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("one that does not compare, beside itself", "var loose = new Loose(1); IComparable<(int, Loose)> held = (1, loose); return held.CompareTo((1, loose)).ToString();"),
        ("held as the interface, a char among them", "IComparable<(int, char)> held = (1, 'a'); return (held.CompareTo((1, 'B')) > 0) + \"|\" + held.CompareTo((1, 'a')) + \"|\" + held.CompareTo((2, 'a'));"),
        ("held as the interface, a float among them", "IComparable<(float, int)> held = (1.5f, 1); return held.CompareTo((2.5f, 1)) + \"|\" + held.CompareTo((1.5f, 1));"),
        ("named at the call, a char among them", "return Math.Sign(Pick.Named((1, 'a'))) + \"|\" + Pick.Named((1, 'B')) + \"|\" + Pick.Named((0, 'a'));"),
        ("named at the call, an enum among them", "return Pick.Ranked((Rank.Average, 1)) + \"|\" + Pick.Ranked((Rank.Low, 9)) + \"|\" + Pick.Ranked((Rank.High, 1));"),
        ("a value that may be null among them", "(int?, string) pair = (null, \"a\"); IComparable<(int?, string)> held = pair; return held.CompareTo((1, \"a\")) + \"|\" + held.CompareTo((null, \"B\"));"),
        ("an object among them", "(int, object) one = (1, \"a\"); IComparable<(int, object)> held = one; return held.CompareTo((1, \"B\")) + \"|\" + held.CompareTo((1, \"a\"));"),
        ("an object among them, of another type", "(int, object) one = (1, 5); IComparable<(int, object)> held = one; try { return held.CompareTo((1, \"a\")).ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("an object among them, in a tuple of its own", "(int, (object, int)) one = (1, (\"a\", 1)); IComparable<(int, (object, int))> held = one; return held.CompareTo((1, (\"B\", 1))) + \"|\" + held.CompareTo((1, (\"a\", 1)));"),
        ("an object among them, one that is IComparable of itself alone", "(int, object) one = (1, new Bare(1)); IComparable<(int, object)> held = one; try { return held.CompareTo((1, new Bare(2))).ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("one that compares with another type alone", "IComparable<(int, Letters)> held = (1, new Letters('a')); try { return held.CompareTo((1, new Letters('b'))).ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("a struct that does not compare, beside itself", "var spot = new Spot(1); IComparable<(int, Spot)> held = (1, spot); try { return held.CompareTo((1, spot)).ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("a delegate among them", "Action one = () => { }, two = () => { one(); }; IComparable<(int, Action)> held = (1, one); try { return held.CompareTo((1, two)).ToString(); } catch (ArgumentException e) { return e.Message; }"),
        ("held as the interface, an enum among them", "IComparable<(Rank, int)> held = (Rank.Average, 1); return held.CompareTo((Rank.High, 1)).ToString();"));

    [SkippableFact]
    public void HeldAsTheInterface_TheValueComparesItself() => SameAsDotNet(
        ("an int", "IComparable<int> held = 5; return held.CompareTo(3) + \"|\" + held.CompareTo(5) + \"|\" + held.CompareTo(10);"),
        ("a text", "IComparable<string> held = \"a\"; return held.CompareTo(\"B\") + \"|\" + held.CompareTo(null);"),
        ("a char", "IComparable<char> held = 'a'; return (held.CompareTo('B') > 0) + \"|\" + held.CompareTo('a');"),
        ("a float", "IComparable<float> held = 1.5f; return held.CompareTo(2.5f) + \"|\" + held.CompareTo(float.NaN);"),
        ("a decimal", "IComparable<decimal> held = 10m; return held.CompareTo(9m).ToString();"),
        ("a Guid", "IComparable<Guid> held = Guid.Parse(\"aa000000-0000-0000-0000-000000000000\"); return held.CompareTo(Guid.Parse(\"b0000000-0000-0000-0000-000000000000\")) + \"|\" + held.CompareTo(Guid.Empty);"),
        ("a class of the app's", "IComparable<Weight> held = new Weight(4); return held.CompareTo(new Weight(20)) + \"|\" + held.CompareTo(null);"),
        ("an explicit member", "IComparable<Told> held = new Told(9); return held.CompareTo(new Told(2)) + \"|\" + held.CompareTo(null);"),
        ("one that compares with an enum", "IComparable<Rank> held = new Holder(Rank.Average, 'a'); return held.CompareTo(Rank.High).ToString();"),
        ("an interface that is one", "IShape held = new Square(3); return held.CompareTo(new Square(2)) + \"|\" + held.IsAbove(new Square(4));"),
        ("one that is null", "IComparable<int>? held = null; try { return held!.CompareTo(1).ToString(); } catch (NullReferenceException e) { return e.Message; }"));

    /// <summary>The value is evaluated before what it is compared with, each once.</summary>
    [SkippableFact]
    public void EachSide_IsEvaluatedOnceInOrder() => SameAsDotNet(
        ("the interface", "var asked = \"\"; IComparable<int> One() { asked += \"a\"; return 1; } int Two() { asked += \"b\"; return 2; } var order = One().CompareTo(Two()); return asked + order;"));
}
