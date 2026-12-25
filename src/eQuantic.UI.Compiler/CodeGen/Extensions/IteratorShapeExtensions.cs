using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// What a function's body says about being an ITERATOR, a method's, an accessor's, an operator's or a local
/// function's, asked by <see cref="FunctionBody"/>. A C# iterator is lazy; the emitted one MATERIALISES into
/// an array, because every sequence in the emitted world is an array and a JS generator would read as
/// undefined the moment a LINQ operator touched it. So the body runs when it is called, to its end, and one
/// that never ends is impossible — which is what <see cref="FindEndlessYieldLoop"/> is for.
/// </summary>
public static class IteratorShapeExtensions
{
    /// <summary>
    /// Whether this body yields in its OWN right. Lambdas and local functions carry their own
    /// iterator-ness, so a yield inside one says nothing about the function containing it.
    /// </summary>
    public static bool IsIteratorBody(this BlockSyntax? body) =>
        body.OwnNodes().OfType<YieldStatementSyntax>().Any();

    /// <summary>
    /// The loop in an iterator body that can never finish: it yields, and nothing leaves it (<see cref="EndlessLoop"/>). In
    /// C# that is an ordinary infinite generator, useful because the caller stops taking. Materialised eagerly it is a hang,
    /// so it is worth a name rather than a frozen tab. Asked of the body as it is written, where a strategy converts a copy of
    /// it. None is found in a body no model can be asked of.
    /// </summary>
    internal static SyntaxNode? FindEndlessYieldLoop(this BlockSyntax? body, SemanticHelper semantics) =>
        (body is null ? null : semantics.Original(body)).OwnNodes().OfType<StatementSyntax>()
            .Where(node => node is WhileStatementSyntax or DoStatementSyntax or ForStatementSyntax)
            .FirstOrDefault(loop => loop.OwnNodes().Any(node => node.IsKind(SyntaxKind.YieldReturnStatement))
                                    && new EndlessLoop(loop, semantics).IsEndless);

    /// <summary>Every node this body owns — the ones a nested lambda or local function owns are its own.</summary>
    internal static IEnumerable<SyntaxNode> OwnNodes(this SyntaxNode? body) =>
        body?.DescendantNodesAndSelf(node => node is not AnonymousFunctionExpressionSyntax
                                             && node is not LocalFunctionStatementSyntax)
        ?? [];
}
