using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// A function the compiler writes around C# code and runs where it stands, <c>(() => { … })()</c> for a <c>switch</c> expression.
/// C# has no function there, so what the code awaits, its own function waits for. In JavaScript an <c>await</c> is the innermost
/// function's, and one in a function that is not async makes a module nobody can load (#3279). So the function is async where the
/// code in it waits, and it is waited for in turn.
/// </summary>
internal static class InPlace
{
    /// <summary>Whether an <c>await</c> is written for <paramref name="code"/>, C#'s own or an action's
    /// (<see cref="SynchronousActions"/>), outside any function in it.</summary>
    internal static bool Waits(SyntaxNode code, ConversionContext context) =>
        code.DescendantNodesAndSelf(node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
            .Any(node => node is AwaitExpressionSyntax || node is InvocationExpressionSyntax call && SynchronousActions.IsAwaited(call, context));
}
