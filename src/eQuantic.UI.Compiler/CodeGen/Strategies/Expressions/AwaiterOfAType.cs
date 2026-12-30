using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// What JavaScript awaits for a type C# awaits through its own <c>GetAwaiter</c>, an extension's among them (#3294): the awaiter it
/// answers, which is the promise itself where it is a task's, and one the runtime makes of the app's own
/// (<see cref="Eq.TaskAwaited"/>). JavaScript awaits any object by answering the object, so the <c>await</c> answered it, with nothing said.
/// </summary>
internal static class AwaiterOfAType
{
    private static readonly string[] Members = ["isCompleted", "onCompleted", "getResult"];

    /// <summary>What <paramref name="awaited"/> awaits: <paramref name="value"/>, or what its type's <c>GetAwaiter</c> makes of it.</summary>
    public static JsExpr Of(AwaitExpressionSyntax awaited, JsExpr value, ConversionContext context)
    {
        if (context.SemanticHelper.AwaitInfo(awaited) is not { GetAwaiterMethod: { ContainingType: { } declaring } asked } info
            || IsAPromise(declaring))
            return value;
        var type = context.SemanticHelper.GetType(awaited.Expression);
        if (ImpliedCall.Of(value, type, asked, _ => [], awaited, context) is not { } awaiter) return Refused(awaited, type ?? declaring, context);
        if (IsAPromise(asked.ReturnType)) return awaiter;
        if (asked.ReturnType is not INamedTypeSymbol own || !ImpliedCall.TwinCarries(own)) return Refused(awaited, asked.ReturnType, context);

        // Each is on the twin, or the wait has no answer: one that stays on the server is refused here.
        var called = AskedOf(info, own);
        if (called.Any(member => member?.ReportIfHostOnly(awaited, context, own) == true)) return JsExpr.Literal("undefined");
        var members = called.Select(member => member switch
        {
            IMethodSymbol method => TwinMethodName.Of(method),
            { } property => property.MemberTwinName(),
            null => null,
        }).ToArray();
        // The runtime asks for the names C# gives them: what the type holds under another is named.
        var named = Array.FindLastIndex(members, 2, name => name is not null && Array.IndexOf(Members, name) != Array.IndexOf(members, name));
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.TaskAwaited),
            [awaiter, .. members.Take(named + 1).Select((name, at) => JsExpr.Literal($"'{name ?? Members[at]}'"))]);
    }

    /// <summary>The members C# calls to await <paramref name="awaited"/>: the <c>GetAwaiter</c>, and those of the awaiter it answers.</summary>
    public static IEnumerable<ISymbol?> Called(AwaitExpressionSyntax awaited, SemanticModel model) =>
        model.GetAwaitExpressionInfo(awaited) is { GetAwaiterMethod: { ContainingType: { } declaring } asked } info && !IsAPromise(declaring)
            ? [asked, .. asked.ReturnType is INamedTypeSymbol own && !IsAPromise(own) ? AskedOf(info, own) : []]
            : [];

    /// <summary>
    /// Refuses an <c>async</c> function that answers a type of the app's, which C# makes through the type's
    /// <c>[AsyncMethodBuilder]</c>: one of the browser's answers a promise, with none of the type's members, its
    /// <c>GetAwaiter</c> among them.
    /// </summary>
    /// <param name="function">The method, the local function or the lambda.</param>
    /// <param name="symbol">Its symbol, or null where no model holds it.</param>
    /// <param name="report">Where a refusal goes.</param>
    public static void RefuseItsBuilder(SyntaxNode function, ISymbol? symbol, Action<SyntaxNode, ConversionSeverity, string, string> report)
    {
        if (symbol is not IMethodSymbol { IsAsync: true, ReturnType: INamedTypeSymbol { TypeKind: not TypeKind.Error } made } || BoundaryShape.IsPlatform(made)) return;
        report(function switch
        {
            MethodDeclarationSyntax method => method.ReturnType,
            LocalFunctionStatementSyntax local => local.ReturnType,
            _ => function,
        }, ConversionSeverity.Error, "EQ2004",
            $"An async function that answers '{made.ToDisplayString()}' has no JavaScript translation: C# makes one through the type's [AsyncMethodBuilder], "
            + "and an async function in the browser answers a promise, which has no member of the type. Answer a Task, and make the type from it where it is needed.");
    }

    /// <summary>What is asked of an awaiter, in the order of <see cref="Members"/>.</summary>
    private static IReadOnlyList<ISymbol?> AskedOf(AwaitExpressionInfo info, INamedTypeSymbol awaiter) =>
        [info.IsCompletedProperty, Continuation(awaiter), info.GetResultMethod];

    /// <summary>Whether a type is .NET's own side of a task, a promise here: the task, what <c>ConfigureAwait</c> and
    /// <c>Yield</c> answer, and the awaiter of each.</summary>
    internal static bool IsAPromise(ITypeSymbol type) =>
        type.OriginalDefinition is INamedTypeSymbol named && BoundaryShape.IsPlatform(named)
        && (named.ContainingType ?? named) is { Name: var name, ContainingNamespace: var home }
        && (home.ToDisplayString(), name) is ("System.Threading.Tasks", "Task" or "ValueTask")
            or ("System.Runtime.CompilerServices", "TaskAwaiter" or "ValueTaskAwaiter" or "ConfiguredTaskAwaitable" or "ConfiguredValueTaskAwaitable" or "YieldAwaitable");

    /// <summary>The method of the awaiter C# hands the rest of the method to: the one that implements
    /// <c>ICriticalNotifyCompletion</c>, where it does, and <c>INotifyCompletion</c>'s otherwise.</summary>
    private static IMethodSymbol? Continuation(INamedTypeSymbol awaiter)
    {
        IEnumerable<INamedTypeSymbol> faces = awaiter.TypeKind == TypeKind.Interface ? [awaiter, .. awaiter.AllInterfaces] : awaiter.AllInterfaces;
        var told = faces.Where(face => face.ContainingNamespace?.ToDisplayString() == "System.Runtime.CompilerServices").ToList();
        var member = (told.Find(face => face.Name == "ICriticalNotifyCompletion") ?? told.Find(face => face.Name == "INotifyCompletion"))
            ?.GetMembers().OfType<IMethodSymbol>().FirstOrDefault();
        return member is null ? null : awaiter.FindImplementationForInterfaceMember(member) as IMethodSymbol ?? member;
    }

    private static JsExpr Refused(AwaitExpressionSyntax awaited, ITypeSymbol type, ConversionContext context)
    {
        context.Report(awaited, ConversionSeverity.Error, "EQ2004",
            $"'{type.ToDisplayString()}' has no JavaScript translation, so '{awaited}' has nothing to wait for in the browser. "
            + "Await a Task, or a type of the app's whose GetAwaiter answers a task's awaiter or one the app writes.");
        return JsExpr.Literal("undefined");
    }
}
