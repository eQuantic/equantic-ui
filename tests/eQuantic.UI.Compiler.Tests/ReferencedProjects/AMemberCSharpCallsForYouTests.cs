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
            var space = inALibrary ? "Common" : "App$Model";
            data.Add(Kept, "Shown", $"shown.{space}$IShown$help() + $eq.text.format(shown.{space}$IShown$seven,", inALibrary);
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

    /// <summary>An array is walked by .NET's own enumerator, which no cursor of the app's can be, cast to a sequence or not. A sequence held
    /// as one may be anyone's.</summary>
    [Theory]
    [InlineData("new[] { 1, 2 }", false)]
    [InlineData("(int[])[1, 2]", false)]
    [InlineData("(IEnumerable<int>)new[] { 1, 2 }", false)]
    [InlineData("_any", true)]
    public void ALoop_AsksWhatCanWalkIt(string over, bool refused)
    {
        using var solution = Of(false, $"    private readonly IEnumerable<int> _any = new List<int> {{ 1 }};\n    public async Task<string> Go() {{ await Task.Yield(); var n = 0; foreach (var x in {over}) n += x; return n.ToString(); }}");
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

    /// <summary>So is a type of the app's that answers with an awaiter the browser has no form of.</summary>
    [Fact]
    public void AnAwaiterOfAPackages_IsRefused()
    {
        using var solution = new Solution()
            .Package("Odds", ("Odd.cs", "using System;\nusing System.Runtime.CompilerServices;\n\nnamespace Odds;\n\npublic sealed class Odd : INotifyCompletion\n{\n    public bool IsCompleted => true;\n    public int GetResult() => 5;\n    public void OnCompleted(Action then) => then();\n}\n"))
            .App("App", references: ["Odds"], globalUsings: SharedLibrary.Factories, files:
            [
                ("Model/Wait.cs", "namespace App.Model;\n\npublic sealed class Wait { public Odds.Odd Its = null!; public Odds.Odd GetAwaiter() => Its; }\n"),
                ("Screens/Home.cs", "using System.Threading.Tasks;\nusing eQuantic.UI.Primitives;\nusing App.Model;\n\nnamespace App.Screens;\n\npublic sealed class Home : StatelessComponent\n{\n    public override VisualNode Build(ComponentContext context) => Text(\"\", TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);\n\n    public static async Task<int> Of(Wait wait) => await wait;\n}\n"),
            ]);
        var built = solution.Build();

        built.Failed.Should().BeTrue("nothing on this side answers for an Odd");
        built.Errors.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().Contain(line => line.Contains("Home.cs") && line.Contains("error EQ2004")
            && line.Contains("'Odds.Odd' has no JavaScript translation") && line.Contains("'await wait'"), built.Errors);
    }

    private const string Works = """
        [AsyncMethodBuilder(typeof(WorkBuilder))]
        public sealed class Work { public Task Its = Task.CompletedTask; public TaskAwaiter GetAwaiter() => Its.GetAwaiter(); }

        [ServerOnly]
        public struct WorkBuilder
        {
            private AsyncTaskMethodBuilder _its;
            public static WorkBuilder Create() => new() { _its = AsyncTaskMethodBuilder.Create() };
            public Work Task => new() { Its = _its.Task };
            public void SetResult() => _its.SetResult();
            public void SetException(Exception thrown) => _its.SetException(thrown);
            public void SetStateMachine(IAsyncStateMachine machine) { }
            public void Start<T>(ref T machine) where T : IAsyncStateMachine => _its.Start(ref machine);
            public void AwaitOnCompleted<A, T>(ref A awaiter, ref T machine) where A : INotifyCompletion where T : IAsyncStateMachine => _its.AwaitOnCompleted(ref awaiter, ref machine);
            public void AwaitUnsafeOnCompleted<A, T>(ref A awaiter, ref T machine) where A : ICriticalNotifyCompletion where T : IAsyncStateMachine => _its.AwaitUnsafeOnCompleted(ref awaiter, ref machine);
        }
        """;

    /// <summary>C# makes what an async function of the app's own task type answers, through its builder. One of the browser's answers a
    /// promise, on which every member of the type is missing.</summary>
    [Theory]
    [InlineData("    public async Work Go() { await Task.Yield(); }")]
    [InlineData("    public static async Work Go() { await Task.Yield(); }")]
    [InlineData("    public async Task<string> Go() { async Work Own() { await Task.Yield(); } await Own(); return \"\"; }")]
    [InlineData("    public async Task<string> Go() { System.Func<Work> own = async () => { await Task.Yield(); }; await own(); return \"\"; }")]
    [InlineData("    public async Task<string> Go() { System.Func<int, Work> own = async x => await Task.Yield(); await own(1); return \"\"; }")]
    [InlineData("    public async Task<string> Go() { System.Func<Work> own = async delegate { await Task.Yield(); }; await own(); return \"\"; }")]
    public void AnAsyncFunctionOfAnAppsTask_IsRefused(string members)
    {
        using var solution = Of(false, members, more: Works);
        var built = solution.Build();

        built.Errors.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().ContainSingle(built.Errors)
            .Which.Should().Contain("error EQ2004").And.Contain("An async function that answers 'App.Model.Work'");
    }

    /// <summary>One of a class that is no component is written by another writer. A value of the type is awaited all the same, and so
    /// is what .NET makes of an async function: a task, a <c>ValueTask</c>, a sequence.</summary>
    [Fact]
    public void AnAsyncFunctionOfAnAppsTask_IsRefusedInAnyClass_AndDotNetsIsNot()
    {
        using var refused = Of(false, "    public string Go() => new Maker().ToString()!;", more: Works + "\npublic sealed class Maker { public async Work Go() { await Task.Yield(); } }");
        refused.Build().Errors.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().ContainSingle().Which.Should().Contain("error EQ2004").And.Contain("Model.cs");

        using var free = Of(false, "    public async ValueTask<int> One() { await new Work(); return 1; } public async void Two() => await One(); "
            + "public async IAsyncEnumerable<int> Three() { await Task.Yield(); yield return 3; }", more: Works);
        var built = free.Build();
        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain("await new Work().getAwaiter()");
    }

    /// <summary>What a member holds may be any collection its interface lets it be, one that keeps a method on the server among them. It is asked
    /// where the code calls the method through the interface (#3369), and where C# does.</summary>
    [Theory]
    [InlineData("Add", "return new Crate { Items = { 1 } }.Items.Count.ToString();")]
    [InlineData("Add", "var crate = new Crate(); crate.Items.Add(1); return \"\" + crate.Items.Count;")]
    [InlineData("Add", "System.Action<int> add = new Crate().Items.Add; add(1); return \"\";")]
    [InlineData("Remove", "return \"\" + new Crate().Items.Remove(1);")]
    [InlineData("Clear", "new Crate().Items.Clear(); return \"\";")]
    [InlineData("Contains", "return \"\" + new Crate().Items.Contains(1);")]
    [InlineData("CopyTo", "var to = new int[1]; new Crate().Items.CopyTo(to, 0); return \"\" + to[0];")]
    public void ACollectionHeldAsItsInterface_IsAskedWhatStandsBehindIt(string marked, string body)
    {
        string On(string method) => method == marked ? "[ServerOnly] " : "";
        using var solution = Of(false, "    public string Go() { " + body + " }",
            more: "public sealed class Crate { public ICollection<int> Items { get; } = new Kept(); }\npublic sealed class Kept : ICollection<int> { public List<int> Its = new(); "
                + On("Add") + "public void Add(int x) => Its.Add(x); public int Count => Its.Count; public bool IsReadOnly => false; "
                + On("Clear") + "public void Clear() => Its.Clear(); " + On("Contains") + "public bool Contains(int x) => Its.Contains(x); "
                + On("CopyTo") + "public void CopyTo(int[] to, int at) => Its.CopyTo(to, at); " + On("Remove") + "public bool Remove(int x) => Its.Remove(x); "
                + "public IEnumerator<int> GetEnumerator() { foreach (var x in Its) yield return x; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }");
        var built = solution.Build();

        built.Errors.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().ContainSingle(built.Errors)
            .Which.Should().Contain("error EQ2010").And.Contain("Kept." + marked);
    }

    private const string AKeptList = "public sealed class Crate { public IList<int> Items { get; } = new Kept(); }\n"
        + "public sealed class Kept : IList<int> { public List<int> Its = new(); public void Add(int x) => Its.Add(x); public int Count { get => Its.Count; } public bool IsReadOnly => false; "
        + "public void Clear() => Its.Clear(); public bool Contains(int x) => Its.Contains(x); public void CopyTo(int[] to, int at) => Its.CopyTo(to, at); public bool Remove(int x) => Its.Remove(x); "
        + "public int IndexOf(int x) => Its.IndexOf(x); public void Insert(int at, int x) => Its.Insert(at, x); public void RemoveAt(int at) => Its.RemoveAt(at); "
        + "public int this[int at] { get => Its[at]; set => Its[at] = value; } "
        + "public IEnumerator<int> GetEnumerator() { foreach (var x in Its) yield return x; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }";

    private const string AKeptSet = "public sealed class Crate { public ISet<int> Items { get; } = new Kept(); }\n"
        + "public sealed class Kept : ISet<int> { public HashSet<int> Its = new(); public bool Add(int x) => Its.Add(x); void ICollection<int>.Add(int x) => Its.Add(x); public int Count { get => Its.Count; } "
        + "public bool IsReadOnly => false; public void Clear() => Its.Clear(); public bool Contains(int x) => Its.Contains(x); public void CopyTo(int[] to, int at) { } public bool Remove(int x) => Its.Remove(x); "
        + "public void ExceptWith(IEnumerable<int> of) => Its.ExceptWith(of); public void IntersectWith(IEnumerable<int> of) => Its.IntersectWith(of); public bool IsProperSubsetOf(IEnumerable<int> of) => false; "
        + "public bool IsProperSupersetOf(IEnumerable<int> of) => false; public bool IsSubsetOf(IEnumerable<int> of) => false; public bool IsSupersetOf(IEnumerable<int> of) => false; "
        + "public bool Overlaps(IEnumerable<int> of) => Its.Overlaps(of); public bool SetEquals(IEnumerable<int> of) => false; public void SymmetricExceptWith(IEnumerable<int> of) { } "
        + "public void UnionWith(IEnumerable<int> of) => Its.UnionWith(of); "
        + "public IEnumerator<int> GetEnumerator() { foreach (var x in Its) yield return x; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }";

    private const string AKeptMap = "public sealed class Crate { public IDictionary<string, int> Items { get; } = new Kept(); }\n"
        + "public sealed class Kept : IDictionary<string, int> { public Dictionary<string, int> Its = new(); public void Add(string key, int x) => Its[key] = x; public bool ContainsKey(string key) => Its.ContainsKey(key); "
        + "public bool Remove(string key) => Its.Remove(key); public bool TryGetValue(string key, out int x) => Its.TryGetValue(key, out x); public int this[string key] { get => Its[key]; set => Its[key] = value; } "
        + "public ICollection<string> Keys { get => Its.Keys; } public ICollection<int> Values => Its.Values; public int Count { get => Its.Count; } public bool IsReadOnly => false; public void Clear() => Its.Clear(); "
        + "public void Add(KeyValuePair<string, int> one) => Its[one.Key] = one.Value; public bool Contains(KeyValuePair<string, int> one) => false; public void CopyTo(KeyValuePair<string, int>[] to, int at) { } "
        + "public bool Remove(KeyValuePair<string, int> one) => false; "
        + "public IEnumerator<KeyValuePair<string, int>> GetEnumerator() { foreach (var x in Its) yield return x; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }";

    /// <summary>So is a list, a set and a dictionary held as theirs (#3369). A set and a dictionary of the app's are refused where they are
    /// declared too, for two members JavaScript holds under one name, and no accessor can be marked, so an indexer has no row.</summary>
    [Theory]
    [InlineData(AKeptList, "public int IndexOf", "return \"\" + new Crate().Items.IndexOf(1);")]
    [InlineData(AKeptList, "public void Insert", "new Crate().Items.Insert(0, 1); return \"\";")]
    [InlineData(AKeptList, "public void RemoveAt", "new Crate().Items.RemoveAt(0); return \"\";")]
    [InlineData(AKeptSet, "public bool Add", "return \"\" + new Crate().Items.Add(1);")]
    [InlineData(AKeptSet, "public void UnionWith", "new Crate().Items.UnionWith(new[] { 1 }); return \"\";")]
    [InlineData(AKeptSet, "public bool Overlaps", "return \"\" + new Crate().Items.Overlaps(new[] { 1 });")]
    [InlineData(AKeptMap, "public void Add", "new Crate().Items.Add(\"a\", 1); return \"\";")]
    [InlineData(AKeptMap, "public bool ContainsKey", "return \"\" + new Crate().Items.ContainsKey(\"a\");")]
    [InlineData(AKeptMap, "public bool TryGetValue", "return \"\" + new Crate().Items.TryGetValue(\"a\", out var x) + x;")]
    [InlineData(AKeptMap, "public bool Remove", "return \"\" + new Crate().Items.Remove(\"a\");")]
    public void AListASetOrADictionaryHeldAsItsInterface_IsAskedToo(string kept, string marked, string body)
    {
        using var solution = Of(false, "    public string Go() { " + body + " }", more: kept.Replace(marked + "(", "[ServerOnly] " + marked + "("));
        var built = solution.Build();

        built.Errors.Split('\n').Where(error => error.Contains("EQ2010")).Should().ContainSingle(built.Errors)
            .Which.Should().Contain("Home.cs").And.Contain("Kept." + marked.Split(' ')[^1] + "'");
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

    /// <summary>A component that takes a service is made as <c>new</c> makes it: C# hands it no service where the code gives none, and what
    /// the code gives goes where the component's constructor takes it, each evaluated where it is written.</summary>
    [Theory]
    [InlineData("Deck deck = [Text(\"a\")]; return deck;", "new Deck(null)")]
    [InlineData("return new Deck { Text(\"a\") };", "new Deck(null)")]
    [InlineData("Deck deck = [with(gap: 3), Text(\"a\")]; return deck;", "new Deck(null, 3)")]
    [InlineData("return new Deck(gap: 3) { Text(\"a\") };", "new Deck(null, 3)")]
    [InlineData("Deck deck = [with(new Hour(), 3), Text(\"a\")]; return deck;", "new Deck(new Hour(), 3)")]
    [InlineData("IHour? clock = null; Deck deck = [with(clock, wide: true), Text(\"a\")]; return deck;", "new Deck(clock ?? null, 1, true)")]
    [InlineData("Deck deck = [with(gap: Of(3), clock: Now()), Text(\"a\")]; return deck;", "(($a0, $a1) => new Deck($a1, $a0))(this.of(3), this.now() ?? null)")]
    [InlineData("IHour clock = Now(); Deck deck = [with(clock!), Text(\"a\")]; return deck;", "new Deck(clock ?? null)")]
    [InlineData("IHour clock = Now(); return new Deck((clock)) { Text(\"a\") };", "new Deck(clock ?? null)")]
    [InlineData("IHour? clock = Now(); return new Deck((clock)) { Text(\"a\") };", "new Deck(clock ?? null)")]
    [InlineData("IHour? clock = Now(); Deck deck = [with(clock!), Text(\"a\")]; return deck;", "new Deck(clock ?? null)")]
    [InlineData("IHour clock = Now(); Shelf shelf = [with(clock!, 1), Text(\"a\")]; return shelf;", "new Shelf(clock ?? null, 1)")]
    [InlineData("IHour clock = Now(); Shelf shelf = [with((clock), 1), Text(\"a\")]; return shelf;", "new Shelf(clock ?? null, 1)")]
    [InlineData("Shelf shelf = [with(2), Text(\"a\")]; return shelf;", "new Shelf(null, 2)")]
    [InlineData("return new Shelf(2) { Text(\"a\") };", "new Shelf(null, 2)")]
    public void AComponentMadeOfItsElements_IsHandedItsServicesAsAnyIs(string build, string written)
    {
        const string held = "{ private readonly List<VisualNode> _its = new(); public void Add(VisualNode one) => _its.Add(one); public override VisualNode Build(ComponentContext context) => _its[0]; "
            + "public IEnumerator<VisualNode> GetEnumerator() { foreach (var it in _its) yield return it; } IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); ";
        using var solution = Of(false, "    private int Of(int n) => n;\n    private IHour Now() => new Hour();\n    public VisualNode Two() { " + build + " }",
            more: "public interface IHour { int Now { get; } }\npublic sealed class Hour : IHour { public int Now => 1; }\n"
            + "public static class Registered { public static void In(Microsoft.Extensions.DependencyInjection.IServiceCollection services) => Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions.AddSingleton<IHour, Hour>(services); }\n"
            + "public sealed class Deck(IHour? clock = null, int gap = 1, bool wide = false) : StatelessComponent, IEnumerable<VisualNode> " + held + "public int Of => (clock?.Now ?? 0) + gap + (wide ? 1 : 0); }\n"
            + "public sealed class Shelf : StatelessComponent, IEnumerable<VisualNode> " + held + "private readonly int _gap; public Shelf(int gap) { _gap = gap; } public Shelf(IHour clock, int gap) { _gap = gap + clock.Now; } public int Of => _gap; }");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain(written);
    }

    /// <summary>A module imports a name once: a class C# calls here with no name in the code, and one of the SDK's the code names, cannot
    /// both be it.</summary>
    [Theory]
    [InlineData("var sack = new Sack(); App.Model.EdgeInsets.Add(sack, 1);")]
    [InlineData("var sack = new Sack { 1 };")]
    [InlineData("Sack sack = [1];")]
    public void AClassCSharpCalls_NamedAsOneOfTheSdks_IsRefused(string filled)
    {
        using var solution = Of(false, "    public int Two() { " + filled + " _ = eQuantic.UI.Primitives.EdgeInsets.All(1f); return sack.Its.Count; }",
            more: "public sealed class Sack : IEnumerable<int> { public List<int> Its = new(); public IEnumerator<int> GetEnumerator() { foreach (var it in Its) yield return it; } "
            + "IEnumerator IEnumerable.GetEnumerator() => GetEnumerator(); }\npublic static class EdgeInsets { public static void Add(this Sack sack, int x) => sack.Its.Add(x); }");
        var built = solution.Build();

        built.Errors.Should().Contain("error EQ1005").And.Contain("App.Model.EdgeInsets");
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
