using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary><c>delegate (x) { … }</c> — an arrow with a block body.</summary>
public class AnonymousMethodExpressionStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        return node is AnonymousMethodExpressionSyntax;
    }

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var anon = (AnonymousMethodExpressionSyntax)node;
        // Named and typed as a lambda's are: a parameter the block never reads takes an underscore
        // (UnreadParameters, #1992), and each says its type, where the anonymous method's said none and
        // the runtime's build refused it as an implicit any (TS7006).
        var parameters = "";
        if (anon.ParameterList is { } list)
        {
            var names = UnreadParameters.Of(list.Parameters, anon.Block, context.SemanticHelper.GetSymbol,
                context.SemanticHelper.GetDeclaredSymbol);
            parameters = string.Join(", ", list.Parameters.Select(p => LambdaExpressionStrategy.Typed(names.NameOf(p), p, context)));
        }
        // `async delegate { … }` keeps its async, for the same reason the local function does:
        // an arrow that is not async makes `await` in its body a SyntaxError, and the module then
        // fails to parse rather than misbehaving somewhere visible.
        var isAsync = anon.Modifiers.Any(Microsoft.CodeAnalysis.CSharp.SyntaxKind.AsyncKeyword);
        AwaiterOfAType.RefuseItsBuilder(anon, context.SemanticHelper.GetSymbol(anon), context.Report);
        return LambdaExpressionStrategy.Block(parameters, anon.Block, isAsync, context);
    }

    public int Priority => 10;
}
