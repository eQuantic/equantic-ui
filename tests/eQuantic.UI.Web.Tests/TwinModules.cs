using System.Text.Json;
using System.Text.RegularExpressions;
using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Which module of the runtime's set each embedded twin belongs to, read from the C# the twins come from and from the
/// text eqc wrote for them (#2196). A twin's ENTRY is its own type, or its engine assembly when its namespace is an
/// engine's vocabulary namespace (<see cref="RuntimeProvidedTypeScanner.VocabularyNamespaces"/> but the visual
/// vocabulary's own, whose twins are the core's). A twin is OUT of the barrel when it is of the code editor's engine, or
/// a component of a library that imports a name that is: the family the core does not carry. A module OWNER that the
/// barrel does not re-export is out of it too: the lowering of a node whose class the pages that build one load.
/// </summary>
internal sealed class TwinModules
{
    /// <summary>The engine whose twins, and the components built on them, leave the barrel first.</summary>
    private const string CodeEngine = "eQuantic.UI.Code";

    private static readonly Regex RuntimeImport = new(@"^import \{ ([^}]*) \} from ""@equantic/runtime"";", RegexOptions.Multiline);
    private static readonly Regex OwnerPath = new(@"deferredTo\('([^']+)'\)", RegexOptions.CultureInvariant);
    private static readonly Regex ExportedClass = new(@"^export (?:abstract )?class (\w+)", RegexOptions.Multiline);

    private TwinModules(
        IReadOnlyDictionary<string, string> entryOf,
        IReadOnlySet<string> outOfBarrel,
        IReadOnlyList<OwnerModule> owners,
        IReadOnlySet<string> typeOnly)
    {
        EntryOf = entryOf;
        OutOfBarrel = outOfBarrel;
        Owners = owners;
        TypeOnly = typeOnly;
    }

    /// <summary>Each twin's entry.</summary>
    public IReadOnlyDictionary<string, string> EntryOf { get; }

    /// <summary>The twins the barrel leaves out.</summary>
    public IReadOnlySet<string> OutOfBarrel { get; }

    /// <summary>The modules that own a deferred node kind's lowering and that the barrel does not re-export.</summary>
    public IReadOnlyList<OwnerModule> Owners { get; }

    /// <summary>The twins that are a type and no value: an interface's.</summary>
    public IReadOnlySet<string> TypeOnly { get; }

    /// <summary>The module that owns a deferred lowering, a path under <c>src/</c> without its extension.</summary>
    /// <param name="Module">The path (<c>shared/code-surface-node</c>).</param>
    /// <param name="Entry">The module's entry in the set.</param>
    /// <param name="Exports">The classes it exports.</param>
    internal sealed record OwnerModule(string Module, string Entry, IReadOnlyList<string> Exports);

    /// <summary>The entry of the module of the runtime's own source that owns a lowering.</summary>
    public string OwnerImport(string name) =>
        Owners.FirstOrDefault(owner => owner.Exports.Contains(name))?.Module ?? string.Empty;

    /// <summary>
    /// Reads the answer. <paramref name="twins"/> is every embedded twin with the C# file it came from and the text
    /// eqc wrote (before the import is pointed at the runtime's own aggregator).
    /// </summary>
    public static TwinModules Read(
        string repoRoot,
        Compilation compilation,
        IReadOnlyList<(string SourcePath, CompilationResult Result)> twins)
    {
        var runtimeSource = Path.Combine(repoRoot, "src", "eQuantic.UI.Runtime", "src");
        var owners = ReadOwners(runtimeSource);

        var engines = RuntimeProvidedTypeScanner.VocabularyNamespaces.Where(space => space != "eQuantic.UI.Primitives").ToArray();
        var trees = compilation.SyntaxTrees.ToDictionary(tree => Path.GetFullPath(tree.FilePath), StringComparer.Ordinal);
        string? Space(string sourcePath) => trees.TryGetValue(Path.GetFullPath(sourcePath), out var tree)
            ? tree.GetRoot().DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>().FirstOrDefault()?.Name.ToString()
            : null;

        var engineOf = new Dictionary<string, string?>(StringComparer.Ordinal);
        var primitives = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (path, result) in twins)
        {
            var space = Space(path);
            engineOf[result.ComponentName] = engines.FirstOrDefault(engine => space == engine || space?.StartsWith(engine + ".", StringComparison.Ordinal) == true);
            if (space is not null && (space == "eQuantic.UI.Primitives" || space.StartsWith("eQuantic.UI.Primitives.", StringComparison.Ordinal)))
                primitives.Add(result.ComponentName);
        }

