using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// A lambda no C# writes, BOUND where an expression of the file is written, so C# itself answers what a call there means: the
/// call a method group stands for (<see cref="Expressions.MethodGroupStrategy"/>), and the <c>Add</c> a collection expression
/// adds each element through (<see cref="Expressions.CollectionOfAType"/>), which the bound tree does not name.
/// </summary>
internal static class SpeculatedLambda
{
    /// <summary>
    /// <paramref name="lambda"/> bound in the scope of <paramref name="written"/>: as a statement inside a body, and as an
    /// initializer outside one. Null where the model does not hold the expression, or C# binds nothing there.
    /// </summary>
    /// <returns>The tree that was bound, and the model that answers for each node of it.</returns>
    public static (SyntaxNode Root, SemanticModel Model)? At(ExpressionSyntax written, ExpressionSyntax lambda, ConversionContext context) =>
        // An expression a strategy rebuilt, inside a ?. chain or a query, stands for the node it was written as, where
        // the model knows its scope. Asked of the rebuilt node, no model knew it (Copilot's second review of #958).
        context.SemanticModel is { } model ? At(context.SemanticHelper.Original(written), lambda, model) : null;

    /// <summary>The same, for an expression as the file has it.</summary>
    public static (SyntaxNode Root, SemanticModel Model)? At(SyntaxNode original, ExpressionSyntax lambda, SemanticModel model)
    {
        if (!ReferenceEquals(original.SyntaxTree, model.SyntaxTree)) return null;
        StatementSyntax statement = SyntaxFactory.ExpressionStatement(SyntaxFactory.AssignmentExpression(
            SyntaxKind.SimpleAssignmentExpression, SyntaxFactory.IdentifierName("_"), lambda));
        if (model.TryGetSpeculativeSemanticModel(original.SpanStart, statement, out var speculated)) return (statement, speculated);
        var initializer = SyntaxFactory.EqualsValueClause(SyntaxFactory.CastExpression(
            SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.ObjectKeyword)), SyntaxFactory.ParenthesizedExpression(lambda)));
        return model.TryGetSpeculativeSemanticModel(original.SpanStart, initializer, out speculated) ? (initializer, speculated) : null;
    }

    /// <summary>A type as C# writes it anywhere, or null for one no source can name.</summary>
    public static string? Written(ITypeSymbol type) =>
        Nameable(type) ? type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) : null;

    /// <summary>Whether a source can name the type: not an anonymous one, nor one that holds such a type.</summary>
    public static bool Nameable(ITypeSymbol type) => type switch
    {
        { TypeKind: TypeKind.Error or TypeKind.Pointer or TypeKind.FunctionPointer } => false,
        INamedTypeSymbol { IsAnonymousType: true } => false,
        IArrayTypeSymbol array => Nameable(array.ElementType),
        INamedTypeSymbol named => named.TypeArguments.All(Nameable) && (named.ContainingType is null || Nameable(named.ContainingType)),
        _ => true,
    };
}
