using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>What an expression is under the punctuation that changes nothing of it.</summary>
internal static class ExpressionSyntaxExtensions
{
    /// <summary>The expression under its parentheses, its <c>!</c> and its <c>checked</c>: <c>ref (cells[i])!</c> names
    /// <c>cells[i]</c>, the very place, since none of them is a value of its own, nor an operation of the bound tree.</summary>
    public static ExpressionSyntax Bare(this ExpressionSyntax expression) => expression switch
    {
        ParenthesizedExpressionSyntax parenthesized => parenthesized.Expression.Bare(),
        PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } forgiven => forgiven.Operand.Bare(),
        CheckedExpressionSyntax region => region.Expression.Bare(),
        _ => expression,
    };

    /// <summary>The whole expression <paramref name="expression"/> is under them (<see cref="Bare"/>).</summary>
    public static ExpressionSyntax Whole(this ExpressionSyntax expression) => expression.Parent switch
    {
        ParenthesizedExpressionSyntax or CheckedExpressionSyntax
            or PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } => ((ExpressionSyntax)expression.Parent).Whole(),
        _ => expression,
    };
}
