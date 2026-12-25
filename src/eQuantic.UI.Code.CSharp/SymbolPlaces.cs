using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FindSymbols;

namespace eQuantic.UI.Code.CSharp;

/// <summary>Where what stands at a position is written, typed, implemented and used, over the whole project.</summary>
internal static class SymbolPlaces
{
    public static async Task<IReadOnlyList<CodeLocation>> DefinitionsAsync(Document read, int at, CodeDefinitionKind kind, CancellationToken cancellation)
    {
        // C# has one place for both, and an editor told so asks for the definition.
        if (kind == CodeDefinitionKind.Declaration) return [];
        if (await SymbolFinder.FindSymbolAtPositionAsync(read, at, cancellation).ConfigureAwait(false) is not { } symbol) return [];
        // The name a file gives a type stands for the type.
        if (symbol is IAliasSymbol { Target: var target } && target.Locations.Any(location => location.IsInSource)) symbol = target;
        IEnumerable<ISymbol> found = kind switch
        {
            CodeDefinitionKind.TypeDefinition => TypesOf(symbol),
            CodeDefinitionKind.Implementation => await ImplementationsAsync(symbol, read.Project.Solution, cancellation).ConfigureAwait(false),
            _ => [symbol],
        };
        return await new FilePlaces(read).OfAsync(found.SelectMany(Declarations), cancellation).ConfigureAwait(false);
    }

    public static async Task<IReadOnlyList<CodeLocation>> ReferencesAsync(Document read, int at, CancellationToken cancellation)
    {
        if (await SymbolFinder.FindSymbolAtPositionAsync(read, at, cancellation).ConfigureAwait(false) is not { } symbol) return [];
        var found = await SymbolFinder.FindReferencesAsync(symbol, read.Project.Solution, cancellation).ConfigureAwait(false);
        var places = new List<Location>(Declarations(symbol));
        foreach (var each in found)
        {
            places.AddRange(Declarations(each.Definition));
            places.AddRange(each.Locations.Select(place => place.Location));
        }
        return await new FilePlaces(read).OfAsync(places, cancellation).ConfigureAwait(false);
    }

    /// <summary>Every place <paramref name="symbol"/> is written: each part of a partial type, and both of a partial member.</summary>
    private static IEnumerable<Location> Declarations(ISymbol symbol)
    {
        ISymbol? other = symbol switch
        {
            IMethodSymbol method => (method.ReducedFrom ?? method) is var whole ? whole.PartialImplementationPart ?? whole.PartialDefinitionPart : null,
            IPropertySymbol property => property.PartialImplementationPart ?? property.PartialDefinitionPart,
            IEventSymbol happening => happening.PartialImplementationPart ?? happening.PartialDefinitionPart,
            _ => null,
        };
        return other is null ? symbol.Locations : symbol.Locations.Concat(other.Locations);
    }

    /// <summary>The type of what <paramref name="symbol"/> is, or, for a collection or a task of the framework, the types it is
    /// of.</summary>
    private static IEnumerable<ISymbol> TypesOf(ISymbol symbol)
    {
        var type = symbol switch
        {
            ILocalSymbol local => local.Type,
            IParameterSymbol parameter => parameter.Type,
            IFieldSymbol field => field.Type,
            IPropertySymbol property => property.Type,
            IEventSymbol happening => happening.Type,
            IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => constructor.ContainingType,
            IMethodSymbol method => method.ReturnType,
            IDiscardSymbol discard => discard.Type,
            ITypeSymbol itself => itself,
            _ => null,
        };
        return type is null ? [] : InSource(type);
    }

    private static IEnumerable<ISymbol> InSource(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => InSource(array.ElementType),
        IPointerTypeSymbol pointer => InSource(pointer.PointedAtType),
        INamedTypeSymbol named when !named.Locations.Any(location => location.IsInSource) || named.IsTupleType => named.TypeArguments.SelectMany(InSource),
        _ => [type],
    };

    /// <summary>What <paramref name="symbol"/> is when it runs: what implements an interface or its member, what derives from a class,
    /// what overrides a member, and the class or the member itself unless it has no body of its own.</summary>
    private static async Task<IEnumerable<ISymbol>> ImplementationsAsync(ISymbol symbol, Solution solution, CancellationToken cancellation)
    {
        if (symbol is INamedTypeSymbol { TypeKind: TypeKind.Class } type)
            return (await SymbolFinder.FindDerivedClassesAsync(type, solution, cancellationToken: cancellation).ConfigureAwait(false)).Prepend(type);
        if (symbol is INamedTypeSymbol { TypeKind: TypeKind.Interface })
            return await SymbolFinder.FindImplementationsAsync(symbol, solution, cancellationToken: cancellation).ConfigureAwait(false);

        var found = new List<ISymbol> { symbol };
        if (symbol.ContainingType?.TypeKind == TypeKind.Interface)
            found.AddRange(await SymbolFinder.FindImplementationsAsync(symbol, solution, cancellationToken: cancellation).ConfigureAwait(false));
        foreach (var each in found.Where(each => each.IsVirtual || each.IsAbstract || each.IsOverride).ToList())
            found.AddRange(await SymbolFinder.FindOverridesAsync(each, solution, cancellationToken: cancellation).ConfigureAwait(false));
        return found.Where(each => !each.IsAbstract);
    }
}
