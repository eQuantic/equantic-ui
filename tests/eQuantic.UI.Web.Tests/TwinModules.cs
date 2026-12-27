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
/// vocabulary's own, whose twins are the core's). There is no barrel (#2196): every twin is a module of the set, and which
/// of them the core carries is what the hand-written modules of the core import, read from the bundler's metafile and
/// never from a list. A module OWNER of a deferred lowering is an entry too: the lowering of a node whose class the pages
/// that build one load.
/// </summary>
internal sealed class TwinModules
{
    private static readonly Regex RuntimeImport = new(@"^import \{ ([^}]*) \} from ""@equantic/runtime"";", RegexOptions.Multiline);
    private static readonly Regex Extends = new(@"export (?:abstract )?class \w+(?:<[^>]*>)? extends (\w+)", RegexOptions.CultureInvariant);
    private static readonly Regex OwnerPath = new(@"deferredTo\('([^']+)'\)", RegexOptions.CultureInvariant);
    private static readonly Regex ExportedClass = new(@"^export (?:abstract )?class (\w+)", RegexOptions.Multiline);
    private static readonly Regex Reexported = new(@"^export \{ ([^}]*) \} from '\./[^']+';", RegexOptions.Multiline);
    private static readonly Regex Semantic = new(@"^export \{([^}]*)\} from '\.\./([^']+)';", RegexOptions.Multiline);
    private static readonly Regex SemanticModule = new(@"^export \* as (\S+) from '\.\./([^']+)';", RegexOptions.Multiline);
    /// <summary>A module of the list, on a line of its own: a comment beside one holds an apostrophe of its own.</summary>
    private static readonly Regex QuotedModule = new(@"^\s*'([^']+)',\r?$", RegexOptions.Multiline | RegexOptions.CultureInvariant);

    private TwinModules(
        IReadOnlyDictionary<string, string> entryOf,
        IReadOnlyList<OwnerModule> owners,
        IReadOnlyList<OwnerModule> standalone,
        IReadOnlyDictionary<string, SemanticName> semantics,
        IReadOnlyList<BrowserCapability> capabilities,
        IReadOnlySet<string> typeOnly,
        IReadOnlyDictionary<string, string> bases,
        IReadOnlyList<string> aggregated)
    {
        EntryOf = entryOf;
        _bases = bases;
        Aggregated = aggregated;
        Owners = owners;
        Standalone = standalone;
        Semantics = semantics;
        Capabilities = capabilities;
        TypeOnly = typeOnly;
    }

    /// <summary>Each twin's entry.</summary>
    public IReadOnlyDictionary<string, string> EntryOf { get; }

    /// <summary>The modules that own a deferred node kind's lowering.</summary>
    public IReadOnlyList<OwnerModule> Owners { get; }

    /// <summary>The hand-written modules that are an entry of their own, which <c>standalone-modules.ts</c> names (#1131).</summary>
    public IReadOnlyList<OwnerModule> Standalone { get; }

    /// <summary>What a browser can do (#2340), each with the class that answers it, whose module is one of <see cref="Standalone"/>.</summary>
    public IReadOnlyList<BrowserCapability> Capabilities { get; }

    /// <summary>
    /// The .NET semantics a module names (<c>$eq$num$dec</c>) and the value types beside them (<c>Decimal</c>), each with the
    /// file of the runtime that declares it: what <c>semantics/&lt;domain&gt;.ts</c> re-exports (#3046).
    /// </summary>
    public IReadOnlyDictionary<string, SemanticName> Semantics { get; }

    /// <summary>Whether a hand-written module of the runtime's own holds <paramref name="name"/>, so a twin takes it from that
    /// module and not from the aggregator.</summary>
    public bool IsHandWritten(string name) => Semantics.ContainsKey(name) || OwnerOf(name) is not null;

    /// <summary>
    /// The imports of <paramref name="names"/> from the hand-written modules that hold them, from the folder of the twins. A
    /// semantic comes from the file that DECLARES it, under the name the text calls it by, and never from its domain: a domain
    /// re-exports several files, and the bundler hands whoever imports one of its names every one of them (#3046).
    /// </summary>
    public IEnumerable<string> HandWrittenImports(IReadOnlyCollection<string> names) =>
        names.Where(Semantics.ContainsKey)
            .GroupBy(name => (Semantics[name].Module, IsWhole: Semantics[name].Declared == SemanticName.Whole))
            .OrderBy(group => group.Key.Module, StringComparer.Ordinal)
            .Select(group => (group.Key.Module, Taken: group.Key.IsWhole
                ? $"* as {group.Single()}"
                : Braced(group.Order(StringComparer.Ordinal)
                    .Select(name => Semantics[name].Declared == name ? name : $"{Semantics[name].Declared} as {name}"))))
            .Concat(names.Where(name => !Semantics.ContainsKey(name))
                .Select(name => (OwnerOf(name)!.Module, Taken: Braced([name]))))
            .Select(import => $"import {import.Taken} from \"{FromTheTwins(import.Module)}\";");

