using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Native.Generators;

/// <summary>
/// .NET's own way of saying which system a line is for, <c>if (OperatingSystem.IsMacOS())</c>, read around a call to a
/// builder: one <c>Program.cs</c> often serves a Mac and a phone, and a line under that guard has already said which. A
/// fact read off it all the same would be in the other one's manifest, where the line never runs (#878).
/// <para>
/// It reads the branches of an <c>if</c> the call sits in, with <c>!</c>, <c>&amp;&amp;</c> and <c>||</c>, and not a
/// <c>return</c> above the call.
/// </para>
/// </summary>
internal static class PlatformGuard
{
    /// <summary>The systems <c>OperatingSystem</c> asks about by name.</summary>
    private static readonly string[] Systems =
    [
        "Android", "Browser", "FreeBSD", "IOS", "Linux", "MacCatalyst", "MacOS", "TvOS", "Wasi", "WatchOS", "Windows",
    ];

    /// <summary>
    /// Whether the <c>if</c>s around <paramref name="call"/> keep it from running on every one of
    /// <paramref name="systems"/>, each by the name <c>OperatingSystem</c> has for it.
    /// </summary>
    internal static bool KeepsOff(string[] systems, SyntaxNode call, SemanticModel model) =>
        systems.All(system => KeepsOff(system, call, model));

    private static bool KeepsOff(string system, SyntaxNode call, SemanticModel model)
    {
        for (var node = call; node.Parent is { } parent; node = parent)
        {
            if (parent is IfStatementSyntax chosen && node == chosen.Statement
                && RulesOut(system, chosen.Condition, holds: true, model)) return true;
            if (node is ElseClauseSyntax && parent is IfStatementSyntax refused
                && RulesOut(system, refused.Condition, holds: false, model)) return true;
        }

        return false;
    }

    /// <summary>Whether <paramref name="compilation"/> is an iPhone app's.</summary>
    internal static bool IsAnIPhones(Compilation compilation) =>
        compilation.GetTypeByMetadataName("UIKit.UIApplication") is not null;

    /// <summary>Whether <paramref name="compilation"/> is an Android app's.</summary>
    internal static bool IsAnAndroids(Compilation compilation) =>
        compilation.GetTypeByMetadataName("Android.App.ActivityAttribute") is not null;

    /// <summary>Whether the system cannot be <paramref name="system"/> once <paramref name="condition"/> came out as
    /// <paramref name="holds"/>.</summary>
    private static bool RulesOut(string system, ExpressionSyntax condition, bool holds, SemanticModel model)
    {
        switch (condition)
        {
            case ParenthesizedExpressionSyntax inner:
                return RulesOut(system, inner.Expression, holds, model);
            case PrefixUnaryExpressionSyntax negated when negated.IsKind(SyntaxKind.LogicalNotExpression):
                return RulesOut(system, negated.Operand, !holds, model);
            // Either side is enough where both are known: an && that held, an || that did not. Where only one of
            // them is, each has to rule it out.
            case BinaryExpressionSyntax both when both.IsKind(SyntaxKind.LogicalAndExpression) || both.IsKind(SyntaxKind.LogicalOrExpression):
                var left = RulesOut(system, both.Left, holds, model);
                var right = RulesOut(system, both.Right, holds, model);
                return both.IsKind(SyntaxKind.LogicalAndExpression) == holds ? left || right : left && right;
            case InvocationExpressionSyntax asked when model.GetSymbolInfo(asked).Symbol is IMethodSymbol method
                && method.ContainingType?.ToDisplayString() == "System.OperatingSystem":
                // "Is it a Mac?" answered yes rules out every other system, whatever version it asked for. Answered no,
                // it rules out a Mac, and only where no version was asked for: an older Mac says no as well.
                return holds
                    ? Systems.Any(other => other != system
                        && (method.Name == "Is" + other || method.Name == "Is" + other + "VersionAtLeast"))
                    : method.Name == "Is" + system;
            default:
                return false;
        }
    }
}
