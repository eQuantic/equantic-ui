using System.Linq;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// What generic code may be closed over once it compares two values of its type parameter (#3290): inside it nothing tells a char, a
/// Guid or an enum's member from a text, so the code that names the type is refused, wherever it names it, and nothing else is.
/// </summary>
public class ComparedParametersTests
{
    private const string Generic = "static T Most<T>(T a, T b) where T : IComparable<T> => a.CompareTo(b) > 0 ? a : b; ";
    private const string Older = "static T Through<T>(T a, T b) where T : IComparable<T> { return Most(a, b); static U Most<U>(U a, U b) where U : IComparable<U> => a.CompareTo(b) > 0 ? a : b; } ";
    private const string Kept = "static T First<T>(T a, T b) where T : IComparable<T> => a; ";
    private const string Cast = "static int Cast<T>(T a, T b) => ((IComparable<T>)a).CompareTo(b); ";
    private const string Paired = "static int Paired<T>(T a, T b) where T : IComparable<T> => Most((a, 1), (b, 1)).Item2; static U Most<U>(U a, U b) where U : IComparable<U> => a.CompareTo(b) > 0 ? a : b; ";
    private const string Named = "static int Named<T>(T a) where T : IComparable<(int, char)> => a.CompareTo((1, 'a')); ";

    [Theory]
    [InlineData(Generic, "Most('a', 'B')", "a char")]
    [InlineData(Generic, "Most(Guid.Empty, Guid.Empty)", "a Guid")]
    [InlineData(Generic, "Most((1, 'a'), (1, 'B'))", "what each of its items is")]
    [InlineData(Generic, "Most((1, Status.Active), (1, Status.Pending))", "what each of its items is")]
    [InlineData(Generic, "Most((Version)null, null)", "how a 'System.Version' orders")]
    [InlineData(Older, "Through('a', 'B')", "a char")]
    [InlineData(Generic, "Most((1, new TestClass()), (2, new TestClass()))", "what each of its items is")]
    // Compared by a cast to the interface, and as an item of a tuple the generic code makes.
    [InlineData(Cast, "Cast('a', 'B')", "a char")]
    [InlineData(Paired, "Paired('a', 'B')", "a char")]
    public void ATypeNothingTellsFromAText_IsRefusedWhereItIsNamed(string generic, string call, string why) =>
        TestHelper.DiagnosticsForBlock($"{generic} var most = {call};")
            .Should().ContainSingle(told => told.Code == "EQ2004").Which.Message.Should().Contain(why).And.Contain("Comparison<");

    [Fact]
    public void AMethodGroup_IsAskedToo() =>
        TestHelper.DiagnosticsForBlock($"{Generic} Func<char, char, char> most = Most;")
            .Should().ContainSingle(told => told.Code == "EQ2004");

    /// <summary>A tuple the code itself names, compared through a type parameter, is refused at the comparison.</summary>
    [Fact]
    public void ATupleNamedAtTheCall_IsRefusedThere() =>
        TestHelper.DiagnosticsForBlock($"{Named} var most = 1;")
            .Should().ContainSingle(told => told.Code == "EQ2004").Which.Message.Should().Contain("what each of its items is").And.Contain("IComparable<(int, char)>");

    [Theory]
    [InlineData(Generic, "Most(1, 2)")]
    [InlineData(Generic, "Most(\"a\", \"b\")")]
    [InlineData(Generic, "Most(1.5m, 2m)")]
    [InlineData(Generic, "Most((1, \"a\"), (1, \"b\"))")]
    [InlineData(Older, "Through(1, 2)")]
    // An enum is no IComparable of itself: the cast throws, on both sides.
    [InlineData(Cast, "Cast(Status.Active, Status.Pending)")]
    // One that hands its values back to where they came from, and compares none.
    [InlineData("static T Ping<T>(T a) where T : IComparable<T> => a is null ? Pong(a) : a; static T Pong<T>(T a) where T : IComparable<T> => Ping(a); ", "Ping('a')")]
    // Code that never compares its values takes any type, as it did.
    [InlineData(Kept, "First('a', 'B')")]
    [InlineData(Kept, "First(Guid.Empty, Guid.Empty)")]
    public void AnyOther_Builds(string generic, string call) =>
        TestHelper.DiagnosticsForBlock($"{generic} var most = {call};").Should().BeEmpty();

