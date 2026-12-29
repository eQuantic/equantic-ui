using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// A function the compiler writes around C# code and runs where it stands, <c>(() => { … })()</c> for a <c>switch</c> expression.
/// C# has no function there, so what the code awaits, its own function waits for. In JavaScript an <c>await</c> is the innermost
/// function's, and one in a function that is not async makes a module nobody can load (#3279). So the function is async where the
/// code in it waits, and it is waited for in turn. An async function adopts a promise it answers, and a <c>Task</c> the code
/// answers is one: C# hands it on as it is, so the function answers its value in an array.
/// </summary>
internal static class InPlace
{
    /// <summary>Whether an <c>await</c> is written for <paramref name="code"/>, C#'s own or an action's
    /// (<see cref="SynchronousActions"/>), outside any function in it.</summary>
    internal static bool Waits(SyntaxNode code, ConversionContext context) =>
        code.DescendantNodesAndSelf(node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
            .Any(node => node is AwaitExpressionSyntax || node is InvocationExpressionSyntax call && SynchronousActions.IsAwaited(call, context));

    /// <summary>What the function answers for <paramref name="value"/>, where it <paramref name="waits"/> or not.</summary>
    internal static JsExpr Answer(JsExpr value, bool waits) => waits ? JsExpr.Array([value]) : value;

    /// <inheritdoc cref="Answer(JsExpr, bool)"/>
    internal static string Answer(string value, bool waits) => waits ? $"[{value}]" : value;

    /// <summary><paramref name="arrow"/> called where it stands, for the value it answers by <see cref="Answer(string, bool)"/>.</summary>
    internal static string Called(string arrow, string arguments, bool waits) =>
        waits ? JsExprWriter.Awaited(arrow, arguments) : $"({arrow})({arguments})";

    /// <summary>The value of <paramref name="call"/>, a call of the function, whose answers are <see cref="Answer(JsExpr, bool)"/>'s.</summary>
    internal static JsExpr Read(JsExpr call, bool waits) => waits ? JsExpr.Index(JsExpr.Group(JsExpr.Prefix("await", call)), JsExpr.Identifier("0")) : call;
}
