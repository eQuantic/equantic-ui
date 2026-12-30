using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// A type's name as .NET's <c>Type.ToString()</c> writes it — <c>System.Comparison`1[System.Int32]</c>,
/// <c>App.Outer+Inner</c>, <c>System.Int32[]</c> — for a message .NET writes with a runtime type in it,
/// which the browser has no reflection to ask.
/// </summary>
internal static class ReflectionName
{
    internal static string Of(ITypeSymbol? type)
    {
        switch (type)
        {
            case null:
                return "";
            case IArrayTypeSymbol array:
                return $"{Of(array.ElementType)}[{new string(',', array.Rank - 1)}]";
            case ITypeParameterSymbol parameter:
                return parameter.Name;
            // What `dynamic` is once it runs.
            case IDynamicTypeSymbol:
                return "System.Object";
            case INamedTypeSymbol named:
            {
                var name = named.MetadataName;
                // A type inside a generic one is closed over its arguments too, which .NET writes first: Outer`1+Inner[System.Int32].
                IEnumerable<ITypeSymbol> closedOver = named.TypeArguments;
                for (var outer = named.ContainingType; outer is not null; outer = outer.ContainingType)
                {
                    name = $"{outer.MetadataName}+{name}";
                    closedOver = outer.TypeArguments.Concat(closedOver);
                }
                var space = named.ContainingNamespace is { IsGlobalNamespace: false } ns ? ns.ToDisplayString() + "." : "";
                var arguments = closedOver.Any() && !named.IsUnboundGenericType
                    ? $"[{string.Join(",", closedOver.Select(Of))}]"
                    : "";
                return space + name + arguments;
            }
            default:
                return type.ToDisplayString();
        }
    }

    /// <summary>Whether <see cref="Of"/> writes the name of the type a value has at run time: nothing in the static one is a type
    /// parameter, whose argument the browser does not carry, an anonymous type, whose name C# makes up, or a type that did not
    /// bind.</summary>
    internal static bool IsKnown(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => IsKnown(array.ElementType),
        IDynamicTypeSymbol => true,
        INamedTypeSymbol { IsAnonymousType: true } or INamedTypeSymbol { TypeKind: TypeKind.Error } => false,
        INamedTypeSymbol named => named.TypeArguments.All(IsKnown) && (named.ContainingType is not { } outer || IsKnown(outer)),
        _ => false,
    };
}
