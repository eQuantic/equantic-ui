using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// Indexing: <c>arr[i]</c>. An access of more than one key is a rectangular array's or an indexer's, a
/// <see cref="Place"/> either way (<c>grid[1, 2]</c> → <c>grid.item(1, 2)</c>). A C# 15 extension indexer lowers
/// to the static <c>item(receiver, …)</c> the emitter writes on the declaring class.
/// </summary>
public class ElementAccessStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        return node is ElementAccessExpressionSyntax;
    }

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var elementAccess = (ElementAccessExpressionSyntax)node;

        // C# 15 extension INDEXER (`seq[2]` bound to an extension block's this[]): the emitter
        // lowers the indexer to a static `item(receiver, …)` on the declaring class.
        if (context.SemanticHelper.GetSymbol(elementAccess) is IPropertySymbol { IsIndexer: true } indexer
            && indexer.ExtensionBlockHome() is { } extensionHome)
        {
            extensionHome.RegisterIntroduced(context);
            var receiver = VariableReference.Receiver(elementAccess.Expression, indexer, context) is { } reference
                ? JsExprWriter.Write(reference)
                : context.Converter.ConvertExpression(elementAccess.Expression);
            var keys = string.Join(", ", elementAccess.ArgumentList.Arguments
                .Select(a => context.Converter.ConvertExpression(a.Expression)));
            return JsExpr.Callish($"{extensionHome.TwinReference()}.item({receiver}, {keys})");
        }

        // An INSTANCE indexer a twin carries (#427) reads through its getter, `receiver.item(keys)`:
        // a subscript read a property named after the key, which no twin had. A list face's indexer
        // (IList<T>, IReadOnlyList<T>) reads through the runtime, an array's subscript and a twin's
        // getter alike, whichever the face holds (#586). A DICTIONARY READ fails
        // for a key that is not there, where the class's own `get` answers `undefined`, so the absence
        // would spread through the program instead of stopping it where .NET stops it. Only a READ: the
        // same syntax on the left of an assignment is how a key is ADDED. Both are a Place's read.
        if ((Indexer.LoweredAt(elementAccess, context) is not null
                || !IsAssignmentTarget(elementAccess) && DictionaryEntry.Of(elementAccess, context) is not null)
            && Place.Of(elementAccess, context, ValueCopies.CopiedReceiver(elementAccess, context)) is { } place)
            return place.Read();

        // More than one key: a rectangular array's element (#2651), and what no model can bind, which is that or an
        // indexer. Nothing else has a form here, and one subscript per key read a property of a property.
        if (elementAccess.ArgumentList.Arguments is not [{ Expression: var key }])
            return Place.Of(elementAccess, context) is { } element
                ? element.Read()
                : JsExpr.Opaque(context.Unhandled(elementAccess, "indexer's (it takes more than one key)"));

        return JsExpr.Index(context.Converter.ConvertIr(elementAccess.Expression), context.Converter.ConvertIr(key));
    }

    /// <summary>
    /// Whether this access CREATES the entry rather than reading it — which is only a plain
    /// assignment. `m[k] = v` puts a key there whether or not it was; `m[k] += 1` and `m[k]++`
    /// READ first and throw in .NET when the key is absent, so guarding them is not optional:
    /// without it an undefined walks into the arithmetic and the page gets NaN instead of the
    /// exception the server would have raised. `out`/`ref` write too.
    /// </summary>
    private static bool IsAssignmentTarget(ElementAccessExpressionSyntax access)
    {
        // Parentheses are not a context: `(m[k]) = v` is still the target of that assignment, and
        // reading through them would emit `($eq.mapGet(…)) = v`, which does not even parse.
        SyntaxNode node = access;
        while (node.Parent is ParenthesizedExpressionSyntax parenthesized) node = parenthesized;

        return node.Parent switch
        {
            // A COMPOUND assignment is NOT here: it reads first, and the assignment strategy
            // lowers it to a guarded read plus a plain write.
            AssignmentExpressionSyntax assignment =>
                assignment.Left == node && assignment.IsKind(SyntaxKind.SimpleAssignmentExpression),
            // ++ and -- also read first, and .NET throws for a key that is not there — but the
            // guarded read cannot BE the target (`$eq.mapGet(…)++` does not parse), so the target
            // stays plain and the unary strategy reads it through the guard (ReadModifyWrite).
            PrefixUnaryExpressionSyntax prefix =>
                prefix.IsKind(SyntaxKind.PreIncrementExpression) || prefix.IsKind(SyntaxKind.PreDecrementExpression),
            PostfixUnaryExpressionSyntax postfix =>
                postfix.IsKind(SyntaxKind.PostIncrementExpression) || postfix.IsKind(SyntaxKind.PostDecrementExpression),
            ArgumentSyntax { RefOrOutKeyword.RawKind: not 0 } => true,
            _ => false,
        };
    }

    public int Priority => 1;
}
