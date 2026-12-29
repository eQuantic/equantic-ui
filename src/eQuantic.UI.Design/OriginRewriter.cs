using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Design;

/// <summary>
/// The native twin of the JS emitter's design mode: every expression that CONSTRUCTS a node is
/// rewritten to stamp the C# span that built it, so a rendered Photon frame can answer "what is at
/// this pixel" with a file and a selection — the same identity the web canvas runs on.
/// <para>
/// C#-to-C#, applied to the compilation the frame is emitted from and never to anything a user
/// ships: <c>new Box(…)</c> becomes <c>VisualNode.DesignOrigin.Stamp(new Box(…), "path|s:c|e:c")</c>.
/// Invocations whose return type is a node are wrapped too — a helper method's call site is the
/// honest answer for a subtree built elsewhere — but the stamp helper keeps the FIRST origin, so a
/// construction's own exact span always beats the call that merely returned it.
/// </para>
/// <para>
/// Spans are taken from the ORIGINAL nodes before any rewriting moves them, and the rewritten call
/// is parsed from text: positions inside the new tree mean nothing and are never read.
/// </para>
/// <para>
/// A <c>new(…)</c> takes its type from where it stands, which the stamp's argument no longer says, so the call says it:
/// <c>Stamp&lt;global::App.Card&gt;(new(…), …)</c>. One whose type has no name there, an anonymous type's row in a generic
/// component, is left as it is written: it loses its origin, and the frame is drawn.
/// </para>
/// </summary>
internal sealed class OriginRewriter : CSharpSyntaxRewriter
{
    private readonly SemanticModel _model;
    private readonly string _path;

    private OriginRewriter(SemanticModel model, string path)
    {
        _model = model;
        _path = path;
    }

    /// <summary>The tree with every node construction stamped, or the tree itself when it has none.</summary>
    public static SyntaxNode Rewrite(SyntaxTree tree, SemanticModel model)
    {
        var rewriter = new OriginRewriter(model, tree.FilePath);
        return rewriter.Visit(tree.GetRoot());
    }

    public override SyntaxNode? VisitObjectCreationExpression(ObjectCreationExpressionSyntax node)
    {
        var visited = base.VisitObjectCreationExpression(node);
        return visited is ExpressionSyntax expression && IsNode(_model.GetTypeInfo(node).Type)
            ? Stamp(expression, node)
            : visited;
    }

    public override SyntaxNode? VisitImplicitObjectCreationExpression(ImplicitObjectCreationExpressionSyntax node)
    {
        var visited = base.VisitImplicitObjectCreationExpression(node);
        return visited is ExpressionSyntax expression && _model.GetTypeInfo(node).Type is { } type && IsNode(type)
               && NameOf(type, node.SpanStart) is { } name
            ? Stamp(expression, node, $"<{name}>")
            : visited;
    }

    public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        var visited = base.VisitInvocationExpression(node);
        return visited is ExpressionSyntax expression
               && _model.GetSymbolInfo(node).Symbol is IMethodSymbol method
               && IsNode(method.ReturnType)
            ? Stamp(expression, node)
            : visited;
    }

    /// <summary>The type as code at <paramref name="position"/> can write it, or null where what is written there would be no
    /// type or another one.</summary>
    private string? NameOf(ITypeSymbol type, int position)
    {
        var name = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var read = _model.GetSpeculativeTypeInfo(position, SyntaxFactory.ParseTypeName(name), SpeculativeBindingOption.BindAsTypeOrNamespace).Type;
        return SymbolEqualityComparer.Default.Equals(read, type) ? name : null;
    }

    /// <summary>By name up the base chain, the same answer <c>RenderNative</c> gives for "is this a
    /// component" — symbol identity would be stricter and wrong across the ref/impl divide.</summary>
    private static bool IsNode(ITypeSymbol? type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current is { Name: "VisualNode", ContainingNamespace: { Name: "Primitives", ContainingNamespace: { Name: "UI", ContainingNamespace.Name: "eQuantic" } } }) return true;
        }
        return false;
    }

    private ExpressionSyntax Stamp(ExpressionSyntax rewritten, SyntaxNode original, string typed = "")
    {
        var span = original.GetLocation().GetLineSpan();
        var origin = $"{_path}|{span.StartLinePosition.Line}:{span.StartLinePosition.Character}"
                     + $"|{span.EndLinePosition.Line}:{span.EndLinePosition.Character}";

        return SyntaxFactory.InvocationExpression(
            SyntaxFactory.ParseExpression("global::eQuantic.UI.Primitives.VisualNode.DesignOrigin.Stamp" + typed),
            SyntaxFactory.ArgumentList(SyntaxFactory.SeparatedList(new[]
            {
                SyntaxFactory.Argument(rewritten),
                SyntaxFactory.Argument(SyntaxFactory.LiteralExpression(
                    SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(origin))),
            })));
    }
}
