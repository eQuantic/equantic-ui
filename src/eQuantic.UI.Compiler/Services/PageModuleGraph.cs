using eQuantic.UI.Codegen;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// The static module graph of each page and layout the app's bundle holds (#2196), which eqc writes beside the bundle as
/// <c>modules.graph.json</c> and the server reads to preload the graph of the page it serves, so a document fetches its
/// modules in one round rather than one import at a time.
/// <para>
/// For each module it holds the app's modules it reaches, itself first, by their path under <c>_equantic/</c>, and the
/// modules of the runtime's set, by their path in the set's folder: every entry the page's graph imports by name, and
/// everything each reaches in the set, read from the manifest's graph of it. The core is not listed: every page imports it,
/// and the server preloads its closure, the dev runtime's where the dev loop runs. The set's hash is written beside them,
/// so a server holding another set takes none of its files for its own.
/// </para>
/// <para>
/// Both halves are the bundlers' graphs, the app's from bun's parse of each output and the set's from the metafile of the
/// build that wrote it, never a second record of what a page imports.
/// </para>
/// </summary>
internal sealed class PageModuleGraph
{
    /// <summary>The file's name in the bundle's folder.</summary>
    public const string FileName = "modules.graph.json";

    private readonly BundleGraph _bundle;
    private readonly RuntimeModules? _runtime;
    private readonly IReadOnlyList<string> _modules;

    /// <summary>The graph of <paramref name="modules"/>, the pages' and the layout's, by the names the browser loads them by.</summary>
    /// <param name="bundle">What the app's bundle produced and what each module imports.</param>
    /// <param name="runtime">The runtime's manifest the build was handed, or null when it was handed none.</param>
    /// <param name="modules">The page and layout modules, each named as its file is, without <c>.js</c>.</param>
    public PageModuleGraph(BundleGraph bundle, RuntimeModules? runtime, IEnumerable<string> modules)
    {
        _bundle = bundle;
        _runtime = runtime;
        _modules = modules.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>The file's text, through the JSON writer every generated JSON file goes through.</summary>
    public string Write() => JsonWriter.Document(json =>
    {
        if (_runtime is not null) json.String("set", _runtime.Set);
        json.Object("modules", modules =>
        {
            foreach (var module in _modules)
            {
                if (_bundle.Reached(module + ".js") is not { } reached) continue;
                modules.Object(module, graph =>
                {
                    graph.Strings("app", reached.Own);
                    graph.Strings("runtime", _runtime?.Closure(reached.RuntimeEntries) ?? reached.RuntimeEntries);
                });
            }
        });
    });
}
