using System.Collections.Generic;
using System.Collections.Immutable;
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
/// data, and so is a class of the SDK's anyone can fill in or build from what it answers, whose methods, if it has any
/// the browser may call, only read it (a parsed <c>MarkdownBlock</c>, an <c>HtmlStyle</c>, an <c>UploadedFile</c>, whose
/// content only the server opens). Every other class of the SDK's is a hand, and so is an app's class that derives from
/// one: a component, a focus node. The private state that makes one a hand is not seen by the compilation this is asked
/// of, which reads a referenced assembly's public members alone: <c>HostHandTests</c> reads every class of the contract
/// whole, and holds the answer to it both ways.
/// </para>
/// <para>
/// A class or a record of the app's own, and a library's, is data, as it always was, unless a member that holds what the
/// value was given (<see cref="StoredPropertyExtensions.IsStored"/>) always holds a hand: a copy of <c>record Entry(string
/// Title, VisualNode Icon)</c> would carry a title and no icon. A <c>Badge</c> computed from the title is computed again
/// in the browser, and says nothing against the record.
/// </para>
/// </summary>
internal static class HostHandRule
{
    /// <summary>The metadata every assembly the SDK ships carries (<c>Directory.Build.targets</c>).</summary>
    private const string Surface = "eQuantic.Surface";

    /// <summary>Whether a value of <paramref name="type"/> stays with the side that made it.</summary>
    public static bool IsHand(ITypeSymbol? type) => HandIn(type) is not null;

    /// <summary>Whether <paramref name="type"/> is a hand of its own, or data with one, where a list of them is a list.</summary>
    public static bool IsHandItself(ITypeSymbol? type) => type is INamedTypeSymbol named && !BoundaryShape.IsPlatform(named) && IsHand(named);

    /// <summary>Whether <paramref name="type"/>'s name says <paramref name="held"/> already: it is one, a list, an array or
    /// a tuple of them, or a class that derives from one.</summary>
    public static bool NamesInItself(ITypeSymbol? type, ITypeSymbol? held) => type switch
    {
        IArrayTypeSymbol array => NamesInItself(array.ElementType, held),
        INamedTypeSymbol named => SymbolEqualityComparer.Default.Equals(named, held)
            || ArgumentsOf(named).Any(argument => NamesInItself(argument, held)),
        _ => false,
    };

