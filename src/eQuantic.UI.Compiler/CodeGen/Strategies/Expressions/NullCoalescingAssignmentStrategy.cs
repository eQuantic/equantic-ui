using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// Strategy for null-coalescing assignment operator.
/// Handles: x ??= y -> x = x ?? y (or x ?? (x = y))
/// </summary>
public class NullCoalescingAssignmentStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        if (node is not AssignmentExpressionSyntax assignment)
            return false;

        return assignment.Kind() == SyntaxKind.CoalesceAssignmentExpression;
    }

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var assignment = (AssignmentExpressionSyntax)node;

        // A PLACE (a dictionary's entry, an entry of an indexer the twin carries, #427) reads before it
        // coalesces, and writes only when that read is null, as C# calls the setter only then. A
        // dictionary's read throws for a key that is not there, as .NET's does: `m[k] ??= v` on a
        // missing key is a KeyNotFoundException, not an insert. The receiver and the keys are bound
        // once each; the value is evaluated only when it is written. An element of an array is one too, whose
        // position is checked by that read (#2886).
        var place = Place.Written(assignment.Left, context);
        var target = place is null ? context.Converter.ConvertIr(assignment.Left) : null;
        var value = context.Converter.ConvertIr(assignment.Right);

        // A value that could change the storage a member of a value is in is evaluated before that value is given its copy,
        // and all of it runs only where the target is null (StorageWrite).
        if (context.Writing is { TakesItsCopies: true } write)
            return write.Coalesced(place?.First() ?? target!, value,
                written => place?.Back(written) ?? JsExpr.Binary(target!, "=", written), ValueCopies.Before(assignment, context));

        if (place is not null) return place.Coalesce(value);

        return ReadModifyWrite.Coalesce(target!, value);
    }

    public int Priority => 15; // Higher than AssignmentExpressionStrategy (10)
}
