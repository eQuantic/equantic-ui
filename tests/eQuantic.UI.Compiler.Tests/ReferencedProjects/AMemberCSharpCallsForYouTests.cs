using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// The members C# calls where the code names none, the app's own or a referenced project's: the <c>Add</c> of an
/// element, a collection builder's method, a <c>GetAwaiter</c>, and what an interface keeps for itself (#3098, #3286, #3291, #3292,
/// #3294). What each answers is the conformance suite's (<c>AMemberCSharpCallsForYouConformanceTests</c>). Here is what a build
/// does with them: the module it brings, and what it refuses and where.
/// </summary>
public sealed class AMemberCSharpCallsForYouTests
{
    private const string Model =
        """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Runtime.CompilerServices;
        using System.Threading.Tasks;
        using eQuantic.UI.Primitives;

        namespace NS;

        public interface IShown
        {
            int Up { get; }
            sealed string Help() => "help" + Up;
            sealed int Seven => 7 + Up;
        }

        public sealed class Shown : IShown { public int Up => 1; public string Help() => "mine"; }

        public class Bag : IEnumerable<int>
        {
            public List<int> Its = new();
            public IEnumerator<int> GetEnumerator() { foreach (var it in Its) yield return it; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public static class BagAdds { ADD public static void Add(this Bag bag, int x) => bag.Its.Add(x * 10); }

        [CollectionBuilder(typeof(Trays), nameof(Trays.Make))]
        public sealed class Tray : IEnumerable<int>
        {
            public List<int> Its = new();
            public IEnumerator<int> GetEnumerator() { foreach (var it in Its) yield return it; }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public static class Trays
        {
            MAKE public static Tray Make(ReadOnlySpan<int> items)
            {
                var tray = new Tray();
                foreach (var item in items) tray.Its.Add(item);
                return tray;
            }
        }

        public sealed class Wait { }

        public static class Waits { AWAITER public static Waiter GetAwaiter(this Wait wait) => new(); }

        public sealed class Waiter : INotifyCompletion
        {
            public bool IsCompleted => true;
            RESULT public int GetResult() => 5;
            RESUMED public void OnCompleted(Action then) => then();
        }

        public sealed class Cursor : IEnumerator<int>
        {
            public int Current => 1;
            object IEnumerator.Current => Current;
            public bool MoveNext() => false;
            public void Reset() { }
            [ServerOnly] public void Dispose() { }
        }
        """;

    private static readonly string[] Marks = ["ADD", "MAKE", "AWAITER", "RESULT", "RESUMED"];

    /// <summary>An app whose page has <paramref name="members"/>, over the model with <paramref name="marked"/> kept on the server.</summary>
    private static Solution Of(bool inALibrary, string members, string? marked = null, string? others = null, string more = "")
    {
        var space = inALibrary ? "Common" : "App.Model";
        var model = Marks.Aggregate(Model, (text, mark) => text.Replace(mark + " ", mark == marked ? "[ServerOnly] " : "")).Replace("NS", space) + "\n" + more;
        var page = $$"""
            using System.Collections.Generic;
            using System.Threading.Tasks;
            using eQuantic.UI.Primitives;
            using {{space}};

            namespace App.Screens;

            public sealed class Home : StatelessComponent
            {
                public override VisualNode Build(ComponentContext context) => Text("", TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);

            {{members}}
            }
            """;
        var solution = new Solution();
        return inALibrary
            ? solution
                .Library("Common", files: [("Model.cs", model)])
                .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", page)])
            : (others is null ? solution : solution.Library("Common", files: [("Others.cs", others)]))
                .App("App", references: others is null ? null : ["Common"], globalUsings: SharedLibrary.Factories, files: [("Model/Model.cs", model), ("Screens/Home.cs", page)]);
    }

    private const string Filled = "    public async Task<string> Go() { await Task.Yield(); return new Bag { 1, 2 }.Its.Count.ToString(); }";
    private const string Listed = "    public async Task<string> Go() { await Task.Yield(); Bag bag = [1, 2]; return bag.Its.Count.ToString(); }";
    private const string Built = "    public async Task<string> Go() { await Task.Yield(); Tray tray = [1, 2]; return tray.Its.Count.ToString(); }";
    private const string Awaited = "    public async Task<string> Go() => (await new Wait()).ToString();";
    private const string Kept = "    public async Task<string> Go() { await Task.Yield(); IShown shown = new Shown(); return shown.Help() + shown.Seven; }";

    public static TheoryData<string, string, string, bool> Reached()
    {
        var data = new TheoryData<string, string, string, bool>();
        foreach (var inALibrary in new[] { false, true })
        {
            data.Add(Filled, "BagAdds$add", "BagAdds$add(", inALibrary);
            data.Add(Listed, "BagAdds$add", "BagAdds$add(", inALibrary);
            data.Add(Built, "Trays$make", "Trays$make([1, 2])", inALibrary);
            data.Add(Awaited, "Waits$getAwaiter", "await $eq.task.awaited(Waits$getAwaiter(new Wait()))", inALibrary);
            data.Add(Kept, "Shown", "shown.IShown$help() + $eq.text.format(shown.IShown$seven,", inALibrary);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(Reached))]
    public void AMemberCSharpCalls_IsCalledFromItsModule(string members, string module, string written, bool inALibrary)
    {
        using var solution = Of(inALibrary, members);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Modules.Should().Contain(module);
        built.Module("Home").Should().Contain(written);
        built.SiblingImportsOf("Home").Should().Contain(module);
    }

