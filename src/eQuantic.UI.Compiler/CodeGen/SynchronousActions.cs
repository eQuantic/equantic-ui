using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// A call of a <c>[ServerAction]</c> that answers with no <c>Task</c> (#3279). C# has the answer when the call returns, and
/// the browser has a promise of it: <c>Of() + "!"</c> was the text <c>[object Promise]!</c>, with nothing said. An async
/// function waits for the call, where C# waits too, so what follows it runs after the action has, and a call that answers
/// nothing is no different. Code that is not async cannot wait, so what reads the answer there is refused (EQ2026), as what
/// hands the method on as a delegate is, whose caller nobody knows. A call whose answer is dropped is left as it is.
/// <para>
/// A call through a contract the action answers says nothing of the action, so the action is what is refused there
/// (<see cref="SynchronousActionContracts"/>).
/// </para>
/// </summary>
internal static class SynchronousActions
{
    /// <summary>Whether <paramref name="method"/> is an action that answers when it returns. One that answers a <c>Task</c> or a
    /// <c>ValueTask</c> is awaited by the code that calls it, and a mark on a method the server registers nothing for is told
    /// there (<see cref="UnregisteredServerActions"/>), unless a compiled package's interface holds it, whose every answer is an
    /// action or stays on the server. An answer whose type C# does not find is an error of C#'s, and says nothing here.</summary>
    internal static bool Is(IMethodSymbol method) => ServerActionMark.Of(method) is { } mark
        && (UnregisteredServerActions.IsRegistered(method) || method.ContainingType.TypeKind == TypeKind.Interface && mark.ReadApplication() is null)
        && !(method.ReturnType is IErrorTypeSymbol
            || method.ReturnType is INamedTypeSymbol { Name: "Task" or "ValueTask" } task && task.ContainingNamespace.ToDisplayString() == "System.Threading.Tasks");

    /// <summary><paramref name="written"/>, the twin of <paramref name="expression"/>, waited for where it calls such an action.</summary>
    internal static JsExpr Awaited(ExpressionSyntax expression, JsExpr written, ConversionContext context)
    {
        switch (context.SemanticHelper.GetOperation(expression))
        {
            case IInvocationOperation call when expression is InvocationExpressionSyntax && Is(call.TargetMethod):
                var isDropped = IsDropped(call);
                if (IsInAnAsyncFunction(call)) return isDropped ? JsExpr.Prefix("await", written) : JsExpr.Group(JsExpr.Prefix("await", written));
                if (!isDropped && !call.TargetMethod.ReturnsVoid) Refuse(call.TargetMethod, "read here, in code that is not async, it would be a promise. Read it in an async method or lambda, which waits for it, or answer", call.Syntax, context);
                break;
            case IMethodReferenceOperation { Method: { ReturnsVoid: false } method } handed when Is(method):
                Refuse(method, "handed on as a delegate, it would be a promise to the code that calls it. Hand on an async lambda that calls it, or answer", handed.Syntax, context);
                break;
        }
        return written;
    }

    private static void Refuse(IMethodSymbol action, string why, SyntaxNode at, ConversionContext context)
    {
        var answer = Answer(action);
        context.Report(at, ConversionSeverity.Error, "EQ2026",
            $"{CrossingMethods.Quoted(action)} is a [ServerAction] that answers '{answer}' and no Task, and the browser has its answer later: {why} 'Task<{answer}>' and await that.");
    }

    /// <summary>What <paramref name="action"/> answers, as C# writes it.</summary>
    internal static string Answer(IMethodSymbol action) => action.ReturnType.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);

    /// <summary>Whether nothing reads what <paramref name="call"/> answers: it is a statement, or is discarded.</summary>
    private static bool IsDropped(IOperation call) => call.Parent switch
    {
        IExpressionStatementOperation => true,
        ISimpleAssignmentOperation { Target: IDiscardOperation } => true,
        IConditionalAccessOperation or IConversionOperation or IParenthesizedOperation => IsDropped(call.Parent),
        _ => false,
    };

    /// <summary>Whether the innermost function around <paramref name="call"/> is async. A clause of a query is a lambda C# writes,
    /// which never is.</summary>
    private static bool IsInAnAsyncFunction(IOperation call)
    {
        for (var at = call.Parent; at is not null; at = at.Parent)
            switch (at)
            {
                case IAnonymousFunctionOperation lambda: return lambda.Symbol.IsAsync;
                case ILocalFunctionOperation local: return local.Symbol.IsAsync;
            }
        return call.SemanticModel?.GetEnclosingSymbol(call.Syntax.SpanStart) is IMethodSymbol { IsAsync: true };
    }
}
