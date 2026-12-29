using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// A call of a <c>[ServerAction]</c> that answers with no <c>Task</c> (#3279). C# has the answer when the call returns, and
/// the browser has a promise of it: <c>Of() + "!"</c> was the text <c>[object Promise]!</c>, with nothing said. An async
/// function waits for the call, where C# waits too, so what follows it runs after the action has, and a call that answers
/// nothing is no different. Code that is not async cannot wait, so what reads the answer there is refused (EQ2026), as what
/// hands the method on as a delegate is, whose caller nobody knows. So is what reads it in a lambda or a method handed to
/// <c>SetState</c>, async or not, since the screen is drawn when that comes back. A call whose answer is dropped is left as it is.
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
                var isRead = IsRead(call, context);
                switch (AroundOf(call, context))
                {
                    case Around.Async:
                        return isRead ? JsExpr.Group(JsExpr.Prefix("await", written)) : JsExpr.Prefix("await", written);
                    // A call the server answers for nobody is told once, by what mends it (EQ2025).
                    case not Around.Async when UnregisteredServerActions.IsAnsweredByNobody((expression as InvocationExpressionSyntax)?.Expression, context):
                        break;
                    case Around.Filter when isRead:
                        Refuse(call.TargetMethod, "read in the filter of a `catch`, which waits for nothing, it would be a promise. Read it in async code before the `try`, and ask the filter of what it answered.", call.Syntax, context);
                        break;
                    case Around.State when isRead:
                        Refuse(call.TargetMethod, $"read in what SetState runs, {DrawnBefore}", call.Syntax, context);
                        break;
                    case Around.Other when isRead:
                        Refuse(call.TargetMethod, $"read here, in code that is not async, it would be a promise. Read it in an async method or lambda, which waits for it, {OrATask(call.TargetMethod)}", call.Syntax, context);
                        break;
                }
                break;
            case IMethodReferenceOperation { Method: { ReturnsVoid: false } method } handed when Is(method) && !IsRunAsATask(handed.Parent, context):
                Refuse(method, $"handed on as a delegate, it would be a promise to the code that calls it. Call it in an async method or lambda and hand on what it answered, {OrATask(method)}", handed.Syntax, context);
                break;
            case IMethodReferenceOperation handed when handed.Method.WhatRuns() is { IsAsync: true } method && IsRunBySetState(handed.Parent, context) && ReadBy(method, context) is { } action:
                Refuse(action, $"read in '{method.Name}', which SetState runs, {DrawnBefore}", handed.Syntax, context);
                break;
        }
        return written;
    }

    /// <summary>What no lambda or method <c>SetState</c> runs can mend by waiting for the answer.</summary>
    private const string DrawnBefore = "it would come after the screen is drawn. Read it before, in an async method or lambda, and set the state with what it answered.";

    private static string OrATask(IMethodSymbol action) => $"or answer 'Task<{Answer(action)}>' and await that.";

    /// <summary>The first action whose answer <paramref name="method"/>, which is async and as it is declared, reads in its own body.</summary>
    private static IMethodSymbol? ReadBy(IMethodSymbol method, ConversionContext context) =>
        (from declaration in method.ReadDeclarations().Select(reference => reference.GetSyntax())
         let model = context.SemanticModel?.Compilation.ModelOf(declaration.SyntaxTree)
         where model is not null
         from written in declaration.DescendantNodes().OfType<InvocationExpressionSyntax>()
         let call = model.GetOperation(written) as IInvocationOperation
         where call is not null && Is(call.TargetMethod) && IsRead(call, context) && AroundOf(call, context) == Around.Async
            && SymbolEqualityComparer.Default.Equals(model.GetEnclosingSymbol(written.SpanStart), method)
         select call.TargetMethod).FirstOrDefault();

    /// <summary>Whether <paramref name="call"/> is written with an <c>await</c> of its own.</summary>
    internal static bool IsAwaited(InvocationExpressionSyntax call, ConversionContext context) =>
        context.SemanticHelper.GetOperation(call) is IInvocationOperation invocation && Is(invocation.TargetMethod) && AroundOf(invocation, context) == Around.Async;

    private static void Refuse(IMethodSymbol action, string why, SyntaxNode at, ConversionContext context) =>
        context.Report(at, ConversionSeverity.Error, "EQ2026",
            $"{CrossingMethods.Quoted(action)} is a [ServerAction] that answers '{Answer(action)}' and no Task, and the browser has its answer later: {why}");

    /// <summary>What <paramref name="action"/> answers, as C# writes it.</summary>
    internal static string Answer(IMethodSymbol action) => action.ReturnType.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);

    /// <summary>Whether something reads what <paramref name="value"/> is: neither a statement does nor a discard, and what becomes a
    /// <c>Task</c> of its own is waited for by who awaits that one.</summary>
    private static bool IsRead(IOperation value, ConversionContext context) => Whole(value, context).Parent switch
    {
        IExpressionStatementOperation => false,
        ISimpleAssignmentOperation { Target: IDiscardOperation } => false,
        IArgumentOperation argument => !IsOfTask(argument, "FromResult"),
        IReturnOperation returned => !IsRunAsATask(FunctionOf(returned)?.Parent, context),
        _ => true,
    };

    /// <summary>The expression <paramref name="value"/> is the value of: a branch hands its own on to what the whole of it is, and so
    /// does a cast nothing is written for. One that is written, an enum's to a number or a number's to a <c>long?</c>, runs over what
    /// it is given, and reads it.</summary>
    private static IOperation Whole(IOperation value, ConversionContext context) => value.Parent switch
    {
        IConversionOperation { OperatorMethod: null } cast when ValueFlow.WritesNothing(cast, context) => Whole(cast, context),
        IParenthesizedOperation held => Whole(held, context),
        IConditionalAccessOperation access when access.WhenNotNull == value => Whole(access, context),
        IConditionalOperation either when either.Condition != value => Whole(either, context),
        ICoalesceOperation either when either.WhenNull == value => Whole(either, context),
        ISwitchExpressionArmOperation arm when arm.Value == value => Whole(arm.Parent!, context),
        _ => value,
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
    private static bool IsRunAsATask(IOperation? made, ConversionContext context) => made is IDelegateCreationOperation && Whole(made, context).Parent is IArgumentOperation argument && IsOfTask(argument, "Run");

    /// <summary>Whether <paramref name="made"/> is the delegate <c>SetState</c> is handed.</summary>
    private static bool IsRunBySetState(IOperation? made, ConversionContext context) => made is IDelegateCreationOperation && Whole(made, context).Parent is IArgumentOperation { Parent: IInvocationOperation { TargetMethod:
        { Name: "SetState", ContainingType: { Name: "StatefulComponent" } component } } } && component.ContainingNamespace.ToDisplayString() == "eQuantic.UI.Primitives";

    private static bool IsOfTask(IArgumentOperation argument, string method) =>
        argument.Parent is IInvocationOperation { TargetMethod: { IsStatic: true } target } && target.Name == method
        && target.ContainingType.Name == "Task" && target.ContainingNamespace.ToDisplayString() == "System.Threading.Tasks";

    /// <summary>What <paramref name="call"/> runs in, by the innermost function around it. A clause of a query is a lambda C# writes,
    /// which is never async, and C# allows no <c>await</c> in the filter of a <c>catch</c> (CS7094), so the function written for one is
    /// none. What <c>SetState</c> is handed runs before the screen is drawn, and it does not wait for a lambda that is async.</summary>
    private static Around AroundOf(IInvocationOperation call, ConversionContext context)
    {
        for (IOperation at = call; at.Parent is { } parent; at = parent)
            switch (parent)
            {
                case ICatchClauseOperation handler when handler.Filter == at:
                    return Around.Filter;
                case IAnonymousFunctionOperation function:
                    return IsRunBySetState(function.Parent, context) ? Around.State : function.Symbol.IsAsync ? Around.Async : Around.Other;
                case ILocalFunctionOperation function:
                    return function.Symbol.IsAsync ? Around.Async : Around.Other;
            }
        return call.SemanticModel?.GetEnclosingSymbol(call.Syntax.SpanStart) is IMethodSymbol { IsAsync: true } ? Around.Async : Around.Other;
    }

    private enum Around { Other, Async, Filter, State }
}
