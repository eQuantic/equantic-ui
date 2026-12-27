using System.Net;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The runtime's set the Server builds, embeds and serves (#2196): the core, the dev runtime and the modules the core does not
/// carry, each under one URL. The manifest is written from the bundler's graph, so what these cases read in it is what the
/// bundler exported, and the page's import map is what the browser resolves a module by.
/// </summary>
public class RuntimeSetTests
{
    [Page("/set-probe")]
    public sealed class SetProbePage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text("set", TypeRole.BodyM);
    }

    [Fact]
    public void TheManifest_PlacesTheCodeEditorAndItsEngineInModulesOfTheirOwn()
    {
        using var manifest = new ServedRuntime().Manifest();
        var entries = manifest.RootElement.GetProperty("entries");
        var core = manifest.RootElement.GetProperty("core").EnumerateArray().Select(name => name.GetString()).ToHashSet();

        entries.GetProperty("CodeEditor").GetString().Should().Be("CodeEditor");
        entries.GetProperty("CodeRange").GetString().Should().Be("eQuantic.UI.Code");
        entries.GetProperty("CodeSurface").GetString().Should().Be("code-surface-node", "the module that owns the surface's lowering is an entry of its own");
        core.Should().Contain("Column", "a type of the core is imported from the core");
        entries.GetProperty("Markdown").GetString().Should().Be("Markdown", "the library is not the core's, a component is a module of the set");
        entries.GetProperty("SheetController").GetString().Should().Be("eQuantic.UI.Sheet", "and so is every engine");
        entries.GetProperty("SheetSurface").GetString().Should().Be("sheet-surface-node", "and the class of every node whose lowering is deferred");
        core.Should().NotContain(["Markdown", "SheetController", "SheetSurface", "Button"]);
        core.Should().NotContain(["CodeEditor", "CodeRange", "CodeSurface"], "what an entry exports is not the core's");
        manifest.RootElement.GetProperty("set").GetString().Should().MatchRegex("^[0-9a-f]{16}$");
    }

    [Fact]
    public void TheManifest_PlacesAFunctionWithTheTypeItReturns_AndAFunctionOfATypeNoTwinIsInTheEntryOfItsClass()
    {
        using var manifest = new ServedRuntime().Manifest();
        var entries = manifest.RootElement.GetProperty("entries");
        var core = manifest.RootElement.GetProperty("core").EnumerateArray().Select(name => name.GetString()).ToHashSet();

        // `UI$codeSurface` returns the code surface, whose module is its own; `UI$column` returns a type of the vocabulary, which
        // has no module of its own, so it rides in the entry of the class it is a function of. The core holds neither: no
        // hand-written module of the core calls a factory, so a page that never calls one never loads it (#2196).
        entries.GetProperty("UI$codeSurface").GetString().Should().Be("code-surface-node");
        entries.GetProperty("UI$column").GetString().Should().Be("UI");
        core.Should().NotContain(["UI$column", "UI$codeSurface"]);
    }

    [Fact]
    public void TheProductionClosure_HoldsNoModuleOfTheDevLoop()
    {
        var meta = Path.Combine(Repository.Root(), "src", "eQuantic.UI.Server", "wwwroot", "runtime", "runtime.meta.json");
        using var metafile = JsonDocument.Parse(File.ReadAllText(meta));
        var outputs = metafile.RootElement.GetProperty("outputs");
        var closure = new ServedRuntime().Closure(dev: false).Select(file => "./" + file).ToHashSet();

        var devInputs = outputs.EnumerateObject().Where(output => closure.Contains(output.Name))
            .SelectMany(output => output.Value.GetProperty("inputs").EnumerateObject().Select(input => input.Name))
            .Where(input => input.Contains("/src/dev/", StringComparison.Ordinal)).ToList();
        devInputs.Should().BeEmpty("the dev loop is the dev runtime's alone");
    }

    [Fact]
    public void TheProductionClosure_HoldsNoFocusWalk_WhichTheCoreAsksForWhenAModalLayerOpens()
    {
        var meta = Path.Combine(Repository.Root(), "src", "eQuantic.UI.Server", "wwwroot", "runtime", "runtime.meta.json");
        using var metafile = JsonDocument.Parse(File.ReadAllText(meta));
        var outputs = metafile.RootElement.GetProperty("outputs").EnumerateObject()
            .ToDictionary(output => Trimmed(output.Name), output => output.Value, StringComparer.Ordinal);
        var closure = new ServedRuntime().Closure(dev: false).Select(Trimmed).ToHashSet(StringComparer.Ordinal);
        string[] walk = ["/src/dom/focus-manager.ts", "/src/shared/components/FocusManager.ts"];

        // The walk, the twins it runs and their records are what a page pays for a Focus it builds (#1897): one that builds
        // none and opens no modal layer downloads none of them, and its Tab is the browser's.
        var carried = closure.SelectMany(file => InputsOf(outputs[file])).Where(input => walk.Any(input.EndsWith)).ToList();
        carried.Should().BeEmpty("the core carries no module of the focus walk");

        // A modal layer can come from markup no lowering wrote, so the core asks for the driver when the first one opens.
        var asked = closure.SelectMany(file => outputs[file].GetProperty("imports").EnumerateArray())
            .Where(import => import.GetProperty("kind").GetString() == "dynamic-import")
            .Select(import => Trimmed(import.GetProperty("path").GetString()!)).ToList();
        var reached = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>(asked);
        while (pending.Count > 0)
        {
            var file = pending.Pop();
            if (!reached.Add(file)) continue;
            foreach (var import in outputs[file].GetProperty("imports").EnumerateArray()
                .Where(import => import.GetProperty("kind").GetString() == "import-statement"))
                pending.Push(Trimmed(import.GetProperty("path").GetString()!));
        }
        reached.SelectMany(file => InputsOf(outputs[file])).Should().Contain(input => input.EndsWith(walk[0], StringComparison.Ordinal),
            "the module the core imports when a modal layer opens is the focus driver's");

        static string Trimmed(string path) => path.StartsWith("./", StringComparison.Ordinal) ? path[2..] : path;
        static IEnumerable<string> InputsOf(JsonElement output) =>
            output.GetProperty("inputs").EnumerateObject().Select(input => input.Name);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task EveryTargetOfThePagesImportMap_Resolves_AndAnUnknownFileOfTheFolderIsNotFound(string environment)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Services.AddUI(options => options.ScanAssembly(Assembly.GetExecutingAssembly()));
        var app = builder.Build();
        app.MapUI();
        await app.StartAsync();
        try
        {
            var client = app.GetTestClient();
            var document = await client.GetStringAsync("/set-probe");
            var map = Regex.Match(document, @"<script type=""importmap""[^>]*>(.*?)</script>", RegexOptions.Singleline).Groups[1].Value;
            using var imports = JsonDocument.Parse(map);
            var served = new ServedRuntime();
            var core = imports.RootElement.GetProperty("imports").GetProperty("@equantic/runtime").GetString()!;
            var prefix = imports.RootElement.GetProperty("imports").GetProperty("@equantic/runtime/").GetString()!;

            prefix.Should().Be(served.Folder);
            core.Should().Be(served.Url(environment == "Development" ? "runtime.dev.js" : "runtime.js"));
            core.Should().NotContain("?v=", "the folder carries the identity");
            (await client.GetAsync(core)).StatusCode.Should().Be(HttpStatusCode.OK);
            using var codeEditor = await client.GetAsync(prefix + "CodeEditor.js");
            codeEditor.StatusCode.Should().Be(HttpStatusCode.OK, "an entry is imported by its name under the prefix");
            codeEditor.Headers.CacheControl!.ToString().Should().Contain("immutable");
            foreach (var chunk in served.Closure(dev: false).Where(file => file != "runtime.js"))
                (await client.GetAsync(prefix + chunk)).StatusCode.Should().Be(HttpStatusCode.OK, chunk);

            (await client.GetAsync(prefix + "NoSuchModule.js")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await client.GetAsync(prefix + "../runtime.modules.json")).StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await client.GetAsync("/_equantic/runtime/0000000000000000/runtime.js")).StatusCode.Should().Be(HttpStatusCode.NotFound,
                "a hash that is not the set's names a set this server does not hold");
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }
}
