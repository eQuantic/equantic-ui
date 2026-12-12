using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.FileProviders;

namespace eQuantic.UI.Server;

/// <summary>
/// The graph of each page and layout module of the app, as eqc wrote it beside the bundle (<c>_equantic/modules.graph.json</c>,
/// #2196), and the modules a document preloads from it: the core's closure, then the layout's graph and the page's. Each is
/// named by the URL the browser imports it by, so the module it fetches ahead is the one it then evaluates, never a second
/// request: the page and the layout under the version the boot imports them with, a module they import under its plain path,
/// and a module of the runtime's set under the set's folder, where the import map resolves it.
/// <para>
/// An app with no graph (a build before this one, a server with no web root) preloads the core alone, and a graph written
/// against another set than the one this server embeds preloads none of the set's files it names, whose chunks this set
/// may name otherwise: the app's own modules it names are still the app's.
/// </para>
/// </summary>
internal sealed class ServedModuleGraph
{
    /// <summary>The file's path in the web root, where eqc writes it beside the bundle.</summary>
    public const string Path = "_equantic/modules.graph.json";

    /// <summary>The URL folder of the app's bundle.</summary>
    private const string AppFolder = "/_equantic/";

    private static readonly ServedModuleGraph None = new(null, new Dictionary<string, (IReadOnlyList<string>, IReadOnlyList<string>)>());

    /// <summary>The graph each web root holds, read again when its file changes: a save under hot reload writes it.</summary>
    private static readonly ConditionalWeakTable<IFileProvider, Kept> Read = new();

    private readonly string? _set;
    private readonly IReadOnlyDictionary<string, (IReadOnlyList<string> App, IReadOnlyList<string> Runtime)> _modules;

    private ServedModuleGraph(string? set, IReadOnlyDictionary<string, (IReadOnlyList<string> App, IReadOnlyList<string> Runtime)> modules)
    {
        _set = set;
        _modules = modules;
    }

    /// <summary>The graph <paramref name="files"/> holds, or one that holds nothing where there is none.</summary>
    public static ServedModuleGraph Of(IFileProvider? files)
    {
        if (files is null) return None;
        var file = files.GetFileInfo(Path);
        if (!file.Exists || file.IsDirectory) return None;
        var kept = Read.GetValue(files, _ => new Kept());
        if (kept.Current is { } current && current.Modified == file.LastModified && current.Length == file.Length) return current.Graph;
        try
        {
            var graph = Parse(file);
            kept.Current = new Snapshot(file.LastModified, file.Length, graph);
            return graph;
        }
        catch (Exception ex) when (ex is JsonException or IOException or KeyNotFoundException or InvalidOperationException)
        {
            // A file eqc is writing as a save lands, read halfway: this document preloads the core, and the next reads it whole.
            return None;
        }
    }

    /// <summary>
    /// The URLs a document preloads, in the order the browser meets them and each once: the core's closure, the layout's
    /// graph and the page's.
    /// </summary>
    /// <param name="set">The runtime's set this server serves.</param>
    /// <param name="devLoop">Whether the page imports the dev runtime in place of the core.</param>
    /// <param name="version">The version the boot imports the page and the layout with (<c>?v=</c>).</param>
    /// <param name="roots">The layout's module and the page's, the ones the boot imports, by name; null where there is none.</param>
    public IReadOnlyList<string> Preloads(ServedRuntimeSet set, bool devLoop, string version, params string?[] roots)
    {
        var urls = new List<string>();
        void Add(string url)
        {
            if (!urls.Contains(url)) urls.Add(url);
        }

        foreach (var file in set.CoreClosure(devLoop)) Add(set.Folder + file);
        foreach (var root in roots)
        {
            if (root is null || !_modules.TryGetValue(root, out var graph)) continue;
            // The module the boot imports first, under its version, then what it imports, under the path the import names.
            for (var index = 0; index < graph.App.Count; index++)
                Add(index == 0 ? $"{AppFolder}{graph.App[index]}?v={version}" : AppFolder + graph.App[index]);
            if (_set != set.Hash) continue;
            foreach (var file in graph.Runtime) Add(set.Folder + file);
        }
        return urls;
    }

    private static ServedModuleGraph Parse(IFileInfo file)
    {
        using var stream = file.CreateReadStream();
        using var document = JsonDocument.Parse(stream);
        var root = document.RootElement;
        var modules = root.GetProperty("modules").EnumerateObject().ToDictionary(
            module => module.Name,
            module => ((IReadOnlyList<string>)Files(module.Value.GetProperty("app")), (IReadOnlyList<string>)Files(module.Value.GetProperty("runtime"))),
            StringComparer.Ordinal);
        return new ServedModuleGraph(root.TryGetProperty("set", out var set) ? set.GetString() : null, modules);
    }

    private static List<string> Files(JsonElement array) => array.EnumerateArray().Select(file => file.GetString()!).ToList();

    /// <summary>The last graph read of one web root.</summary>
    private sealed class Kept
    {
        public volatile Snapshot? Current;
    }

    /// <summary>A graph, with the time and the length of the file it was read from.</summary>
    private sealed record Snapshot(DateTimeOffset Modified, long Length, ServedModuleGraph Graph);
}
