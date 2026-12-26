using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The classes of an app's source that derive from another of them, however far below it, or implement an interface of
/// it, those of the projects it references included: what a value held as the base may be instead (#2922).
/// </summary>
internal static class DerivedClasses
{
    private static readonly ConditionalWeakTable<Compilation, ILookup<ISymbol, INamedTypeSymbol>> Known = new();

    /// <summary>The concrete classes that derive from <paramref name="type"/>, or implement it.</summary>
    public static IEnumerable<INamedTypeSymbol> Of(INamedTypeSymbol type, Compilation compilation) =>
        Known.GetValue(compilation, Read)[type.OriginalDefinition];

    private static ILookup<ISymbol, INamedTypeSymbol> Read(Compilation compilation) =>
        compilation.ReferencedCompilations().Prepend(compilation)
            .SelectMany(each => each.Assembly.GlobalNamespace.TypesWithin())
            .Where(type => type is { TypeKind: TypeKind.Class, IsAbstract: false })
            .SelectMany(type => BasesOf(type).Select(below => (Base: below, Derived: type)))
            .ToLookup(pair => pair.Base, pair => pair.Derived, SymbolEqualityComparer.Default);

    private static IEnumerable<ISymbol> BasesOf(INamedTypeSymbol type)
    {
        for (var at = type.BaseType; at is not null && at.Locations.Any(location => location.IsInSource); at = at.BaseType)
            yield return at.OriginalDefinition;
        foreach (var face in type.AllInterfaces)
            if (face.Locations.Any(location => location.IsInSource)) yield return face.OriginalDefinition;
    }
}
