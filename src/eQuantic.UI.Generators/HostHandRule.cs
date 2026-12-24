using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Generators;

/// <summary>
/// What a component may hold that is no data: an object each side makes for itself, a hand of the host.
///
/// <para>
/// The navigator a context hands out moves the page it stands in, a form's controller holds what was typed and the
/// callbacks of its fields, a node of the tree is what the page builds: the server's says nothing to the browser, which
/// has its own. One crossed all the same, as the public properties the serializer writes, and came back as an object
/// with none of what it works with. A page that kept its navigator in a field did not start at all, since the browser's
/// is one object and no class (#2771).
/// </para>
/// <para>
/// It is told by what the type declares, so a class the SDK gains is told with no list to keep: a record or a struct is
/// data, and so is a class of the SDK's anyone can fill in or build from what it answers, whose methods, if it has any,
/// only read it (a parsed <c>MarkdownBlock</c>, an <c>HtmlStyle</c>). Every other class of the SDK's is a hand, and so
/// is an app's class that derives from one: a component, a focus node. The private state that makes one a hand is not
/// seen by the compilation this is asked of, which reads a referenced assembly's public members alone:
/// <c>HostHandTests</c> reads it by reflection and holds the answer to it, for every class the SDK ships.
/// </para>
/// <para>
/// A class or a record of the app's own, and a library's, is data, as it always was, unless a member the wire writes
/// always holds a hand: a copy of <c>record Entry(string Title, VisualNode Icon)</c> would carry a title and no icon.
/// </para>
/// </summary>
internal static class HostHandRule
{
    /// <summary>The metadata every assembly the SDK ships carries (<c>Directory.Build.targets</c>).</summary>
    private const string Surface = "eQuantic.Surface";

    /// <summary>Whether a value of <paramref name="type"/> stays with the side that made it.</summary>
    public static bool IsHand(ITypeSymbol? type) => HandIn(type) is not null;

    /// <summary>
    /// The hand a value of <paramref name="type"/> is or always brings with it: a list, a set, a dictionary, an array or
    /// a tuple of them, and a class or a record that answers one in a member the wire writes. Null for data.
    /// </summary>
    public static ITypeSymbol? HandIn(ITypeSymbol? type) => HandIn(type, new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default));

    private static ITypeSymbol? HandIn(ITypeSymbol? asked, HashSet<ITypeSymbol> seen)
    {
        if (asked is IArrayTypeSymbol array) return HandIn(array.ElementType, seen);
        if (asked is not INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface } named) return null;
        if (named.IsTupleType) return First(named.TupleElements.Select(element => element.Type));
        if (BoundaryShape.IsPlatform(named)) return First(named.TypeArguments);

        for (var at = named; at is not null && !BoundaryShape.IsPlatform(at); at = at.BaseType)
            if (IsOfTheSdk(at) && !IsData(at)) return named;

        // An interface says nothing of what stands behind it, and a type that holds itself was asked already.
        if (named.TypeKind == TypeKind.Interface || !seen.Add(named)) return null;
        var type = named;
        for (; !BoundaryShape.IsPlatform(type); type = type.BaseType!)
            if (First(type.GetMembers().Where(WireMember.IsWritten).Select(AlwaysHeld)) is { } held) return held;
        // A list of the app's own is written as the list it derives from.
        return HandIn(type, seen);

        ITypeSymbol? First(IEnumerable<ITypeSymbol?> types) => types.Select(held => HandIn(held, seen)).FirstOrDefault(held => held is not null);
    }

    /// <summary>What a member holds whenever its type is made. One that may hold nothing says nothing of the value, which
    /// is whole without it.</summary>
    private static ITypeSymbol? AlwaysHeld(ISymbol member) => member switch
    {
        IPropertySymbol { NullableAnnotation: NullableAnnotation.NotAnnotated } property => property.Type,
        IFieldSymbol { NullableAnnotation: NullableAnnotation.NotAnnotated } field => field.Type,
        _ => null,
    };

    private static bool IsOfTheSdk(INamedTypeSymbol type) =>
        type.ContainingAssembly?.GetAttributes().Any(attribute =>
            attribute.AttributeClass?.Name == "AssemblyMetadataAttribute"
            && attribute.ConstructorArguments.Length == 2
            && attribute.ConstructorArguments[0].Value as string == Surface) == true;

    private static bool IsData(INamedTypeSymbol type) =>
        type.TypeKind != TypeKind.Class || type.IsRecord || (!type.IsAbstract && OnlyRead(type) && CanBeMade(type));

    /// <summary>Whether nothing its public members do changes it: each method takes nothing and answers something, and
    /// it raises no event.</summary>
    private static bool OnlyRead(INamedTypeSymbol type)
    {
        for (var at = type; at is not null && !BoundaryShape.IsPlatform(at); at = at.BaseType)
            foreach (var member in at.GetMembers())
            {
                if (member.IsStatic || member.DeclaredAccessibility != Accessibility.Public) continue;
                if (member is IEventSymbol) return false;
                if (member is IMethodSymbol { MethodKind: MethodKind.Ordinary, IsOverride: false } method
                    && (method.ReturnsVoid || method.Parameters.Length > 0))
                    return false;
            }
        return true;
    }

    /// <summary>
    /// Whether what it answers is enough to make another: it is made with nothing and filled in through a public
    /// property, or built from parameters it answers again under their names. One made with nothing that nothing fills
    /// in is an identity, as a <c>GlobalKey</c> is, whatever it answers for a reader.
    /// </summary>
    private static bool CanBeMade(INamedTypeSymbol type)
    {
        var properties = type.GetMembers().OfType<IPropertySymbol>()
            .Where(property => property is { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public, GetMethod: not null })
            .ToList();
        return type.InstanceConstructors.Any(constructor => constructor.DeclaredAccessibility == Accessibility.Public
            && (constructor.Parameters.All(parameter => parameter.IsOptional)
                ? properties.Any(property => property.SetMethod?.DeclaredAccessibility == Accessibility.Public)
                : constructor.Parameters.All(parameter => properties.Any(property =>
                    string.Equals(property.Name, parameter.Name, System.StringComparison.OrdinalIgnoreCase)
                    && SymbolEqualityComparer.Default.Equals(property.Type, parameter.Type)))));
    }
}