    private const string Set = "static int Set<T>(T a, T b) => new System.Collections.Generic.SortedSet<T> { a, b }.Count; ";
    private const string Keys = "static int Keys<T>(T a) where T : notnull => new System.Collections.Generic.SortedDictionary<T, int> { [a] = 1 }.Count; ";
    private const string Listed = "static int List<T>(T a) where T : notnull => new System.Collections.Generic.SortedList<T, int> { [a] = 1 }.Count; ";
    private const string Written = "static int Written<T>(T a, T b) { System.Collections.Generic.SortedSet<T> kept = [a, b]; return kept.Count; } ";
    private const string Pairs = "static int Pairs<T>(T a) => new System.Collections.Generic.SortedSet<(T, int)> { (a, 1) }.Count; ";

    /// <summary>A sorted collection generic code makes orders by .NET's default comparer, which takes an enum's member as it is (#3314).</summary>
    [Theory]
    [InlineData(Set, "Set('a', 'B')", "a char")]
    [InlineData(Set, "Set(Guid.Empty, Guid.Empty)", "a Guid")]
    [InlineData(Set, "Set(Status.Active, Status.Pending)", "an enum's member, held as its name")]
    [InlineData(Set, "Set<Status?>(null, Status.Pending)", "an enum's member, held as its name")]
    [InlineData(Set, "Set((1, 'a'), (1, 'B'))", "what each of its items is")]
    [InlineData(Set, "Set((Version)null, null)", "how a 'System.Version' orders")]
    [InlineData(Keys, "Keys('a')", "a char")]
    [InlineData(Listed, "List(Status.Active)", "an enum's member, held as its name")]
    [InlineData(Written, "Written('a', 'B')", "a char")]
    public void ASortedCollectionOverATypeNothingTellsFromAText_IsRefused(string generic, string call, string why) =>
        TestHelper.DiagnosticsForBlock($"{generic} var kept = {call};")
            .Should().ContainSingle(told => told.Code == "EQ2004").Which.Message.Should().Contain(why).And.Contain("sort it by a 'Comparison<T>'");

    [Fact]
    public void ASortedCollectionOfTuplesThatHoldOne_IsRefused() =>
        TestHelper.DiagnosticsForBlock($"{Pairs} var kept = Pairs(Status.Active);").Should().ContainSingle(told => told.Code == "EQ2004");

    [Theory]
    [InlineData(Set, "Set(\"a\", \"B\")")]
    [InlineData(Set, "Set(1.5m, 2m)")]
    [InlineData(Set, "Set<int?>(1, null)")]
    [InlineData(Set, "Set<object>(1, 2)")]
    [InlineData(Set, "Set(new TestClass(), new TestClass())")]
    [InlineData(Set, "Set(StringSplitOptions.None, StringSplitOptions.TrimEntries)")]
    [InlineData(Pairs, "Pairs(\"a\")")]
    // One it is handed keeps the order it was made with.
    [InlineData("static int Count<T>(System.Collections.Generic.SortedSet<T> kept) => kept.Count; ", "Count(new System.Collections.Generic.SortedSet<char> { 'a' })")]
    public void ASortedCollectionOverAnyOther_Builds(string generic, string call) =>
        TestHelper.DiagnosticsForBlock($"{generic} var kept = {call};").Should().BeEmpty();

