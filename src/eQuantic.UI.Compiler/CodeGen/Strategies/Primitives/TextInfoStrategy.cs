using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Primitives;

/// <summary>
/// A culture's <c>TextInfo</c>: <c>CultureInfo.CurrentCulture.TextInfo</c>, the page's culture's, and
/// <c>CultureInfo.InvariantCulture.TextInfo</c>, the invariant one's. The page's culture travels with its list
/// separator under .NET's name (<c>CultureFormatBridge</c>), so the read is that object and
/// <c>ListSeparator</c> is read by name (<see cref="PlatformMemberRead"/>): the culture's own answer, which is not
/// its decimal separator's (de-CH writes a decimal point and lists with <c>;</c>). It was EQ2004 where a formula
/// engine shows and reads the separator a person types the arguments of a function with.
/// <para>
/// Claimed whole, before its receiver is converted, as <see cref="NumberFormatInfoStrategy"/> claims a number format:
/// a culture held in a variable, or the UI culture's, has no counterpart in the browser and is not claimed.
/// </para>
/// </summary>
public class TextInfoStrategy : IExpressionIrStrategy
{
    public int Priority => 12;

    public bool CanConvert(SyntaxNode node, ConversionContext context) => Culture(node, context) is not null;

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.TextInfo), JsExpr.Literal(Culture(node, context) is true ? "true" : "false"));
    }

    /// <summary>True for a read of the invariant culture's text info, false for the page's, and null for
    /// anything else.</summary>
    private static bool? Culture(SyntaxNode node, ConversionContext context)
    {
        if (node is not MemberAccessExpressionSyntax access
            || context.SemanticHelper.GetSymbol(node) is not IPropertySymbol property)
            return null;

        return (property.ContainingType.ToDisplayString(), property.Name) switch
        {
            ("System.Globalization.CultureInfo", "TextInfo")
                when NamedCulture.IsInvariant(access.Expression, context) => true,
            ("System.Globalization.CultureInfo", "TextInfo")
                when !NamedCulture.IsNull(access.Expression, context) && NamedCulture.IsCurrent(access.Expression, context) => false,
            _ => null,
        };
    }
}
