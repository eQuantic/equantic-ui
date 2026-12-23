using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Types;

/// <summary>
/// A draw from .NET's shared random source, <c>Random.Shared</c> (#989): <c>NextDouble()</c> and <c>Next</c> in its
/// three forms, as the browser draws, from <c>Math.random()</c>, in the range .NET documents and refusing the
/// arguments .NET refuses, with its exception, its <c>ParamName</c> and its words (measured on .NET 10). Honest for
/// the shared source, which promises no sequence; <c>new Random(seed)</c> promises one, .NET's, and stays refused.
/// <para>
/// Only a call is translated: the source held as a value is no value of the browser's, and the read fence refuses
/// it (EQ2004), as it refuses any other member of <c>Random</c>. A method group of a draw is the delegate its call is
/// (<see cref="Expressions.MethodGroupStrategy"/>), which holds no receiver for this one.
/// </para>
/// <para>
/// A draw inside the key of an ordering, of a <c>MinBy</c> or of a <c>MaxBy</c> is refused by them
/// (<see cref="SharedRandomExtensions.RefuseADraw"/>), until #2767.
/// </para>
/// </summary>
public class RandomStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context) =>
        node is InvocationExpressionSyntax invocation && Drawn(invocation, context) is not null;

    /// <summary>The draw a call makes from the shared source, or null for any other call.</summary>
    private static IMethodSymbol? Drawn(InvocationExpressionSyntax invocation, ConversionContext context) =>
        invocation.Expression is MemberAccessExpressionSyntax { Expression: var receiver }
        && context.SemanticHelper.GetSymbol(receiver).IsSharedRandom()
        && context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol { Name: "NextDouble" or "Next" } method
            ? method
            : null;

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var invocation = (InvocationExpressionSyntax)node;
        var method = Drawn(invocation, context)!;
        if (method.Name == "NextDouble") return JsExpr.Call(JsExpr.Identifier("Math.random"));

        switch (method.Parameters.Length)
        {
            case 0:
                // Below int.MaxValue, as .NET's Next() is.
                return JsExpr.Template("Math.floor(Math.random() * 2147483647)");

            case 1:
                context.UsedHelpers.Add(Eq.Import);
                // .NET's own guard, ThrowIfNegative over maxValue: 0 answers 0.
                return ParameterTemplate.Call(
                    $"({Eq.Guard}.throwIfNegativeCount({{0}}, 'maxValue'), Math.floor(Math.random() * {{0}}))",
                    null, invocation, method, context);

            default:
                context.UsedHelpers.Add(Eq.Import);
                var refused = $"{Eq.ExceptionOf}('System.ArgumentOutOfRangeException', "
                    + JsStringLiteral.Quote("'minValue' cannot be greater than maxValue. (Parameter 'minValue')") + ")";
                return ParameterTemplate.Call(
                    $"({{0}} > {{1}} ? {Eq.Raise}({refused}) : Math.floor(Math.random() * ({{1}} - {{0}})) + {{0}})",
                    null, invocation, method, context);
        }
    }

    public int Priority => 10;
}
