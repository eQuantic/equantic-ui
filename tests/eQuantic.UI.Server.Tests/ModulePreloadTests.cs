using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The document preloads the modules its page reaches (#2196): one <c>modulepreload</c> link per module of the core's closure
/// and of the page's static graph, read from the graph the app's build wrote beside its bundle
/// (<c>_equantic/modules.graph.json</c>), each carrying the page's nonce, after the import map and before the boot script. Each
/// link names the URL the browser then imports the module by: the page under the version the boot imports it with, an app
/// chunk under its plain path, and a module of the runtime's set under the set's folder.
/// </summary>
public class ModulePreloadTests
{
    [Page("/code")]
    public sealed class CodeProbePage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text("code", TypeRole.BodyM);
    }

    [Page("/plain")]
    public sealed class PlainProbePage : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) => new Text("plain", TypeRole.BodyM);
    }

    private const string AppChunk = "AzulejoScreen-m7vswwtq.js";

    private static string PageModule => TwinName.OfType(typeof(CodeProbePage));

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task TheCodePage_PreloadsTheCoresClosure_AndItsGraph_EachOnce_WithTheNonce_BetweenTheImportMapAndTheBoot(string environment)
    {
        var served = new ServedRuntime();
        var editor = Closure(served, "CodeEditor.js");
        await using var app = await App.Start(environment, Graph(served.Hash, editor));

        using var response = await app.Client.GetAsync("/code");
        var document = await response.Content.ReadAsStringAsync();
        var links = Links(document);

        var dev = environment == "Development";
        var expected = served.Closure(dev).Select(file => served.Url(file))
            .Append($"/_equantic/{PageModule}.js?v={UIExtensions.BuildId}")
            .Append("/_equantic/" + AppChunk)
            .Concat(editor.Select(file => served.Url(file)))
            .Distinct()
            .ToList();
        links.Select(link => link.Href).Should().Equal(expected,
            "the core's closure (the dev runtime's where the dev loop runs), then the page under the version the boot imports it " +
            "with, the app's chunk under its path, and the code editor's entry and every module of the set it reaches, each once");
        links.Select(link => link.Href).Should().NotContain(served.Url(dev ? "runtime.js" : "runtime.dev.js"),
            "the page imports one core, and a preload of the other would fetch a module nothing evaluates");

        var nonce = Regex.Match(response.Headers.GetValues("Content-Security-Policy").Single(), "'nonce-([^']+)'").Groups[1].Value;
        nonce.Should().NotBeEmpty("the app turned the policy on");
        links.Should().OnlyContain(link => link.Nonce == nonce, "script-src admits a module preload by the page's nonce");

        var map = document.IndexOf("<script type=\"importmap\"", StringComparison.Ordinal);
        var boot = document.IndexOf("import { boot }", StringComparison.Ordinal);
        links.Should().OnlyContain(link => link.At > map && link.At < boot,
            "after the import map, which a module fetched before it would have the browser ignore, and before the boot");

        foreach (var file in editor.Concat(served.Closure(dev)))
            (await app.Client.GetAsync(served.Url(file))).IsSuccessStatusCode.Should().BeTrue($"{file} is served where its link names it");
    }

    [Fact]
    public async Task APageTheGraphDoesNotHold_PreloadsTheCoreAlone()
    {
        var served = new ServedRuntime();
        await using var app = await App.Start("Production", Graph(served.Hash, Closure(served, "CodeEditor.js")));

        var links = Links(await app.Client.GetStringAsync("/plain"));

        links.Select(link => link.Href).Should().Equal(served.Closure(dev: false).Select(file => served.Url(file)),
            "no module is preloaded that the page's graph does not reach");
    }

    [Fact]
    public async Task AGraphOfAnotherSet_PreloadsNoneOfItsFiles_ButTheAppsOwn()
    {
        var served = new ServedRuntime();
        await using var app = await App.Start("Production", Graph("0000000000000000", ["CodeEditor.js", "chunks/runtime-elsewhere.js"]));

        var links = Links(await app.Client.GetStringAsync("/code")).Select(link => link.Href).ToList();

        links.Should().NotContain(served.Url("CodeEditor.js"), "another set may name its chunks otherwise, and this server serves its own");
        links.Should().NotContain(link => link.EndsWith("runtime-elsewhere.js", StringComparison.Ordinal));
        links.Should().Contain("/_equantic/" + AppChunk, "the app's modules are the app's whichever set it was built against");
    }

    [Fact]
    public async Task AnAppWithNoGraph_PreloadsTheCore()
    {
        var served = new ServedRuntime();
        await using var app = await App.Start("Production", graph: null);

        Links(await app.Client.GetStringAsync("/code")).Select(link => link.Href)
            .Should().Equal(served.Closure(dev: false).Select(file => served.Url(file)));
    }

    [Fact]
    public async Task AGraphTheBuildWritesAgain_IsReadAgain()
    {
        // A save under hot reload writes the graph again, and the next document preloads what it says now.
        var served = new ServedRuntime();
        await using var app = await App.Start("Production", Graph(served.Hash, []));
        Links(await app.Client.GetStringAsync("/code")).Select(link => link.Href).Should().NotContain(served.Url("CodeEditor.js"));

        app.WriteGraph(Graph(served.Hash, Closure(served, "CodeEditor.js")));

        Links(await app.Client.GetStringAsync("/code")).Select(link => link.Href).Should().Contain(served.Url("CodeEditor.js"));
    }

    /// <summary>The graph eqc would write for the probe page: its module, an app chunk, and <paramref name="runtime"/> of the set.</summary>
    private static string Graph(string set, IReadOnlyList<string> runtime) => JsonSerializer.Serialize(new
    {
        set,
        modules = new Dictionary<string, object>
        {
            [PageModule] = new { app = new[] { PageModule + ".js", AppChunk }, runtime },
        },
    });

    /// <summary>What <paramref name="entry"/> reaches in the set, read from the manifest's own graph of it, itself first.</summary>
    private static IReadOnlyList<string> Closure(ServedRuntime served, string entry)
    {
        using var manifest = served.Manifest();
        var imports = manifest.RootElement.GetProperty("imports");
        var seen = new List<string>();
        var pending = new Stack<string>([entry]);
        while (pending.Count > 0)
        {
            var file = pending.Pop();
            if (seen.Contains(file)) continue;
            seen.Add(file);
            foreach (var import in imports.GetProperty(file).EnumerateArray().Reverse()) pending.Push(import.GetString()!);
        }
        seen.Should().HaveCountGreaterThan(1, "the code editor's entry imports chunks of the set");
        return seen;
    }

    private sealed record Link(string Href, string? Nonce, int At);

    private static List<Link> Links(string document) =>
        Regex.Matches(document, "<link rel=\"modulepreload\" href=\"([^\"]+)\"(?: nonce=\"([^\"]+)\")?>")
            .Select(match => new Link(System.Net.WebUtility.HtmlDecode(match.Groups[1].Value),
                match.Groups[2].Success ? match.Groups[2].Value : null, match.Index))
            .ToList();

    /// <summary>An app serving the probe pages from a web root of its own, which holds the graph.</summary>
    private sealed class App : IAsyncDisposable
    {
        private readonly WebApplication _app;
        private readonly string _webRoot;

        private App(WebApplication app, string webRoot)
        {
            _app = app;
            _webRoot = webRoot;
            Client = app.GetTestClient();
        }

        public HttpClient Client { get; }

        public static async Task<App> Start(string environment, string? graph)
        {
            var webRoot = Directory.CreateTempSubdirectory("eq-preload-").FullName;
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment, WebRootPath = webRoot });
            builder.WebHost.UseTestServer();
            builder.Services.AddUI(options => options.ScanAssembly(Assembly.GetExecutingAssembly()).UseContentSecurityPolicy());
            var app = builder.Build();
            app.MapUI();
            await app.StartAsync();
            var started = new App(app, webRoot);
            if (graph is not null) started.WriteGraph(graph);
            return started;
        }

        /// <summary>Writes the graph as eqc does, with a time of its own, so a server that read the last one sees a new file.</summary>
        public void WriteGraph(string graph)
        {
            var path = Path.Combine(_webRoot, "_equantic", "modules.graph.json");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var stamp = File.Exists(path) ? File.GetLastWriteTimeUtc(path).AddSeconds(2) : DateTime.UtcNow;
            File.WriteAllText(path, graph);
            File.SetLastWriteTimeUtc(path, stamp);
        }

        public async ValueTask DisposeAsync()
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
            Directory.Delete(_webRoot, recursive: true);
        }
    }
}
