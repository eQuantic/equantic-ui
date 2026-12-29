using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Linq;

/// <summary>
/// Converts LINQ .Count() to JavaScript.
/// - Count() without predicate -> .length, and what the runtime counts over a query, which for an ordering is its
///   source's count, no key read, and over what may be a collection of the app's, asked its own Count
/// - Count(predicate) -> .filter(predicate).length
/// </summary>
public class CountStrategy : IConversionStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        if (node is not InvocationExpressionSyntax invocation)
            return false;

        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
            return false;

        if (memberAccess.Name.Identifier.ValueText != "Count")
            return false;

        // Semantic Check
        var symbol = context.SemanticHelper.GetSymbol(invocation);
        if (symbol is IMethodSymbol ms && context.SemanticHelper.IsLinqExtension(ms.ContainingType))
        {
            return true;
        }

        // Name decides ONLY where guessing is honest — see ConversionContext.CanGuess. Under an
        // AUTHORITATIVE model, in-tree-but-unbindable is reported (EQ2006), never guessed.
        if (symbol == null && context.CanGuess(node))
        {
            return true;
        }

        return false;
    }

    public string Convert(SyntaxNode node, ConversionContext context)
    {
        var invocation = (InvocationExpressionSyntax)node;
        var memberAccess = (MemberAccessExpressionSyntax)invocation.Expression;
        
        var hasArguments = invocation.ArgumentList.Arguments.Count > 0;
        if (!hasArguments && LinqSource.IsCounted(memberAccess.Expression, context))
        {
            context.UsedHelpers.Add(Eq.Import);
            return $"{Eq.Query}.count({JsExprWriter.Write(LinqSource.Lazy(memberAccess.Expression, context))})";
        }

        var caller = LinqSource.Text(memberAccess.Expression, context);
        if (hasArguments)
        {
            // Count(predicate) -> filter(predicate).length
            var predicate = context.Converter.ConvertExpression(
                invocation.ArgumentList.Arguments[0].Expression
            );
            return $"{caller}.filter({predicate}).length";
        }
        else
        {
            // Count() -> .length
            return $"{caller}.length";
        }
    }

    public int Priority => 10;
}