    /// <summary>
    /// The hand a value of <paramref name="type"/> is or always brings with it: a list, a set, a dictionary, an array or
    /// a tuple of them, a type parameter held to one, and a class or a record given one. Null for data.
    /// </summary>
    public static ITypeSymbol? HandIn(ITypeSymbol? type) =>
        HandIn(type, new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default), ImmutableStack<INamedTypeSymbol>.Empty);

    /// <param name="asked">The type.</param>
    /// <param name="seen">Every type asked about so far.</param>
    /// <param name="around">The types this one was met inside of, the nearest first.</param>
    private static ITypeSymbol? HandIn(ITypeSymbol? asked, HashSet<ITypeSymbol> seen, ImmutableStack<INamedTypeSymbol> around)
    {
        if (asked is IArrayTypeSymbol array) return HandIn(array.ElementType, seen, around);
        if (asked is ITypeParameterSymbol parameter) return seen.Add(parameter) ? First(parameter.ConstraintTypes) : null;
        if (asked is not INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface } named) return null;
        if (named.IsTupleType) return First(named.TupleElements.Select(element => AlwaysHeld(element, named)));
        if (BoundaryShape.IsPlatform(named)) return First(ArgumentsOf(named));

        for (var at = named; at is not null && !BoundaryShape.IsPlatform(at); at = at.BaseType)
            if (IsOfTheSdk(at) && !IsData(at)) return named;

        // An interface says nothing of what stands behind it, and a type that holds itself was asked already.
        if (named.TypeKind == TypeKind.Interface || Grows(named, around) || !seen.Add(named)) return null;
        around = around.Push(named);
        // One whose base is not known yet, as another generator's is not, has no base here.
        var type = named;
        for (; type is not null && !BoundaryShape.IsPlatform(type); type = type.BaseType)
            if (First(type.GetMembers().Where(WireMember.IsWritten).Select(member => AlwaysHeld(member, named))) is { } held) return held;
        // A list of the app's own is written as the list it derives from.
        return HandIn(type, seen, around);

        ITypeSymbol? First(IEnumerable<ITypeSymbol?> types) =>
            types.Select(held => HandIn(held, seen, around)).FirstOrDefault(held => held is not null);
    }

    /// <summary>Whether <paramref name="type"/> is one more of a generic type that holds itself with a longer argument each
    /// time, as <c>Tree&lt;T&gt;</c> with a <c>Tree&lt;List&lt;T&gt;&gt;</c>: no end of types, where the first few say what
    /// every one holds. One met beside the others and not inside them, as nine cells of a row are, grows nothing.</summary>
    private static bool Grows(INamedTypeSymbol type, ImmutableStack<INamedTypeSymbol> around) =>
        type.IsGenericType && around.Count(one => SymbolEqualityComparer.Default.Equals(one.OriginalDefinition, type.OriginalDefinition)) >= 8;

    /// <summary>The type arguments a type is made with, those of the type it is declared in included: a dictionary's
    /// <c>Values</c> are of a type inside the dictionary's.</summary>
    private static IEnumerable<ITypeSymbol> ArgumentsOf(INamedTypeSymbol type)
    {
        for (var at = type; at is not null; at = at.ContainingType)
            foreach (var argument in at.TypeArguments) yield return argument;
    }

    /// <summary>What a member of a value of <paramref name="builtAs"/> holds whenever the value is made. One that may hold
    /// nothing says nothing of the value, which is whole without it, and neither does one computed from the others.</summary>
    private static ITypeSymbol? AlwaysHeld(ISymbol member, INamedTypeSymbol builtAs) => member switch
    {
        IPropertySymbol { NullableAnnotation: NullableAnnotation.NotAnnotated } property when property.IsStored(builtAs) => property.Type,
        IFieldSymbol { NullableAnnotation: NullableAnnotation.NotAnnotated } field => field.Type,
        _ => null,
    };

    /// <summary>Whether <paramref name="type"/> is one an assembly of the SDK's declares.</summary>
    public static bool IsOfTheSdk(INamedTypeSymbol type) =>
        type.ContainingAssembly?.GetAttributes().Any(attribute =>
            attribute.AttributeClass?.Name == "AssemblyMetadataAttribute"
            && attribute.ConstructorArguments.Length == 2
            && attribute.ConstructorArguments[0].Value as string == Surface) == true;

    private static bool IsData(INamedTypeSymbol type) =>
        type.TypeKind != TypeKind.Class || type.IsRecord || (!LeavesWorkOpen(type) && OnlyRead(type) && CanBeMade(type));

    /// <summary>Whether a member of its own is another class's to write: a node says what it is to whoever draws it, where
    /// a chart's <c>Dataset</c> is abstract with nothing left open, a name and its numbers.</summary>
    private static bool LeavesWorkOpen(INamedTypeSymbol type) => type.IsAbstract && type.GetMembers().Any(member => member.IsAbstract);

    /// <summary>Whether nothing its public members do in the browser changes it: each method takes nothing and answers
    /// something, or stays on the server, and it raises no event.</summary>
    private static bool OnlyRead(INamedTypeSymbol type)
    {
        for (var at = type; at is not null && !BoundaryShape.IsPlatform(at); at = at.BaseType)
            foreach (var member in at.GetMembers())
            {
                if (member.IsStatic || member.DeclaredAccessibility != Accessibility.Public) continue;
                if (member is IEventSymbol) return false;
                if (member is IMethodSymbol { MethodKind: MethodKind.Ordinary, IsOverride: false } method
                    && !IsServerOnly(method) && (method.ReturnsVoid || method.Parameters.Length > 0))
                    return false;
            }
        return true;
    }

    /// <summary>Whether a member says it stays on the server, with <c>[ServerOnly]</c>.</summary>
    public static bool IsServerOnly(ISymbol member) =>
        member.GetAttributes().Any(attribute => attribute.AttributeClass?.Name is "ServerOnlyAttribute" or "ServerOnly");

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
        // An abstract one is made by the class that derives from it, through a constructor it opens to every class.
        return type.InstanceConstructors.Any(constructor => (constructor.DeclaredAccessibility == Accessibility.Public
                || (type.IsAbstract && constructor.DeclaredAccessibility == Accessibility.Protected))
            && (constructor.Parameters.All(parameter => parameter.IsOptional)
                ? properties.Any(property => property.SetMethod?.DeclaredAccessibility == Accessibility.Public)
                : constructor.Parameters.All(parameter => properties.Any(property =>
                    string.Equals(property.Name, parameter.Name, System.StringComparison.OrdinalIgnoreCase)
                    && SymbolEqualityComparer.Default.Equals(property.Type, parameter.Type)))));
    }
}
