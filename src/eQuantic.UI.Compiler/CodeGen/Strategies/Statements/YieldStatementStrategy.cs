using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Statements;

/// <summary>
/// <c>yield return</c>/<c>yield break</c>. Inside an iterator the converter names a buffer
/// (<see cref="ConversionContext.Iterator"/>): a yield pushes into it and a break returns it,
/// since every sequence in the emitted world is an array. Inside an async one a yield hands its item to the loop and waits for it to
/// ask for the next, a loop that left by then has it return, and so does a break (#2889). With none in force the body was not lowered as an
/// iterator's (<see cref="FunctionBody"/>), and a <c>yield</c> written as JavaScript's own is one no module loads
/// with (#2884), so the build fails.
/// </summary>
public class YieldStatementStrategy : IStatementStrategy
{
    public bool CanConvert(StatementSyntax node, ConversionContext context)
    {
        return node is YieldStatementSyntax;
    }

    public JsStatement Convert(StatementSyntax node, ConversionContext context)
    {
        var yieldStmt = (YieldStatementSyntax)node;
        if (context.Iterator is not { } target)
        {
            context.Report(node, ConversionSeverity.Error, "EQ1004",
                "This `yield` stands in a body that was not written as an iterator's, and has no JavaScript of its own. "
                + "Move the iterator into a method and call it, and report the shape it stood in.");
            return JsStatement.Return(null);
        }
        if (yieldStmt.Kind() == SyntaxKind.YieldBreakStatement)
            return JsStatement.Return(target.IsAsync ? null : JsExpr.Identifier(target.Name));

        // What the value declares is hoisted in front, as a return's is (enclosing block).
        var declared = ExpressionVariableScanner.InFrontOf(yieldStmt, yieldStmt.Expression, context);
        var value = context.Converter.ConvertIr(yieldStmt.Expression!);
        return JsStatement.Hoisted(declared, target.IsAsync
            ? JsStatement.If(JsExpr.Prefix("await", JsExpr.Call(JsExpr.Identifier(target.Name), value)), JsStatement.Return(null), null)
            : JsStatement.Expression(JsExpr.Call(JsExpr.Member(JsExpr.Identifier(target.Name), "push"), value)));
    }

    public int Priority => 10;
}
