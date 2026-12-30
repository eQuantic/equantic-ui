using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// A collection expression over a type whose twin carries its own methods: a class or a struct of the app's, or of the
/// vocabulary. It makes the type, as C# makes it: through the method its <c>[CollectionBuilder]</c> names, handed the elements,
/// or through its constructor and one <c>Add</c> per element, an extension's among them, each element evaluated
/// and added before the next one is. It went out as an array, on which every member of the type threw (#3286).
/// </summary>
internal static class CollectionOfAType
{
    /// <summary>The name the collection has where its adds are bound, and the one an element of a spread has.</summary>
    private const string Held = "__held", Item = "__item";

    /// <summary>
    /// What <paramref name="collection"/> makes, or null where it is written for a type of .NET's, whose shape here is
    /// another's to say.
    /// </summary>
    /// <param name="collection">The expression.</param>
    /// <param name="element">One of its elements as an array holds it, converted to the type the collection holds.</param>
    /// <param name="spread">The sequence a spread copies.</param>
    /// <param name="context">The conversion.</param>
    public static JsExpr? Of(CollectionExpressionSyntax collection, Func<CollectionElementSyntax, ITypeSymbol?, JsExpr> element,
        Func<SpreadElementSyntax, JsExpr> spread, ConversionContext context)
    {
        if (context.SemanticHelper.GetOperation(collection) is ICollectionExpressionOperation { Type: ITypeParameterSymbol { Name: var erased } })
            return ObjectCreationStrategy.OfATypeParameter(collection, erased, "a collection expression", context);
        if (context.SemanticHelper.GetOperation(collection) is not ICollectionExpressionOperation
            {
                Type: INamedTypeSymbol type, ConstructMethod: { } makes,
            } made
            || !ImpliedCall.TwinCarries(type))
            return null;
        var arguments = made.ConstructArguments.OfType<IArgumentOperation>().ToList();
        var elements = collection.Elements.Where(one => one is not WithElementSyntax).ToList();
        if (makes.MethodKind == MethodKind.Constructor)
            return ObjectInitializer.Over(ObjectCreationStrategy.ForACollection(type, makes, arguments, collection, context), type,
                target => Added(target, type, collection, elements, spread, context), context);

        // The builder takes the elements as one span, last, and what a with(…) gives before it.
        var held = (makes.Parameters[^1].Type as INamedTypeSymbol)?.TypeArguments.FirstOrDefault();
        JsExpr Argument(ExpressionSyntax argument) => argument == collection
            ? JsExpr.Array(elements.Select(one => element(one, held)).ToList())
            : VariableReference.Argument(argument, context);
        return BoundArguments.Of(makes, arguments, Argument) is { } bound
            ? InvocationStrategy.OfATwin(makes, bound.InParameterOrder(), collection, context)
            : JsExpr.Opaque(context.Unhandled(collection, "collection expression"));
    }

    private static IReadOnlyList<JsExpr> Added(JsExpr target, INamedTypeSymbol type, CollectionExpressionSyntax collection,
        IReadOnlyList<CollectionElementSyntax> elements, Func<SpreadElementSyntax, JsExpr> spread, ConversionContext context)
    {
        // As the file has it: a strategy that rebuilt the expression put a name of its own in it, which C# does not know.
        var written = context.SemanticHelper.Original(collection) as CollectionExpressionSyntax ?? collection;
        var adds = context.SemanticModel is { } model ? Bound(type, written, model) : null;
        return elements.Select((element, at) =>
        {
            var (add, bound) = adds is null ? (null, null) : adds[at];
            JsExpr? Through(ExpressionSyntax written, JsExpr? item) => add is null ? null
                : AddedElement.Through(target, type, add, bound, [written], _ => item ?? context.Converter.ConvertIr(written), element, context,
                    item is null ? null : (Item, element.ToString()));
            return element switch
            {
                ExpressionElementSyntax one => Through(one.Expression, null),
                // Each is added as the sequence gives it, before the next one is asked for.
                SpreadElementSyntax all when Through(all.Expression, ItemOf(all, add, context)) is { } added =>
                    JsExpr.Call(JsExpr.Identifier("Array.from"), spread(all), ElementFunction.Of(added, context)),
                _ => null,
            } ?? JsExpr.Opaque(context.Unhandled(element, "collection expression"));
        }).ToList();
    }

