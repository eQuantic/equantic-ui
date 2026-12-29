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
                var isRead = IsRead(call);
                switch (AroundOf(call))
                {
                    case Around.Async:
                        return isRead ? JsExpr.Group(JsExpr.Prefix("await", written)) : JsExpr.Prefix("await", written);
                    case Around.Filter when isRead:
                        Refuse(call.TargetMethod, "read in the filter of a `catch`, which waits for nothing, it would be a promise. Read it in async code before the `try`,", call.Syntax, context);
                        break;
                    case Around.State when isRead:
                        Refuse(call.TargetMethod, "read in what SetState runs, it would come after the screen is drawn. Read it before, in an async method or lambda, and set the state with what it answered,", call.Syntax, context);
                        break;
                    case Around.Other when isRead:
                        Refuse(call.TargetMethod, "read here, in code that is not async, it would be a promise. Read it in an async method or lambda, which waits for it,", call.Syntax, context);
                        break;
                }
                break;
            case IMethodReferenceOperation { Method: { ReturnsVoid: false } method } handed when Is(method) && !IsRunAsATask(handed.Parent):
                Refuse(method, "handed on as a delegate, it would be a promise to the code that calls it. Call it in an async method or lambda and hand on what it answered,", handed.Syntax, context);
                break;
        }
        return written;
    }

    /// <summary>Whether <paramref name="call"/> is written with an <c>await</c> of its own.</summary>
    internal static bool IsAwaited(InvocationExpressionSyntax call, ConversionContext context) =>
        context.SemanticHelper.GetOperation(call) is IInvocationOperation invocation && Is(invocation.TargetMethod) && AroundOf(invocation) == Around.Async;

    private static void Refuse(IMethodSymbol action, string why, SyntaxNode at, ConversionContext context)
    {
        var answer = Answer(action);
        context.Report(at, ConversionSeverity.Error, "EQ2026",
            $"{CrossingMethods.Quoted(action)} is a [ServerAction] that answers '{answer}' and no Task, and the browser has its answer later: {why} or answer 'Task<{answer}>' and await that.");
    }

    /// <summary>What <paramref name="action"/> answers, as C# writes it.</summary>
    internal static string Answer(IMethodSymbol action) => action.ReturnType.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);

    /// <summary>Whether something reads what <paramref name="value"/> is: neither a statement does nor a discard, and what becomes a
    /// <c>Task</c> of its own is waited for by who awaits that one. A branch hands its value on to what the whole of it is, and so
    /// does a cast that changes nothing of it.</summary>
    private static bool IsRead(IOperation value) => value.Parent switch
    {
        IExpressionStatementOperation => false,
        ISimpleAssignmentOperation { Target: IDiscardOperation } => false,
        IConversionOperation { OperatorMethod: null, Conversion.IsNumeric: false } cast => IsRead(cast),
        IParenthesizedOperation held => IsRead(held),
        IConditionalAccessOperation access when access.WhenNotNull == value => IsRead(access),
        IConditionalOperation either when either.Condition != value => IsRead(either),
        ICoalesceOperation either when either.WhenNull == value => IsRead(either),
        ISwitchExpressionArmOperation arm when arm.Value == value => IsRead(arm.Parent!),
        IArgumentOperation argument => !IsOfTask(argument, "FromResult"),
        IReturnOperation returned => !IsRunAsATask(FunctionOf(returned)?.Parent),
        _ => true,
    };

    /// <summary>The lambda <paramref name="returned"/> answers for, however deep in its body it stands, and none where that is a
    /// method or a local function.</summary>
    private static IAnonymousFunctionOperation? FunctionOf(IReturnOperation returned)
    {
        for (var at = returned.Parent; at is not null and not ILocalFunctionOperation; at = at.Parent)
            if (at is IAnonymousFunctionOperation function) return function;
        return null;
    }

    /// <summary>Whether <paramref name="made"/> is the delegate <c>Task.Run</c> is handed, whose answer is the task's.</summary>
    private static bool IsRunAsATask(IOperation? made) => made is IDelegateCreationOperation { Parent: IArgumentOperation argument } && IsOfTask(argument, "Run");

    private static bool IsOfTask(IArgumentOperation argument, string method) =>
        argument.Parent is IInvocationOperation { TargetMethod: { IsStatic: true } target } && target.Name == method
        && target.ContainingType.Name == "Task" && target.ContainingNamespace.ToDisplayString() == "System.Threading.Tasks";

    /// <summary>What <paramref name="call"/> runs in, by the innermost function around it. A clause of a query is a lambda C# writes,
    /// which is never async, and C# allows no <c>await</c> in the filter of a <c>catch</c> (CS7094), so the function written for one is
    /// none. What <c>SetState</c> is handed runs before the screen is drawn, and it does not wait for a lambda that is async.</summary>
    private static Around AroundOf(IInvocationOperation call)
    {
        for (IOperation at = call; at.Parent is { } parent; at = parent)
            switch (parent)
            {
                case ICatchClauseOperation handler when handler.Filter == at:
                    return Around.Filter;
                case IAnonymousFunctionOperation function:
                    return function.Parent is IDelegateCreationOperation { Parent: IArgumentOperation { Parent: IInvocationOperation { TargetMethod: var taker } } } && IsSetState(taker) ? Around.State
                        : function.Symbol.IsAsync ? Around.Async : Around.Other;
                case ILocalFunctionOperation function:
                    return function.Symbol.IsAsync ? Around.Async : Around.Other;
            }
        return call.SemanticModel?.GetEnclosingSymbol(call.Syntax.SpanStart) is IMethodSymbol { IsAsync: true } ? Around.Async : Around.Other;
    }

    private static bool IsSetState(IMethodSymbol method) =>
        method.Name == "SetState" && method.ContainingType.Name == "StatefulComponent" && method.ContainingNamespace.ToDisplayString() == "eQuantic.UI.Primitives";

    private enum Around { Other, Async, Filter, State }
}
