using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The members C# finds by their name and calls where the code names none: the <c>Add</c> of each element of an initializer and of a
/// collection expression, the method a <c>[CollectionBuilder]</c> names, the <c>GetAwaiter</c> of what is awaited with the members of
/// its awaiter, the <c>GetEnumerator</c> of a loop and the <c>Deconstruct</c> of what is taken apart. What reads the code for
/// what it reaches asks here, once, beside the names it reads: which file a module's import means
/// (<see cref="Services.NamedSourceTypes"/>), what a component runs in the browser (<see cref="BrowserCode"/>) and whether what it runs
/// reads outside its object (<see cref="OutsideReads"/>) (#3286, #3294).
/// </summary>
internal static class CalledByCSharp
{
    /// <summary>Those <paramref name="node"/> calls itself, never what is under it.</summary>
    public static IEnumerable<ISymbol> At(SyntaxNode node, SemanticModel model) => (node switch
    {
        InitializerExpressionSyntax { RawKind: (int)SyntaxKind.CollectionInitializerExpression } filled =>
            filled.Expressions.Select(element => model.GetCollectionInitializerSymbolInfo(element).Symbol),
        CollectionExpressionSyntax collection => CollectionOfAType.Called(collection, model),
        AwaitExpressionSyntax awaited => AwaiterOfAType.Called(awaited, model),
        CommonForEachStatementSyntax loop =>
            [model.GetForEachStatementInfo(loop).GetEnumeratorMethod, .. loop is ForEachVariableStatementSyntax items ? Apart(model.GetDeconstructionInfo(items)) : []],
        AssignmentExpressionSyntax { Left: TupleExpressionSyntax or DeclarationExpressionSyntax } apart => Apart(model.GetDeconstructionInfo(apart)),
        RecursivePatternSyntax { PositionalPatternClause: not null } parts => [(model.GetOperation(parts) as IRecursivePatternOperation)?.DeconstructSymbol],
        _ => Enumerable.Empty<ISymbol?>(),
    }).OfType<ISymbol>();

    private static IEnumerable<ISymbol?> Apart(DeconstructionInfo taken) => [taken.Method, .. taken.Nested.IsDefault ? [] : taken.Nested.SelectMany(Apart)];
}