    private const string App = """
        #nullable enable
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using eQuantic.UI.Primitives;

        public static class Pick { public static T Most<T>(T a, T b) where T : IComparable<T> => a.CompareTo(b) > 0 ? a : b; }

        public class Range<T> where T : IComparable<T>
        {
            public T Low { get; set; } = default!;
            public bool Holds(T item) => Low.CompareTo(item) <= 0;
            public string Named(T item) => $"{item}";
            public bool this[T item] => Low.CompareTo(item) == 0;
            public static Func<T, T, int> Ascending => (a, b) => a.CompareTo(b);
            public static bool operator >(Range<T> a, Range<T> b) => a.Low.CompareTo(b.Low) > 0;
            public static bool operator <(Range<T> a, Range<T> b) => a.Low.CompareTo(b.Low) < 0;
        }

        public interface IRanged<T> where T : IComparable<T>
        {
            T Low { get; }
            bool Holds(T item) => Low.CompareTo(item) <= 0;
        }

        public interface ILetters : IRanged<char> { }

        // Its one comparison stays on the server.
        public class Kept<T> where T : IComparable<T>
        {
            public T Low { get; set; } = default!;
            [ServerOnly] public bool Holds(T item) => Low.CompareTo(item) <= 0;
        }

        public class Shelf<T> { private readonly SortedSet<T> _held = new(); public void Add(T item) => _held.Add(item); }

        public abstract class Chooser { public abstract T Of<T>(T a, T b) where T : IComparable<T>; }
        public sealed class First : Chooser { public override T Of<T>(T a, T b) => a; }

        public interface IPicker { T Of<T>(T a, T b) where T : IComparable<T>; }
        public sealed class Greatest : IPicker { public T Of<T>(T a, T b) where T : IComparable<T> => a.CompareTo(b) > 0 ? a : b; }

        """;

    private static string[] CodesOf(string source) =>
        [.. ProjectProbe.Compile(App + source).SelectMany(result => result.Errors).Select(error => error.Code).Distinct()];

    /// <summary>Each place that hands generic code a type names one member of it, or all of them.</summary>
    [Theory]
    [InlineData("object Run()", "Pick.Most('a', 'B')")]
    [InlineData("object Run()", "\"abc\".Aggregate(Pick.Most)")]
    [InlineData("object Run()", "(Func<char, char, char>)Pick.Most")]
    [InlineData("object Run()", "new Range<char>()")]
    [InlineData("object Run()", "new Shelf<char>()")]
    [InlineData("object Run(Range<char> held)", "held.Holds('a')")]
    [InlineData("object Run(Range<char>? held)", "held?.Holds('a')!")]
    [InlineData("object Run(Range<char> held)", "held['a']")]
    [InlineData("object Run(Range<char> a, Range<char> b)", "a > b")]
    [InlineData("object Run()", "Range<char>.Ascending")]
    [InlineData("object Run(IRanged<Guid> held)", "held.Holds(Guid.Empty)")]
    [InlineData("object Run(IPicker held)", "held.Of('a', 'B')")]
    public void EachPlaceThatHandsItAChar_IsRefused(string signature, string answer) =>
        CodesOf($"public static class Probe {{ public static {signature} => {answer}; }}").Should().Equal("EQ2004");

    /// <summary>What a type takes closed, as its base or an interface with a default member, in each kind of type.</summary>
    [Theory]
    [InlineData("public sealed class Letters : Range<char> { }")]
    [InlineData("public sealed class Letters : Shelf<char> { }")]
    [InlineData("public sealed class Letters : IRanged<char> { public char Low => 'a'; }")]
    [InlineData("public sealed class Letters : ILetters { public char Low => 'a'; }")]
    [InlineData("public sealed record Letters(char Low) : IRanged<char>;")]
    [InlineData("public readonly record struct Letters(char Low) : IRanged<char>;")]
    [InlineData("public struct Letters : IRanged<char> { public char Low => 'a'; }")]
    public void ATypeThatTakesItClosedOverAChar_IsRefused(string type) => CodesOf(type).Should().Equal("EQ2004");

    /// <summary>A member that compares nothing in the browser takes any type.</summary>
    [Theory]
    [InlineData("object Run(Range<char> held)", "held.Named('a')")]
    [InlineData("object Run(Range<char> held)", "held.Low")]
    [InlineData("object Run()", "new Range<int>()")]
    [InlineData("object Run()", "new Kept<char>()")]
    [InlineData("object Run(Chooser held)", "held.Of('a', 'B')")]
    public void AMemberThatComparesNothingThere_Builds(string signature, string answer) =>
        CodesOf($"public static class Probe {{ public static {signature} => {answer}; }}").Should().BeEmpty();
}
