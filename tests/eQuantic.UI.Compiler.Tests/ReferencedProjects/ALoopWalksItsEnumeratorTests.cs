using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// What a build does with a loop whose enumerator C# finds by its name (#3373) and with an async iterator (#2889): the module an
/// extension brings, and what it refuses and where. What each walks is the conformance suite's
/// (<c>ALoopWalksItsEnumeratorConformanceTests</c>).
/// </summary>
public sealed class ALoopWalksItsEnumeratorTests
{
    private const string Model =
        """
        using System.Collections.Generic;
        using System.Runtime.CompilerServices;
        using System.Threading.Tasks;
        using eQuantic.UI.Primitives;

        namespace NS;

        public sealed class Deck { public int Size = 2; }

        public sealed class Slow { public int Size = 2; }

        public static class Decks
        {
            WALK public static IEnumerator<int> GetEnumerator(this Deck deck) { for (var i = 0; i < deck.Size; i++) yield return i; }
            WAITED public static async IAsyncEnumerator<int> GetAsyncEnumerator(this Slow slow) { for (var i = 0; i < slow.Size; i++) { await Task.Yield(); yield return i; } }
        }
        """;

    /// <summary>An app whose page has <paramref name="members"/>, over the model with <paramref name="marked"/> kept on the server.</summary>
    private static Solution Of(bool inALibrary, string members, string? marked = null, string more = "")
    {
        var space = inALibrary ? "Common" : "App.Model";
        var model = new[] { "WALK", "WAITED" }.Aggregate(Model, (text, mark) => text.Replace(mark + " ", mark == marked ? "[ServerOnly] " : "")).Replace("NS", space) + "\n" + more;
        var page = $$"""
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;
            using {{space}};

            namespace App.Screens;

            public sealed class Home : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => Text("", TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);

                public static async IAsyncEnumerable<int> Ticks(int n) { for (var i = 0; i < n; i++) { await Task.Yield(); yield return i; } }

            {{members}}
            }
            """;
        return inALibrary
            ? new Solution()
                .Library("Common", files: [("Model.cs", model)])
                .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", page)])
            : new Solution()
                .App("App", globalUsings: SharedLibrary.Factories, files: [("Model/Model.cs", model), ("Screens/Home.cs", page)]);
    }

    private const string Walked = "    public int Go() { var n = 0; foreach (var x in new Deck()) n += x; return n; }";
    private const string Waited = "    public async Task<int> Go() { var n = 0; await foreach (var x in new Slow()) n += x; return n; }";

    [Theory]
    [InlineData(Walked, "Decks$getEnumerator", "of $eq.linq.iterate(Decks$getEnumerator(new Deck()))", false)]
    [InlineData(Walked, "Decks$getEnumerator", "of $eq.linq.iterate(Decks$getEnumerator(new Deck()))", true)]
    [InlineData(Waited, "Decks$getAsyncEnumerator", "of $eq.linq.iterateAsync(Decks$getAsyncEnumerator(new Slow()))", false)]
    [InlineData(Waited, "Decks$getAsyncEnumerator", "of $eq.linq.iterateAsync(Decks$getAsyncEnumerator(new Slow()))", true)]
    public void AnExtensionsEnumerator_IsCalledFromItsModule(string members, string module, string written, bool inALibrary)
    {
        using var solution = Of(inALibrary, members);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain(written);
        built.SiblingImportsOf("Home").Should().Contain(module);
    }

    [Theory]
    [InlineData(Walked, "WALK", "Decks.GetEnumerator", false)]
    [InlineData(Walked, "WALK", "Decks.GetEnumerator", true)]
    [InlineData(Waited, "WAITED", "Decks.GetAsyncEnumerator", false)]
    [InlineData(Waited, "WAITED", "Decks.GetAsyncEnumerator", true)]
    public void OneThatStaysOnTheServer_IsRefusedAtTheLoop(string members, string marked, string member, bool inALibrary)
    {
        using var solution = Of(inALibrary, members, marked);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().OnlyContain(line =>
            line.StartsWith(solution.FileOf("App", "Screens/Home.cs") + "(") && line.Contains("error EQ2010") && line.Contains(member), built.Errors);
    }

    /// <summary>What the browser has no form of fails the build at what the loop walks, once.</summary>
    [Theory]
    [InlineData("await foreach (var x in new Odd()) n += x;", "Turn.MoveNextAsync()", "'new Odd()'")]
    [InlineData("await foreach (var x in Ticks(4).Where(x => x > 1)) n += x;", "'System.Linq.AsyncEnumerable.Where'", "Home.cs(15,")]
    [InlineData("n = await Ticks(4).CountAsync();", "'System.Linq.AsyncEnumerable.CountAsync'", "Home.cs(15,")]
    public void AWalkTheBrowserHasNoFormOf_IsRefused(string walked, string member, string at)
    {
        using var solution = Of(false, "    public async Task<int> Go() { var n = 0; " + walked + " return n; }",
            more: "public sealed class Odd { public Turn GetAsyncEnumerator() => new(); }\n"
            + "public sealed class Turn { public int Current => 1; public Step MoveNextAsync() => new(); }\n"
            + "public sealed class Step { public TaskAwaiter<bool> GetAwaiter() => Task.FromResult(false).GetAwaiter(); }");
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().ContainSingle(built.Errors)
            .Which.Should().Contain("error EQ2004").And.Contain(member).And.Contain(at);
    }

