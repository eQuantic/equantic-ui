using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Where a module imports the names the runtime provides from (#2196): the one decision every import of the runtime
/// goes through, so the four shapes of module eqc writes (a component, a record, an interface, a class) cannot say it
/// four ways. A build handed no manifest has one runtime module, <c>@equantic/runtime</c>, and writes the import it
/// always wrote. A build handed the runtime's manifest imports each name from the module that exports it, and a name of
/// a twin the runtime transpiles that the manifest lacks is refused there, with the type's name, since the bundle holds
/// no export of it and the page would fail at load.
/// </summary>
internal sealed class RuntimeImports
{
    private readonly Func<RuntimeModules?> _modules;
    private readonly Func<Compilation?> _compilation;
    private readonly Func<IReadOnlyDictionary<string, string>> _capabilities;
    private (Compilation Compilation, HashSet<string> Names)? _twins;

    /// <summary>The router over the manifest, the compilation the names are asked of and what a browser can do, each read
    /// when asked.</summary>
    public RuntimeImports(Func<RuntimeModules?> modules, Func<Compilation?> compilation, Func<IReadOnlyDictionary<string, string>> capabilities)
    {
        _modules = modules;
        _compilation = compilation;
        _capabilities = capabilities;
    }

    /// <summary>
    /// The imports of <paramref name="names"/> from the runtime, the core's first, in the order the names came, then
    /// each entry's in the order of the entries' names. <paramref name="refuse"/> is told each name no module of the
    /// runtime's set holds. A class that answers a capability is imported under the name the module knows it by
    /// (<see cref="BrowserServices.BrowsersClass"/>).
    /// </summary>
    public IReadOnlyList<JsImport> Of(IEnumerable<string> names, Action<string> refuse)
    {
        var browsers = _capabilities().Values.Distinct(StringComparer.Ordinal).ToDictionary(BrowserServices.BrowsersClass, realization => realization, StringComparer.Ordinal);
        string Imported(string name) => browsers.TryGetValue(name, out var realization) ? $"{realization} as {name}" : name;

        var all = names.ToList();
        if (_modules() is not { } modules) return [new JsImport(all.ConvertAll(Imported), RuntimeModules.CoreSpecifier)];

        var bySpecifier = new Dictionary<string, List<string>> { [RuntimeModules.CoreSpecifier] = [] };
        foreach (var name in all)
        {
            var specifier = modules.SpecifierOf(browsers.GetValueOrDefault(name, name));
            if (specifier is null)
            {
                if (name.StartsWith(Eq.Prefix, StringComparison.Ordinal) || IsTwinOfTheRuntime(name)) refuse(name);
                specifier = RuntimeModules.CoreSpecifier;
            }
            if (!bySpecifier.TryGetValue(specifier, out var group)) bySpecifier[specifier] = group = [];
            group.Add(Imported(name));
        }
        return bySpecifier
            .Where(pair => pair.Value.Count > 0)
            .OrderBy(pair => pair.Key == RuntimeModules.CoreSpecifier ? 0 : 1)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new JsImport(pair.Value, pair.Key))
            .ToList();
    }

    /// <summary>
    /// Whether <paramref name="name"/> is the twin of a type the runtime transpiles (the engines', the libraries'): the
    /// types a manifest must hold, since each is a module of the set. A hand-written twin, a helper and a value type
    /// are the core's, and a manifest lists only what the bundler exported.
    /// </summary>
    private bool IsTwinOfTheRuntime(string name)
    {
        if (_compilation() is not { } compilation) return false;
        if (_twins is not { } known || !ReferenceEquals(known.Compilation, compilation))
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            Walk(compilation.GlobalNamespace, names);
            _twins = known = (compilation, names);
        }
        return known.Names.Contains(name);
    }

    private static void Walk(INamespaceSymbol space, HashSet<string> names)
    {
        foreach (var member in space.GetMembers())
        {
            switch (member)
            {
                case INamespaceSymbol nested when space.IsGlobalNamespace
                    ? nested.Name == "eQuantic"
                    : true:
                    Walk(nested, names);
                    break;
                case INamedTypeSymbol { DeclaredAccessibility: Accessibility.Public } type when type.IsTranspiledRuntime():
                    if (type.TypeKind is TypeKind.Class or TypeKind.Struct or TypeKind.Interface && !type.CrossesAsFunctions())
                        names.Add(type.TwinReference());
                    break;
            }
        }
    }
}
