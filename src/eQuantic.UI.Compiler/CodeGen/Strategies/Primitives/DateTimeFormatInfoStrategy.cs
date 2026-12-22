using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Primitives;

/// <summary>
/// A culture's <c>DateTimeFormatInfo</c>: <c>DateTimeFormatInfo.CurrentInfo</c> and
/// <c>CultureInfo.CurrentCulture.DateTimeFormat</c>, the page's culture's, and <c>DateTimeFormatInfo.InvariantInfo</c>
/// and <c>CultureInfo.InvariantCulture.DateTimeFormat</c>, the invariant one's. The page's culture travels with its
/// date and time format under .NET's names (<c>CultureFormatBridge</c>), so the read is that object, and its date and
/// time separators are read by name (<see cref="PlatformMemberRead"/>). Each was EQ2004 where the mask engine reads
/// what a mask's <c>/</c> and <c>:</c> stand for, as .NET's <c>MaskedTextProvider</c> does (#1969).
/// <para>
/// Claimed whole, before its receiver is converted, as <see cref="NumberFormatInfoStrategy"/> claims a number format:
/// a culture held in a variable, or the UI culture's format, has no counterpart in the browser and is not claimed.
/// </para>
/// </summary>
public class DateTimeFormatInfoStrategy : IExpressionIrStrategy
{
    public int Priority => 12;

    public bool CanConvert(SyntaxNode node, ConversionContext context) => Culture(node, context) is not null;

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.DateTimeFormat), JsExpr.Literal(Culture(node, context) is true ? "true" : "false"));
    }

    /// <summary>True for a read of the invariant culture's date and time format, false for the page's, and null for
    /// anything else.</summary>
    private static bool? Culture(SyntaxNode node, ConversionContext context)
    {
        if (node is not MemberAccessExpressionSyntax access
            || context.SemanticHelper.GetSymbol(node) is not IPropertySymbol property)
            return null;

        return (property.ContainingType.ToDisplayString(), property.Name) switch
        {
            ("System.Globalization.DateTimeFormatInfo", "CurrentInfo") => false,
            ("System.Globalization.DateTimeFormatInfo", "InvariantInfo") => true,
            ("System.Globalization.CultureInfo", "DateTimeFormat")
                when NamedCulture.IsInvariant(access.Expression, context) => true,
            ("System.Globalization.CultureInfo", "DateTimeFormat")
                when !NamedCulture.IsNull(access.Expression, context) && NamedCulture.IsCurrent(access.Expression, context) => false,
            _ => null,
        };
    }
}
