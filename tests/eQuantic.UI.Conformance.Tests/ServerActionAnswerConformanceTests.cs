using System.Reflection;
using System.Runtime.Loader;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What a page does with its Server Actions answers in the browser as in .NET (#3279). There an action runs when it is called,
/// and here a call of it is answered later. One that answers with no <c>Task</c> was read as the promise, and what followed it
/// ran before it had. An argument handed with <c>in</c> through an interface was sent as the browser's own stand-in for the
/// variable, and a method that hides its base's was called by a name its class did not have. Every action here runs a class the
/// browser has too, <c>Shelf</c>, which is what answers each call there, by the name the call gives.
/// </summary>
public sealed class ServerActionAnswerConformanceTests
{
    private const string Head = "using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using eQuantic.UI.Primitives; "
        + "using eQuantic.UI.Components; using static eQuantic.UI.Components.UI;";

    private const string Build = "public override VisualNode Build(ComponentContext context) => Text(\"s\", TypeRole.BodyM);";

    /// <summary>What answers, in both, and keeps the order it was asked in.</summary>
    private const string Shelf = """
        public class Shelf
        {
            public static List<string> Log { get; } = new();
            public string Of(int n) { Log.Add($"of {n}"); return $"a{n}"; }
            public int Count() { Log.Add("count"); return 3; }
            public void Save(int n) { Log.Add($"save {n}"); }
            public List<int> All() => [1, 2];
            public int Twice(int n) => n * 2;
            public string Name() => "n";
            public int[] Fetch(string which) { Log.Add(which); return [1, 2, 2]; }
            public int Hidden() => 1;
            public int Mine() => 2;
        }
        """;

    private static readonly (string Name, string Body)[] Cases =
    [
        ("Text", "return Of(1) + \"!\";"),
        ("Interpolated", "return $\"{Of(1)} {Count():000}\";"),
        ("Member", "return Of(1).ToUpper() + Of(12).Length;"),
        ("Argument", "Save(Count()); return Said();"),
        ("Statement", "Save(1); Shelf.Log.Add(\"after\"); return Said();"),
        ("Discarded", "_ = Of(5); Shelf.Log.Add(\"after\"); return Said();"),
        ("Guarded", "Home? none = null; Home? some = this; none?.Save(1); some?.Save(2); return (none?.Of(1) ?? \"none\") + some?.Of(2).Trim() + Said();"),
        ("Condition", "if (Count() > 2 && Of(1) == \"a1\") return Count() > 3 ? Of(1) : Of(2); return \"no\";"),
        ("Loop", "var s = \"\"; foreach (var n in All()) s += n; for (var i = 0; i < Count(); i++) s += i; return s;"),
        ("Elements", "int[] all = [Count(), .. All()]; return string.Join(\",\", all.Select(n => n + 1));"),
        ("Lambda", "Func<Task<string>> f = async () => Of(4) + \"?\"; Func<Task<string>> g = async () => Of(5); return await f() + await g();"),
        ("Local", "async Task<string> Go() { Save(6); return Of(6) + Said(); } return await Go();"),
        ("In", "var x = 3; return $\"{await Twice(in x)} {await Twice(x)} {await Twice(4)} {await Twice()}\";"),
        ("InThroughAnInterface", "var x = 3; IStore s = this; return $\"{await s.Twice(in x)} {await s.Twice(4)}\";"),
        ("Hidden", "var k = new Kin(); Base b = k; return $\"{await k.Hidden()} {await b.Hidden()}\";"),
        ("Switch", "return Count() switch { 1 => \"no\", 3 when Of(1) == \"b\" => Of(9), 3 => Of(2) + Said(), _ => Of(3) } + \"!\";"),
        ("SwitchWithin", "return Count() switch { 3 => Of(1).Length switch { 2 => Of(7), _ => \"no\" }, _ => \"no\" };"),
        ("SwitchOfTasks", "return (await Twice(2) switch { 4 when await Twice(1) == 2 => await Twice(8), var n when n > 5 => n, _ => await Twice(9) }).ToString();"),
        ("SwitchThatAnswersATask", "Task<string> t = await Twice(2) switch { 4 => Later(\"a\"), _ => Later(\"b\") }; Shelf.Log.Add(\"before\"); return await t + Said();"),
        ("SwitchAskedOfAnAction", "Task<string> t = 1 switch { 1 when Of(1) == \"a1\" => Later(\"a\"), _ => Later(\"b\") }; Shelf.Log.Add(\"before\"); return await t + Said();"),
        ("SwitchThatFailsLater", "Task<string> t = 1 switch { 1 when Of(1) == \"a1\" => Fail(), _ => Later(\"b\") }; try { return await t; } catch (InvalidOperationException) { return \"failed\" + Said(); }"),
        ("Added", "var bag = new Bag { Count(), await Twice(4), 1 }; return bag.Sum + Said();"),
        ("AddedToOneWithAThen", "var steps = new Steps { Count(), await Twice(4) }; return steps.Then(1) + Said();"),
        ("Joined", "var all = (await Fetch(\"outer\")).Join(await Fetch(\"inner\"), a => a, b => b, (a, b) => a + b).ToList(); return string.Join(\",\", all) + Said();"),
        ("GroupJoined", "var all = All().GroupJoin(All(), a => a, b => b + 1, (a, b) => a * 10 + b.Count()).ToList(); return string.Join(\",\", all);"),
        ("Chunked", "int[] all = [1, 2, 3, 4]; return string.Join(\"|\", all.Chunk(Count()).Select(part => part.Length));"),
        ("Run", "return await Task.Run(() => Of(1)) + await Task.Run(Name) + await Task.FromResult(Of(2)) + string.Join(\",\", await Task.WhenAll(new[] { 4, 5 }.Select(n => Task.FromResult(Of(n)))));"),
        ("Branches", "var is3 = Count() == 3; _ = is3 ? Of(1) : Of(2); _ = is3 switch { true => Of(3), _ => \"\" }; return Said();"),
        ("HiddenUnmarked", "var k = new Low(); Bare b = k; return $\"{await k.Hidden()} {await b.Hidden()}\";"),
    ];

    private static string App => $$"""
        {{Head}}
        namespace App;
        {{Shelf}}
        public class Bag : System.Collections.IEnumerable { public int Sum; public void Add(int n) => Sum += n; public System.Collections.IEnumerator GetEnumerator() { yield return Sum; } }
        public class Steps : Bag { public int Then(int n) => Sum + n; }
        public interface IStore { Task<int> Twice(in int n = 5); }
        public class Base : StatelessComponent { [ServerAction] public Task<int> Hidden() => Task.FromResult(new Shelf().Hidden()); {{Build}} }
        public class Kin : Base { [ServerAction(Name = "Mine")] public new Task<int> Hidden() => Task.FromResult(new Shelf().Mine()); }
        public class Bare : StatelessComponent { public Task<int> Hidden() => Task.FromResult(7); {{Build}} }
        public class Low : Bare { [ServerAction] public new Task<int> Hidden() => Task.FromResult(new Shelf().Hidden()); }
        public class Home : StatelessComponent, IStore
        {
            [ServerAction] public string Of(int n) => new Shelf().Of(n);
            [ServerAction] public int Count() => new Shelf().Count();
            [ServerAction] public void Save(int n) => new Shelf().Save(n);
            [ServerAction] public List<int> All() => new Shelf().All();
            [ServerAction] public string Name() => new Shelf().Name();
            [ServerAction] public Task<int[]> Fetch(string which) => Task.FromResult(new Shelf().Fetch(which));
            [ServerAction] public Task<int> Twice(in int n = 5) => Task.FromResult(new Shelf().Twice(n));
            private static async Task<string> Later(string which) { await Task.Delay(5); Shelf.Log.Add(which); return which; }
            private static async Task<string> Fail() { await Task.Delay(5); throw new InvalidOperationException("later"); }
            private static string Said() { var said = string.Join(",", Shelf.Log); Shelf.Log.Clear(); return said; }
            {{string.Join("\n    ", Cases.Select(one => $"public async Task<string> Run{one.Name}() {{ await Task.Yield(); Shelf.Log.Clear(); {one.Body} }}"))}}
            {{Build}}
        }
        """;

    [Fact]
    public void WhatAPageReadsOfItsActions_IsWhatDotNetReads()
    {
        var bun = JsExecutor.RequireBun();
        using var solution = new Solution().App("App", files: ("Home.cs", App));
        var built = solution.Build(bun: bun);
        built.Errors.Should().NotContain("error EQ");

        InTheBrowser(bun, solution, built).Should().Equal(InDotNet(solution));
    }

    private static string[] InDotNet(Solution solution)
    {
        var context = new AssemblyLoadContext("answers", isCollectible: true);
        try
        {
            var page = context.LoadFromStream(new MemoryStream(File.ReadAllBytes(solution.AssemblyOf("App")))).GetType("App.Home")!;
            var home = Activator.CreateInstance(page);
            return Cases.Select(one => $"{one.Name}: {((Task<string>)page.GetMethod("Run" + one.Name, BindingFlags.Public | BindingFlags.Instance)!.Invoke(home, null)!).GetAwaiter().GetResult()}").ToArray();
        }
        finally
        {
            context.Unload();
        }
    }

    private static string[] InTheBrowser(string bun, Solution solution, Built built)
    {
        var shim = Path.Combine(solution.Root, "node_modules", "@equantic", "runtime");
        Directory.CreateDirectory(shim);
        File.WriteAllText(Path.Combine(shim, "package.json"), """{ "name": "@equantic/runtime", "type": "module", "main": "index.js" }""");
        File.WriteAllText(Path.Combine(shim, "index.js"), $"export * from '{ConformanceRunner.RuntimeJsUrl()}';\n");

        var driver = Path.Combine(solution.Root, "answers.mjs");
        File.WriteAllText(driver,
            $$"""
            import { getServerActionsClient } from '@equantic/runtime';
            import { Home } from '{{new Uri(built.ModulePath("Home")).AbsoluteUri}}';
            import { Shelf } from '{{new Uri(built.ModulePath("Shelf")).AbsoluteUri}}';
            getServerActionsClient().invoke = async (id, args) => {
              await new Promise(answered => setTimeout(answered, 1));
              const name = id.split('/')[1];
              return new Shelf()[name[0].toLowerCase() + name.slice(1)](...args);
            };
            const home = new Home();
            for (const name of {{System.Text.Json.JsonSerializer.Serialize(Cases.Select(one => one.Name))}}) {
              let said;
              try { said = await home['run' + name](); } catch (error) { said = 'threw ' + error; }
              console.log(name + ': ' + said);
            }
            """);
        var (code, stdout, stderr) = JsExecutor.RunProcess(bun, ["run", driver], 30000);
        code.Should().Be(0, $"the page's module runs:\n{stderr}\n{stdout}");
        return stdout.Trim().Split('\n').Select(line => line.TrimEnd('\r')).ToArray();
    }
}
