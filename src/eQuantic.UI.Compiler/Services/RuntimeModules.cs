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

    /// <summary>A manifest from what it holds.</summary>
    /// <param name="set">The hash of the set's files, which names the folder the server serves it under.</param>
    /// <param name="core">The names the core exports.</param>
    /// <param name="entries">Each name an entry exports, mapped to that entry.</param>
    public RuntimeModules(string set, IEnumerable<string> core, IReadOnlyDictionary<string, string> entries)
    {
        Set = set;
        _core = new HashSet<string>(core, StringComparer.Ordinal);
        _entries = new Dictionary<string, string>(entries, StringComparer.Ordinal);
    }

    /// <summary>The set's hash.</summary>
    public string Set { get; }

    /// <summary>The manifest the file at <paramref name="path"/> holds.</summary>
    /// <exception cref="IOException">The file cannot be read.</exception>
    /// <exception cref="JsonException">The file is not a manifest.</exception>
    public static RuntimeModules Read(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        var entries = root.GetProperty("entries").EnumerateObject()
            .ToDictionary(entry => entry.Name, entry => entry.Value.GetString()!, StringComparer.Ordinal);
        return new RuntimeModules(
            root.GetProperty("set").GetString()!,
            root.GetProperty("core").EnumerateArray().Select(name => name.GetString()!),
            entries);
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