    private static string Braced(IEnumerable<string> names) => $"{{ {string.Join(", ", names)} }}";

    /// <summary>The module of a lowering or of an entry of its own that exports <paramref name="name"/>. A name an import takes
    /// under another (<c>WebClock as $WebClock</c>) is the one it is exported by.</summary>
    private OwnerModule? OwnerOf(string name) =>
        Owners.Concat(Standalone).FirstOrDefault(module => module.Exports.Contains(name.Split(" as ")[0]));

    private static string FromTheTwins(string module) =>
        Path.GetRelativePath(Path.Combine("shared", "components"), module).Replace('\\', '/');

    private readonly IReadOnlyDictionary<string, string> _bases;

    /// <summary>
    /// The twins a module reads from the aggregator and not from their file, because that module is the base of their class
    /// and imports it: a class and the module of its base import each other, and ES modules evaluate a base after what it
    /// imports, so the base reading the derived class from its file would meet <c>extends</c> an <c>undefined</c> base. The
    /// aggregator re-exports them (<c>runtime-exports.ts</c>), a lazy binding the base only reads when it runs.
    /// </summary>
    public IReadOnlyList<string> Aggregated { get; }

    /// <summary>Whether <paramref name="name"/> is a class that extends <paramref name="self"/>, directly or by a chain.</summary>
    public bool ExtendsSelf(string name, string self)
    {
        for (var current = name; _bases.TryGetValue(current, out var parent); current = parent)
            if (parent == self) return true;
        return false;
    }

    /// <summary>The twins that are a type and no value: an interface's.</summary>
    public IReadOnlySet<string> TypeOnly { get; }

    /// <summary>The module that owns a deferred lowering, a path under <c>src/</c> without its extension.</summary>
    /// <param name="Module">The path (<c>shared/code-surface-node</c>).</param>
    /// <param name="Entry">The module's entry in the set.</param>
    /// <param name="Exports">The classes it exports.</param>
    internal sealed record OwnerModule(string Module, string Entry, IReadOnlyList<string> Exports);

    /// <summary>A name of the .NET semantics: the file that declares it, a path under <c>src/</c> without its extension, and
    /// the name it has there, or <see cref="Whole"/> where the name is the module itself (<c>$eq$query</c>).</summary>
    internal sealed record SemanticName(string Module, string Declared)
    {
        internal const string Whole = "*";
    }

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
        var capabilities = RuntimeTwins.BrowserCapabilities(Path.Combine(repoRoot, "src"));
        var standalone = ReadStandalone(runtimeSource, capabilities);

        var engines = RuntimeProvidedTypeScanner.VocabularyNamespaces.Where(space => space != "eQuantic.UI.Primitives").ToArray();
        var trees = compilation.SyntaxTrees.ToDictionary(tree => Path.GetFullPath(tree.FilePath), StringComparer.Ordinal);
        string? Space(string sourcePath) => trees.TryGetValue(Path.GetFullPath(sourcePath), out var tree)
            ? tree.GetRoot().DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>().FirstOrDefault()?.Name.ToString()
            : null;

