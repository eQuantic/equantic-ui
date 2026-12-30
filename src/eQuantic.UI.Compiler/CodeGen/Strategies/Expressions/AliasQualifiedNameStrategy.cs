using eQuantic.UI.Compiler.CodeGen.Ir;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// A type named past an alias where an expression goes, <c>global::Kid.Count</c>: the type itself, wherever the alias starts
/// looking for it. Only a type of the global namespace is written so on its own, since any other is a member of its
/// namespace (<c>global::App.Kid</c>), and it was refused as a construct with no translation (#2986).
/// </summary>
internal sealed class AliasQualifiedNameStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context) => node is AliasQualifiedNameSyntax;

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var aliased = (AliasQualifiedNameSyntax)node;
        return context.SemanticHelper.GetSymbol(aliased) is INamedTypeSymbol type && TypeReceiver.Of(type, aliased, context) is { } written
            ? written
            : context.Converter.ConvertIr(aliased.Name);
    }

    public int Priority => 5;
}