    public static TheoryData<string, string, string, bool> KeptOnTheServer()
    {
        var data = new TheoryData<string, string, string, bool>();
        foreach (var inALibrary in new[] { false, true })
        {
            data.Add(Filled, "ADD", "BagAdds.Add", inALibrary);
            data.Add(Listed, "ADD", "BagAdds.Add", inALibrary);
            data.Add(Built, "MAKE", "Trays.Make", inALibrary);
            data.Add(Awaited, "AWAITER", "Waits.GetAwaiter", inALibrary);
            data.Add(Awaited, "RESULT", "Waiter.GetResult", inALibrary);
            data.Add(Awaited, "RESUMED", "Waiter.OnCompleted", inALibrary);
        }
        return data;
    }

    [Theory]
    [MemberData(nameof(KeptOnTheServer))]
    public void OneThatStaysOnTheServer_IsRefusedWhereCSharpCallsIt(string members, string marked, string member, bool inALibrary)
    {
        using var solution = Of(inALibrary, members, marked);
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.Errors.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().OnlyContain(line =>
            line.StartsWith(solution.FileOf("App", "Screens/Home.cs") + "(") && line.Contains("error EQ2010") && line.Contains(member), built.Errors);
    }

    /// <summary>An array is walked by .NET's own enumerator, which no cursor of the app's can be. A sequence may be anyone's.</summary>
    [Theory]
    [InlineData("new[] { 1, 2 }", false)]
    [InlineData("(int[])[1, 2]", false)]
    [InlineData("(IEnumerable<int>)new[] { 1, 2 }", true)]
    public void ALoop_AsksWhatCanWalkIt(string over, bool refused)
    {
        using var solution = Of(false, $"    public async Task<string> Go() {{ await Task.Yield(); var n = 0; foreach (var x in {over}) n += x; return n.ToString(); }}");
        var built = solution.Build();

        built.Failed.Should().Be(refused, built.Errors);
        if (refused) built.Errors.Should().Contain("error EQ2010").And.Contain("Cursor.Dispose");
    }

    /// <summary>What the browser has no form of is refused at the <c>await</c>: JavaScript would answer the object.</summary>
    [Fact]
    public void AnAwaitOfAPackagesType_IsRefused()
    {
        using var solution = new Solution()
            .Package("Odds", ("Odd.cs", "using System.Runtime.CompilerServices;\nusing System.Threading.Tasks;\n\nnamespace Odds;\n\npublic sealed class Odd\n{\n    public TaskAwaiter<int> GetAwaiter() => Task.FromResult(5).GetAwaiter();\n}\n"))
            .App("App", references: ["Odds"], globalUsings: SharedLibrary.Factories, files:
            [
                ("Screens/Home.cs", "using System.Threading.Tasks;\nusing eQuantic.UI.Primitives;\nusing Odds;\n\nnamespace App.Screens;\n\npublic sealed class Home : StatelessComponent\n{\n    public override VisualNode Build(ComponentContext context) => Text(\"\", TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);\n\n    public static async Task<int> Of(Odd odd) => await odd;\n}\n"),
            ]);
        var built = solution.Build();

        built.Failed.Should().BeTrue("Odd has no twin to ask for its awaiter");
        built.Errors.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().ContainSingle(built.Errors)
            .Which.Should().Contain("error EQ2004").And.Contain("'Odds.Odd' has no JavaScript translation").And.Contain("'await odd'");
    }

    /// <summary>A type parameter's own type is erased, so nothing says what the expression makes.</summary>
    [Fact]
    public void ACollectionExpressionOfATypeParameter_IsRefused()
    {
        using var solution = Of(false, "    public static T Of<T>() where T : Shelf, new() => [1, 2];", more: "public class Shelf : Bag { public void Add(int x) => Its.Add(x); }");
        var built = solution.Build();

        built.Errors.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().ContainSingle(built.Errors)
            .Which.Should().Contain("error EQ2003").And.Contain("type parameter 'T' with a collection expression");
    }

    /// <summary>A container of the vocabulary is made and filled as an initializer makes and fills it.</summary>
    [Fact]
    public void ACollectionExpressionOfAContainer_MakesTheNode()
    {
        using var solution = Of(false, "    public VisualNode Two(string say) { Column column = [Text(say), Text(\"b\")]; return column; }");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain("new Column(").And.Contain(".add(UI$text(say");
    }

    /// <summary>Two classes of one name: the module is of the one C# calls, and the other project's, whose code is the server's,
    /// never comes.</summary>
    [Theory]
    [InlineData(Filled)]
    [InlineData(Listed)]
    public void TheModule_IsOfTheOneCSharpCalls(string members)
    {
        using var solution = Of(false, members, others: "namespace Common;\n\npublic static class BagAdds { public static void Add(string x) => System.IO.File.Delete(x); }\n");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("BagAdds$add").Should().Contain("listAdd(bag.its").And.NotContain("delete");
    }
}
