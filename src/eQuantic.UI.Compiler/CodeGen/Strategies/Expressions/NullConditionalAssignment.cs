using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// C# 14 null-conditional assignment: <c>a?.B = v</c>, <c>a?.B += v</c>, <c>a?[i] = v</c>, <c>a?.B?.C = v</c>. The
/// PARSE shape is a conditional access whose WhenNotNull is the assignment (the target binding on
/// the left), so <see cref="ConditionalAccessStrategy"/> owns the entry point. JavaScript rejects
/// <c>?.</c> on an assignment target outright (SyntaxError — the whole emitted module dies), so
/// the guard lowers to an arrow that evaluates the receiver exactly once and assigns only when it
/// is non-null. The right side is evaluated ONLY behind the guard, which is the C# rule:
/// <c>customer?.Order = GetCurrent()</c> must not call GetCurrent() for a null customer.
/// <para>
/// Behind the guard the assignment is the one a plain target gets, whatever it writes: its target starts with a member of
/// the value the guard took (<see cref="HeldNodes"/>), and nothing else about it is this lowering's. A second
/// lowering of it knew no list, whose write moves the version, no array, whose write is checked, no compound over an entry
/// and no value to copy (#2886).
/// </para>
/// </summary>
internal static class NullConditionalAssignment
{
    /// <summary>The guarded lowering, or null when the target is one this does not model —
    /// the caller reports EQ1004 instead of emitting broken JS.</summary>
    public static string? Convert(ConditionalAccessExpressionSyntax access, ConversionContext context, int depth = 0)
    {
        var tail = access.WhenNotNull switch
        {
            AssignmentExpressionSyntax assignment => assignment.Left,
            ConditionalAccessExpressionSyntax deeper => deeper.Expression,
            _ => null,
        };
        if (tail is null || ConditionalAccessStrategy.RootBinding(tail) is not { } binding) return null;

        var receiver = context.Converter.ConvertExpression(access.Expression);
        var t = depth == 0 ? "$t" : $"$t{depth}";
        var (_, guarded) = ConditionalAccessStrategy.Rebuild(tail, binding, access.Expression, t,
            ConditionalAccessStrategy.Received(access, context), context);
        var write = context.Held.Over(guarded, () => access.WhenNotNull switch
        {
            AssignmentExpressionSyntax assignment => Written(assignment, context),
            ConditionalAccessExpressionSyntax deeper => Convert(deeper, context, depth + 1),
            _ => null,
        });
        return write is null ? null : Guard(context.TypeAnnotations ? $"({t}: any)" : t, t, write, receiver);
    }

    /// <summary>The assignment over the value the guard took. A subscription (<c>s?.Fired += h</c>, #1445) is text its strategy
    /// wrote, which the writer cannot fence for itself.</summary>
    private static string Written(AssignmentExpressionSyntax assignment, ConversionContext context)
    {
        var written = context.Converter.ConvertIr(assignment);
        return context.SemanticHelper.GetSymbol(assignment.Left) is IEventSymbol
            ? $"({JsExprWriter.Write(written)})"
            : JsExprWriter.WriteIn(written, JsPrecedence.Call);
    }

    /// <summary>The write behind the guard, over the receiver read once. A value that awaits runs behind
    /// the guard too, as C# skips it for a null receiver, so the arrow is async and the assignment awaits
    /// it, in the method around it, at every level of a chain.</summary>
    private static string Guard(string parameter, string t, string write, string receiver)
    {
        var suspends = JsExprWriter.Suspends(JsExpr.Callish(write));
        var arrow = $"{parameter} => {(suspends ? "[" : "")}{t} == null ? null : {write}{(suspends ? "]" : "")}";
        return suspends ? JsExprWriter.Awaited(arrow, receiver) : $"({arrow})({receiver})";
    }
}
