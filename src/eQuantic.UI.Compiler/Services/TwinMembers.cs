using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.CodeGen;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// A record's or a struct's twin, as the server asks for it when it writes a value of the type (#2357): the public members
/// its twin derives, which it computes when they are read and never adopts from what arrives, so the server leaves them out.
/// </summary>
/// <param name="Assembly">The simple name of the assembly that declares the type.</param>
/// <param name="Type">The type's full name as .NET's <c>Type.FullName</c> writes it, a generic one's definition.</param>
/// <param name="Derived">The members, by their C# names.</param>
internal sealed record TwinMembers(string Assembly, string Type, IReadOnlyList<string> Derived)
{
    /// <summary>The twin of <paramref name="type"/>, a type of the source <see cref="RecordTypeEmitter"/> writes one for.</summary>
    public static TwinMembers Of(INamedTypeSymbol type) =>
        new(type.ContainingAssembly.Name, DefaultText.FullName(type.OriginalDefinition), DerivedBy(type).ToList());

    /// <summary>
    /// What the twin computes, its bases' members included, each as the most derived type declares it. A name a derived type
    /// declares anew is that type's member alone: it hides the base's on the twin as it does in C#.
    /// </summary>
    private static IEnumerable<string> DerivedBy(INamedTypeSymbol type)
    {
        var known = new HashSet<string>(StringComparer.Ordinal);
        for (var at = type; at is not null && RecordTypeEmitter.EmitsTwin(at.OriginalDefinition); at = at.BaseType)
            foreach (var member in at.GetMembers())
                if (member is IPropertySymbol { IsIndexer: false } or IFieldSymbol { IsImplicitlyDeclared: false }
                    && member is { IsStatic: false, DeclaredAccessibility: Accessibility.Public }
                    && known.Add(TwinName.Of(member.Name))
                    && member is IPropertySymbol property && IsDerived(property, type))
                    yield return property.Name;
    }

    /// <summary>
    /// Whether the twin of <paramref name="type"/> answers <paramref name="property"/> with a getter and has no setter for it,
    /// which is what the browser leaves alone when it adopts a value's members (<c>adoptMember</c>): a property C# computes,
    /// and none it stores, builds the value with or inherits a setter of. An abstract one has no accessor on its own twin.
    /// </summary>
    private static bool IsDerived(IPropertySymbol property, INamedTypeSymbol type)
    {
        if (property is not { GetMethod: not null, IsAbstract: false } || property.IsStored(type)) return false;
        for (var overridden = property.OverriddenProperty; overridden is not null; overridden = overridden.OverriddenProperty)
            if (overridden.SetMethod is not null) return false;
        return true;
    }
}
