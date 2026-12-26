using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>What an expression is under the punctuation that changes nothing of it.</summary>
internal static class ExpressionSyntaxExtensions
{
    /// <summary>The expression under its parentheses and its <c>!</c>: <c>ref (cells[i])!</c> names <c>cells[i]</c>, the
    /// very place, since neither is a value of its own.</summary>
    public static ExpressionSyntax Bare(this ExpressionSyntax expression) => expression switch
    {
        ParenthesizedExpressionSyntax parenthesized => parenthesized.Expression.Bare(),
        PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } forgiven => forgiven.Operand.Bare(),
        _ => expression,
    };
}
