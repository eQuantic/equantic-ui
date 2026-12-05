using System.Linq;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// Which get-only properties are DATA: what a value holds because it was built with it, which EqJson writes and the
/// browser has to rebuild, as against a property computed from other members, which the twin derives (#1938).
/// </summary>
internal static class StoredPropertyExtensions
{
    /// <summary>
    /// Whether a get-only property holds what a value of <paramref name="builtAs"/> was built with. Either the compiler
    /// stores it (an auto-property: in source its backing field is a member of the type, and from metadata, where a
    /// private field is not imported, its getter carries <c>[CompilerGenerated]</c>), or the widest constructor of the
    /// type being built is handed it by name and type, the match System.Text.Json makes to build an immutable value,
    /// inherited members included. <c>RadialOpacityGradient.Stops</c> is the second (<c>=&gt; _stops</c>, from
    /// its constructor's <c>stops</c>), <c>RadialExtent.Kind</c> the first (its constructor is private), and
    /// <c>OpacityGradient.Resolved</c> neither: it is computed from the stops. The WIDEST constructor, the one that
    /// builds the whole value, as a positional record's primary one does: a convenience constructor names what it
    /// derives the members from (<c>SheetSelection(SheetRange range)</c>, whose <c>Range</c> is computed from
    /// <c>Ranges</c>).
    /// <para>
    /// The constructor is the built type's, and for a type read from METADATA a public one, because an app's build
    /// reads the vocabulary from its REFERENCE assembly, which keeps what another assembly may reach and nothing else
    /// (#2073). The stops were matched to <c>OpacityGradient</c>'s own constructor, which is <c>private protected</c>:
    /// the tests, compiled against the implementation, found it, and eqc, handed <c>obj/ref</c>, did not, so a mask's
    /// stops crossed as the doubles of the wire's text. A type in source is the same source in every build, so all its
    /// constructors count. An abstract base is never built, and holds as data only what it stores.
    /// </para>
    /// </summary>
    internal static bool HoldsWhatItWasBuiltWith(this IPropertySymbol property, INamedTypeSymbol builtAs) =>
        property is { IsStatic: false, IsIndexer: false, GetMethod: not null }
        && (property.IsAutoProperty() || property.IsHandedToTheConstructorOf(builtAs));

    private static bool IsAutoProperty(this IPropertySymbol property) =>
        property.ContainingType.GetMembers().OfType<IFieldSymbol>()
            .Any(field => SymbolEqualityComparer.Default.Equals(field.AssociatedSymbol, property))
        || property.GetMethod!.GetAttributes().Any(attribute =>
            attribute.AttributeClass?.ToDisplayString() == "System.Runtime.CompilerServices.CompilerGeneratedAttribute");

    private static bool IsHandedToTheConstructorOf(this IPropertySymbol property, INamedTypeSymbol builtAs) =>
        !builtAs.IsAbstract
        && builtAs.InstanceConstructors
            .Where(constructor => (constructor.DeclaredAccessibility == Accessibility.Public
                    || builtAs.Locations.Any(location => location.IsInSource))
                && !(constructor.Parameters.Length == 1
                    && SymbolEqualityComparer.Default.Equals(constructor.Parameters[0].Type, builtAs)))
            .OrderByDescending(constructor => constructor.Parameters.Length)
            .FirstOrDefault()?.Parameters.Any(parameter =>
                string.Equals(parameter.Name, property.Name, System.StringComparison.OrdinalIgnoreCase)
                && SymbolEqualityComparer.Default.Equals(parameter.Type, property.Type)) == true;
}