    /// <summary>An extension of a package that carries no source has no module to call it from.</summary>
    [Fact]
    public void AnExtensionOfAPackage_IsRefused()
    {
        using var solution = new Solution()
            .Package("Odds", ("Odd.cs", "using System.Collections.Generic;\n\nnamespace Odds;\n\npublic static class Odd\n{\n    public static IEnumerator<int> GetEnumerator(this int upTo) { for (var i = 0; i < upTo; i++) yield return i; }\n}\n"))
            .App("App", references: ["Odds"], globalUsings: SharedLibrary.Factories, files:
            [
                ("Screens/Home.cs", "using eQuantic.UI.Primitives;\nusing Odds;\n\nnamespace App.Screens;\n\npublic sealed class Home : StatelessComponent\n{\n    public override VisualNode Build(ComponentContext context) => Text(\"\", TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);\n\n    public static int Of(int n) { var sum = 0; foreach (var x in n) sum += x; return sum; }\n}\n"),
            ]);
        var built = solution.Build();

        built.Failed.Should().BeTrue("the browser was handed a number to walk");
        built.Errors.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().ContainSingle(built.Errors)
            .Which.Should().Contain("error EQ2004").And.Contain("Odds.Odd.GetEnumerator").And.Contain("'n'");
    }

    /// <summary>One twin has one walk, so a class that is two async sequences would hand one of them the other's.</summary>
    [Theory]
    [InlineData("public sealed class Two : IAsyncEnumerable<int>, IAsyncEnumerable<string>\n{\n"
        + "    public async IAsyncEnumerator<int> GetAsyncEnumerator(System.Threading.CancellationToken token = default) { await Task.Yield(); yield return 1; }\n"
        + "    async IAsyncEnumerator<string> IAsyncEnumerable<string>.GetAsyncEnumerator(System.Threading.CancellationToken token) { await Task.Yield(); yield return \"a\"; }\n}\n", true)]
    [InlineData("public sealed class Two : IAsyncEnumerable<int>\n{\n"
        + "    public async IAsyncEnumerator<int> GetAsyncEnumerator(System.Threading.CancellationToken token = default) { await Task.Yield(); yield return 1; }\n}\n", false)]
    public void TwoAsyncSequencesOnOneClass_AreRefused(string two, bool refused)
    {
        using var solution = Of(false, "    public async Task<int> Go() { var n = 0; await foreach (var x in (IAsyncEnumerable<int>)new Two()) n += x; return n; }", more: two);
        var built = solution.Build();

        built.Failed.Should().Be(refused, built.Errors);
        if (refused) built.Errors.Should().Contain("error EQ1007").And.Contain("IAsyncEnumerable<int>").And.Contain("IAsyncEnumerable<string>");
    }

    /// <summary>One that never ends is read until its loop leaves it, where an iterator that waits for nothing fills an array and cannot.</summary>
    [Theory]
    [InlineData("async IAsyncEnumerable<int>", "await Task.Yield(); ", false)]
    [InlineData("IEnumerable<int>", "", true)]
    public void AnIteratorThatNeverEnds_BuildsWhereItsLoopWaitsForIt(string returns, string waits, bool refused)
    {
        using var solution = Of(false, "    public static " + returns + " Endless() { for (var i = 0; ; i++) { " + waits + "yield return i; } }");
        var built = solution.Build();

        built.Failed.Should().Be(refused, built.Errors);
        if (refused) built.Errors.Should().Contain("error EQ2005");
        else built.Module("Home").Should().Contain("return $eq.linq.produced(async ($give$) => {").And.Contain("if (await $give$(i)) return;");
    }

    /// <summary>A module whose iterator is all it has of the runtime imports it.</summary>
    [Fact]
    public void AModuleWithNothingElseOfTheRuntime_ImportsIt()
    {
        using var solution = Of(false, "    public async Task<int> Go() { var n = 0; await foreach (var x in new After().One(Task.CompletedTask)) n += x; return n; }",
            more: "public sealed class After { public async IAsyncEnumerable<int> One(Task first) { await first; yield return 1; } }");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("After").Should().Contain("$eq.linq.produced(").And.MatchRegex("import \\{[^}]*\\$eq\\b[^}]*\\} from \"@equantic/runtime\"");
    }

    /// <summary>A parameter the body only reads is the function's, and the module says nothing of it.</summary>
    [Theory]
    [InlineData("while (n > 0) { await Task.Yield(); yield return n--; }", "async ($give$, n) => {", "}, () => [n]);")]
    [InlineData("for (var i = 0; i < n; i++) { await Task.Yield(); yield return i; }", "async ($give$) => {", "\n        });")]
    public void AParameterTheBodyWrites_IsHandedToEachRun(string body, string head, string tail)
    {
        using var solution = Of(false, "    public static async IAsyncEnumerable<int> Down(int n) { " + body + " }");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain("$eq.linq.produced(" + head).And.Contain(tail);
    }
}
