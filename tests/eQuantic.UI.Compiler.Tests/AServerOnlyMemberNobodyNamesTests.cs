using System.Globalization;
using System.Text.RegularExpressions;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// C# calls <c>Equals</c> for <c>==</c> over two records, <c>GetAwaiter</c> for an <c>await</c> and <c>Slice</c> for a range, and .NET
/// calls <c>GetEnumerator</c> on a sequence handed to it, <c>CompareTo</c> on what it orders and <c>ToString</c> on what it
/// formats. The build asked the names a file holds, so a <c>[ServerOnly]</c> member reached one of these ways was refused by
/// nothing: no module holds it, and the browser threw, or answered without it (#3278). Each case of
/// <see cref="MembersNobodyNames"/> is refused where it stands, once, in the app's own source and over a referenced project.
/// </summary>
public class AServerOnlyMemberNobodyNamesTests
{
    public static TheoryData<int, bool> Families
    {
        get
        {
            var all = new TheoryData<int, bool>();
            for (var i = 0; i < MembersNobodyNames.All.Length; i++) { all.Add(i, false); all.Add(i, true); }
            return all;
        }
    }

    /// <summary>What the runtime asks of a value it holds, by the member marked and what the page writes to read it.</summary>
    private static readonly (string Member, string Named, string Read)[] OfAnyValue =
    [
        ("[ServerOnly] public override string ToString() => \"t\" + N;", "T.ToString'", "t.ToString()"),
        ("[ServerOnly] public override string ToString() => \"t\" + N;", "T.ToString'", "$\"{t}\""),
        ("[ServerOnly] public override string ToString() => \"t\" + N;", "T.ToString'", "\"\" + t"),
        ("[ServerOnly] public override string ToString() => \"t\" + N;", "T.ToString'", "string.Format(\"{0}\", t)"),
        ("[ServerOnly] public override string ToString() => \"t\" + N;", "T.ToString'", "Convert.ToString(t)!"),
        ("[ServerOnly] public override int GetHashCode() => N;", "T.GetHashCode'", "\"\" + t.GetHashCode()"),
        ("public int Deep { [ServerOnly] get => N * 2; }", "EQ2019", "\"\" + t.Deep"),
    ];

    /// <summary>How a page comes by a value: it makes one, a Server Action answers it, or the server hands it with the page.</summary>
    private static readonly string[] Sources =
    [
        "private T One = new() { N = 1 };",
        "private T One = null!; [ServerAction] public Task<T> Load() => Task.FromResult(new T { N = 1 }); private async Task Go() => One = await Load();",
        "public T One { get; private set; } = null!; public Task PrefetchAsync(IServiceProvider services, CancellationToken token) { One = new T { N = 1 }; return Task.CompletedTask; }",
        "private List<T> _all = []; private T One => _all[0]; public Task PrefetchAsync(IServiceProvider services, CancellationToken token) { _all = [new T { N = 1 }]; return Task.CompletedTask; }",
    ];

    public static TheoryData<int, int, bool> AskedOfAnyValue
    {
        get
        {
            var all = new TheoryData<int, int, bool>();
            for (var asked = 0; asked < OfAnyValue.Length; asked++)
                // A class of data alone the server hands over is no class in the browser: its property arrives computed, and no accessor runs.
                for (var from = 0; from < (OfAnyValue[asked].Named == "EQ2019" ? 1 : Sources.Length); from++) { all.Add(asked, from, false); all.Add(asked, from, true); }
            return all;
        }
    }

