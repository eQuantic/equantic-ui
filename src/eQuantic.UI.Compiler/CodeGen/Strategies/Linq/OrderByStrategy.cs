using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Linq;

/// <summary>
/// The LINQ operators that order by a key: <c>OrderBy</c>, <c>ThenBy</c>, their descending forms, <c>Order</c>,
/// <c>OrderDescending</c>, <c>MinBy</c> and <c>MaxBy</c>, each through the runtime's (<c>$eq.query.orderBy</c>…,
/// <c>$eq.linq.minBy</c>…) with the order its key takes.
/// <para>
/// The runtime reads each key once an element, over a source copied once, in .NET's order (#2767): a comparator
/// written here read the keys of both sides at every comparison, so a key that draws gave some orders more often than
/// others. The order is the key TYPE's, by the one table (<see cref="ValueOrdering"/>), or the comparer's the call is
/// handed (<see cref="SortOrders"/>), where <c>&lt;</c> ordered text by code unit, a decimal by its text and an enum by
/// its member's name, and a comparer was dropped (#2991). An ordering is a value of the runtime's own that holds its
/// keys, so a <c>ThenBy</c> of one held in a local or a field refines it, where only a chain written in one expression did.
/// </para>
/// </summary>
public class OrderByStrategy : IExpressionIrStrategy
{
    public int Priority => 10;

    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        if (node is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access }
            || Template(access.Name.Identifier.ValueText) is null) return false;
        return context.SemanticHelper.GetSymbol(node) switch
        {
            IMethodSymbol method => context.SemanticHelper.IsLinqExtension(method.ContainingType),
            null => context.CanGuess(node),
            _ => false,
        };
    }

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var invocation = (InvocationExpressionSyntax)node;
        var access = (MemberAccessExpressionSyntax)invocation.Expression;
        var name = access.Name.Identifier.ValueText;
        var template = Template(name)!;
        // The source goes in as it is: the runtime reads it when the ordering is walked (#685), through the one
        // place every operator reads its source.
        var source = LinqSource.Lazy(access.Expression, context);
        context.UsedHelpers.Add(Eq.Import);

        if (context.SemanticHelper.GetSymbol(invocation) is not IMethodSymbol method) return Guessed(invocation, name, template, source, context);

        // MinBy and MaxBy of no element answer null where the element may be one, and throw where it may not. Of a type
        // parameter that says neither, nothing in the browser says which.
        var element = method.TypeArguments[0];
        if (name is "MinBy" or "MaxBy")
        {
            if (element is ITypeParameterSymbol { IsValueType: false, IsReferenceType: false })
            {
                context.Report(invocation, ConversionSeverity.Error, "EQ1004",
                    $"'{name}' of no element answers null where '{element.Name}' is a class and throws where it is a value, and the browser "
                    + $"cannot say which '{element.Name}' stands for. Constrain it, 'where {element.Name} : class' or 'where {element.Name} : struct', "
                    + "or take the least where the element's type is known.");
                return SortOrders.Refused(invocation);
            }

            if (!element.IsValueType || element.IsNullableValue()) template = template.Replace("{order}", "{order}, true");
        }

        var takesAKey = name is not ("Order" or "OrderDescending");
        var comparer = method.Parameters.FirstOrDefault(parameter => parameter.Type.Name == "IComparer")?.Ordinal;
        return SortOrders.Call(template, source, invocation, method, comparer, method.TypeArguments[takesAKey ? 1 : 0], context, byKey: true);
    }

    /// <summary>With no model to ask, the key's own order by <c>&lt;</c>, which numbers have. A comparer cannot be told
    /// from what it is, so a call that hands one is refused.</summary>
    private static JsExpr Guessed(InvocationExpressionSyntax invocation, string name, string template, JsExpr source, ConversionContext context)
    {
        var arguments = invocation.ArgumentList.Arguments;
        if (arguments.Count != (name is "Order" or "OrderDescending" ? 0 : 1))
            return JsExpr.Opaque(context.Unhandled(invocation, $"{name} with a comparer"));
        return JsExpr.Template(template.Replace("{order}", $"{Eq.SortOrder}('value', 'comparable')"),
            [source, .. arguments.Select(argument => context.Converter.ConvertIr(argument.Expression))]);
    }

    /// <summary>The runtime's call over the operator's parameters: <c>{0}</c> its source, <c>{1}</c> its key selector.</summary>
    private static string? Template(string name) => name switch
    {
        "OrderBy" => $"{Eq.Query}.orderBy({{0}}, {{1}}, {{order}})",
        "OrderByDescending" => $"{Eq.Query}.orderBy({{0}}, {{1}}, {{order}}, true)",
        "ThenBy" => $"{Eq.Query}.thenBy({{0}}, {{1}}, {{order}})",
        "ThenByDescending" => $"{Eq.Query}.thenBy({{0}}, {{1}}, {{order}}, true)",
        "Order" => $"{Eq.Query}.order({{0}}, {{order}})",
        "OrderDescending" => $"{Eq.Query}.order({{0}}, {{order}}, true)",
        "MinBy" => $"{Eq.LinqMinBy}({{0}}, {{1}}, {{order}})",
        "MaxBy" => $"{Eq.LinqMaxBy}({{0}}, {{1}}, {{order}})",
        _ => null,
    };
}
