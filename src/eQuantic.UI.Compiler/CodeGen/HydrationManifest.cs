using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The hydration manifest as eqc reads it: the <c>[assembly: HydratedMember(...)]</c> entries the source
/// generator wrote for one component, which reach eqc's compilation among the generated sources it already
/// reads.
/// <para>
/// The server writes a component's state from the same entries, so the twin adopts exactly what the
/// server sends, each value under the name the twin declares (<see cref="StringExtensions.ToCamelCase"/>,
/// the rule the two share) and coerced by its C# type. A type is matched by the metadata name the
/// manifest records, resolved by the compilation itself (<c>GetTypeByMetadataName</c>), so no second
/// spelling of that name lives here.
/// </para>
/// </summary>
internal static class HydrationManifest
{
    private const string Hydrated = "eQuantic.UI.Primitives.HydratedMemberAttribute";
    private const string Handed = "eQuantic.UI.Primitives.HandedMemberAttribute";

    /// <summary>
    /// Each value <paramref name="component"/> carries: the twin's name for it, its C# type, and the
    /// projection it crosses as when it is a server value (null when it crosses whole).
    /// </summary>
    public static IReadOnlyList<(string Key, ITypeSymbol? Type, string? Projection)> Of(INamedTypeSymbol component, Compilation compilation)
    {
        var carried = new List<(string Key, ITypeSymbol? Type, string? Projection)>();
        foreach (var attribute in Entries(Hydrated, component, compilation))
        {
            if (attribute.ConstructorArguments is not
                [_, { Value: string declaringName }, { Value: string member }, { Value: int kind }])
                continue;

            var projection = attribute.NamedArguments
                .Where(argument => argument.Key == "Projection")
                .Select(argument => argument.Value.Value as string)
                .FirstOrDefault();
            var declaring = OnChain(component, compilation.GetTypeByMetadataName(declaringName));
            // HydratedMemberKind.BackingField crosses into the slot the twin keeps the property's store in, which an
            // override has of its own, and a captured parameter into the slot the instance holds it in.
            var key = kind switch
            {
                3 => eQuantic.UI.TwinName.BackingSlot(member, PropertyOf(declaring, member) is { IsOverride: true } ? declaring!.TwinTypeName() : null),
                2 when ParameterOf(declaring, member) is { } captured => captured.HeldSlot(),
                _ => member.ToCamelCase(),
            };
            carried.Add((key, TypeOf(declaring, member, kind), projection));
        }

        return carried;
    }

    /// <summary>The slots the twin holds the captured parameters in that the manifest says <paramref name="component"/>'s
    /// parent hands it, one that never crosses included: a controller, by its instance, still says who a row is.</summary>
    public static IEnumerable<string> HandedTo(INamedTypeSymbol component, Compilation compilation) =>
        Entries(Handed, component, compilation)
            .Select(attribute => attribute.ConstructorArguments is [_, { Value: string declaring }, { Value: string member }]
                ? ParameterOf(OnChain(component, compilation.GetTypeByMetadataName(declaring)), member)?.HeldSlot()
                : null)
            .OfType<string>();

    /// <summary>The attributes of one name the generator wrote for <paramref name="component"/>.</summary>
    private static IEnumerable<AttributeData> Entries(string name, INamedTypeSymbol component, Compilation compilation) =>
        compilation.Assembly.GetAttributes().Where(attribute =>
            attribute.AttributeClass?.ToDisplayString() == name
            && attribute.ConstructorArguments is [{ Value: string componentName }, ..]
            && SymbolEqualityComparer.Default.Equals(compilation.GetTypeByMetadataName(componentName), component.OriginalDefinition));

    /// <summary>
    /// The type the manifest names, as the component's chain constructs it: an inherited member of
    /// <c>LoadingPage&lt;long&gt;</c> is a <c>List&lt;long&gt;</c>, where the definition the manifest's name resolves
    /// to declares a <c>List&lt;T&gt;</c>, which no spec can say how to coerce.
    /// </summary>
    private static INamedTypeSymbol? OnChain(INamedTypeSymbol component, INamedTypeSymbol? definition)
    {
        if (definition is null) return null;
        for (var type = component; type is not null; type = type.BaseType)
            if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, definition.OriginalDefinition))
                return type;
        return definition;
    }

    private static IPropertySymbol? PropertyOf(INamedTypeSymbol? declaring, string member) =>
        declaring?.GetMembers(member).OfType<IPropertySymbol>().FirstOrDefault();

    /// <summary>The C# type of the member an entry names, by the kind it was declared with.</summary>
    private static ITypeSymbol? TypeOf(INamedTypeSymbol? declaring, string member, int kind) => kind switch
    {
        // HydratedMemberKind.Field
        0 => declaring?.GetMembers(member).OfType<IFieldSymbol>().FirstOrDefault()?.Type,
        // HydratedMemberKind.Property, and HydratedMemberKind.BackingField, whose store is of the property's type
        1 or 3 => PropertyOf(declaring, member)?.Type,
        // HydratedMemberKind.CapturedParameter: a parameter of the primary constructor.
        2 => ParameterOf(declaring, member)?.Type,
        _ => null,
    };

    /// <summary>The parameter an entry names, the primary constructor's where one of another constructor shares its name.</summary>
    private static IParameterSymbol? ParameterOf(INamedTypeSymbol? declaring, string member) =>
        declaring?.InstanceConstructors
            .SelectMany(constructor => constructor.Parameters)
            .Where(parameter => parameter.Name == member)
            .OrderByDescending(parameter => parameter.IsPrimaryConstructorParameter())
            .FirstOrDefault();
}
