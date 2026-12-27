using System.Text.Json;
using System.Text.RegularExpressions;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The bundler's metafile of the runtime's set (#2196), read for what the core reaches: the inputs that are the static import
/// closure of the core's entry, which of them are transpiled twins, and which input two outputs carry. What is core is read
/// from the graph the build wrote, never from a list of names.
/// </summary>
internal sealed class RuntimeMetafile
{
    /// <summary>The core's entry, an input of the scratch folder the set is built from.</summary>
    private const string CoreEntry = "runtime.ts";

    /// <summary>What the core's entry is written as.</summary>
    private const string CoreOutput = "./runtime.js";

    private static readonly Regex Twin = new(@"/shared/components/([^/]+)\.ts$", RegexOptions.CultureInvariant);

    private readonly Dictionary<string, List<string>> _imports = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _carriedBy = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _outputImports = new(StringComparer.Ordinal);

    private RuntimeMetafile(JsonDocument metafile)
    {
        var root = metafile.RootElement;
        foreach (var input in root.GetProperty("inputs").EnumerateObject())
            _imports[input.Name] = input.Value.GetProperty("imports").EnumerateArray()
                .Where(import => import.GetProperty("kind").GetString() == "import-statement")
                .Select(import => import.GetProperty("path").GetString()!)
                .ToList();
        foreach (var output in root.GetProperty("outputs").EnumerateObject())
            _outputImports[output.Name] = output.Value.GetProperty("imports").EnumerateArray()
                .Where(import => import.GetProperty("kind").GetString() == "import-statement")
                .Select(import => import.GetProperty("path").GetString()!)
                .ToList();
        foreach (var output in root.GetProperty("outputs").EnumerateObject())
            foreach (var input in output.Value.GetProperty("inputs").EnumerateObject())
                if (input.Value.GetProperty("bytesInOutput").GetInt64() > 0)
                    (_carriedBy.TryGetValue(input.Name, out var outputs) ? outputs : _carriedBy[input.Name] = []).Add(output.Name);
    }

    /// <summary>The metafile in <paramref name="json"/>.</summary>
    public static RuntimeMetafile Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return new RuntimeMetafile(document);
    }

    /// <summary>
    /// The outputs of the core that are two only because of <paramref name="entries"/>: the bundler writes one output for what
    /// the same entries reach, so two whose entries differ by those alone would be one without them. Each is a request every
    /// page makes for the sake of an entry few pages import.
    /// </summary>
    public IReadOnlyList<string> CoreOutputsSplitBy(IReadOnlySet<string> entries)
    {
        IReadOnlyList<string> Closure(string output)
        {
            var seen = new List<string>();
            var pending = new Stack<string>([output]);
            while (pending.Count > 0)
            {
                var next = pending.Pop();
                if (seen.Contains(next)) continue;
                seen.Add(next);
                foreach (var import in _outputImports.GetValueOrDefault(next, [])) pending.Push(import);
            }
            return seen;
        }

        // An entry is an output of the set's own folder, and what the bundler split off is under chunks/.
        var reached = _outputImports.Keys.Where(output => !output.StartsWith("./chunks/", StringComparison.Ordinal))
            .ToDictionary(entry => entry, entry => Closure(entry).ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);
        reached.Should().ContainKey(CoreOutput, "the metafile holds the core's output");
        string Importers(string output, bool asked) => string.Join(' ', reached
            .Where(entry => entries.Contains(entry.Key) == asked && entry.Value.Contains(output))
            .Select(entry => entry.Key).Order(StringComparer.Ordinal));

        // The same entries but for those asked about, which reach one of the outputs and not another. The core's own output is
        // one of them: what it alone reached is in it, until an entry that reads it too takes it out.
        return reached[CoreOutput]
            .GroupBy(output => Importers(output, asked: false), StringComparer.Ordinal)
            .Where(group => group.Select(output => Importers(output, asked: true)).Distinct(StringComparer.Ordinal).Count() > 1)
            .Select(group => string.Join(" and ", group.Order(StringComparer.Ordinal)))
            .Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>Every input the core's entry reaches by static import, itself first.</summary>
    public IReadOnlyList<string> CoreInputs()
    {
        _imports.ContainsKey(CoreEntry).Should().BeTrue("the metafile holds the core's entry, {0}", CoreEntry);
        var seen = new List<string>();
        var pending = new Stack<string>([CoreEntry]);
        while (pending.Count > 0)
        {
            var input = pending.Pop();
            if (seen.Contains(input)) continue;
            seen.Add(input);
            if (_imports.TryGetValue(input, out var imports))
                foreach (var import in Enumerable.Reverse(imports)) pending.Push(import);
        }
        return seen;
    }

    /// <summary>
    /// How <paramref name="from"/> reaches <paramref name="to"/> by static import, the shortest way, written as the names of
    /// the modules on it, or null where it does not. A module is named as the runtime's source names it,
    /// <c>utils/format</c>, and one the set does not hold fails, since a path from nowhere would never be found.
    /// </summary>
    public string? Way(string from, string to)
    {
        string Input(string module) => _imports.Keys.SingleOrDefault(input => input.EndsWith($"/src/{module}.ts", StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"the metafile holds no module {module}");
        var target = Input(to);
        var reachedFrom = new Dictionary<string, string?>(StringComparer.Ordinal) { [Input(from)] = null };
        var pending = new Queue<string>(reachedFrom.Keys);
        while (pending.TryDequeue(out var input))
        {
            if (input == target)
            {
                var way = new Stack<string>();
                for (string? at = input; at is not null; at = reachedFrom[at]) way.Push(Path.GetFileNameWithoutExtension(at));
                return string.Join(" > ", way);
            }
            foreach (var import in _imports.GetValueOrDefault(input, []))
                if (reachedFrom.TryAdd(import, input)) pending.Enqueue(import);
        }
        return null;
    }

    /// <summary>
    /// The twins of the core that no hand-written module of the core imports, each with the modules that do import it. A twin the
    /// core reaches only through another twin the core needs is accounted for: the engine's modules import each other. A twin
    /// reached through a module under <c>shared/components/</c> that is not a twin (a barrel) is not: the barrel imports every
    /// one of them, whatever the core needs. A twin is a name <paramref name="twins"/> holds.
    /// </summary>
    public IReadOnlyList<string> TwinsTheCoreDoesNotImport(IReadOnlySet<string> twins)
    {
        var core = CoreInputs();
        bool IsTwin(string input) => Named(input) is { } name && twins.Contains(name);
        var accounted = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Queue<string>();
        void Account(string module)
        {
            foreach (var import in _imports.GetValueOrDefault(module, []))
                if (IsTwin(import) && accounted.Add(import)) pending.Enqueue(import);
        }
        foreach (var input in core.Where(input => Named(input) is null)) Account(input);
        while (pending.Count > 0) Account(pending.Dequeue());

        var problems = core.Where(input => IsTwin(input) && !accounted.Contains(input))
            .Select(input => $"{Named(input)} is in the core, and only {Importers(core, input)} import it")
            .ToList();
        problems.AddRange(core.Where(input => Named(input) is not null && !IsTwin(input))
            .Select(input => $"{Named(input)} sits among the twins and is none: a barrel, which imports every twin"));
        return problems;
    }

    /// <summary>The inputs written into two or more outputs, each with the outputs that carry it.</summary>
    public IReadOnlyList<string> InputsInTwoOutputs() =>
        _carriedBy.Where(pair => pair.Value.Count > 1)
            .Select(pair => $"{pair.Key} in {string.Join(", ", pair.Value)}").Order(StringComparer.Ordinal).ToList();

    /// <summary>The twin's name when <paramref name="input"/> is a module of <c>shared/components/</c>.</summary>
    private static string? Named(string input) => Twin.Match(input) is { Success: true } match ? match.Groups[1].Value : null;

    private string Importers(IReadOnlyList<string> core, string input) =>
        string.Join(", ", core.Where(other => _imports.GetValueOrDefault(other, []).Contains(input))
            .Select(other => Named(other) ?? Path.GetFileName(other)).Order(StringComparer.Ordinal));
}
