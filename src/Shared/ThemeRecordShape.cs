using Microsoft.CodeAnalysis;

namespace eQuantic.UI;

/// <summary>
/// Whether a type can be one of a theme's own values (<c>ThemeValues</c>, #2464): a record of data, which the
/// server writes in the theme's JSON and the browser revives by the record's hydration spec, and which Photon
/// reads as it is. A record holds tokens, type styles, families, distances, insets, shadows, motion, numbers,
/// flags, strings, enums, and lists and records of them; a delegate, a node, a service or any type whose form
/// only the run knows has no form on the wire.
/// <para>
/// Decided from the shape of the type, never from a list of names: a record or a struct is data when every
/// member the wire writes is (the public instance properties System.Text.Json writes), the numbers, the flags,
/// the strings and the enums are, and a collection is when its elements are. The vocabulary's own values
/// (<c>ColorToken</c>, <c>TypeStyle</c>, <c>FontFamily</c>, <c>EdgeInsets</c>…) pass because they are records of
/// those, and a node or a component does not because it is a class.
/// </para>
/// <para>
/// Two assemblies that cannot reference each other ask it: the analyzer both SDKs carry (EQ3108), so a record a
/// native app declares is refused where a web app's would be, and eqc where it lowers a read (EQ2020), so a
/// record the analyzer did not see (a referenced project's) is still refused before the browser meets it.
/// </para>
/// </summary>
internal static class ThemeRecordShape
{
    /// <summary>
    /// Why <paramref name="record"/> cannot be a theme's value, or null when it can: the member that has no form
    /// on the wire, as a path from the record (<c>Nested.Pick</c>), empty when the type itself is refused, and
    /// what that member, or the type, is.
    /// </summary>
    public static (string Member, string Why)? Refusal(ITypeSymbol record)
    {
        if (record is INamedTypeSymbol { TypeKind: TypeKind.Struct })
            return (string.Empty, $"'{record.ToDisplayString()}' is a value type: a theme's value is a record class, so "
                + "a subtree can lay its own over it");
        if (Shape(record) is { } own) return (string.Empty, $"'{record.ToDisplayString()}' is {own}");
        return Members((INamedTypeSymbol)record, string.Empty,
            new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default) { record });
    }

    /// <summary>The first member of <paramref name="type"/>, or of a record it holds, that has no form.</summary>
    private static (string Member, string Why)? Members(INamedTypeSymbol type, string path, HashSet<ITypeSymbol> visiting)
    {
        foreach (var property in Written(type))
        {
            var member = path.Length == 0 ? property.Name : path + "." + property.Name;
            if (Refused(property.Type, member, visiting) is { } refused) return refused;
        }
        return null;
    }

    /// <summary>Why a member of type <paramref name="type"/> has no form, or null when it has one.</summary>
    private static (string Member, string Why)? Refused(ITypeSymbol type, string member, HashSet<ITypeSymbol> visiting)
    {
        type = Underlying(type);
        if (Element(type) is { } elements)
        {
            foreach (var element in elements)
                if (Refused(element, member, visiting) is { } refused) return refused;
            return null;
        }
        if (Shape(type) is { } why) return (member, $"'{type.ToDisplayString()}', {why}");
        // A record or a struct of data: its members, once each, so a record that holds itself ends.
        if (type is INamedTypeSymbol { TypeKind: TypeKind.Struct or TypeKind.Class, SpecialType: SpecialType.None } named
            && visiting.Add(named.OriginalDefinition))
        {
            try
            {
                return Members(named, member, visiting);
            }
            finally
            {
                visiting.Remove(named.OriginalDefinition);
            }
        }
        return null;
    }

    /// <summary>
    /// What makes a type that is not a collection have no form, or null when it has one as far as the type itself
    /// says: a number, a flag, a string, an enum, or a record or a struct whose members are then read.
    /// </summary>
    private static string? Shape(ITypeSymbol type)
    {
        type = Underlying(type);
        switch (type.SpecialType)
        {
            case SpecialType.System_Boolean or SpecialType.System_String or SpecialType.System_Decimal
                or SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16
                or SpecialType.System_UInt16 or SpecialType.System_Int32 or SpecialType.System_UInt32
                or SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Single
                or SpecialType.System_Double:
                return null;
            case SpecialType.System_Object:
                return "an object, whose form only the run knows";
        }
        switch (type.TypeKind)
        {
            case TypeKind.Enum:
                return null;
            case TypeKind.Delegate:
                return "a delegate, which is code and has no form on the wire";
            case TypeKind.TypeParameter:
                return "a type parameter, whose type only the run knows";
            case TypeKind.Interface:
                return "an interface, whose form only the run knows";
            case TypeKind.Dynamic or TypeKind.Pointer or TypeKind.FunctionPointer or TypeKind.Error:
                return "a type with no form on the wire";
        }
        if (BoundaryShape.IsPlatform(type))
            return "a type of the platform a theme's values do not carry";
        if (type.IsAbstract)
            return "abstract, so which type it holds only the run knows";
        if (type.TypeKind == TypeKind.Class && !type.IsRecord)
            return "a class that is not a record: a node, a component or a service is not data";
        return type.TypeKind is TypeKind.Struct or TypeKind.Class ? null : "a type with no form on the wire";
    }

    /// <summary>The type a <c>Nullable&lt;T&gt;</c> holds, which crosses as that type or as null; any other type as it is.</summary>
    private static ITypeSymbol Underlying(ITypeSymbol type) =>
        type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : type;

    /// <summary>
    /// The types a collection holds, its keys and its values for a dictionary, or null for a type that is not a
    /// collection the wire carries: an array, a list or a set and the faces they answer to, and a dictionary.
    /// </summary>
    private static IEnumerable<ITypeSymbol>? Element(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array) return [array.ElementType];
        if (BoundaryShape.IsSequence(type) || BoundaryShape.CollectionClass(type) is not null)
            return [((INamedTypeSymbol)type).TypeArguments[0]];
        if (BoundaryShape.DictionaryName(type) is not null)
            return ((INamedTypeSymbol)type).TypeArguments;
        return null;
    }

    /// <summary>The members System.Text.Json writes of a value of <paramref name="type"/>: every public instance
    /// property with a public getter, its bases' included, an indexer left out.</summary>
    private static IEnumerable<IPropertySymbol> Written(INamedTypeSymbol type)
    {
        var seen = new HashSet<string>();
        for (var at = type; at is not null && !BoundaryShape.IsPlatform(at); at = at.BaseType)
        {
            foreach (var property in at.GetMembers().OfType<IPropertySymbol>())
            {
                if (property is { IsStatic: false, IsIndexer: false, DeclaredAccessibility: Accessibility.Public,
                        GetMethod.DeclaredAccessibility: Accessibility.Public }
                    && seen.Add(property.Name))
                    yield return property;
            }
        }
    }
}