        var engineOf = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var (path, result) in twins)
        {
            var space = Space(path);
            engineOf[result.ComponentName] = engines.FirstOrDefault(engine => space == engine || space?.StartsWith(engine + ".", StringComparison.Ordinal) == true);
        }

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
                && returned != name && (twins.Any(twin => twin.Result.ComponentName == returned) || owners.Any(module => module.Exports.Contains(returned))))
                entry = EntryFor(returned, depth + 1);
            else entry = name.Contains('$') ? name[..name.IndexOf('$')] : name;
            return entryOf[name] = entry;
        }
        foreach (var (_, result) in twins) EntryFor(result.ComponentName);
        foreach (var export in owners.SelectMany(owner => owner.Exports)) EntryFor(export);

        var typeOnly = twins.Where(twin => twin.Result.IsInterfaceTwin).Select(twin => twin.Result.ComponentName)
            .ToHashSet(StringComparer.Ordinal);
        var library = twins.Select(twin => twin.Result.ComponentName).ToHashSet(StringComparer.Ordinal);
        var bases = twins
            .Select(twin => (Name: twin.Result.ComponentName, Match: Extends.Match(twin.Result.TypeScript)))
            .Where(twin => twin.Match.Success && library.Contains(twin.Match.Groups[1].Value))
            .ToDictionary(twin => twin.Name, twin => twin.Match.Groups[1].Value, StringComparer.Ordinal);
        var semantics = ReadSemantics(runtimeSource);
        var shell = new TwinModules(entryOf, owners, standalone, semantics, capabilities, typeOnly, bases, []);
        var aggregated = twins
            .SelectMany(twin => ImportsOf(twin.Result.TypeScript).Where(name => library.Contains(name) && shell.ExtendsSelf(name, twin.Result.ComponentName)))
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        return new TwinModules(entryOf, owners, standalone, semantics, capabilities, typeOnly, bases, aggregated);
    }

    /// <summary>The names a twin takes from the runtime.</summary>
    private static IReadOnlyList<string> ImportsOf(string typeScript) =>
        RuntimeImport.Matches(typeScript)
            .SelectMany(match => match.Groups[1].Value.Split(", ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToArray();

    /// <summary>The classes a hand-written module exports: the ones it declares, then the ones it hands on from a leaf beside it.</summary>
    private static IReadOnlyList<string> ExportsOf(string typeScript) =>
        ExportedClass.Matches(typeScript).Select(export => export.Groups[1].Value)
            .Concat(SemanticsOf(typeScript).Select(semantic => semantic.Name))
            .Concat(Reexported.Matches(typeScript).SelectMany(export => export.Groups[1].Value
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)))
            .ToArray();

    /// <summary>
    /// The owners of a deferred lowering, and the classes each exports. The table declares the owners (<c>deferredTo</c>)
    /// and the module says what it exports.
    /// </summary>
    private static IReadOnlyList<OwnerModule> ReadOwners(string runtimeSource)
    {
        var table = File.ReadAllText(Path.Combine(runtimeSource, "shared", "lowering", "strategies.ts"));
        return OwnerPath.Matches(table).Select(match => match.Groups[1].Value).Distinct(StringComparer.Ordinal)
            .Select(module => new OwnerModule(
                module,
                Path.GetFileName(module),
                ExportsOf(File.ReadAllText(Path.Combine(runtimeSource, module + ".ts")))))
            .OrderBy(owner => owner.Module, StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>
    /// The hand-written modules that are an entry of their own, and the classes each exports: the list
    /// <c>standalone-modules.ts</c> declares, each module's entry named after its file, and the module of each capability,
    /// its entry named after the class that answers it.
    /// </summary>
    private static IReadOnlyList<OwnerModule> ReadStandalone(string runtimeSource, IReadOnlyList<BrowserCapability> capabilities)
    {
        var list = File.ReadAllText(Path.Combine(runtimeSource, "standalone-modules.ts"));
        var declaration = list[list.IndexOf("STANDALONE_MODULES", StringComparison.Ordinal)..];
        return QuotedModule.Matches(declaration[..(declaration.IndexOf(']') + 1)]).Select(match => match.Groups[1].Value)
            // A domain's entry is named with its folder: `text.js` beside `Text.js` is one file on a Mac and on Windows.
            .Select(module => (Module: module, Entry: module.StartsWith("semantics/", StringComparison.Ordinal)
                ? module.Replace('/', '.') : Path.GetFileName(module)))
            .Concat(capabilities.Select(capability => (capability.Module, Entry: capability.Realization)))
            .Select(module => new OwnerModule(
                module.Module,
                module.Entry,
                ExportsOf(File.ReadAllText(Path.Combine(runtimeSource, module.Module + ".ts")))))
            .OrderBy(module => module.Module, StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>What each domain of the semantics re-exports, the core's among them.</summary>
    private static IReadOnlyDictionary<string, SemanticName> ReadSemantics(string runtimeSource) =>
        Directory.GetFiles(Path.Combine(runtimeSource, "semantics"), "*.ts")
            .Where(file => !file.EndsWith(".spec.ts", StringComparison.Ordinal))
            .SelectMany(file => SemanticsOf(File.ReadAllText(file)))
            .ToDictionary(semantic => semantic.Name, semantic => semantic.At, StringComparer.Ordinal);

    /// <summary>The names a domain re-exports, each with the file it comes from.</summary>
    private static IEnumerable<(string Name, SemanticName At)> SemanticsOf(string typeScript) =>
        Semantic.Matches(typeScript).SelectMany(export => export.Groups[1].Value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(name => name.Split(" as "))
            .Select(name => (name[^1], new SemanticName(export.Groups[2].Value, name[0]))))
            .Concat(SemanticModule.Matches(typeScript)
                .Select(export => (export.Groups[1].Value, new SemanticName(export.Groups[2].Value, SemanticName.Whole))));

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

    /// <summary>The file this set is committed in, beside the twins.</summary>
    public string ToJson()
    {
        var model = new
        {
            entries = EntryOf.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal),
            typeOnly = TypeOnly.OrderBy(name => name, StringComparer.Ordinal).ToArray(),
            aggregated = Aggregated,
            owners = Owners.Select(owner => new { module = owner.Module, entry = owner.Entry, exports = owner.Exports }).ToArray(),
            standalone = Standalone.Select(module => new { module = module.Module, entry = module.Entry, exports = module.Exports }).ToArray(),
            capabilities = Capabilities.OrderBy(capability => capability.Interface, StringComparer.Ordinal)
                .ToDictionary(capability => capability.Interface, capability => capability.Realization, StringComparer.Ordinal),
        };
        return JsonSerializer.Serialize(model, FixtureJson.Options) + "\n";
    }
}
