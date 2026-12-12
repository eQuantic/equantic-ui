namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// The modules a bundle produced and what each imports statically, as bun's parser read them in the text the browser
/// parses (#2196): a chunk by the relative specifier bun wrote, a module of the runtime's set by its bare one
/// (<c>@equantic/runtime/&lt;Entry&gt;.js</c>). What the document preloads of a page's graph is read from here, so it is
/// the bundler's graph and never a second record of it.
/// </summary>
internal sealed class BundleGraph
{
    /// <summary>A bundle that produced nothing, before the first one.</summary>
    public static readonly BundleGraph Empty = new(new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal));

    private readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _imports;

    /// <summary>A graph from each module's path under the output folder, with <c>/</c> between its folders, and the
    /// specifiers it imports statically.</summary>
    public BundleGraph(IReadOnlyDictionary<string, IReadOnlyList<string>> imports) => _imports = imports;

    /// <summary>
    /// What <paramref name="module"/> reaches by static import, itself first, in the order a browser meets the imports:
    /// the bundle's own modules by their path under the output folder, and the runtime's by the file of its set the
    /// import map resolves the specifier to. The core (<c>@equantic/runtime</c>) is not among them: the page imports it
    /// whatever its graph, and the server preloads its closure for every document. Null when the bundle produced no
    /// such module.
    /// </summary>
    public ReachedModules? Reached(string module)
    {
        if (!_imports.ContainsKey(module)) return null;
        var own = new List<string>();
        var runtime = new List<string>();
        var pending = new Stack<string>([module]);
        while (pending.Count > 0)
        {
            var file = pending.Pop();
            if (own.Contains(file)) continue;
            own.Add(file);
            if (!_imports.TryGetValue(file, out var imports)) continue;
            var reached = new List<string>();
            foreach (var specifier in imports)
            {
                if (specifier.StartsWith(RuntimeModules.CoreSpecifier + "/", StringComparison.Ordinal))
                {
                    var entry = specifier[(RuntimeModules.CoreSpecifier.Length + 1)..];
                    if (!runtime.Contains(entry)) runtime.Add(entry);
                }
                else if (specifier.StartsWith("./", StringComparison.Ordinal) || specifier.StartsWith("../", StringComparison.Ordinal))
                {
                    reached.Add(Resolve(file, specifier));
                }
            }
            for (var index = reached.Count - 1; index >= 0; index--) pending.Push(reached[index]);
        }
        return new ReachedModules(own, runtime);
    }

    /// <summary>A relative specifier as the browser resolves it from the URL of the module that wrote it.</summary>
    private static string Resolve(string importer, string specifier)
    {
        var folder = importer.Contains('/') ? importer[..importer.LastIndexOf('/')].Split('/').ToList() : [];
        foreach (var segment in specifier.Split('/'))
        {
            if (segment == ".") continue;
            if (segment == "..")
            {
                if (folder.Count > 0) folder.RemoveAt(folder.Count - 1);
                continue;
            }
            folder.Add(segment);
        }
        return string.Join('/', folder);
    }
}
