using System.Text.Json;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// What the runtime's set holds and where, as the build that wrote the set recorded it
/// (<c>runtime.modules.json</c>, #2196): the names the core exports, and for every other name the entry that does.
/// eqc reads it where it decides what a module imports of the runtime: a name the core exports comes from
/// <c>@equantic/runtime</c>, and a name an entry exports comes from <c>@equantic/runtime/&lt;Entry&gt;.js</c>, the file the import map's prefix resolves it to.
/// <para>
/// The specifiers are web-only plumbing no developer reads or writes. The manifest is written from the bundler's graph,
/// never by hand, so it cannot disagree with the files the set serves.
/// </para>
/// </summary>
public sealed class RuntimeModules
{
    /// <summary>The bare name the core is imported by, which the page's import map resolves.</summary>
    internal const string CoreSpecifier = "@equantic/runtime";

    private readonly HashSet<string> _core;
    private readonly Dictionary<string, string> _entries;
    private readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _imports;
    private readonly Dictionary<string, string> _capabilities;

    /// <summary>A manifest from what it holds.</summary>
    /// <param name="set">The hash of the set's files, which names the folder the server serves it under.</param>
    /// <param name="core">The names the core exports.</param>
    /// <param name="entries">Each name an entry exports, mapped to that entry.</param>
    /// <param name="imports">Each module of the set, by its path in the set's folder, and the modules of the set it imports
    /// statically, by theirs: the bundler's graph of the set, which a page's graph follows into it.</param>
    /// <param name="capabilities">What a browser can do: each interface of the SDK a browser answers, by its simple name, and
    /// the class of the set that answers it.</param>
    public RuntimeModules(string set, IEnumerable<string> core, IReadOnlyDictionary<string, string> entries,
        IReadOnlyDictionary<string, IReadOnlyList<string>> imports, IReadOnlyDictionary<string, string> capabilities)
    {
        Set = set;
        _core = new HashSet<string>(core, StringComparer.Ordinal);
        _entries = new Dictionary<string, string>(entries, StringComparer.Ordinal);
        _imports = imports;
        _capabilities = new Dictionary<string, string>(capabilities, StringComparer.Ordinal);
    }

    /// <summary>The set's hash.</summary>
    public string Set { get; }

    /// <summary>What a browser can do (#2340): each interface of the SDK it answers, by its simple name, and the class of the
    /// set that answers it, which a page that asks for the interface builds and imports.</summary>
    public IReadOnlyDictionary<string, string> Capabilities => _capabilities;

    /// <summary>The manifest the file at <paramref name="path"/> holds.</summary>
    /// <exception cref="IOException">The file cannot be read.</exception>
    /// <exception cref="JsonException">The file is not a manifest.</exception>
    public static RuntimeModules Read(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        var entries = root.GetProperty("entries").EnumerateObject()
            .ToDictionary(entry => entry.Name, entry => entry.Value.GetString()!, StringComparer.Ordinal);
        var imports = root.GetProperty("imports").EnumerateObject()
            .ToDictionary(module => module.Name,
                module => (IReadOnlyList<string>)module.Value.EnumerateArray().Select(file => file.GetString()!).ToList(),
                StringComparer.Ordinal);
        return new RuntimeModules(
            root.GetProperty("set").GetString()!,
            root.GetProperty("core").EnumerateArray().Select(name => name.GetString()!),
            entries,
            imports,
            root.GetProperty("capabilities").EnumerateObject()
                .ToDictionary(capability => capability.Name, capability => capability.Value.GetString()!, StringComparer.Ordinal));
    }

    /// <summary>
    /// The modules of the set <paramref name="files"/> reach by static import, each of them first, in the order a browser
    /// meets the imports: what a page that imports them downloads of the set.
    /// </summary>
    internal IReadOnlyList<string> Closure(IEnumerable<string> files)
    {
        var seen = new List<string>();
        var pending = new Stack<string>(files.Reverse());
        while (pending.Count > 0)
        {
            var file = pending.Pop();
            if (seen.Contains(file)) continue;
            seen.Add(file);
            if (_imports.TryGetValue(file, out var imports))
                foreach (var import in imports.Reverse()) pending.Push(import);
        }
        return seen;
    }

    /// <summary>
    /// The module a name is imported from, or null when the set holds it in neither place. The core answers first: a
    /// name both hold (an interface's twin, which the engine's entry carries as a type and the core as the value its
    /// defaults ride on) is the core's.
    /// </summary>
    public string? SpecifierOf(string name) =>
        _core.Contains(name) ? CoreSpecifier
        : _entries.TryGetValue(name, out var entry) ? $"{CoreSpecifier}/{entry}.js"
        : null;
}
