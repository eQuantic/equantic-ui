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
        // A discard among what an assignment writes takes nothing, which a JavaScript pattern says with a hole.
        var assigned = IsAssigned(tuple);
        var elements = tuple.Arguments.Select(argument => assigned && Discards.Is(argument.Expression, context)
            ? ""
            : context.Converter.ConvertExpression(argument.Expression));
        return $"[{string.Join(", ", elements)}]";
    }

    /// <summary>Whether the tuple names what an assignment writes, itself or as a part of the one that does.</summary>
    private static bool IsAssigned(SyntaxNode target) => target.Parent switch
    {
        AssignmentExpressionSyntax assignment => assignment.Left == target,
        ParenthesizedExpressionSyntax around => IsAssigned(around),
        ArgumentSyntax { Parent: TupleExpressionSyntax around } => IsAssigned(around),
        _ => false,
    };

    public int Priority => 10;
}
