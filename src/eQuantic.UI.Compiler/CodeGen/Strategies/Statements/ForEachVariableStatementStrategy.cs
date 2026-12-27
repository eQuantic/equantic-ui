using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Statements;

/// <summary>
/// <c>foreach (var (k, v) in pairs)</c> — a deconstructing loop becomes <c>for (const [k, v] of …)</c>.
/// A dictionary is iterable as it is: the pairs its runtime class enumerates destructure AND answer
/// <c>.key</c>/<c>.value</c>, each key in its own type. A record or a struct is not iterable, and
/// destructures as every deconstruction does (<see cref="DeconstructionPattern"/>): by name, through
/// a <c>Deconstruct</c> the app wrote when it has one, in the body, where each element is at hand
/// (#486).
/// </summary>
public class ForEachVariableStatementStrategy : IStatementStrategy
{
    public bool CanConvert(StatementSyntax node, ConversionContext context)
    {
        return node is ForEachVariableStatementSyntax;
    }

    public JsStatement Convert(StatementSyntax node, ConversionContext context)
    {
        var foreachStmt = (ForEachVariableStatementSyntax)node;
        var deconstruction = DeconstructionPattern.Of(foreachStmt.Variable,
            context.SemanticHelper.GetDeconstructionInfo(foreachStmt),
            context.SemanticHelper.ForEachInfo(foreachStmt)?.ElementType, context);
        var pattern = deconstruction?.Pattern ?? ConvertDesignation(foreachStmt.Variable);
        var declared = ExpressionVariableScanner.Declarations(foreachStmt.Expression, context);
        // A class's public GetEnumerator() beside the interface's is called as the loop binds it
        // (IterableTwin.ForEachSource).
        var source = context.Converter.ConvertIr(foreachStmt.Expression);
        var sourceType = context.SemanticHelper.GetType(foreachStmt.Expression);
        IterableTwin.FenceForEach(foreachStmt, sourceType, context);
        var collection = JsExprWriter.Write(
            foreachStmt.AwaitKeyword.Value == null && context.SemanticHelper.ForEachInfo(foreachStmt) is { } info
            && IterableTwin.ForEachSource(info, sourceType, source, context.UsedHelpers) is { } bound
                ? bound
                : ForEachStatementStrategy.Walked(source, sourceType, context));

        var body = context.Converter.ConvertStatementIr(foreachStmt.Statement);
        var loopType = foreachStmt.AwaitKeyword.Value != null ? "for await" : "for";
        var parts = foreachStmt.Variable.DescendantNodesAndSelf().OfType<SingleVariableDesignationSyntax>().ToList();
        var keyword = ValueCopies.DeclaredAs(parts.Select(context.SemanticHelper.GetDeclaredSymbol), foreachStmt.Statement, context);
        // Through a Deconstruct the app wrote, at the top or at a nested level, or with a part its
        // variable's type converts (#542), each element is named and destructured in the body, where
        // the converted part is declared from its temporary. `$` cannot begin a C# identifier, so the
        // element's name shadows nothing the body reads. So is one whose part has the name of an outer variable the loop
        // goes over.
        var hidden = OuterNames.AreHidden(foreachStmt.Expression, parts.Select(part => part.Identifier.ValueText), context);
        var loop = hidden && deconstruction is null
            ? JsStatement.Headed($"{loopType} (const $element of {collection})", JsStatement.Block(
                [JsStatement.Raw($"{keyword} {pattern} = $element;"), body]))
            : deconstruction is { } lowered
            && (hidden || lowered.Called is not null || lowered.Steps.Count > 0 || lowered.Declared.Count > 0)
            ? JsStatement.Headed($"{loopType} (const $element of {collection})", JsStatement.Block(
            [
                JsStatement.Raw($"{keyword} {pattern} = {JsExprWriter.Write(lowered.Called is { } called ? DeconstructionPattern.Through(called, lowered.Receiver, foreachStmt.Variable, JsExpr.Identifier("$element"), context) : JsExpr.Identifier("$element"))}{DeconstructionPattern.StepDeclarators(lowered, context)};"),
                body,
            ]))
            : JsStatement.Headed($"{loopType} ({keyword} {pattern} of {collection})", body);
        // What the collection expression declares is the loop's own (see ForEachStatementStrategy).
        return declared.Length == 0 ? loop : JsStatement.Block([JsStatement.Raw(declared.TrimEnd()), loop]);
    }

    private static string ConvertDesignation(ExpressionSyntax variable) => variable switch
    {
        DeclarationExpressionSyntax declaration => ExpressionVariableScanner.BindingPattern(declaration.Designation),
        TupleExpressionSyntax tuple =>
            "[" + string.Join(", ", tuple.Arguments.Select(a => ConvertDesignation(a.Expression))) + "]",
        _ => variable.ToString(),
    };

    public int Priority => 0;
}
