using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// A call whose method is written in parentheses, <c>(point.Deconstruct)(out x, out y)</c>, which C# reads as the call
/// without them. The strategies know a call by what stands before its arguments, a member access or a name, so each of
/// them took it for something else: a receiver was read off <c>this</c>, and a method of the platform was refused (#2682).
/// The call is written without them once, before a strategy is asked, and the model answers for every node of it by the
/// one it stands for.
/// </summary>
internal static class ParenthesizedCallee
{
    /// <summary><paramref name="expression"/> with no parentheses around the member or the name it calls, and itself where it
    /// has none. Any other callee in parentheses, <c>(first ?? second)(x)</c>, is a value they keep together.</summary>
    public static ExpressionSyntax Freed(ExpressionSyntax expression, ConversionContext context)
    {
        if (expression is not InvocationExpressionSyntax { Expression: ParenthesizedExpressionSyntax parenthesized }) return expression;
        ExpressionSyntax callee = parenthesized;
        while (callee is ParenthesizedExpressionSyntax inner) callee = inner.Expression;
        if (callee is not (MemberAccessExpressionSyntax or SimpleNameSyntax)) return expression;

        // In a copy of the whole tree, so that a strategy that asks what stands around the call still finds it.
        var kept = expression.AncestorsAndSelf().Concat(expression.DescendantNodes()).ToArray();
        var root = expression.AncestorsAndSelf().Last();
        var tracked = root.TrackNodes(kept);
        var freed = tracked.ReplaceNode(tracked.GetCurrentNode(parenthesized)!, tracked.GetCurrentNode(callee)!);
        foreach (var original in kept)
            if (freed.GetCurrentNode(original) is { } current) context.SemanticHelper.MapSynthetic(current, original);
        return freed.GetCurrentNode(expression)!;
    }
}
