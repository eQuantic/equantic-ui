using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// <c>a ?? b</c>. As a <see cref="JsBinary"/> the writer can enforce the rule that makes this
/// operator dangerous: JavaScript REFUSES <c>??</c> unparenthesized beside <c>&amp;&amp;</c> or
/// <c>||</c>, while C# needs no parentheses there at all.
/// </summary>
public class NullCoalescingStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        return node is BinaryExpressionSyntax binary &&
               binary.IsKind(SyntaxKind.CoalesceExpression);
    }

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var binary = (BinaryExpressionSyntax)node;
        var (left, right) = (context.Converter.ConvertIr(binary.Left), context.Converter.ConvertIr(binary.Right));
        // `email ?? "none"`: a type's own conversion runs over the value alone, and what it answers is the answer, a null
        // included. The bound tree holds it on the operation, where no expression of the source stands for it (#2665).
        if (context.SemanticHelper.GetOperation(binary) is ICoalesceOperation
            {
                ValueConversion: { IsUserDefined: true, MethodSymbol: { Parameters.Length: 1 } method }, Value: var value, Type: var to,
            })
        {
            var converted = ValueFlow.Converted(method, value.Type.UnwrapNullable(), to, JsExpr.Callish("{0}"),
                isChecked: false, context);
            return JsExpr.Template($"({{0}} != null ? {JsExprWriter.WriteIn(converted, JsPrecedence.Assignment)} : {{1}})", left, right);
        }
        // `letter ?? (object)"none"`, `count ?? 5L`: so does C#'s own conversion of it, a boxing, a list's mark or a wider number, which
        // the bound tree holds there too (#3169).
        if (context.SemanticHelper.GetOperation(binary) is ICoalesceOperation { Value.Type: { } held, Type: { } result }
            && held.UnwrapNullable() is { } from && !SymbolEqualityComparer.Default.Equals(from, result.UnwrapNullable())
            && context.SemanticModel?.Compilation is CSharpCompilation compilation)
        {
            var there = JsExpr.Callish("{0}");
            var applied = ValueFlow.Apply(compilation.ClassifyConversion(from, result), from, result, null, null, there, context);
            if (!ReferenceEquals(applied, there))
                return JsExpr.Template($"({{0}} != null ? {JsExprWriter.WriteIn(applied, JsPrecedence.Assignment)} : {{1}})", left, right);
        }
        return JsExpr.Binary(left, "??", right);
    }

    public int Priority => 10; // Higher than BinaryExpressionStrategy
}
