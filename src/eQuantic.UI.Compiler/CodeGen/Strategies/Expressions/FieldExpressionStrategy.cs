using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// C# 14's <c>field</c> — the compiler-provided backing store of the property being written, which
/// is what lets a property keep an INVARIANT without the author hand-rolling a private field:
/// <c>init => field = value.Count > 3 ? throw … : value;</c>.
///
/// <para>
/// JavaScript has no such thing, so the twin names the slot: <c>$name</c>, after the property. The
/// <c>$</c> is deliberate — C# identifiers cannot start with one, so the generated slot can never
/// collide with a field the author declared themselves.
/// </para>
/// </summary>
public class FieldExpressionStrategy : IConversionStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context) => node is FieldExpressionSyntax;

    public string Convert(SyntaxNode node, ConversionContext context)
    {
        var property = node.FirstAncestorOrSelf<PropertyDeclarationSyntax>();
        if (property is null) return "undefined";
        var isAValue = context.TypeAnnotations && context.SemanticHelper.Original(node) is FieldExpressionSyntax field
            && context.SemanticHelper.Knows(field) && PropertyStore.IsAValue(field, context.SemanticModel);
        return $"this.{BackingSlot(property)}{(isAValue ? "!" : "")}";
    }

    /// <summary>The slot a property keeps its store in: <c>$name</c>, and for an override one that names the type
    /// that declares it, since C# gives each level of the chain a store of its own.</summary>
    public static string BackingSlot(PropertyDeclarationSyntax property) =>
        eQuantic.UI.TwinName.BackingSlot(property.Identifier.ValueText,
            property.Modifiers.Any(SyntaxKind.OverrideKeyword) ? (property.Parent as BaseTypeDeclarationSyntax)?.TwinTypeName() : null);

    /// <summary>Whether this property's accessors read or write the compiler-provided store — the
    /// emitter needs the slot declared before the accessors that name it.</summary>
    public static bool UsesBackingField(PropertyDeclarationSyntax property) =>
        property.DescendantNodes().Any(node => node is FieldExpressionSyntax);

    public int Priority => 10;
}
