using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Native.Generators;

/// <summary>
/// .NET's own way of saying which system a line is for, <c>if (OperatingSystem.IsMacOS())</c>, read around a call to a
/// builder: one <c>Program.cs</c> often serves a Mac and a phone, and a line under that guard has already said which.
/// It reads the branches of an <c>if</c> the call sits in, with <c>!</c>, <c>&amp;&amp;</c> and <c>||</c>, as .NET's
/// platform analyzer does, and not a <c>return</c> above the call.
/// </summary>
internal static class PlatformGuard
{
    /// <summary>Whether an <c>if</c> around <paramref name="call"/> keeps it from running on an iPhone.</summary>
    internal static bool KeepsOffAnIPhone(SyntaxNode call, SemanticModel model)
    {
        for (var node = call; node.Parent is { } parent; node = parent)
        {
            if (parent is IfStatementSyntax chosen && node == chosen.Statement
                && RulesOutAnIPhone(chosen.Condition, holds: true, model)) return true;
            if (node is ElseClauseSyntax && parent is IfStatementSyntax refused
                && RulesOutAnIPhone(refused.Condition, holds: false, model)) return true;
        }

        return false;
    }

    /// <summary>Whether the system cannot be an iPhone's once <paramref name="condition"/> came out as
    /// <paramref name="holds"/>.</summary>
    private static bool RulesOutAnIPhone(ExpressionSyntax condition, bool holds, SemanticModel model)
    {
        switch (condition)
        {
            case ParenthesizedExpressionSyntax inner:
                return RulesOutAnIPhone(inner.Expression, holds, model);
            case PrefixUnaryExpressionSyntax negated when negated.IsKind(SyntaxKind.LogicalNotExpression):
                return RulesOutAnIPhone(negated.Operand, !holds, model);
            // Either side is enough where both are known: an && that held, an || that did not. Where only one of
            // them is, each has to rule it out.
            case BinaryExpressionSyntax both when both.IsKind(SyntaxKind.LogicalAndExpression) || both.IsKind(SyntaxKind.LogicalOrExpression):
                var left = RulesOutAnIPhone(both.Left, holds, model);
                var right = RulesOutAnIPhone(both.Right, holds, model);
                return both.IsKind(SyntaxKind.LogicalAndExpression) == holds ? left || right : left && right;
            case InvocationExpressionSyntax asked when model.GetSymbolInfo(asked).Symbol is IMethodSymbol method
                && method.ContainingType?.ToDisplayString() == "System.OperatingSystem":
                return holds
                    ? method.Name is "IsMacOS" or "IsMacOSVersionAtLeast" or "IsWindows" or "IsLinux" or "IsAndroid"
                    : method.Name == "IsIOS";
            default:
                return false;
        }
    }
}