        var imports = twins.ToDictionary(twin => twin.Result.ComponentName, twin => ImportsOf(twin.Result.TypeScript), StringComparer.Ordinal);
        var outNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in engineOf.Where(pair => pair.Value == CodeEngine).Select(pair => pair.Key)) outNames.Add(name);
        foreach (var export in owners.SelectMany(owner => owner.Exports)) outNames.Add(export);
        var codeFamily = new HashSet<string>(outNames, StringComparer.Ordinal);
        foreach (var (name, imported) in imports.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            if (engineOf[name] is null && !primitives.Contains(name) && imported.Any(codeFamily.Contains))
                outNames.Add(name);

        var returns = ReturnTypes(compilation);
        var entryOf = new Dictionary<string, string>(StringComparer.Ordinal);
        string EntryFor(string name, int depth = 0)
        {
            if (entryOf.TryGetValue(name, out var known)) return known;
            var owner = owners.FirstOrDefault(module => module.Exports.Contains(name));
            string entry;
            if (owner is not null) entry = owner.Entry;
            else if (engineOf.GetValueOrDefault(name) is { } engine) entry = engine;
            else if (name.Contains('$') && depth < 3 && returns.TryGetValue(name, out var returned)
                && returned != name && (twins.Any(twin => twin.Result.ComponentName == returned) || owners.Any(module => module.Exports.Contains(returned)))
                && (outNames.Contains(returned) || !outNames.Contains(name)))
                entry = EntryFor(returned, depth + 1);
            else entry = name.Contains('$') ? name[..name.IndexOf('$')] : name;
            return entryOf[name] = entry;
        }
        foreach (var (_, result) in twins) EntryFor(result.ComponentName);
        foreach (var export in owners.SelectMany(owner => owner.Exports)) EntryFor(export);

        var typeOnly = twins.Where(twin => twin.Result.IsInterfaceTwin).Select(twin => twin.Result.ComponentName)
            .ToHashSet(StringComparer.Ordinal);
        var outOfBarrel = outNames.Where(name => twins.Any(twin => twin.Result.ComponentName == name)).ToHashSet(StringComparer.Ordinal);
        return new TwinModules(entryOf, outOfBarrel, owners, typeOnly);
    }

    /// <summary>The names a twin takes from the runtime.</summary>
    private static IReadOnlyList<string> ImportsOf(string typeScript) =>
        RuntimeImport.Matches(typeScript)
            .SelectMany(match => match.Groups[1].Value.Split(", ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToArray();

    /// <summary>
    /// The owners of a deferred lowering that no aggregator of the runtime re-exports, and the classes each exports. The
    /// table declares the owners (<c>deferredTo</c>), the module says what it exports, and the aggregator says whether
    /// the core reaches it.
    /// </summary>
    private static IReadOnlyList<OwnerModule> ReadOwners(string runtimeSource)
    {
        var table = File.ReadAllText(Path.Combine(runtimeSource, "shared", "lowering", "strategies.ts"));
        var aggregators = File.ReadAllText(Path.Combine(runtimeSource, "shared", "runtime-exports.ts"))
            + File.ReadAllText(Path.Combine(runtimeSource, "index.ts"));
        return OwnerPath.Matches(table).Select(match => match.Groups[1].Value).Distinct(StringComparer.Ordinal)
            .Where(module => !aggregators.Contains($"from './{Path.GetFileName(module)}'", StringComparison.Ordinal))
            .Select(module => new OwnerModule(
                module,
                Path.GetFileName(module),
                ExportedClass.Matches(File.ReadAllText(Path.Combine(runtimeSource, module + ".ts")))
                    .Select(export => export.Groups[1].Value).ToArray()))
            .OrderBy(owner => owner.Module, StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>The type each function of a static class returns, by the twin the function crosses as.</summary>
    private static Dictionary<string, string> ReturnTypes(Compilation compilation)
    {
        var answers = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var tree in compilation.SyntaxTrees)
        {
            var model = compilation.GetSemanticModel(tree);
            foreach (var method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
            {
                if (model.GetDeclaredSymbol(method) is not IMethodSymbol { IsStatic: true, ContainingType: { IsStatic: true } owner } symbol) continue;
                if (!owner.CrossesAsFunctions()) continue;
                if (symbol.ReturnType is not INamedTypeSymbol returned) continue;
                var name = $"{owner.Name}${char.ToLowerInvariant(symbol.Name[0])}{symbol.Name[1..]}";
                answers.TryAdd(name, returned.Name);
            }
        }
        return answers;
    }

    /// <summary>The file this set is committed in, beside the barrel.</summary>
    public string ToJson()
    {
        var model = new
        {
            entries = EntryOf.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal),
            outOfBarrel = OutOfBarrel.OrderBy(name => name, StringComparer.Ordinal).ToArray(),
            typeOnly = TypeOnly.OrderBy(name => name, StringComparer.Ordinal).ToArray(),
            owners = Owners.Select(owner => new { module = owner.Module, entry = owner.Entry, exports = owner.Exports }).ToArray(),
        };
        return JsonSerializer.Serialize(model, new JsonSerializerOptions { WriteIndented = true }) + "\n";
    }
}
