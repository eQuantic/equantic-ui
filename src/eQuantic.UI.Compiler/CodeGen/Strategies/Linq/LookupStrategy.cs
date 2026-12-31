using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Linq;

/// <summary>
/// The two members a lookup answers by a key, <c>ILookup&lt;TKey, TElement&gt;</c> or the concrete
/// <c>Lookup&lt;TKey, TElement&gt;</c> it is: its indexer <c>lookup[key]</c> and <c>lookup.Contains(key)</c>.
/// A lookup (from <see cref="LinqTableStrategy"/>'s
/// <c>ToLookup</c> / GroupBy) is represented as an array of groupings, each an items array carrying a
/// <c>key</c> property, so both search the groups for the one of that key: the indexer answers it, and,
/// matching .NET `ILookup`, an <b>empty sequence</b> (never throws) for an absent key; <c>Contains</c>
/// answers whether there is one. Equality is the key type's (<see cref="LinqKeys"/>), the one the groups
/// were built with. Priority above the generic element-access strategy and <see cref="ContainsStrategy"/>,
/// so it wins for lookup receivers: <c>Contains</c> was a collection's there, which looked for an ELEMENT
/// equal to the key among the groups and answered false for every key (#1145). The key is evaluated once,
/// before the search runs, where it ran once per group, and the search's name takes a `$` (#397).
/// <para>
/// A class of the app's is an <c>ILookup</c> as readily, and holds no array of groups: held as the interface
/// (<see cref="TypeSymbolExtensions.IsLookupFace"/>), the value says when the member is read whether its groups are
/// searched or its own <c>contains</c> or <c>item</c> is asked. The search threw over one (#3306).
/// </para>
/// </summary>
public class LookupStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context) => node switch
    {
        ElementAccessExpressionSyntax { ArgumentList.Arguments.Count: 1 } access =>
            IsLookup(context.SemanticHelper.GetType(access.Expression)),
        InvocationExpressionSyntax { ArgumentList.Arguments.Count: 1 } invocation =>
            invocation.TryGetInstanceCall(out _, out var name) && name.Identifier.ValueText == "Contains"
            && ContainsOf(invocation, context) is not null,
        _ => false,
    };

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        if (node is ElementAccessExpressionSyntax access)
        {
            var lookupType = context.SemanticHelper.GetType(access.Expression);
            return JsExpr.Template(Answer($"({Search("find", lookupType, node, context)} ?? [])", Indexer.Get, lookupType, context),
                [context.Converter.ConvertIr(access.Expression), context.Converter.ConvertIr(access.ArgumentList.Arguments[0].Expression)]);
        }

        var invocation = (InvocationExpressionSyntax)node;
        invocation.TryGetInstanceCall(out var receiver, out _);
        var face = ContainsOf(invocation, context)!.ContainingType;
        return JsExpr.Template(Answer(Search("some", face, invocation, context), "contains", face, context),
            [context.Converter.ConvertIr(receiver), context.Converter.ConvertIr(invocation.ArgumentList.Arguments[0].Expression)]);
    }

    /// <summary>The groups of the lookup <c>{0}</c> searched by <paramref name="method"/> for the one whose
    /// key is the key <c>{1}</c>, which the writer binds outside the search.</summary>
    private static string Search(string method, ITypeSymbol? lookupType, SyntaxNode at, ConversionContext context)
    {
        var keyType = lookupType is INamedTypeSymbol { TypeArguments: [var first, ..] } ? first : null;
        return $"{{0}}.{method}(($g) => {LinqKeys.Matches(keyType, "$g.key", "{1}", at, context)})";
    }

    /// <summary><paramref name="search"/>, what the groups of the lookup <c>{0}</c> answer, or for a value held as the
    /// interface that is no array of groups, what its own <paramref name="member"/> answers for the key <c>{1}</c>. A
    /// typed module knows the value as an array alone, and widens it there.</summary>
    private static string Answer(string search, string member, ITypeSymbol? lookupType, ConversionContext context) =>
        lookupType.IsLookupFace()
            ? $"(Array.isArray({{0}}) ? {search} : {(context.TypeAnnotations ? "({0} as any)" : "{0}")}.{member}({{1}}))"
            : search;

    /// <summary>The lookup's own <c>Contains(key)</c> a call binds to, or null for any other: a LINQ
    /// <c>Contains</c> over a lookup's groups is <see cref="ContainsStrategy"/>'s.</summary>
    private static IMethodSymbol? ContainsOf(InvocationExpressionSyntax invocation, ConversionContext context) =>
        context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol { IsStatic: false } method && IsLookup(method.ContainingType)
            ? method
            : null;

    /// <summary>Whether a type is <c>System.Linq.ILookup&lt;TKey, TElement&gt;</c>, what <c>ToLookup</c>
    /// answers, or <c>System.Linq.Lookup&lt;TKey, TElement&gt;</c>, the class it builds, which a cast, an
    /// <c>as</c> or a type pattern reaches (#1168).</summary>
    internal static bool IsLookup(ITypeSymbol? type) =>
        type is INamedTypeSymbol named
        && named.OriginalDefinition?.ContainingNamespace?.ToDisplayString() == "System.Linq"
        && named.OriginalDefinition.Name is "ILookup" or "Lookup";

    public int Priority => 12;
}
