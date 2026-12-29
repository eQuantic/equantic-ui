using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The class the app registers for a capability of the SDK's, said to the components of the library that ask for one
/// themselves (#2967): the consent banner asks for <c>IConsent</c>, the file field for <c>IUploads</c>, a Markdown page for
/// <c>ITextClipboard</c>. Their modules are the runtime's, the same bytes in every app, and each writes the browser's own class
/// beside its question, which registers it where nothing answers yet. So a module of the app that imports one of them
/// registers the app's class first, as it loads:
/// <c>$eq$services$provide('IConsent', () =&gt; new ShopConsent(), 'singleton');</c>
/// <para>
/// It is written in the module that imports the component, never in one of its own the module would import for its effect: a
/// bundler drops an import no name uses where the app's <c>package.json</c> says <c>"sideEffects": false</c>, and the browser's
/// class would answer in that app with nothing said. Which component asks for what is read from the set's manifest
/// (<see cref="RuntimeModules.AskedThrough"/>), so a component added to the library that asks for a capability is in this rule
/// the day it arrives.
/// </para>
/// </summary>
internal sealed class AppCapabilities
{
    private readonly RuntimeModules? _modules;
    private readonly ConversionContext _context;
    private readonly Func<IEnumerable<string>, IReadOnlyList<JsImport>> _runtimeImports;

    /// <param name="modules">The runtime's manifest, or null in a build handed none, whose one runtime module says nothing of
    /// what its parts ask for.</param>
    /// <param name="context">The conversion the module was written in, which carries the registrations.</param>
    /// <param name="runtimeImports">Where the runtime's names are imported from (<see cref="RuntimeImports"/>).</param>
    public AppCapabilities(RuntimeModules? modules, ConversionContext context, Func<IEnumerable<string>, IReadOnlyList<JsImport>> runtimeImports)
    {
        _modules = modules;
        _context = context;
        _runtimeImports = runtimeImports;
    }

    /// <summary><paramref name="module"/> with a registration for each capability its imports of the library ask for and the app
    /// registers a class for, and with what those registrations name imported.</summary>
    /// <param name="module">The module as its writer left it.</param>
    /// <param name="self">The name the module declares, which it never imports.</param>
    /// <param name="at">The declaration it is written from, where a diagnostic points.</param>
    public JsModule Answering(JsModule module, string self, SyntaxNode at)
    {
        if (_modules is not { } modules || _context.AppServices.Capabilities.IsEmpty) return module;
        var opening = new List<string>();
        var said = new HashSet<string>(StringComparer.Ordinal);
        // The class of one answer may bring a module of the library that asks for another.
        while (modules.AskedThrough(module.Imports.Select(import => import.From)).Where(said.Add).ToList() is { Count: > 0 } asked)
            foreach (var capability in asked)
            {
                var (registration, imports) = Written(capability, self, at);
                if (registration is null) continue;
                opening.Add(registration + ";");
                module = module with { Imports = JsImport.Merged(module.Imports, imports) };
            }
        return opening.Count == 0 ? module : module with { Opening = opening };
    }

    /// <summary>One registration, and the imports of every name it holds: the conversion's own sets are asked for exactly these,
    /// since one of them may name already what the module never imported.</summary>
    private (string? Registration, IReadOnlyList<JsImport> Imports) Written(string capability, string self, SyntaxNode at)
    {
        HashSet<string>[] used = [_context.UsedRuntimeTypes, _context.UsedAppTypes];
        var before = used.Select(names => names.ToList()).ToList();
        foreach (var names in used) names.Clear();
        var registration = BrowserServices.AppsAnswer(capability, at, _context);
        var runtime = TypeScriptEmitter.SemanticsIn(registration ?? "").Concat(_context.UsedRuntimeTypes).Order(StringComparer.Ordinal).ToList();
        var siblings = _context.UsedAppTypes.Where(name => name != self).Order(StringComparer.Ordinal)
            .Select(name => new JsImport([name], $"./{name}")).ToList();
        foreach (var (names, kept) in used.Zip(before)) names.UnionWith(kept);
        return (registration, registration is null ? [] : [.. _runtimeImports(runtime), .. siblings]);
    }
}
