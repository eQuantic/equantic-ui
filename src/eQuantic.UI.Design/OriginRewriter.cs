using eQuantic.UI.Compiler.CodeGen;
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
/// <c>Stamp&lt;Card&gt;(new(…), …)</c>. One whose type has no name there, an anonymous type's row in a generic
/// component, is left as it is written: it loses its origin, and the frame is drawn.
/// </para>
/// <para>
/// What stands after a <c>?.</c> is no expression without what stands before it, so a call there is stamped around the whole,
/// <c>Stamp(_card?.Header(), …)</c>, with the span of the call, which is the one the web canvas says. Stamped where it
/// stands, it left a tree no compiler reads, and the frame was an exception (#3307).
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
        return visited is ExpressionSyntax expression && _model.GetTypeInfo(node).Type is { } type && type.IsVisualNode()
               && Construction.NameOf(type, _model, node.SpanStart) is { } name
            ? Stamp(expression, node, $"<{name}>")
            : visited;
    }

    public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node)
    {
        var visited = base.VisitInvocationExpression(node);
        return visited is ExpressionSyntax expression && AnswersANode(node) && !IsBehindAGuard(node)
            ? Stamp(expression, node)
            : visited;
    }

    public override SyntaxNode? VisitConditionalAccessExpression(ConditionalAccessExpressionSyntax node)
    {
        var visited = base.VisitConditionalAccessExpression(node);
        var last = node.WhenNotNull;
        while (last is ConditionalAccessExpressionSyntax further) last = further.WhenNotNull;
        return visited is ExpressionSyntax expression && last is InvocationExpressionSyntax call && AnswersANode(call)
               && !IsBehindAGuard(node) && !AssignsWhatItsGuardSays(node)
            ? Stamp(expression, call)
            : visited;
    }

    /// <summary>
    /// Whether a guarded call assigns a variable the code around it reads, <c>_card?.Header(out var height)</c>, one it declares
    /// itself among them. C# knows one assigned where the answer is not null, and reads that off the <c>?.</c> itself: behind a stamp
    /// it knows nothing, and the code after it no longer compiles. Such a call loses its origin, and the frame is drawn. What a
    /// lambda handed to the call declares is the lambda's.
    /// </summary>
    private bool AssignsWhatItsGuardSays(ConditionalAccessExpressionSyntax node)
    {
        return _model.AnalyzeDataFlow(node) is { Succeeded: true } flow && flow.WrittenInside.Any(written => !IsOfALambda(written));

        bool IsOfALambda(ISymbol written) => written.DeclaringSyntaxReferences.Any(declaration => node.Span.Contains(declaration.Span)
            && declaration.GetSyntax().Ancestors().TakeWhile(around => around != node).Any(around => around is AnonymousFunctionExpressionSyntax));
    }

    /// <summary>Whether a call answers a node, and by value: what one answers by <c>ref</c> is a place to write to, which the
    /// stamp's answer is not.</summary>
    private bool AnswersANode(InvocationExpressionSyntax call) =>
        _model.GetSymbolInfo(call).Symbol is IMethodSymbol { RefKind: RefKind.None } method && IsNode(method.ReturnType);

    /// <summary>A node's type, or a type parameter whose argument can only be one: <c>new T()</c> makes a node where
    /// <c>T</c> is held to be one.</summary>
    private static bool IsNode(ITypeSymbol? type) =>
        type.IsVisualNode() || type is ITypeParameterSymbol parameter && parameter.ConstraintTypes.Any(IsNode);

    /// <summary>Whether <paramref name="node"/> starts at a <c>?.</c> or a <c>?[</c>, and so is a part of the expression that
    /// guards it.</summary>
    private static bool IsBehindAGuard(ExpressionSyntax node) => node switch
    {
        MemberBindingExpressionSyntax or ElementBindingExpressionSyntax => true,
        InvocationExpressionSyntax call => IsBehindAGuard(call.Expression),
        MemberAccessExpressionSyntax member => IsBehindAGuard(member.Expression),
        ElementAccessExpressionSyntax element => IsBehindAGuard(element.Expression),
        ConditionalAccessExpressionSyntax guarded => IsBehindAGuard(guarded.Expression),
        PostfixUnaryExpressionSyntax postfix => IsBehindAGuard(postfix.Operand),
        _ => false,
    };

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
