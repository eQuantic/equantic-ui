using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;
using System.Linq;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Types;

/// <summary>
/// Converts C# tuples (a, b) to JavaScript arrays [a, b].
/// </summary>
public class TupleExpressionStrategy : IConversionStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        return node is TupleExpressionSyntax;
    }

    public string Convert(SyntaxNode node, ConversionContext context)
    {
        var tuple = (TupleExpressionSyntax)node;
        // A discard among the targets of an assignment takes nothing, which a pattern writes as a hole: read as a name, `_`
        // was a member of the component, and `(a, _) = (1, 2)` threw where there is no `this`.
        var assigned = IsAssigned(tuple);
        var elements = tuple.Arguments.Select(arg => assigned && OutArgument.IsDiscard(arg.Expression, context)
            ? ""
            : context.Converter.ConvertExpression(arg.Expression));
        return $"[{string.Join(", ", elements)}]";
    }

    /// <summary>Whether the tuple names what an assignment writes, itself or as a part of the one that does.</summary>
    private static bool IsAssigned(TupleExpressionSyntax tuple) => tuple.Parent switch
    {
        AssignmentExpressionSyntax assignment => assignment.Left == tuple,
        ArgumentSyntax { Parent: TupleExpressionSyntax around } => IsAssigned(around),
        _ => false,
    };

    public int Priority => 10;
}
