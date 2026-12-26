using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Types;

/// <summary>
/// Maps element access on a value tuple to an array index, since tuples are emitted as JS arrays.
/// Handles both the positional accessor (<c>t.Item1</c> → <c>t[0]</c>) and declared element names
/// (<c>(int X, int Y) p; p.X</c> → <c>p[0]</c>). Gated on a tuple receiver whose member resolves to an
/// element; anything else (e.g. <c>t.ToString()</c>) falls through to the default member access.
/// A nullable tuple's element is read through <c>?.</c>, whose rebuilt receiver has the nullable's
/// type, so the tuple is read through it: <c>t?.A</c> was <c>t?.a</c>, undefined on the array (#847).
/// The tuple stays a node of its own, so a compound write reads it once: <c>pairs[i++].B += 4</c> stepped <c>i</c> twice.
/// Priority 12 — above the general <see cref="Expressions.MemberAccessStrategy"/>.
/// </summary>
public class TupleMemberAccessStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        return node is MemberAccessExpressionSyntax access && Element(access, context) is not null;
    }

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var access = (MemberAccessExpressionSyntax)node;
        return JsExpr.Index(context.Converter.ConvertIr(access.Expression), Element(access, context)!);
    }

    /// <summary>The place in the array of the tuple's element <paramref name="access"/> names, or null where it names none.</summary>
    internal static JsExpr? Element(MemberAccessExpressionSyntax access, ConversionContext context) =>
        TupleOf(context.SemanticHelper.GetType(access.Expression)).TupleElementIndex(access.Name.Identifier.ValueText) is >= 0 and var at
            ? JsExpr.Literal(at.ToString())
            : null;

    /// <summary>The tuple a value of <paramref name="type"/> holds, a nullable's included.</summary>
    private static ITypeSymbol? TupleOf(ITypeSymbol? type) =>
        type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : type;

    public int Priority => 12;
}
