using Microsoft.CodeAnalysis;

namespace eQuantic.UI;

/// <summary>How the runtime names a type.</summary>
internal static class TypeNames
{
    /// <summary>
    /// The name the runtime gives the type's definition (<see cref="System.Type.FullName"/>): its
    /// namespace, its containing types joined by <c>+</c>, and the arity a generic one carries
    /// (<c>Shop.Grid`1</c>).
    /// </summary>
    public static string MetadataFullName(this INamedTypeSymbol type)
    {
        var name = type.MetadataName;
        for (var outer = type.ContainingType; outer is not null; outer = outer.ContainingType)
            name = outer.MetadataName + "+" + name;
        var space = type.ContainingNamespace;
        return space is null || space.IsGlobalNamespace ? name : space.ToDisplayString() + "." + name;
    }
}
