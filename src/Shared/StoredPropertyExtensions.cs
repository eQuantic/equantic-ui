using System.Linq;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI;

/// <summary>
/// Which properties are DATA: what a value holds because it was given it, which EqJson writes and the browser has to
/// rebuild, as against a property computed from other members, which the twin derives (#1938).
///
/// <para>
/// eqc asks it for what a twin adopts from the wire, and the hydration manifest for whether a value of the app's holds a
/// hand of the host (<c>HostHandRule</c>). A <c>Badge</c> computed from a product's name is a node the browser draws for
/// itself, and says nothing against the product (#2771).
/// </para>
/// </summary>
internal static class StoredPropertyExtensions
{
    /// <summary>Whether a property holds what a value of <paramref name="builtAs"/> was given: it has a setter, or it is
    /// get-only and <see cref="HoldsWhatItWasBuiltWith"/>.</summary>
    internal static bool IsStored(this IPropertySymbol property, INamedTypeSymbol builtAs) =>
        property.SetMethod is not null || property.HoldsWhatItWasBuiltWith(builtAs);

    /// <summary>
    /// Whether a get-only property holds what a value of <paramref name="builtAs"/> was built with. Either the compiler
    /// stores it (an auto-property: in source its backing field is a member of the type, and from metadata, where a
    /// private field is not imported, its getter carries <c>[CompilerGenerated]</c>), or the widest constructor of the
    /// type being built, or of the type that declares it, is handed it by name and type, the match System.Text.Json
    /// makes to build an immutable value. <c>RadialOpacityGradient.Stops</c> is the second (<c>=&gt; _stops</c>, from
    /// its constructor's <c>stops</c>), <c>RadialExtent.Kind</c> the first (its constructor is private), and
    /// <c>OpacityGradient.Resolved</c> neither: it is computed from the stops. The WIDEST constructor, the one that
    /// builds the whole value, as a positional record's primary one does: a convenience constructor names what it
    /// derives the members from (<c>SheetSelection(SheetRange range)</c>, whose <c>Range</c> is computed from
    /// <c>Ranges</c>).
    /// <para>
    /// Only the constructors every build sees count (#2073). An app's build reads the vocabulary from its REFERENCE
    /// assembly, which keeps what another assembly may reach and nothing else: the stops were matched to
    /// <c>OpacityGradient</c>'s own constructor, which is <c>private protected</c>, and the tests, compiled against the
    /// implementation, found it where eqc, handed <c>obj/ref</c>, did not, so a mask's stops crossed as the doubles of
    /// the wire's text. A type read from metadata is matched to its public constructors, which every image keeps, and
    /// a type in source to all of its own, since source is the same in every build.
    /// </para>
    /// </summary>
    internal static bool HoldsWhatItWasBuiltWith(this IPropertySymbol property, INamedTypeSymbol builtAs) =>
        property is { IsStatic: false, IsIndexer: false, GetMethod: not null }
        && (property.IsAutoProperty() || property.IsHandedToTheConstructorOf(builtAs)
            || property.IsHandedToTheConstructorOf(property.ContainingType));

    /// <summary>Whether a property is one the compiler keeps a field for, whose accessors run no code of their own.</summary>
    internal static bool IsAutoProperty(this IPropertySymbol property) =>
        property.ContainingType.GetMembers().OfType<IFieldSymbol>()
            .Any(field => SymbolEqualityComparer.Default.Equals(field.AssociatedSymbol, property))
        || property.GetMethod is { } getter && getter.GetAttributes().Any(attribute =>
            attribute.AttributeClass?.ToDisplayString() == "System.Runtime.CompilerServices.CompilerGeneratedAttribute");

    private static bool IsHandedToTheConstructorOf(this IPropertySymbol property, INamedTypeSymbol type) =>
        type.InstanceConstructors
            .Where(constructor => (constructor.DeclaredAccessibility == Accessibility.Public
                    || type.Locations.Any(location => location.IsInSource))
                && !(constructor.Parameters.Length == 1
                    && SymbolEqualityComparer.Default.Equals(constructor.Parameters[0].Type, type)))
            .OrderByDescending(constructor => constructor.Parameters.Length)
            .FirstOrDefault()?.Parameters.Any(parameter =>
                string.Equals(parameter.Name, property.Name, System.StringComparison.OrdinalIgnoreCase)
                && SymbolEqualityComparer.Default.Equals(parameter.Type, property.Type)) == true;
}