    /// <summary>An element of the sequence <paramref name="spread"/> copies, as the <c>Add</c> takes it.</summary>
    private static JsExpr ItemOf(SpreadElementSyntax spread, IMethodSymbol? add, ConversionContext context) =>
        context.SemanticHelper.GetOperation(spread) is ISpreadOperation { ElementType: { } element } operation
            ? ValueFlow.Apply(operation.GetElementConversion(), element, add?.Parameters.FirstOrDefault()?.Type, null, null, ElementFunction.Element, context)
            : ElementFunction.Element;

    /// <summary>The methods C# calls to make <paramref name="collection"/>: the builder's, or the <c>Add</c> of each element.</summary>
    public static IEnumerable<ISymbol?> Called(CollectionExpressionSyntax collection, SemanticModel model) =>
        model.GetOperation(collection) is ICollectionExpressionOperation { Type: INamedTypeSymbol type, ConstructMethod: { } makes } made && ImpliedCall.TwinCarries(type)
            ? [makes, .. Adds(made, model).Select(added => added.Add)]
            : [];

    /// <summary>Each element of <paramref name="made"/> with the <c>Add</c> C# calls for it, where the type is made by its constructor.</summary>
    public static IEnumerable<(CollectionElementSyntax Element, IMethodSymbol Add)> Adds(ICollectionExpressionOperation made, SemanticModel model)
    {
        if (made is not { Type: INamedTypeSymbol type, ConstructMethod.MethodKind: MethodKind.Constructor, Syntax: CollectionExpressionSyntax collection }
            || !ImpliedCall.TwinCarries(type) || Bound(type, collection, model) is not { } bound)
            yield break;
        foreach (var (element, (add, _)) in collection.Elements.Where(one => one is not WithElementSyntax).Zip(bound))
            if (add is not null) yield return (element, add);
    }

    /// <summary>
    /// The <c>Add</c> C# calls for each element of <paramref name="collection"/>, which the bound tree does not name, with the call it
    /// makes: bound where the expression is written, over a collection of the type, each on the line its element starts at, which is
    /// the one a caller-info parameter is handed. Null where the type cannot be written there or nothing is bound.
    /// </summary>
    private static IReadOnlyList<(IMethodSymbol? Add, IInvocationOperation? Call)>? Bound(INamedTypeSymbol type, CollectionExpressionSyntax collection,
        SemanticModel model)
    {
        var elements = collection.Elements.Where(one => one is not WithElementSyntax).ToList();
        if (elements.Count == 0) return [];
        if (SpeculatedLambda.Written(type) is not { } named) return null;
        var body = new StringBuilder($"async () => {{ {named} {Held} = default!;\n");
        foreach (var element in elements)
        {
            var line = element.GetLocation().GetMappedLineSpan().StartLinePosition.Line + 1;
            body.Append(element switch
            {
                SpreadElementSyntax spread => $"foreach (var {Item} in {spread.Expression})\n#line {line}\n{Held}.Add({Item});\n",
                _ => $"#line {line}\n{Held}.Add({((ExpressionElementSyntax)element).Expression});\n",
            });
        }
        body.Append('}');
        if (SpeculatedLambda.At(collection, SyntaxFactory.ParseExpression(body.ToString(), options: ParseDefaults.Options), model) is not var (root, bound))
            return null;
        // The calls stand where they were written above: a statement each, or a spread's loop over one.
        var block = root.DescendantNodes().OfType<ParenthesizedLambdaExpressionSyntax>().First().Block!;
        return block.Statements.Skip(1)
            .Select(statement => (InvocationExpressionSyntax)((ExpressionStatementSyntax)(statement is ForEachStatementSyntax loop ? loop.Statement : statement)).Expression)
            .Select(call => (bound.GetSymbolInfo(call).Symbol as IMethodSymbol, bound.GetOperation(call) as IInvocationOperation))
            .ToList();
    }
}
