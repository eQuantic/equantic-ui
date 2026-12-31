using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// eqc writes the static module graph of each page and layout beside the bundle (<c>modules.graph.json</c>, #2196), through
/// its own build and the REAL bun, and the server preloads it with the page. A page here imports a component of the app that
/// another page imports too, so bun puts it in a chunk, and a component of the runtime's set, whose entry imports chunks of
/// the set. The graph holds the page's module, the chunk, the entry and every module of the set the entry reaches, read
/// against two oracles of their own: the bundle's files, read as the browser reads them, and the metafile of the set's build.
/// </summary>
public class ThePagesModuleGraphTests
{
    private const string Mark =
        """
        using eQuantic.UI.Primitives;

        namespace App.Parts;

        public sealed class SharedMark(string label) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text(label, TypeRole.BodyM);
        }
        """;

    private const string Home =
        """
        using eQuantic.UI.Primitives;
        using App.Parts;

        namespace App.Pages;

        [Page("/")]
        public sealed class Home : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new SharedMark("home");
        }
        """;

    private const string Editor =
        """
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;
        using App.Parts;

        namespace App.Pages;

        [Page("/code")]
        public sealed class Editor : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context)
            {
                var column = new Column(gap: Space.S2);
                column.Add(new SharedMark("code"));
                column.Add(new CodeEditor("let x = 1;"));
                return column;
            }
        }
        """;

    /// <summary>A page that asks the browser for its camera (#2340).</summary>
    private const string Scan =
        """
        using eQuantic.UI.Primitives;

        namespace App.Pages;

        [Page("/scan")]
        public sealed class Scan(ICamera camera) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                new Text(camera.IsAvailable ? "ready" : "no camera", TypeRole.BodyM);
        }
        """;

    private const string Layout =
        """
        using eQuantic.UI.Primitives;

        namespace App.Shell;

        public sealed class ConsoleLayout(VisualNode body) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => body;
        }
        """;

    private const string Program =
        """
        var options = new eQuantic.UI.Server.UIOptions();
        options.UseLayout<App.Shell.ConsoleLayout>();
        """;

