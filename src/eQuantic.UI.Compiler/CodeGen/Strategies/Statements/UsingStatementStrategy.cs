using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Statements;

/// <summary>
/// <c>using (resource) body</c> → a block that binds the resource, runs the body in a
/// <c>try</c>, and disposes in the <c>finally</c> — through the runtime's <c>dispose()</c>
/// contract, guarded, since the value may not have one.
/// </summary>
public class UsingStatementStrategy : IStatementStrategy
{
    public bool CanConvert(StatementSyntax node, ConversionContext context)
    {
        return node is UsingStatementSyntax;
    }

    public JsStatement Convert(StatementSyntax node, ConversionContext context)
    {
        var usingStmt = (UsingStatementSyntax)node;
        var isAsync = usingStmt.AwaitKeyword.Value != null;
        // What the resources declare is the statement's own, Roslyn scopes it there, and the block this lowering opens is
        // exactly that scope. An expression is held under a name of the lowering's, one for every one: a nested using's
        // shadows it, and `$` cannot begin a C# identifier. A name drawn from a fresh Guid wrote another module on every
        // compile, which no pin could hold (found by #1865's emission shape).
        return JsStatement.Block(usingStmt.Declaration is { } declaration
            ? UsingLowering.Declared(declaration, isAsync, usingStmt.Statement, Body, context)
            : UsingLowering.Held("$disposable", context.SemanticHelper.GetType(usingStmt.Expression!), usingStmt.Expression, usingStmt.Expression!, isAsync,
                isWritten: false, Body, context));

        IReadOnlyList<JsStatement> Body() =>
            context.Converter.ConvertStatementIr(usingStmt.Statement) is var body && body is JsBlock block ? block.Statements : [body];
    }

    public int Priority => 0;
}
