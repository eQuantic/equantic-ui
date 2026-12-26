using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// What <c>System.Text.Json</c> writes for a type under <c>EqJson.Options</c>, for a twin to write the same (the
/// members <see cref="WireMember"/> names). <c>JSON.stringify</c> writes every own key of an object, and the runtime cannot tell a field from a property
/// by an instance's keys, so fields, private state and an explicit implementation's store reached the JSON a server
/// action received, where the server's serializer never writes them (#745). Only the static type knows.
/// </summary>
internal static class JsonContract
{
    /// <summary>
    /// The JavaScript array of what a twin of <paramref name="type"/> writes: each member's twin name, which is what the
    /// wire calls it, whatever a <c>[JsonPropertyName]</c> says of the app's own JSON (#2988), in a pair with its slot
    /// where the twin keeps a field in another, out of a member's way. Null where the twin holds
    /// nothing else, so its own keys are the contract, and for a type of the SDK's or one a framework class derives,
    /// which never crosses to a server action, so its twin carries no list.
    /// </summary>
    internal static string? Members(INamedTypeSymbol type)
    {
        var chain = new List<INamedTypeSymbol>();
        for (var at = type; at is { SpecialType: not (SpecialType.System_Object or SpecialType.System_ValueType) }; at = at.BaseType)
        {
            if (!at.Locations.Any(location => location.IsInSource) || at.HasARuntimeTwin() || at.ContainingAssembly?.IsSdk() == true) return null;
            chain.Add(at);
        }
        if (!chain.Any(HoldsWhatItDoesNotWrite)) return null;

        return $"[{string.Join(", ", OwnState.Written(type).Select(NameAndSlot))}]";
    }

    private static string NameAndSlot(ISymbol member)
    {
        var name = JsStringLiteral.Quote(member.Name.ToCamelCase());
        var slot = member is IFieldSymbol field ? JsStringLiteral.Quote(field.TwinSlot()) : name;
        return slot == name ? name : $"[{name}, {slot}]";
    }

    /// <summary>Whether a type's twin holds a key the serializer does not write.</summary>
    private static bool HoldsWhatItDoesNotWrite(INamedTypeSymbol type) =>
        type.GetMembers().Any(member => member switch
        {
            IFieldSymbol { IsStatic: false, IsImplicitlyDeclared: false, IsConst: false } => true,
            IPropertySymbol { IsStatic: false, IsImplicitlyDeclared: false } property => !WireMember.IsWritten(property),
            _ => false,
        }) || (!type.IsRecord && type.InstanceConstructors.Any(constructor => constructor.Parameters.Length > 0
            && constructor.ReadDeclarations().Any(reference => reference.GetSyntax() is TypeDeclarationSyntax)));
}
