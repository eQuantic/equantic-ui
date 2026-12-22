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
    /// <summary>Whether a value the function returns is a null or a default forgiven with <c>!</c>
    /// (<c>=&gt; null!</c>, <c>return default!;</c>), read in the function itself and not in a lambda or a
    /// local function nested in it, which return to someone else. Only where the value is what the function returns:
    /// the expression itself, either branch of a condition, an arm of a switch, the right of a <c>??</c>, what a cast
    /// converts (<c>(Node)null!</c>, which a condition often needs for its type). A null
    /// handed to a call there (<c>=&gt; Format(null!)</c>) is not returned.</summary>
    public static bool ForgivesANull(BlockSyntax? body, ArrowExpressionClauseSyntax? arrow)
    {
        IEnumerable<ExpressionSyntax> returned = arrow is not null
            ? [arrow.Expression]
            : body?.DescendantNodes(node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
                  .OfType<ReturnStatementSyntax>().Select(statement => statement.Expression).OfType<ExpressionSyntax>()
              ?? [];
        return returned.Any(IsAForgivenNull);
    }

    private static bool IsAForgivenNull(ExpressionSyntax expression) => expression switch
    {
        ParenthesizedExpressionSyntax parenthesized => IsAForgivenNull(parenthesized.Expression),
        CastExpressionSyntax cast => IsAForgivenNull(cast.Expression),
        ConditionalExpressionSyntax conditional => IsAForgivenNull(conditional.WhenTrue) || IsAForgivenNull(conditional.WhenFalse),
        SwitchExpressionSyntax switched => switched.Arms.Any(arm => IsAForgivenNull(arm.Expression)),
        BinaryExpressionSyntax coalesce when coalesce.IsKind(SyntaxKind.CoalesceExpression) => IsAForgivenNull(coalesce.Right),
        PostfixUnaryExpressionSyntax forgiven when forgiven.IsKind(SyntaxKind.SuppressNullableWarningExpression) =>
            forgiven.Operand is LiteralExpressionSyntax { RawKind: (int)SyntaxKind.NullLiteralExpression or (int)SyntaxKind.DefaultLiteralExpression }
                or DefaultExpressionSyntax,
        _ => false,
    };

    /// <summary>Whether C# lets the function return null: a reference it declares without <c>?</c> where nullable
    /// annotations are off, or a null its body forgives, which a value type's default never is (<c>int Zero() =&gt;
    /// default!</c> is a zero). One written with <c>?</c> says so in its type already.</summary>
    public static bool LetsANullThrough(ITypeSymbol returned, BlockSyntax? body, ArrowExpressionClauseSyntax? arrow) =>
        returned is { IsReferenceType: true, NullableAnnotation: not NullableAnnotation.NotAnnotated }
        || !returned.IsValueType && ForgivesANull(body, arrow);

    /// <summary><paramref name="promise"/>, what a function that returns its task unmarked answers, as one that may be
    /// null where C# lets the task be: the promise is built from the task's argument, so it says nothing of the task's
    /// own <c>?</c>.</summary>
    public static string TaskMayBeNull(string promise, ITypeSymbol task, BlockSyntax? body, ArrowExpressionClauseSyntax? arrow) =>
        LetsANullThrough(task, body, arrow) ? TypeScriptEmitter.OrNull(promise) : promise;

    /// <summary><paramref name="annotation"/>, the TypeScript of a declared return, as one that may be null where C#
    /// lets the function return null and the annotation does not say it already.</summary>
    public static string MayBeNull(string annotation, TypeSyntax declared, ITypeSymbol returned, BlockSyntax? body,
        ArrowExpressionClauseSyntax? arrow) =>
        annotation is "any" || declared is NullableTypeSyntax || !LetsANullThrough(returned, body, arrow)
            ? annotation
            : TypeScriptEmitter.OrNull(annotation);
}
