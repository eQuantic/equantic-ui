using System.Reflection;
using System.Text.Json;

namespace eQuantic.UI.Server;

/// <summary>
/// The runtime's set as this assembly embeds it (#2196): the core, the dev runtime and the modules the core does not
/// carry, each under one URL, <c>/_equantic/runtime/&lt;set hash&gt;/&lt;file&gt;</c>. The hash is written by the build that
/// wrote the set, from the set's files, so it changes when they do and never with an app's build: a module the page
/// imports has one URL for the life of the document, a hot reload included, and the browser keeps it forever.
/// </summary>
internal sealed class ServedRuntimeSet
{
    /// <summary>The prefix every embedded file of the set carries in the assembly's resource names.</summary>
    private const string ResourcePrefix = "eQuantic.UI.Server.runtime/";

    /// <summary>The URL folder of every set, under which the hash is the next segment.</summary>
    public const string Route = "/_equantic/runtime";

    private static readonly Lazy<ServedRuntimeSet> Embedded = new(() => Read(typeof(ServedRuntimeSet).Assembly));

    private readonly Assembly _assembly;
    private readonly HashSet<string> _files;
    private readonly HashSet<string> _devOnly;

    private ServedRuntimeSet(Assembly assembly, string hash, HashSet<string> files, HashSet<string> devOnly)
    {
        _assembly = assembly;
        Hash = hash;
        _files = files;
        _devOnly = devOnly;
    }

    /// <summary>The set this assembly embeds.</summary>
    public static ServedRuntimeSet Current => Embedded.Value;

    /// <summary>The set's hash.</summary>
    public string Hash { get; }

    /// <summary>The folder the set is served from, ending in a slash: <c>/_equantic/runtime/&lt;hash&gt;/</c>.</summary>
    public string Folder => $"{Route}/{Hash}/";

    /// <summary>The file of the runtime a page imports as <c>@equantic/runtime</c>: the core, or the core with the dev loop.</summary>
    public static string CoreFile(bool devLoop) => devLoop ? "runtime.dev.js" : "runtime.js";

    /// <summary>The embedded files, by their path under the set's folder.</summary>
    public IReadOnlyCollection<string> Files => _files;

    /// <summary>
    /// Whether the set serves <paramref name="file"/> to a request: a module or, in Development alone, its map, which
    /// carries a path and no text. A module only the dev loop reaches is served where the dev loop is, and a production
    /// server ships it in its assembly and never serves it.
    /// </summary>
    public bool Serves(string file, bool development, bool devLoop)
    {
        if (!_files.Contains(file)) return false;
        var isMap = file.EndsWith(".map", StringComparison.Ordinal);
        if (isMap && !development) return false;
        return devLoop || !_devOnly.Contains(isMap ? file[..^".map".Length] : file);
    }

    /// <summary>The bytes of <paramref name="file"/>, or null where the set holds none.</summary>
    public Stream? Open(string file) => _files.Contains(file) ? _assembly.GetManifestResourceStream(ResourcePrefix + file) : null;

    private static ServedRuntimeSet Read(Assembly assembly)
    {
        var files = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal))
            .Select(name => name[ResourcePrefix.Length..])
            .ToHashSet(StringComparer.Ordinal);
        using var manifest = assembly.GetManifestResourceStream(ResourcePrefix + "runtime.modules.json")
            ?? throw new InvalidOperationException("The runtime's set was not embedded: runtime.modules.json is missing.");
        using var document = JsonDocument.Parse(manifest);
        var root = document.RootElement;
        var production = root.GetProperty("closure").EnumerateArray().Select(file => file.GetString()!).ToHashSet(StringComparer.Ordinal);
        var devOnly = root.GetProperty("devClosure").EnumerateArray().Select(file => file.GetString()!)
            .Where(file => !production.Contains(file)).ToHashSet(StringComparer.Ordinal);
        // The manifest and the bundler's own records are not served: eqc reads the manifest from the package.
        files.Remove("runtime.modules.json");
        return new ServedRuntimeSet(assembly, root.GetProperty("set").GetString()!, files, devOnly);
    }
}
