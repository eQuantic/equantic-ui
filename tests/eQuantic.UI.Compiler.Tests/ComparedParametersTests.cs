using System;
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

    /// <summary>The cast to the interface throws in .NET for a type that is no <c>IComparable</c> of itself, and the browser, which holds
    /// no type to ask, would compare the two.</summary>
    [Theory]
    [InlineData("Cast(Status.Active, Status.Pending)", "Status")]
    [InlineData("Cast<object>(1, 2)", "object")]
    [InlineData("Cast<int?>(1, 2)", "int?")]
    [InlineData("Cast(new List<int>(), new List<int>())", "System.Collections.Generic.List<int>")]
    [InlineData("Cast(new TestClass(), new TestClass())", "TestClass")]
    public void ATypeThatIsNoComparableOfItself_IsRefusedWhereACastWouldThrow(string call, string type) =>
        TestHelper.DiagnosticsForBlock($"{Cast} var most = {call};")
            .Should().ContainSingle(told => told.Code == "EQ2004").Which.Message.Should().Contain($"which a '{type}' is not").And.Contain("Comparison<T>");

    /// <summary>What the call itself names says its order there, and one the browser has no order for is refused there.</summary>
    [Theory]
    [InlineData("(int, char)", "(1, 'a')", "undefined, 'value'")]
    [InlineData("(Guid, int)", "(Guid.Empty, 1)", "'value', undefined")]
    [InlineData("(int, (object, string))", "(1, (2, \"a\"))", "undefined, ['boxed', undefined]")]
    [InlineData("(int, TestClass)", "(1, new TestClass())", "undefined, 'reference'")]
    public void ATupleNamedAtTheCall_HandsEachItemsOrder(string tuple, string value, string orders)
    {
        var source = $"static int Named<T>(T a) where T : IComparable<{tuple}> => a.CompareTo({value}); var most = 1;";
        TestHelper.DiagnosticsForBlock(source).Should().BeEmpty();
        TestHelper.ConvertCodeBlock(source).Should().Contain($", [{orders}])");
    }

    [Theory]
    [InlineData("(int, Version)")]
    [InlineData("Version")]
    [InlineData("(Half, int)")]
    public void ATypeTheBrowserHasNoOrderFor_IsRefusedAtTheCall(string type) =>
        TestHelper.DiagnosticsForBlock($"static int Named<T>(T a, {type} b) where T : IComparable<{type}> => a.CompareTo(b); static int Held(IComparable<{type}> a, {type} b) => a.CompareTo(b); var most = 1;")
            .Where(told => told.Code == "EQ2004").Should().HaveCount(2).And.OnlyContain(told => told.Message.Contains("has no order for a 'System."));

    /// <summary>One of the app's own that compares itself with another type is handed that type as it is.</summary>
    [Theory]
    [InlineData("Status")]
    [InlineData("TestClass")]
    public void AnotherTypeOfTheApps_IsComparedWith(string type) =>
        TestHelper.DiagnosticsForBlock($"static int With<T>(T a, {type} b) where T : IComparable<{type}> => a.CompareTo(b); var most = 1;").Should().BeEmpty();

    /// <summary>Code that calls itself is asked whatever leads to it, in either order of what it hands on.</summary>
    [Theory]
    [InlineData("again ? Deep((a, 0), (b, 0), false) : a.CompareTo(b)")]
    [InlineData("!again ? a.CompareTo(b) : Deep((a, 0), (b, 0), false)")]
    public void CodeThatHandsItselfATuple_IsAskedForOne(string body)
    {
        var deep = $"static int Deep<T>(T a, T b, bool again) where T : IComparable<T> => {body}; ";
        TestHelper.DiagnosticsForBlock($"{deep} var most = Deep(1, 2, true);").Should().BeEmpty();
        TestHelper.DiagnosticsForBlock($"{deep} static int Cast<T>(T a, T b, bool again) => again ? Cast((a, 0), (b, 0), false) : 0; var most = Deep('a', 'B', true);")
            .Should().ContainSingle(told => told.Code == "EQ2004");
        // One that compares its values in a tuple alone, reached through a call of itself.
        var paired = $"static int Paired<T>(T a, T b, bool again) => {body.Replace("Deep", "Paired").Replace("a.CompareTo(b)", "((IComparable<(T, int)>)(a, 0)).CompareTo((b, 0))")}; ";
        TestHelper.DiagnosticsForBlock($"{paired} var most = Paired(Status.Active, Status.Pending, true);")
            .Should().ContainSingle(told => told.Code == "EQ2004").Which.Message.Should().Contain("compares two 'Status'").And.Contain("an enum's member, held as its name");
    }

    [Theory]
    [InlineData(Generic, "Most(1, 2)")]
    [InlineData(Generic, "Most(\"a\", \"b\")")]
    [InlineData(Generic, "Most(1.5m, 2m)")]
    [InlineData(Generic, "Most((1, \"a\"), (1, \"b\"))")]
    [InlineData(Older, "Through(1, 2)")]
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

        public interface ISpelled : IRanged<char> { bool IRanged<char>.Holds(char item) => Low == item; }

        // A default in a type that stays on the server is no code of the browser's.
        [ServerOnly] public static class Desk { public interface IDesk<T> where T : IComparable<T> { T Low { get; } bool Holds(T item) => Low.CompareTo(item) <= 0; } }

        public class Total<T> where T : IComparable<T>
        {
            public T Most { get; set; } = default!;
            public static implicit operator Total<T>(T value) => new() { Most = value.CompareTo(value) > 0 ? default! : value };
            public static Total<T> operator +(Total<T> a, T b) => new() { Most = a.Most.CompareTo(b) > 0 ? a.Most : b };
            public class Node { public T Value { get; set; } = default!; public string Shown => $"{Value}"; }
        }

        // It compares in a type of its own that nothing of it makes.
        public class Store<T> where T : IComparable<T>
        {
            public T Kept { get; set; } = default!;
            [ServerOnly] public class Sorter { public int Order(T a, T b) => a.CompareTo(b); }
        }

        public sealed class Told<T> where T : IComparable<T>
        {
            public event Action? Changed { add { Most(default!, default!); } remove { } }
            private static T Most(T a, T b) => a.CompareTo(b) > 0 ? a : b;
        }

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
    [InlineData("object Run(IPicker held)", "held.Of('a', 'B')")]
    [InlineData("Total<char> Run()", "'a'")]
    [InlineData("object Run(Total<char> held)", "held += 'B'")]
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

    /// <summary>One that writes the member itself takes none of the interface's code.</summary>
    [Theory]
    [InlineData("public sealed class Letters : IRanged<char> { public char Low => 'a'; public bool Holds(char item) => Low == item; }")]
    [InlineData("public sealed class Letters : IRanged<char> { public char Low => 'a'; bool IRanged<char>.Holds(char item) => Low == item; }")]
    [InlineData("public sealed class Letters : ISpelled { public char Low => 'a'; }")]
    [InlineData("public sealed class Letters : Desk.IDesk<char> { public char Low => 'a'; }")]
    public void ATypeThatWritesTheMemberItself_Builds(string type) => CodesOf(type).Should().BeEmpty();

    /// <summary>The refusal says where: the entry of the base list that hands the type on.</summary>
    [Theory]
    [InlineData("public sealed class Letters : IPicker, IRanged<char> { public char Low => 'a'; public T Of<T>(T a, T b) where T : IComparable<T> => a; }", "IRanged<char>")]
    [InlineData("public sealed class Letters : Range<char>, IPicker { public T Of<T>(T a, T b) where T : IComparable<T> => a; }", "Range<char>")]
    [InlineData("public static class Probe { public static object Run() => Pick.Most('a', 'B'); }", "Pick.Most('a', 'B')")]
    public void TheRefusal_IsWhereTheTypeIsNamed(string type, string at)
    {
        var source = App + type;
        var error = ProjectProbe.Compile(source).SelectMany(result => result.Errors).Should().ContainSingle().Which;
        var before = source[..source.LastIndexOf(at, StringComparison.Ordinal)];
        (error.Line, error.Column).Should().Be((before.Count(letter => letter == '\n') + 1, before.Length - before.LastIndexOf('\n')));
    }

    /// <summary>A member that compares nothing in the browser takes any type.</summary>
    [Theory]
    [InlineData("object Run(Range<char> held)", "held.Named('a')")]
    [InlineData("object Run(Range<char> held)", "held.Low")]
    [InlineData("object Run()", "new Range<int>()")]
    [InlineData("object Run()", "new Kept<char>()")]
    [InlineData("object Run(Chooser held)", "held.Of('a', 'B')")]
    // Whoever answers it writes its own code, or is refused where it takes the default.
    [InlineData("object Run(IRanged<Guid> held)", "held.Holds(Guid.Empty)")]
    [InlineData("object Run()", "new Store<char>()")]
    [InlineData("object Run()", "new Total<char>.Node().Shown")]
    public void AMemberThatComparesNothingThere_Builds(string signature, string answer) =>
        CodesOf($"public static class Probe {{ public static {signature} => {answer}; }}").Should().BeEmpty();
}
