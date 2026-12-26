using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>Whether a place is written where it stands, the one check of it every pass asks.</summary>
internal static class WrittenPlaceExtensions
{
    /// <summary>Whether <paramref name="node"/> is written: the left of an assignment, simple or compound, or a part
    /// of the tuple a deconstruction assigns, the operand of an increment or a decrement, or an argument passed by
    /// <c>ref</c> or <c>out</c>, never by <c>in</c>.</summary>
    internal static bool IsWritten(this SyntaxNode node)
    {
        var place = node;
        while (place.Parent is ParenthesizedExpressionSyntax) place = place.Parent;
        return place.Parent switch
        {
            AssignmentExpressionSyntax assignment => assignment.Left == place,
            PrefixUnaryExpressionSyntax unary => unary.IsKind(SyntaxKind.PreIncrementExpression)
                || unary.IsKind(SyntaxKind.PreDecrementExpression),
            PostfixUnaryExpressionSyntax unary => unary.IsKind(SyntaxKind.PostIncrementExpression)
                || unary.IsKind(SyntaxKind.PostDecrementExpression),
            ArgumentSyntax { Parent: TupleExpressionSyntax parts } => parts.IsWritten(),
            // `in` passes a read-only reference: a read.
            ArgumentSyntax argument => argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword)
                || argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword),
            _ => false,
        };
    }

    /// <summary>Whether <paramref name="node"/> is written where it is read too: the left of a compound assignment,
    /// <c>??=</c> included, or the operand of an increment or a decrement.</summary>
    internal static bool IsReadAndWritten(this SyntaxNode node)
    {
        var place = node;
        while (place.Parent is ParenthesizedExpressionSyntax) place = place.Parent;
        return place.IsWritten() && place.Parent is PrefixUnaryExpressionSyntax or PostfixUnaryExpressionSyntax
            || place.Parent is AssignmentExpressionSyntax assignment && assignment.Left == place
               && !assignment.IsKind(SyntaxKind.SimpleAssignmentExpression);
    }
}