    [Theory]
    [MemberData(nameof(Families))]
    public void ACallNobodyNames_IsRefusedWhereItIsMade(int family, bool inAProject)
    {
        var asked = MembersNobodyNames.All[family];

        var told = Told(asked.Marked, asked.Cases, inAProject);

        var missed = asked.Cases.Where((one, i) => told[i].Count(line => line.Contains("EQ2010") && line.Contains(asked.Name)) != 1 || one.Unanswered is null && told[i].Count > 1)
            .Select(one => $"{one.Name}: {string.Join(" && ", told[Array.IndexOf(asked.Cases, one)])}");
        string.Join("\n", missed).Should().BeEmpty($"each reaches {asked.Name}, and says so once");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatReachesNoneOfThem_Builds(bool inAProject)
    {
        var told = Told(MembersNobodyNames.OthersMarked + MembersNobodyNames.Beside.Marked, MembersNobodyNames.Beside.Cases, inAProject);

        string.Join("\n", told.SelectMany((lines, i) => lines.Select(line => $"{MembersNobodyNames.Beside.Cases[i].Name}: {line}"))).Should().BeEmpty();
    }

    /// <summary>A record that keeps another method of its own compares as it always did: the <c>Equals</c> C# writes for it asks its
    /// own typed one alone.</summary>
    [Fact]
    public void ARecordThatKeepsAnotherMethod_IsCompared()
    {
        var told = Told("public record Note(int N) { [ServerOnly] public virtual bool Same(Note? other) => other is not null; }",
            [new("==", "return new Note(1) == new Note(1);"), new("one typed object", "object one = new Note(1); return one.Equals(new Note(1));")], inAProject: false);

        string.Join("\n", told.SelectMany(lines => lines)).Should().BeEmpty();
    }

    /// <summary>A record asks its base's <c>Equals</c> of the base part alone, as <c>base.Equals</c> does, so a sibling that keeps its own
    /// is asked nothing.</summary>
    [Fact]
    public void ARecordBesideOneThatKeepsItsEquality_IsCompared()
    {
        var told = Told("public record Note(int N) { public virtual bool Equals(Note? other) => other is not null && N == other.N; public override int GetHashCode() => N; } "
            + "public record Jotting(int N) : Note(N); public record Letter(int N) : Note(N) { [ServerOnly] public virtual bool Equals(Letter? other) => other is not null; public override int GetHashCode() => N; }",
            [new("==", "return new Jotting(1) == new Jotting(1);"), new("== of a type parameter only the other heir's sibling is", "static bool Same<T>(T a, T b) where T : Jotting => a == b; return Same(new Jotting(1), new Jotting(1));"), new("Equals", "return new Jotting(1).Equals(new Jotting(1));"), new("Contains", "return new List<Jotting> { new(1) }.Contains(new Jotting(1));")], inAProject: false);

        string.Join("\n", told.SelectMany(lines => lines)).Should().BeEmpty();
    }

    /// <summary>A sort over a base type asks the <c>IComparable</c> of what it holds: an <c>IComparable&lt;T&gt;</c> of an heir over
    /// itself alone is never asked there, and is over a list of the heir.</summary>
    [Fact]
    public void AnHeirThatTakesTheOrderTwice_IsAskedTheOneOfTheTypeThatIsSorted()
    {
        var told = Told("public class P(int start) { public int N = start; } public class Twice(int start) : P(start), IComparable, IComparable<Twice> { "
            + "public int CompareTo(object? other) => N.CompareTo(((P)other!).N); [ServerOnly] public int CompareTo(Twice? other) => 0; }",
            [new("the base", "var all = new List<P> { new Twice(2), new Twice(1) }; all.Sort(); return all[0].N;"),
             new("the heir", "var all = new List<Twice> { new Twice(2), new Twice(1) }; all.Sort(); return all[0].N;")], inAProject: false);

        told[0].Should().BeEmpty();
        told[1].Should().ContainSingle().Which.Should().Contain("EQ2010").And.Contain("Twice.CompareTo'");
    }

    /// <summary>A type that takes the order of two types is sorted by the one over itself.</summary>
    [Fact]
    public void ATypeThatOrdersAnotherToo_IsAskedItsOwn()
    {
        var told = Told("public class C(int start) : IComparable<int>, IComparable<C> { public int N = start; public int CompareTo(C? other) => N.CompareTo(other?.N ?? 0); [ServerOnly] int IComparable<int>.CompareTo(int other) => 0; }",
            [new("Sort", "var all = new List<C> { new C(2), new C(1) }; all.Sort(); return all[0].N;")], inAProject: false);

        told[0].Should().BeEmpty();
    }

    /// <summary>What orders a type that takes the order several times, or by several of its bases, is the one .NET looks up: an heir's before its
    /// base's, and the one over the type itself first. A marked one it never runs is asked nothing.</summary>
    [Theory]
    [InlineData("public class C(int start) : IComparable<C> { public int N = start; [ServerOnly] public int CompareTo(C? other) => 0; } public class T(int start) : C(start), IComparable<T> { public int CompareTo(T? other) => N.CompareTo(other!.N); }", null)]
    [InlineData("public interface IHas { int N { get; } } public class T(int start) : IComparable<IHas>, IComparable<T>, IHas { public int N { get; } = start; [ServerOnly] public int CompareTo(IHas? other) => 0; public int CompareTo(T? other) => N.CompareTo(other!.N); }", null)]
    [InlineData("public class T(int start) : IComparable<object>, IComparable<T> { public int N { get; } = start; [ServerOnly] public int CompareTo(object? other) => 0; public int CompareTo(T? other) => N.CompareTo(other!.N); }", null)]
    [InlineData("public class C(int start) : IComparable<T> { public int N { get; } = start; [ServerOnly] public int CompareTo(T? other) => 0; } public class T(int start) : C(start), IComparable<object> { public int CompareTo(object? other) => N.CompareTo(((T)other!).N); }", null)]
    [InlineData("public class C(int start) : IComparable<T> { public int N { get; } = start; public int CompareTo(T? other) => N.CompareTo(other!.N); } public class T(int start) : C(start), IComparable<object> { [ServerOnly] public int CompareTo(object? other) => 0; }", "Held.T.CompareTo'")]
    [InlineData("public class T(int start) : IComparable, IComparable<T> { public int N { get; } = start; [ServerOnly] int IComparable.CompareTo(object? other) => 0; public int CompareTo(T? other) => N.CompareTo(other!.N); }", null)]
    [InlineData("public class C(int start) : IComparable<C> { public int N { get; } = start; public int CompareTo(C? other) => N.CompareTo(other!.N); } public class T(int start) : C(start), IComparable { [ServerOnly] int IComparable.CompareTo(object? other) => 0; }", null)]
    [InlineData("public interface IRanked<X> : IComparable<X>; public class C(int start) : IComparable<C> { public int N { get; } = start; [ServerOnly] public int CompareTo(C? other) => 0; } public class T(int start) : C(start), IRanked<T> { public int CompareTo(T? other) => N.CompareTo(other!.N); }", null)]
    [InlineData("public class C(int start) : IComparable<C> { public int N { get; } = start; [ServerOnly] public int CompareTo(C? other) => 0; } public class T(int start) : C(start), IComparable { public int CompareTo(object? other) => N.CompareTo(((T)other!).N); }", "Held.C.CompareTo'")]
    public void AnOrderIsTheOneDotNetLooksUp(string types, string? refused)
    {
        var told = Told(types,
            [new("Sort", "var all = new List<T> { new T(2), new T(1) }; all.Sort(); return all[0].N;"), new("OrderBy", "return new[] { new T(2), new T(1) }.OrderBy(one => one).First().N;"),
             new("Max", "return new[] { new T(2), new T(1) }.Max()!.N;"), new("a sorted set", "return new SortedSet<T> { new T(2), new T(1) }.First().N;"),
             new("a tuple", "return new[] { new T(2), new T(1) }.OrderBy(one => (one, 1)).First().N;"),
             new("a guard", "try { ArgumentOutOfRangeException.ThrowIfGreaterThan(new T(2), new T(1)); return 1; } catch (ArgumentOutOfRangeException) { return 2; }")], inAProject: false);

        if (refused is null) string.Join("\n", told.SelectMany(lines => lines)).Should().BeEmpty();
        else told.Should().OnlyContain(lines => lines.Count == 1 && lines[0].Contains("EQ2010") && lines[0].Contains(refused));
    }

    /// <summary>What finds or orders by a comparer it is handed asks the type nothing, and the comparer the browser can't take is all that is
    /// told.</summary>
    [Fact]
    public void WhatIsHandedAComparer_IsToldOfTheComparerAlone()
    {
        var told = Told("public record B(int N) { [ServerOnly] public virtual bool Equals(B? other) => other is not null; public override int GetHashCode() => 1; } public record K(int N) : B(N); "
            + "public class ByN : IEqualityComparer<K> { public bool Equals(K? a, K? b) => a!.N == b!.N; public int GetHashCode(K one) => one.N; }",
            [new("a set", "return new HashSet<K>(new ByN()).Count;"), new("a dictionary", "return new Dictionary<K, int>(new ByN()).Count;"),
             new("Distinct", "return new[] { new K(1) }.Distinct(new ByN()).Count();"), new("ToHashSet", "return new[] { new K(1) }.ToHashSet(new ByN()).Count;")], inAProject: false);

        told.Should().OnlyContain(lines => lines.Count == 1 && lines[0].Contains("EQ2007"));
    }

    /// <summary>Two values handed to a comparer of the app's are compared by it, and only the call the browser has no translation of is
    /// told.</summary>
    [Fact]
    public void WhatAComparerOfTheAppsCompares_IsNotAskedItsOwnEquals() =>
        Told("public record B(int N) { [ServerOnly] public virtual bool Equals(B? other) => other is not null; public override int GetHashCode() => 1; } "
                + "public class ByN : IEqualityComparer<B> { public bool Equals(B? a, B? b) => a!.N == b!.N; public int GetHashCode(B one) => one.N; }",
                [new("through the interface", "IEqualityComparer<B> by = new ByN(); return by.Equals(new B(1), new B(1));")], inAProject: false)[0]
            .Should().ContainSingle().Which.Should().Contain("EQ2004");

    /// <summary>What a collection finds a value typed <c>object</c> by, or one of a type parameter that says nothing, is any type's, and is not
    /// refused for what the value may be.</summary>
    [Fact]
    public void AValueThatSaysNothing_IsNotRefusedForWhatItMayBe() =>
        Told("public class V(int start) { public int N = start; [ServerOnly] public override bool Equals(object? other) => true; public override int GetHashCode() => 1; }"
                + " public class I(int start) : IEquatable<I> { public int N = start; [ServerOnly] public bool Equals(I? other) => true; public override bool Equals(object? other) => false; public override int GetHashCode() => 1; }",
                [new("a queue", "return new Queue<object>([1]).Contains(1);"), new("a stack", "static bool Has<T>(Stack<T> all, T one) => all.Contains(one); return Has(new Stack<int>([1]), 1);"),
                 new("a queue of tuples", "static bool Has<T>(Queue<(T, object)> all, T one) => all.Contains((one, 1)); return Has(new Queue<(int, object)>([(1, 1)]), 1);")], inAProject: false)
            .Should().OnlyContain(lines => lines.Count == 0);

    /// <summary>An array is compared by reference, whatever a class of the app's says of the values it is.</summary>
    [Fact]
    public void AnArrayIsAskedNothing() =>
        Told("public class V { [ServerOnly] public override bool Equals(object? other) => true; public override int GetHashCode() => 1; }",
                [new("a queue", "return new Queue<int[]>([[1]]).Contains([1]);"), new("a queue of tuples", "return new Queue<(int[], int)>([([1], 1)]).Contains(([1], 1));"), new("object.Equals", "return Equals(new[] { 1 }, new[] { 1 });")], inAProject: false)
            .Should().OnlyContain(lines => lines.Count == 0);

    /// <summary>A type parameter that is a record is compared as one, and the refusal names the record's member.</summary>
    [Fact]
    public void AnEqualityOverATypeParameter_NamesTheRecords() =>
        Told("public record R(int N) { [ServerOnly] public virtual bool Equals(R? other) => other is not null; public override int GetHashCode() => 1; }",
                [new("==", "static bool Same<T>(T a, T b) where T : R => a == b; return Same(new R(1), new R(2));"), new("a tuple's", "static bool Same<T>(T a, T b) where T : R => (a, 1) == (b, 1); return Same(new R(1), new R(2));")], inAProject: false)
            .Should().OnlyContain(lines => lines.Count == 1 && lines[0].Contains("'Held.R.Equals' is HOST ONLY"));

    /// <summary>And so is a comparer that compares a type and its base.</summary>
    [Fact]
    public void AComparerOfATypeAndItsBase_IsAskedTheOneOfTheType() =>
        string.Join("\n", Told("public class P(int start) { public int N = start; } public class Q(int start) : P(start); public class By : IComparer<P>, IComparer<Q> { [ServerOnly] public int Compare(P? a, P? b) => 0; public int Compare(Q? a, Q? b) => a!.N - b!.N; }",
                [new("Sort", "var all = new List<Q> { new Q(2), new Q(1) }; all.Sort(new By()); return all[0].N;"), new("OrderBy", "return new[] { new Q(2), new Q(1) }.OrderBy(q => q, new By()).First().N;")], inAProject: false)
            .SelectMany(lines => lines)).Should().BeEmpty();

    /// <summary>One expression that runs two of them is one line to correct, and the second is told once the first is.</summary>
    [Fact]
    public void AnExpressionThatRunsTwo_IsToldOnce()
    {
        var told = Told("public record R(int N) { [ServerOnly] public virtual bool Equals(R? other) => other is not null; public override int GetHashCode() => 1; } "
            + "public record B(int N) { [ServerOnly] public virtual bool Equals(B? other) => other is not null; public override int GetHashCode() => 1; }",
            [new("a tuple of two", "return (new R(1), new B(1)) == (new R(11), new B(2));")], inAProject: false);

        told[0].Should().ContainSingle().Which.Should().Contain("EQ2010").And.Contain("R.Equals'");
    }

    /// <summary>A sequence that is refused where a function of the app's is handed it is not told again where .NET walks what the function
    /// answers.</summary>
    [Fact]
    public void WhatAFunctionIsHanded_IsToldThere()
    {
        var told = Told("public class Bag : IEnumerable<int> { [ServerOnly] public IEnumerator<int> GetEnumerator() { yield return 1; } System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); } "
            + "public static class Of { public static IEnumerable<int> It(IEnumerable<int> all) => all; }",
            [new("a text of it", "return string.Join(\",\", Of.It(new Bag().Take(1)));")], inAProject: false);

        told[0].Should().ContainSingle().Which.Should().Contain("'Held.Bag.GetEnumerator' is HOST ONLY");
    }

    /// <summary>The member that is named is the one that runs, the record's own, and not the <c>object.Equals</c> it is reached by.</summary>
    [Fact]
    public void ARecordsEquality_IsToldByTheOneThatRuns()
    {
        var told = Told("public record B(int N) { [ServerOnly] public virtual bool Equals(B? other) => other is not null; public override int GetHashCode() => 1; } public record K(int N) : B(N); "
            + "public record struct S(int N) { [ServerOnly] public bool Equals(S other) => true; public override int GetHashCode() => 1; }",
            [new("object.Equals", "return Equals(new B(1), new B(2));"), new("the default comparer over an heir", "return EqualityComparer<K>.Default.Equals(new K(1), new K(2));"),
             new("== of a nullable", "S? a = new S(1); return a == new S(2);")], inAProject: false);

        told.Should().OnlyContain(lines => lines.Count == 1);
        told[0][0].Should().Contain("'Held.B.Equals' is HOST ONLY");
        told[1][0].Should().Contain("'Held.B.Equals' is HOST ONLY");
        told[2][0].Should().Contain("'Held.S.Equals' is HOST ONLY");
    }

    /// <summary>The <c>Equals</c> C# writes for a base calls the one its own base writes, which is told where <c>base.Equals</c> is written. An
    /// heir of the base is asked nothing there.</summary>
    [Fact]
    public void TheEqualityABaseInherits_IsToldWhereItIsCalledOnBase()
    {
        const string marked = "[ServerOnly] public virtual bool Equals(Root? other) => other is not null; public override int GetHashCode() => 1;";

        ErrorsOf($"public record Root(int N) {{ {marked} }} public record B(int N) : Root(N); public record J(int N) : B(N) {{ public virtual bool Equals(J? other) => base.Equals(other); public override int GetHashCode() => N; }}",
            [new("one", "return new J(1).N;")], inAProject: false).Should().ContainSingle().Which.Should().Contain("Held.cs(").And.Contain("Root.Equals'");
        ErrorsOf($"public record B(int N); public record Root(int N) : B(N) {{ {marked} }} public record J(int N) : B(N) {{ public virtual bool Equals(J? other) => base.Equals(other); public override int GetHashCode() => N; }}",
            [new("one", "return new J(1).N;")], inAProject: false).Should().BeEmpty();
    }

    /// <summary>The mark of a member goes with every override of it, so the one a value answers with is the one named, and not each above it.</summary>
    [Fact]
    public void AnHeirThatWritesTheMemberAgain_IsTheOneNamed() =>
        Told("public abstract class Doc { public virtual string Say() => \"doc\"; } public class Page : Doc { [ServerOnly] public override string Say() => \"page\"; } public interface ITag; "
                + "public class Open : Page, ITag { public override string Say() => \"open\"; }",
                [new("a type parameter only the heir answers", "static string Of<T>(T t) where T : Doc, ITag => t.Say(); return Of(new Open());")], inAProject: false)[0]
            .Should().ContainSingle().Which.Should().Contain("may reach 'Held.Open.Say', kept on the server by the [ServerOnly] of 'Held.Page.Say', which");

    /// <summary>What a Server Action answers is made of what the wire carried, an array whatever sequence it is typed as, so
    /// no enumerator of the app's walks it.</summary>
    [Fact]
    public void TheSequenceAServerActionAnswers_IsNoneOfTheApps()
    {
        var page = ("Screens/Home.cs", """
            using System; using System.Collections; using System.Collections.Generic; using System.Threading.Tasks; using eQuantic.UI.Primitives; using static eQuantic.UI.Components.UI;
            namespace App.Screens;
            public class Bag : IEnumerable<int> { [ServerOnly] public IEnumerator<int> GetEnumerator() { yield return 1; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }
            [Page("/")]
            public sealed class Home : StatefulComponent
            {
                private List<int> _all = [];
                private string _said = "";
                public int Bags => new List<Bag> { new() }.Count;
                [ServerAction] public Task<IEnumerable<int>> Load() => Task.FromResult<IEnumerable<int>>([1, 2]);
                private async Task Go() { _said = string.Join(",", await Load()); _all.AddRange(await Load()); _all = new List<int>(await Load()); }
                public override VisualNode Build(ComponentContext context) => Text(_said + _all.Count, TypeRole.BodyM);
            }
            """);
        using var solution = new Solution().App("App", files: [page]);

        solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().BeEmpty();
    }

    /// <summary>
    /// What the runtime asks of every value it holds is refused where the type declares it, once, however the page comes by the
    /// value: one it makes, one a Server Action answers and one the server hands it with the page. A value of a type no page comes by
    /// is in no browser, and nothing is told of it.
    /// </summary>
    [Theory]
    [MemberData(nameof(AskedOfAnyValue))]
    public void WhatTheRuntimeAsksOfAnyValue_IsRefusedWhereItIsDeclared(int asked, int source, bool inAProject)
    {
        var (member, named, read) = OfAnyValue[asked];
        var from = Sources[source];
        var held = ("Model/T.cs", $"using eQuantic.UI.Primitives;\nnamespace Held;\npublic class T {{ public int N {{ get; set; }}\n{member}\n}}");
        var page = ("Screens/Home.cs", $$"""
            using System; using System.Collections.Generic; using System.Threading; using System.Threading.Tasks; using eQuantic.UI.Primitives; using static eQuantic.UI.Components.UI; using Held;
            namespace App.Screens;
            [Page("/")]
            public sealed class Home : StatefulComponent{{(from.Contains("PrefetchAsync") ? ", IServerPrefetch" : "")}}
            {
                {{from}}
                private string Say() { var t = One; return {{read}}; }
                public override VisualNode Build(ComponentContext context) => Text(Say(), TypeRole.BodyM);
            }
            """);
        using var solution = inAProject
            ? new Solution().Library("Pack", files: held).App("App", references: ["Pack"], files: page)
            : new Solution().App("App", files: [held, page]);

        var errors = solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ")).ToList();

        errors.Should().NotBeEmpty().And.OnlyContain(line => line.Contains(named), "the member is what is told");
        errors.Select(line => line.Split('(')[0]).Should().OnlyHaveUniqueItems("a call that names the member is told where it is written, and the mark where it stands");
    }

    /// <summary>What the build says of each case, each written on a line of its own.</summary>
    private static List<string>[] Told(string types, MembersNobodyNames.Case[] cases, bool inAProject)
    {
        var errors = ErrorsOf(types, cases, inAProject);
        errors.Should().NotContain(line => line.Contains("Cases.cs(1,"), "each is told at the case that makes the call");
        return cases.Select((_, i) => errors.Where(line => Regex.Match(line, @"Cases\.cs\((\d+),") is { Success: true } at
            && int.Parse(at.Groups[1].Value, CultureInfo.InvariantCulture) == i + 3).ToList()).ToArray();
    }

    /// <summary>All that the build says, of the cases and of the types.</summary>
    private static List<string> ErrorsOf(string types, MembersNobodyNames.Case[] cases, bool inAProject)
    {
        var body = string.Join("\n", cases.Select((one, i) => $"public static object? Case{i}() {{ {one.Statements} }}"));
        var files = new[] { ("Model/Cases.cs", $"{MembersNobodyNames.Usings} using Held;\npublic static class Cases {{\n{body}\n}}"),
            ("Screens/Home.cs", "using eQuantic.UI.Primitives; using static eQuantic.UI.Components.UI;\nnamespace App.Screens;\npublic sealed class Home : StatelessComponent { "
                + $"public object?[] Go() => [{string.Join(", ", cases.Select((_, i) => $"Cases.Case{i}()"))}]; "
                + "public override VisualNode Build(ComponentContext context) => Text(\"drawn\", TypeRole.BodyM); }") };
        var held = ("Model/Held.cs", $"{MembersNobodyNames.Usings}\nnamespace Held;\n{types}");
        using var solution = inAProject
            ? new Solution().Library("Pack", files: held).App("App", references: ["Pack"], files: files)
            : new Solution().App("App", files: [held, .. files]);

        return solution.Build().Errors.Split('\n').Where(line => line.Contains("error ")).ToList();
    }
}
