using System.Text.Json;
using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// The twins of the crossing's fixtures, transpiled once for every case: eqc over every source in this
/// folder and every source the C# compiler generated for this assembly (the hydration manifest among
/// them), as an app's build transpiles them, and run by the embedded Bun on the runtime the Server
/// serves.
/// </summary>
public sealed class CrossingTwins : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"eq-crossing-{Guid.NewGuid():N}");

    /// <summary>The script's walk over what a page lowered: every text, and the destination of every link, in order.</summary>
    private const string TextsAndLinks = """
        const draw = (node, into) => {
          if (!node) return into;
          if (node.tag === '#text') into.push(node.textContent);
          if (node.tag === 'a') into.push('href ' + node.attributes?.href);
          for (const child of node.children ?? []) draw(child, into);
          return into;
        };
        """;

    public CrossingTwins()
    {
        var root = RepoRoot.Find() ?? throw new InvalidOperationException("No repository root.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var project = Path.Combine(root, "tests", "eQuantic.UI.Conformance.Tests");
        // Read off the folder, never listed: a fixture added here is a fixture transpiled.
        var sources = Directory.GetFiles(Path.Combine(project, "Hydration"), "*.cs")
            .Where(file => Path.GetFileName(file) != "CrossingTwins.cs")
            .ToList();
        var generated = Generated(project);
        // Material, a package that carries its sources (#2464): its files and the usings its build generates, compiled
        // with the fixtures as an app's build compiles such a package, so a fixture that names its types has their twins.
        // Without its marker it is an assembly, as a package that carries none is, and a read of its record is refused.
        var material = MaterialSources(root);

        var compiler = new ComponentCompiler();
        compiler.SetProjectCompilation(ProjectCompilationHelper.CreateCompilationFromSources(
            sources.Concat(generated).Concat(material.Sources).Concat(material.Usings),
            [
                typeof(eQuantic.UI.Primitives.VisualNode).Assembly.Location, typeof(eQuantic.UI.Code.CodeDocument).Assembly.Location,
                typeof(eQuantic.UI.Sheet.SheetDocument).Assembly.Location, typeof(System.Text.Json.JsonSerializer).Assembly.Location,
                .. material.Assembly,
            ],
            "Crossing"));

        Directory.CreateDirectory(_folder);
        foreach (var source in sources.Concat(material.Sources))
        {
            var twins = compiler.CompileSource(File.ReadAllText(source), source).ToList();
            Refusal.Of(twins).Select(refusal => refusal.ToString())
                .Should().BeEmpty($"the build accepts every module of {Path.GetFileName(source)}");
            // The bare module the page's import map names, which a script has no map for.
            foreach (var twin in twins)
                File.WriteAllText(Path.Combine(_folder, twin.ComponentName + ".ts"),
                    twin.TypeScript.Replace("\"@equantic/runtime\"", $"\"{runtime}\""));
        }
    }

    /// <summary>
    /// What a page's twin draws on each payload, in order: every text, and the destination of every
    /// link, as its first build lowers them. The twin is built the way the boot builds a page on a load
    /// and the router on a navigation: the payload in the hydration door, no arguments, and the page's
    /// address as the document's, which is what its navigator reads. The document's payload is written into a script, as the
    /// server writes it, and the answer to a navigation is the JSON the router parses: the two read one text differently (#3331).
    /// </summary>
    public string[] Draw(string page, string path, string served, params string[] answered) => Drawn(page, path, answered.Length + 1, $$"""
        for (const payload of [{{string.Join(", ", answered.Select(json => $"JSON.parse({JsonSerializer.Serialize(json)})").Prepend(served))}}]) {
          globalThis.__INITIAL_STATE__ = payload;
          show(new {{page}}());
        }
        """);

    /// <summary>What a page's twin draws on the payload, and what the same page draws after its <c>Change()</c>, built
    /// again over the tree it has, as a state change builds it.</summary>
    public string[] DrawChanged(string page, string path, string payload) => Drawn(page, path, 2, $$"""
        globalThis.__INITIAL_STATE__ = {{payload}};
        const page = new {{page}}();
        show(page);
        page.change();
        show(page);
        """);

    /// <summary>The lines <paramref name="steps"/> shows of a page's twin, each what one build draws.</summary>
    private string[] Drawn(string page, string path, int count, string steps)
    {
        var program = $$"""
            import { {{page}} } from '{{new Uri(Path.Combine(_folder, page + ".ts")).AbsoluteUri}}';
            globalThis.window = globalThis;
            globalThis.location = new URL({{JsonSerializer.Serialize(path)}}, 'https://app.test');
            {{TextsAndLinks}}
            const show = (built) => console.log('=' + draw(built.render(), []).join(' | '));
            {{steps}}
            """;
        var output = JsExecutor.Run(program, timeoutMs: 120_000).Split('\n');
        var drawn = output.Where(line => line.StartsWith('=')).Select(line => line.TrimEnd('\r')[1..]).ToArray();
        return drawn.Length == count
            ? drawn
            : throw new InvalidOperationException($"The twin drew {drawn.Length} times, not {count}:\n{string.Join('\n', output)}");
    }

    /// <summary>
    /// What a page's twin draws once <paramref name="handler"/> has run in it, a method of its own that asks the server: every
    /// request it makes is answered <paramref name="answer"/>, the bytes the server's endpoint wrote.
    /// </summary>
    public string DrawAfter(string page, string handler, string answer) => Asked(page, handler, answer).Drawn;

    /// <summary><see cref="DrawAfter"/>, and the arguments the page's first request carries, as the browser writes them.</summary>
    public (string Arguments, string Drawn) Asked(string page, string handler, string answer)
    {
        var (arguments, drawn) = AskedInTurn(page, (handler, answer));
        return (arguments[0], drawn);
    }

    /// <summary>The same for a page asked for one handler after another, each with the answer its request is given: the
    /// arguments of each one's first request, and what the page draws at the end.</summary>
    public (string[] Arguments, string Drawn) AskedInTurn(string page, params (string Handler, string Answer)[] turns)
    {
        var program = $$"""
            import { {{page}} } from '{{new Uri(Path.Combine(_folder, page + ".ts")).AbsoluteUri}}';
            globalThis.window = globalThis;
            globalThis.location = new URL('https://app.test/');
            let turn;
            globalThis.fetch = async (_, request) => {
              console.log('>' + JSON.stringify([turn.handler, request.body]));
              return new Response(turn.answer, { headers: { 'content-type': 'application/json' } });
            };
            {{TextsAndLinks}}
            const made = new {{page}}();
            for (turn of {{JsonSerializer.Serialize(turns.Select(one => new { handler = one.Handler, answer = one.Answer }))}}) await made[turn.handler]();
            console.log('=' + draw(made.render(), []).join(' | '));
            """;
        var output = JsExecutor.Run(program, timeoutMs: 120_000).Split('\n');
        var drawn = output.SingleOrDefault(line => line.StartsWith('='))?.TrimEnd('\r')[1..]
            ?? throw new InvalidOperationException($"The twin drew nothing:\n{string.Join('\n', output)}");
        var requests = output.Where(line => line.StartsWith('>'))
            .Select(line => JsonSerializer.Deserialize<string[]>(line.TrimEnd('\r')[1..])!)
            .ToLookup(asked => asked[0], asked => asked[1]);
        return ([.. turns.Select(one => ArgumentsOf(requests[one.Handler].FirstOrDefault()
            ?? throw new InvalidOperationException($"The twin's {one.Handler} asked nothing:\n{string.Join('\n', output)}")))], drawn);
    }

    private static string ArgumentsOf(string body)
    {
        using var request = JsonDocument.Parse(body);
        return request.RootElement.GetProperty("arguments").GetRawText();
    }

    /// <summary>
    /// What a page's twin draws on a load under the theme the server sent (#2464): every text and every class its
    /// first build writes, in order, each class as <c>class …</c>. The theme's script, as the server served it, runs
    /// first, and the runtime is handed the theme it describes, as the boot hands it before it builds a page.
    /// </summary>
    public string[] DrawInTheme(string page, string themeScript)
    {
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var program = $$"""
            import { {{page}} } from '{{new Uri(Path.Combine(_folder, page + ".ts")).AbsoluteUri}}';
            import { materializeTheme, setPhotonTheme } from '{{runtime}}';
            globalThis.window = globalThis;
            {{themeScript}}
            setPhotonTheme(materializeTheme(globalThis.__EQ_THEME__));
            const draw = (node, into) => {
              if (!node) return into;
              if (node.tag === '#text') into.push(node.textContent);
              else if (node.attributes?.class) into.push('class ' + node.attributes.class);
              for (const child of node.children ?? []) draw(child, into);
              return into;
            };
            for (const line of draw(new {{page}}().render(), [])) console.log('=' + line);
            """;
        var output = JsExecutor.Run(program, timeoutMs: 120_000).Split('\n');
        var drawn = output.Where(line => line.StartsWith('=')).Select(line => line.TrimEnd('\r')[1..]).ToArray();
        return drawn.Length > 0
            ? drawn
            : throw new InvalidOperationException($"The twin drew nothing:\n{string.Join('\n', output)}");
    }

    /// <summary>
    /// Material as an app's build reads it beside the SDK's source tree (<c>Sdk.targets</c>): a project that holds
    /// <c>EqSourceLibrary.marker</c> beside its project file is compiled from its sources, its C# files outside
    /// <c>obj</c> and <c>bin</c> and the usings its build generated (<c>ImplicitUsings</c>); one that holds none is an
    /// assembly, whose types have no twin.
    /// </summary>
    private static (IReadOnlyList<string> Sources, IReadOnlyList<string> Usings, IReadOnlyList<string> Assembly) MaterialSources(string root)
    {
        var project = Path.Combine(root, "src", "eQuantic.UI.Material");
        if (!File.Exists(Path.Combine(project, "EqSourceLibrary.marker")))
            return ([], [], [typeof(eQuantic.UI.Material.MaterialTheme).Assembly.Location]);
        var sources = Directory.GetFiles(project, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                           && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Order(StringComparer.Ordinal)
            .ToList();
        var usings = Directory.GetFiles(Path.Combine(project, "obj"), "*.GlobalUsings.g.cs", SearchOption.AllDirectories)
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .Take(1)
            .ToList();
        return (sources, usings, []);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    /// <summary>
    /// The sources the generators wrote for this assembly, read from where they wrote them for the
    /// configuration that built this test: the files eqc reads in an app's build.
    /// </summary>
    private static IReadOnlyList<string> Generated(string project)
    {
        var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
        var framework = new DirectoryInfo(AppContext.BaseDirectory).Name;
        var directory = Path.Combine(project, "obj", configuration, framework, "generated");
        var files = ProjectCompilationHelper.GetCompilerGeneratedFiles(project, directory).ToList();
        files.Should().Contain(file => Path.GetFileName(file) == "HydrationManifest.g.cs",
            $"the generator writes the hydration manifest under {directory}");
        return files;
    }
}
