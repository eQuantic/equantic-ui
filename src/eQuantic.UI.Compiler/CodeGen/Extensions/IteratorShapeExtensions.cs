using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// What a function's body says about being an ITERATOR, a method's, an accessor's, an operator's or a local
/// function's, asked by <see cref="FunctionBody"/>. A C# iterator is lazy; the emitted one MATERIALISES into an array, because every
/// sequence in the emitted world is an array and a JS generator would read as undefined the moment
/// a LINQ operator touched it. That trade is invisible for the sequences UI code actually builds,
/// and impossible for one that never ends — which is what <see cref="FindEndlessYieldLoop"/> is for.
/// </summary>
public static class IteratorShapeExtensions
{
    /// <summary>
    /// Whether this body yields in its OWN right. Lambdas and local functions carry their own
    /// iterator-ness, so a yield inside one says nothing about the function containing it.
    /// </summary>
    public static bool IsIteratorBody(this BlockSyntax? body) =>
        body.OwnStatements().OfType<YieldStatementSyntax>().Any();

    /// <summary>
    /// The loop in an iterator body that can never finish: it yields, and nothing that runs in it leaves it, by C#'s own
    /// reading of its flow (<see cref="SemanticHelper.NeverLeft"/>), nor throws out of it. In C# that is an ordinary infinite
    /// generator, useful because the caller stops taking. Materialised eagerly it is a hang, so it is worth a name rather
    /// than a frozen tab. None is found in a body no model can be asked of.
    /// </summary>
    internal static SyntaxNode? FindEndlessYieldLoop(this BlockSyntax? body, SemanticHelper semantics) =>
        body.OwnStatements().OfType<StatementSyntax>()
            .Where(node => node is WhileStatementSyntax or DoStatementSyntax or ForStatementSyntax)
            .FirstOrDefault(loop => loop.OwnStatements().Any(node => node.IsKind(SyntaxKind.YieldReturnStatement))
                                    && !loop.OwnStatements().Any(node => node.ThrowsOutOf(loop))
                                    && semantics.NeverLeft(loop));

    /// <summary>Whether <paramref name="node"/> throws, a statement or an expression, and no <c>catch</c> inside
    /// <paramref name="loop"/> may take it: the loop goes on after one that does.</summary>
    private static bool ThrowsOutOf(this SyntaxNode node, SyntaxNode loop) =>
        node is ThrowStatementSyntax or ThrowExpressionSyntax
        && !node.Ancestors().TakeWhile(ancestor => ancestor != loop).OfType<TryStatementSyntax>()
            .Any(guarded => guarded.Catches.Count > 0 && guarded.Block.Span.Contains(node.Span));

    /// <summary>Every node this body owns — the ones a nested lambda or local function owns are its own.</summary>
    private static IEnumerable<SyntaxNode> OwnStatements(this SyntaxNode? body) =>
        body?.DescendantNodesAndSelf(node => node is not AnonymousFunctionExpressionSyntax
                                             && node is not LocalFunctionStatementSyntax)
        ?? [];
}
