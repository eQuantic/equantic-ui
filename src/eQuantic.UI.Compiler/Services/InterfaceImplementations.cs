using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// The methods a call through an interface may run, among the types the sources declare: what
/// <c>IRouter router = …; router.Route&lt;Home&gt;(…)</c> reaches (<see cref="PageRoutes"/>). Read once, and only for an app
/// that routes a page through an interface.
/// </summary>
internal sealed class InterfaceImplementations(
    IReadOnlyList<(Compilation Compilation, SyntaxTree Tree)> sources, Func<Compilation, SyntaxTree, SemanticModel> modelOf)
{
    private readonly Dictionary<string, HashSet<string>> _byMethod = new(StringComparer.Ordinal);
    private List<INamedTypeSymbol>? _types;

    /// <summary>What implements <paramref name="method"/>, each by <see cref="PageRoutes.IdentityOf(IMethodSymbol)"/>, and
    /// nothing where it is no interface's.</summary>
    public IReadOnlyCollection<string> Of(IMethodSymbol method)
    {
        if (method.ContainingType is not { TypeKind: TypeKind.Interface } contract) return [];
        var called = PageRoutes.IdentityOf(method);
        if (_byMethod.TryGetValue(called, out var known)) return known;

        var declaring = PageRoutes.IdentityOf(contract);
        var found = new HashSet<string>(StringComparer.Ordinal);
        foreach (var type in _types ??= Declared())
            // The interface as this type implements it, from the compilation the type is of.
            foreach (var implemented in type.AllInterfaces.Where(implemented => PageRoutes.IdentityOf(implemented) == declaring))
                foreach (var slot in implemented.GetMembers(method.Name).OfType<IMethodSymbol>().Where(slot => PageRoutes.IdentityOf(slot) == called))
                    if (type.FindImplementationForInterfaceMember(slot) is IMethodSymbol implementation)
                        found.Add(PageRoutes.IdentityOf(implementation));
        return _byMethod[called] = found;
    }

    private List<INamedTypeSymbol> Declared() =>
    [
        .. sources.SelectMany(source => source.Tree.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>()
            .Select(declaration => modelOf(source.Compilation, source.Tree).GetDeclaredSymbol(declaration)).OfType<INamedTypeSymbol>()),
    ];
}
