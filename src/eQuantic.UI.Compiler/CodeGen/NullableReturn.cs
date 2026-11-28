using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Where C# lets a function return null, which the twin writes as null, so a declared return there must not refuse
/// it: one written with <c>?</c>, one where nullable annotations are off, as <c>Base Find() { return null; }</c> in a
/// <c>#nullable disable</c> file, and a null or a default the body forgives with <c>!</c> (found by the review of #793).
/// </summary>
internal static class NullableReturn
{
    /// <summary>Whether a value the function returns holds a null or a default forgiven with <c>!</c>
    /// (<c>=&gt; null!</c>, <c>return default!;</c>), read in the function itself and not in a lambda or a
    /// local function nested in it, which return to someone else.</summary>
    public static bool ForgivesANull(BlockSyntax? body, ArrowExpressionClauseSyntax? arrow)
    {
        IEnumerable<ExpressionSyntax> returned = arrow is not null
            ? [arrow.Expression]
            : body?.DescendantNodes(node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
                  .OfType<ReturnStatementSyntax>().Select(statement => statement.Expression).OfType<ExpressionSyntax>()
              ?? [];
        return returned.SelectMany(expression => expression.DescendantNodesAndSelf(
                node => node is not AnonymousFunctionExpressionSyntax))
            .OfType<PostfixUnaryExpressionSyntax>()
            .Any(forgiven => forgiven.IsKind(SyntaxKind.SuppressNullableWarningExpression)
                && forgiven.Operand is LiteralExpressionSyntax { RawKind: (int)SyntaxKind.NullLiteralExpression or (int)SyntaxKind.DefaultLiteralExpression }
                    or DefaultExpressionSyntax);
    }

    /// <summary>Whether C# lets the function return null: a reference it declares without <c>?</c> where nullable
    /// annotations are off, or a null its body forgives. One written with <c>?</c> says so in its type already.</summary>
    public static bool LetsANullThrough(ITypeSymbol returned, BlockSyntax? body, ArrowExpressionClauseSyntax? arrow) =>
        returned is { IsReferenceType: true, NullableAnnotation: not NullableAnnotation.NotAnnotated }
        || ForgivesANull(body, arrow);

    /// <summary><paramref name="annotation"/>, the TypeScript of a declared return, as one that may be null where C#
    /// lets the function return null and the annotation does not say it already.</summary>
    public static string MayBeNull(string annotation, TypeSyntax declared, ITypeSymbol returned, BlockSyntax? body,
        ArrowExpressionClauseSyntax? arrow) =>
        annotation is "any" || declared is NullableTypeSyntax || !LetsANullThrough(returned, body, arrow)
            ? annotation
            : TypeScriptEmitter.OrNull(annotation);
}
