using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// .NET's shared random source, <c>Random.Shared</c>: a source with no state and no sequence it promises, which the
/// browser answers with its own (<c>Math.random()</c>). Asked of the property's symbol, so an alias and
/// <c>using static</c> are the same source.
/// </summary>
internal static class SharedRandomExtensions
{
    /// <summary>Whether <paramref name="symbol"/> is <c>System.Random.Shared</c>.</summary>
    internal static bool IsSharedRandom(this ISymbol? symbol) =>
        symbol is IPropertySymbol
        {
            Name: "Shared",
            ContainingType: { Name: "Random", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } },
        };

    /// <summary>EQ2004 for a <paramref name="key"/> that draws from <c>Random.Shared</c>, until #2767: an ordering, a
    /// <c>MinBy</c> and a <c>MaxBy</c> read their key at every comparison in the browser, where .NET reads it once an
    /// element, and a key that changes favours some elements. Under <c>using static</c> the source is a plain
    /// name.</summary>
    internal static void RefuseADraw(this ExpressionSyntax key, ConversionContext context)
    {
        if (key.DescendantNodesAndSelf().OfType<ExpressionSyntax>()
                .FirstOrDefault(node => node is MemberAccessExpressionSyntax or IdentifierNameSyntax
                    && context.SemanticHelper.GetSymbol(node).IsSharedRandom()) is not { } draw)
            return;
        context.Report(draw, ConversionSeverity.Error, "EQ2004",
            "A draw from 'System.Random.Shared' inside the key of an ordering, of a MinBy or of a MaxBy has no JavaScript "
            + "translation: the browser reads the key at every comparison, and the elements would not have an even chance. "
            + "Draw the keys first, in a Select that pairs each element with its own, compare the pairs by it, and take the "
            + "elements back from the pairs.");
    }
}
