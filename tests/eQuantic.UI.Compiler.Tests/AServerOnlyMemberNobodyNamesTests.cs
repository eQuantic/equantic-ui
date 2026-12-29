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

        var missed = asked.Cases.Where((_, i) => told[i].Count(line => line.Contains("EQ2010") && line.Contains(asked.Name)) != 1)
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
            + "public record Memo(int N) : Note(N); public record Letter(int N) : Note(N) { [ServerOnly] public virtual bool Equals(Letter? other) => other is not null; public override int GetHashCode() => N; }",
            [new("==", "return new Memo(1) == new Memo(1);"), new("Equals", "return new Memo(1).Equals(new Memo(1));"), new("Contains", "return new List<Memo> { new(1) }.Contains(new Memo(1));")], inAProject: false);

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
        var body = string.Join("\n", cases.Select((one, i) => $"public static object? Case{i}() {{ {one.Statements} }}"));
        var files = new[] { ("Model/Cases.cs", $"{MembersNobodyNames.Usings} using Held;\npublic static class Cases {{\n{body}\n}}"),
            ("Screens/Home.cs", "using eQuantic.UI.Primitives; using static eQuantic.UI.Components.UI;\nnamespace App.Screens;\npublic sealed class Home : StatelessComponent { "
                + $"public object?[] Go() => [{string.Join(", ", cases.Select((_, i) => $"Cases.Case{i}()"))}]; "
                + "public override VisualNode Build(ComponentContext context) => Text(\"drawn\", TypeRole.BodyM); }") };
        var held = ("Model/Held.cs", $"{MembersNobodyNames.Usings}\nnamespace Held;\n{types}");
        using var solution = inAProject
            ? new Solution().Library("Pack", files: held).App("App", references: ["Pack"], files: files)
            : new Solution().App("App", files: [held, .. files]);

        var errors = solution.Build().Errors.Split('\n');

        return cases.Select((_, i) => errors.Where(line => Regex.Match(line, @"Cases\.cs\((\d+),") is { Success: true } at
            && int.Parse(at.Groups[1].Value, CultureInfo.InvariantCulture) == i + 3).ToList()).ToArray();
    }
}
