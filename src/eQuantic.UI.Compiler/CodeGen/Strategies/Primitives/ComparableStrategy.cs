using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Primitives;

/// <summary>
/// <c>CompareTo</c> through <c>IComparable&lt;T&gt;</c>, the interface or a type parameter held to it: <c>a.CompareTo(b) &gt; 0 ? a : b</c>
/// in a <c>Most&lt;T&gt;(T a, T b) where T : IComparable&lt;T&gt;</c> (#3290). It was refused.
/// <para>
/// The value compares itself (<c>$eq.collections.comparedTo</c>): a number, a text, a date or a box as its .NET type does, and any
/// other object by the <c>compareTo</c> its twin carries, one written as an explicit member included. What is held as a text and is
/// none says so where the type is known: a <c>char</c> held as the interface is in a box (<see cref="Boxing"/>), the order of a
/// <c>Guid</c> and of a <c>char</c> is written beside a call that names one, and a type parameter closed over either is refused where it is closed (<see cref="ComparedParameters"/>).
/// </para>
/// </summary>
internal sealed class ComparableStrategy : IExpressionIrStrategy
{
    /// <summary>Above the general invocation, which refuses a member of .NET's it has no name for.</summary>
    public int Priority => 31;

    public bool CanConvert(SyntaxNode node, ConversionContext context) =>
        node is InvocationExpressionSyntax { ArgumentList.Arguments.Count: 1 } invocation
        && context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol method && ComparedParameters.IsCompareTo(method);

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var invocation = (InvocationExpressionSyntax)node;
        var method = (IMethodSymbol)context.SemanticHelper.GetSymbol(invocation)!;
        var receiver = invocation.TryGetInstanceCall(out var written, out _) ? written : null;
        if (method.ReportIfHostOnly(invocation, context, receiver is null ? null : context.SemanticHelper.GetType(receiver)))
            return JsExpr.Literal("undefined");

        context.UsedHelpers.Add(Eq.Import);
        // Called bare, a default member of an interface that is comparable asks its own object.
        var value = receiver is null ? JsExpr.Identifier("this") : context.Converter.ConvertIr(receiver);
        var other = context.Converter.ConvertIr(invocation.ArgumentList.Arguments[0].Expression);
        var compared = method.ContainingType.TypeArguments[0];
        // A box says its type, and a type parameter's value is in none.
        if (receiver is not null && context.SemanticHelper.GetType(receiver) is ITypeParameterSymbol && ComparedParameters.WhyUnordered(compared) is { } why)
            context.Report(invocation, ConversionSeverity.Error, "EQ2004", why);
        return ComparedParameters.IsAText(compared)
            ? JsExpr.Call(JsExpr.Identifier(Eq.ComparedTo), value, other, JsExpr.Literal("'value'"))
            : JsExpr.Call(JsExpr.Identifier(Eq.ComparedTo), value, other);
    }
}
