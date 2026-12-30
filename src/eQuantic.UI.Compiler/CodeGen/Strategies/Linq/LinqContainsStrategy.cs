using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Linq;

/// <summary>
/// LINQ's <c>Contains</c> where it is handed a comparer, an array's among them, which C# binds to the one spans have, and in its
/// static form, <c>Enumerable.Contains(source, value)</c> (#3282).
/// <para>
/// The comparer finds the value: the source is walked and each element handed to it with the value, a set's own equality never
/// asked, as .NET walks one. It was dropped, and the value sought by the element type's equality, so
/// <c>words.Contains("A", StringComparer.OrdinalIgnoreCase)</c> was false over an <c>"a"</c>. The operators that KEEP their keys or
/// their elements refuse such a comparer (<see cref="CollectionComparerExtensions"/>), since what they build has a hash to find by;
/// this one keeps nothing.
/// </para>
/// </summary>
internal sealed class LinqContainsStrategy : IExpressionIrStrategy
{
    /// <summary>Above the refusal of a static form (<see cref="LinqStaticFormStrategy"/>) and above every strategy that takes a
    /// <c>Contains</c> by its receiver, a string's and a set's.</summary>
    public int Priority => 46;

    public bool CanConvert(SyntaxNode node, ConversionContext context) =>
        node is InvocationExpressionSyntax invocation
        && context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol { Name: "Contains" } method
        && (context.SemanticHelper.IsLinqExtension(method.ContainingType) && method.IsExtensionMethod
            ? method.MethodKind == MethodKind.Ordinary || Comparer(method) is not null
            : method.IsOfSpans() && method.MethodKind == MethodKind.ReducedExtension && Comparer(method) is { } comparer
                && ParameterTemplate.Filling(invocation, method, comparer.Ordinal) is not null);

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var invocation = (InvocationExpressionSyntax)node;
        var method = (IMethodSymbol)context.SemanticHelper.GetSymbol(invocation)!;
        var called = method.MethodKind == MethodKind.ReducedExtension && invocation.TryGetInstanceCall(out var receiver, out _) ? receiver : null;
        // The value's parameter, and the comparer's after it: the source is a parameter of the static form alone.
        var value = called is null ? 1 : 0;
        var written = Comparer(method) is { } parameter ? ParameterTemplate.Filling(invocation, method, parameter.Ordinal) : null;
        var comparer = JsExpr.Literal("null");
        var asksTheElement = true;
        if (written is not null)
        {
            if (context.SemanticHelper.GetOperation(written.Expression.Bare()) is not { } operation)
                return JsExpr.Opaque(context.Unhandled(invocation, "Contains with a comparer"));
            if (operation.EqualityAskedFor("Contains", context) is not { } asked) return JsExpr.Opaque(invocation.ToString());
            comparer = asked;
            asksTheElement = !operation.IsNeverNull();
        }

        context.UsedHelpers.Add(Eq.Import);
        // With no comparer to be handed, the source answers by its own Contains where it is a collection.
        if (Comparer(method) is null)
        {
            var sequence = ParameterTemplate.Filling(invocation, method, 0) is { } handed ? context.SemanticHelper.GetType(handed.Expression) : null;
            var found = ContainsStrategy.Found(method.TypeArguments[0], sequence, invocation, context);
            return ParameterTemplate.Call($"{Eq.Query}.contains({{0}}, {{1}}{found})", null, invocation, method, context, argument =>
                ParameterTemplate.Filling(invocation, method, 0) == argument ? LinqSource.Lazy(argument.Expression, context)
                : context.Converter.ConvertIr(argument.Expression));
        }

        // Asked where no comparer is, so one the call always hands leaves the elements' own equality alone, one kept on the server too.
        var equality = asksTheElement ? ElementEquality.Of(method.TypeArguments[0], invocation, context) ?? "false" : "false";
        var sought = $"{Eq.EqualTo}({{1}}, {(written is null ? "null" : "{2}")}, {equality})";
        return ParameterTemplate.Call($"{Eq.Query}.any({{0}}, {sought})", called is null ? null : LinqSource.Lazy(called, context),
            invocation, method, context, argument =>
                argument == written ? comparer
                : called is null && ParameterTemplate.Filling(invocation, method, value - 1) == argument ? LinqSource.Lazy(argument.Expression, context)
                : context.Converter.ConvertIr(argument.Expression));
    }

    private static IParameterSymbol? Comparer(IMethodSymbol method) => method.Parameters.FirstOrDefault(parameter => parameter.Type.IsEqualityComparer());
}
