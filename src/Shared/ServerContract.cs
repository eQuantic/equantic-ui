using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI;

/// <summary>
/// What stays on the server by its contract: a method that implements an interface's marked <c>[ServerOnly]</c>.
/// <para>
/// A contract the SERVER calls says it once, and whoever implements it stays there. A page's
/// <c>ConfigureMetadata(SeoBuilder)</c> and <c>ConfigureAssets(AssetBuilder)</c> run while the server writes the
/// document, and each crossed with everything its body named, code no browser calls, until the build asked the builders
/// for a twin the runtime does not have and refused every page that states its title (#2552).
/// </para>
/// <para>
/// The class that writes the method need not be the one that names the contract: a base with a
/// <c>ConfigureMetadata</c> of its own fulfils it for the page that says <c>IHandleMetadata</c>, and an interface may
/// fulfil it by default. A method marked <c>[ServerAction]</c> says itself what it is, and its mark stands.
/// </para>
/// <para>
/// Two assemblies that cannot reference each other have to answer this identically. eqc leaves such a method out of the
/// twin, and the source generator decides what of a server's value the browser reads: one that read the method's body
/// refused a page whose <c>PrefetchAsync</c> hands the value to a service.
/// </para>
/// </summary>
internal static class ServerContract
{
    /// <summary>Whether <paramref name="symbol"/> is marked <c>[ServerOnly]</c> itself: by the attribute's full name, or by
    /// the name as written where it binds to an error type, a compilation that does not reference it.</summary>
    public static bool IsMarked(ISymbol symbol) =>
        symbol.GetAttributes().Any(attribute => attribute.AttributeClass?.Name is "ServerOnly" or "ServerOnlyAttribute");

    /// <summary>Whether <paramref name="method"/>, or a method it overrides, implements an interface's method marked
    /// <c>[ServerOnly]</c>, for the type that declares it or, in source, for one that inherits it.</summary>
    public static bool IsFulfilledBy(IMethodSymbol method)
    {
        if (method.IsStatic || method.MethodKind is not (MethodKind.Ordinary or MethodKind.ExplicitInterfaceImplementation)) return false;
        if (method.ExplicitInterfaceImplementations.Any(IsMarked)) return true;
        if (method.GetAttributes().Any(attribute => attribute.AttributeClass?.Name is "ServerAction" or "ServerActionAttribute")) return false;
        for (var at = method.OriginalDefinition; at is not null; at = at.OverriddenMethod?.OriginalDefinition)
            if (at.ContainingType is { TypeKind: TypeKind.Class or TypeKind.Struct } type
                && Implementations.GetValue(ReadWith(type), ImplementationsIn).Contains(at))
                return true;
        return false;
    }

    /// <summary>What is read to know who implements a method of <paramref name="type"/>: every type its assembly declares,
    /// where it is source, since a page of it may name the contract its base fulfils, and the type itself in a library,
    /// whose own build read the rest.</summary>
    private static ISymbol ReadWith(INamedTypeSymbol type) => type.ContainingAssembly is ISourceAssemblySymbol source ? source : type;

    /// <summary>The methods that implement a <c>[ServerOnly]</c> one of an interface, by what was read
    /// (<see cref="ReadWith"/>), once each.</summary>
    private static readonly ConditionalWeakTable<ISymbol, HashSet<ISymbol>> Implementations = new();

    private static HashSet<ISymbol> ImplementationsIn(ISymbol read)
    {
        var implementations = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var marked = new Dictionary<INamedTypeSymbol, List<IMethodSymbol>>(SymbolEqualityComparer.Default);
        foreach (var type in read is IAssemblySymbol assembly ? TypesOf(assembly.GlobalNamespace) : [(INamedTypeSymbol)read])
        {
            if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct)) continue;
            foreach (var contract in type.AllInterfaces)
            {
                if (!marked.TryGetValue(contract, out var members))
                    marked[contract] = members = BoundaryShape.IsPlatform(contract)
                        ? []
                        : contract.GetMembers().OfType<IMethodSymbol>().Where(IsMarked).ToList();
                foreach (var member in members)
                    if (type.FindImplementationForInterfaceMember(member)?.OriginalDefinition is { } implementation)
                        implementations.Add(implementation);
            }
        }
        return implementations;
    }

    private static IEnumerable<INamedTypeSymbol> TypesOf(INamespaceOrTypeSymbol container)
    {
        foreach (var member in container.GetMembers())
        {
            if (member is INamedTypeSymbol type) yield return type;
            if (member is not INamespaceOrTypeSymbol inner) continue;
            foreach (var nested in TypesOf(inner)) yield return nested;
        }
    }
}