    [SkippableFact]
    public void APageThatImportsAComponent_WhichImportsAChunk_HasItsWholeGraphInTheFile()
    {
        var bun = JsExecutor.RequireBun();
        var set = Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Server", "wwwroot", "runtime");
        using var solution = new Solution().App("App", files:
        [
            ("Program.cs", Program),
            ("Parts/SharedMark.cs", Mark),
            ("Pages/Home.cs", Home),
            ("Pages/Editor.cs", Editor),
            ("Pages/Scan.cs", Scan),
            ("Shell/ConsoleLayout.cs", Layout),
        ]);

        var built = solution.Build(bun: bun, runtimeModules: Path.Combine(set, "runtime.modules.json"));

        built.Failed.Should().BeFalse($"the app builds and bundles:\n{built.Errors}");
        using var graph = JsonDocument.Parse(File.ReadAllText(Path.Combine(built.OutputDirectory, "modules.graph.json")));
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(set, "runtime.modules.json")));
        graph.RootElement.GetProperty("set").GetString().Should().Be(manifest.RootElement.GetProperty("set").GetString(),
            "a server holding another set takes none of the graph's files of the set for its own");
        var modules = graph.RootElement.GetProperty("modules");
        modules.EnumerateObject().Select(module => module.Name).Should().BeEquivalentTo(["ConsoleLayout", "Editor", "Home", "Scan"],
            "every page and the layout, the modules the boot imports by name, and nothing else");

        var editor = Files(modules.GetProperty("Editor"), "app");
        editor[0].Should().Be("Editor.js", "the page's own module first, which the boot imports");
        editor.Should().BeEquivalentTo(Reached(built.OutputDirectory, "Editor.js"),
            "every module of the bundle the page reaches by static import, read from the files as the browser reads them");
        var chunk = editor.Should().ContainSingle(file => file != "Editor.js", "the component both pages import is a chunk of its own").Subject;
        Files(modules.GetProperty("Home"), "app").Should().Equal(["Home.js", chunk], "the other page reaches the same chunk");

        var runtime = Files(modules.GetProperty("Editor"), "runtime");
        runtime.Should().Equal(SetClosure(set, "CodeEditor.js"),
            "the editor's entry and every module of the set it reaches, as the metafile of the set's build records them");
        runtime.Should().Contain(file => file.StartsWith("chunks/", StringComparison.Ordinal), "the entry imports chunks of the set");
        Files(modules.GetProperty("Home"), "runtime").Should().NotContain("CodeEditor.js",
            "a page that builds no code editor does not reach its module");

        Files(modules.GetProperty("Scan"), "runtime").Should().Equal(SetClosure(set, "WebCamera.js"),
            "the camera's module and what it reaches, which the page asked for (#2340)");
        Files(modules.GetProperty("Home"), "runtime").Should().NotContain(file => file.StartsWith("Web", StringComparison.Ordinal),
            "a page that asks the browser for nothing downloads nothing it can do");
    }

    /// <summary>
    /// A page downloads the .NET semantics its code uses (#2339): the dates, the calendar of a culture and the decimal were in the
    /// core, so a page with none of them downloaded all three. What a page downloads is the core and its graph, read as the
    /// source modules those files were bundled from, and one that is there and should not be is named with what imports it.
    /// </summary>
    [SkippableFact]
    public void APageDownloadsTheDatesAndTheDecimal_WhereItsCodeUsesThem()
    {
        var bun = JsExecutor.RequireBun();
        var set = Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Server", "wwwroot", "runtime");
        using var solution = new Solution().App("App", files:
        [
            ("Pages/Plain.cs", Holding("Plain", "int", "$\"{_held + 1} of {new[] { 3, 1, 2 }.Length}\"")),
            ("Pages/Dated.cs", Holding("Dated", "DateTime", "$\"{_held.Year}\"")),
            ("Pages/Priced.cs", Holding("Priced", "decimal", "(_held * 2).ToString()")),
            ("Pages/Planned.cs", Page("Planned", "public override VisualNode Build(ComponentContext context) => new Calendar(null, _ => { });")),
        ]);

        var built = solution.Build(bun: bun, runtimeModules: Path.Combine(set, "runtime.modules.json"));

        built.Failed.Should().BeFalse($"the app builds and bundles:\n{built.Errors}");
        using var graph = JsonDocument.Parse(File.ReadAllText(Path.Combine(built.OutputDirectory, "modules.graph.json")));
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(set, "runtime.modules.json")));
        using var metafile = JsonDocument.Parse(File.ReadAllText(Path.Combine(set, "runtime.meta.json")));
        var core = manifest.RootElement.GetProperty("closure").EnumerateArray().Select(file => file.GetString()!).ToList();
        const string date = "utils/datetime", counted = "shared/culture-calendar", money = "utils/decimal";
        string[] Of(string page)
        {
            var held = Sources(metafile, core.Concat(Files(graph.RootElement.GetProperty("modules").GetProperty(page), "runtime")));
            return new[] { date, counted, money }.Where(held.ContainsKey).Select(module => $"{module} (imported by {string.Join(", ", held[module])})").ToArray();
        }

        Of("Plain").Should().BeEmpty("a page that writes a count uses neither, and one in the core is in every page");
        Of("Dated").Should().ContainSingle("a page that holds a date brings the dates and no decimal").Which.Should().StartWith(date);
        Of("Priced").Should().ContainSingle("a page that holds a price brings the decimal and no date").Which.Should().StartWith(money);
        Of("Planned").Select(held => held.Split(' ')[0]).Should().Equal([date, counted], "a page that draws a calendar brings what it counts days with");
    }

    /// <summary>A page whose state holds one value, which the server hands over, and whose text is <paramref name="text"/>.</summary>
    private static string Holding(string name, string type, string text) => Page(name, $$"""
        private {{type}} _held;
            public override VisualNode Build(ComponentContext context) => new Text({{text}}, TypeRole.BodyM);
        """, "StatefulComponent");

    private static string Page(string name, string members, string kind = "StatelessComponent") => $$"""
        using System;
        using eQuantic.UI.Components;
        using eQuantic.UI.Primitives;

        namespace App.Pages;

        [Page("/{{name.ToLowerInvariant()}}")]
        public sealed class {{name}} : {{kind}}
        {
            {{members}}
        }
        """;

    /// <summary>The source modules <paramref name="files"/> of the set were bundled from, named as the runtime's source names them,
    /// each with the modules among them that import it.</summary>
    private static Dictionary<string, List<string>> Sources(JsonDocument metafile, IEnumerable<string> files)
    {
        static string Named(string input) => Regex.Replace(input, @"^.*/eQuantic\.UI\.Runtime/src/|^.*\.\./src/|\.ts$", "");
        var outputs = metafile.RootElement.GetProperty("outputs");
        var inputs = metafile.RootElement.GetProperty("inputs");
        var held = files.Distinct()
            .SelectMany(file => outputs.GetProperty("./" + file).GetProperty("inputs").EnumerateObject())
            .Where(input => input.Value.GetProperty("bytesInOutput").GetInt32() > 0)
            .Select(input => input.Name).Distinct().ToList();
        return held.ToDictionary(Named, input => held
            .Where(other => inputs.GetProperty(other).GetProperty("imports").EnumerateArray().Any(import => import.GetProperty("path").GetString() == input))
            .Select(Named).ToList(), StringComparer.Ordinal);
    }

    private static List<string> Files(JsonElement module, string half) =>
        module.GetProperty(half).EnumerateArray().Select(file => file.GetString()!).ToList();

    /// <summary>What a module of the bundle reaches through relative static imports, read from the files' text: the oracle.</summary>
    private static HashSet<string> Reached(string folder, string module)
    {
        var import = new Regex(@"(?:import|export)\s*(?:[\w*${}\s,]*?\s*from\s*)?[""'](\./[^""']+)[""']");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Queue<string>([module]);
        while (pending.TryDequeue(out var file))
        {
            if (!seen.Add(file)) continue;
            foreach (Match match in import.Matches(File.ReadAllText(Path.Combine(folder, file))))
                pending.Enqueue(match.Groups[1].Value[2..]);
        }
        return seen;
    }

    /// <summary>
    /// What <paramref name="entry"/> reaches in the set by static import, read from the metafile of the build that wrote it: the
    /// oracle. A dynamic import is not followed: what the set loads on demand (the focus walk a modal layer asks for, #1897) is
    /// fetched when it is asked for, and a page that preloaded it would pay for it whether or not it ever opens a layer.
    /// </summary>
    private static List<string> SetClosure(string set, string entry)
    {
        using var metafile = JsonDocument.Parse(File.ReadAllText(Path.Combine(set, "runtime.meta.json")));
        var outputs = metafile.RootElement.GetProperty("outputs");
        var seen = new List<string>();
        var pending = new Stack<string>([entry]);
        while (pending.Count > 0)
        {
            var file = pending.Pop();
            if (seen.Contains(file)) continue;
            seen.Add(file);
            foreach (var import in outputs.GetProperty("./" + file).GetProperty("imports").EnumerateArray().Reverse()
                .Where(import => import.GetProperty("kind").GetString() == "import-statement"))
                pending.Push(import.GetProperty("path").GetString()![2..]);
        }
        return seen;
    }
}
