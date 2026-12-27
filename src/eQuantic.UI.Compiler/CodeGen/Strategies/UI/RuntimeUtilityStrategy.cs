using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.UI;

/// <summary>
/// The class builder of the web's escape hatch, whose twin is on the runtime's <c>$eq.css</c>: <c>ClassBuilder.Create()</c>
/// starts a chain there, a member of a builder is the twin's own, and the functions of <c>ClassBuilderExtensions</c> are
/// functions of the namespace.
/// </summary>
public class RuntimeUtilityStrategy : IExpressionIrStrategy
{
    private const string Namespace = "eQuantic.UI.Web.Styling";

    public int Priority => 50; // Higher priority to intercept before generic invocation

    public bool CanConvert(SyntaxNode node, ConversionContext context) =>
        node is InvocationExpressionSyntax invocation && Writes(context.SemanticHelper.GetSymbol(invocation) as IMethodSymbol);

    /// <summary>Whether a call of <paramref name="method"/> is written here, asked too by the fence that refuses a
    /// package's static before any strategy sees it.</summary>
    internal static bool Writes(IMethodSymbol? method) =>
        method?.ContainingType is { } type
        && type.ContainingNamespace?.ToDisplayString() == Namespace && type.ContainingAssembly?.IsSdk() == true;

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var invocation = (InvocationExpressionSyntax)node;
        if (context.SemanticHelper.GetSymbol(invocation) is not IMethodSymbol method)
            return context.Unhandled(invocation, "runtime utility");

        // Emitting $eq.* requires the single $eq import (resolved by the page import map).
        context.UsedHelpers.Add(Eq.Import);

        var receiver = method.IsStatic ? Home(method.ContainingType)
            : invocation.Expression is MemberAccessExpressionSyntax access ? context.Converter.ConvertIr(access.Expression)
            : null;
        // A shape neither covers, `builder?.When(…)`, arrives as a member BINDING, not a member access, and used to
        // ship raw C# here.
        return receiver is null
            ? context.Unhandled(invocation, "runtime utility")
            : JsExpr.Call(JsExpr.Member(receiver, method.Name.ToCamelCase()), Arguments(invocation, method, context));
    }

    /// <summary>
    /// What a static of <paramref name="type"/> is a member of: the class on the namespace, or the namespace itself
    /// for a static class's function. <c>ClassBuilderExtensions.JoinClasses</c> is <c>$eq.css.joinClasses</c>, and
    /// written through its class it named <c>$eq.css.classBuilderExtensions</c>, which the runtime does not have (#2552).
    /// </summary>
    private static JsExpr Home(INamedTypeSymbol type)
    {
        var css = JsExpr.Member(JsExpr.Identifier(Eq.Import), "css");
        return type.IsStatic ? css : JsExpr.Member(css, type.Name.ToCamelCase());
    }

    /// <summary>The call's arguments in their parameters' places, an array handed whole to the classes spread.</summary>
    private static List<JsExpr> Arguments(InvocationExpressionSyntax invocation, IMethodSymbol method, ConversionContext context)
    {
        var arguments = invocation.ArgumentList.Arguments;
        var written = arguments.Select(argument => OrNone(BoundArguments.Convert(argument, context), argument, method, context)).ToList();
        var places = BoundArguments.InPlaces(arguments, method);
        var last = Array.FindLastIndex(places, place => place is not null);
        return BoundArguments.PassedInPlaces(arguments, written, places, Enumerable.Range(0, last + 1),
            _ => JsExpr.Identifier("undefined"), packed: -1, context);
    }

    /// <summary>
    /// What <c>When(condition, classes)</c> spreads where <c>classes</c> may be null: nothing. C# hands the array over and
    /// <c>When</c> reads it only where the condition holds, <c>When(extra is not null, extra)</c>, while a spread reads it
    /// before the call. A value C# takes for one that is not null is asked too where a <c>!</c> says so.
    /// </summary>
    private static JsExpr OrNone(JsExpr written, ArgumentSyntax argument, IMethodSymbol method, ConversionContext context) =>
        written is JsSpread { Operand: { } classes } && method.Name == "When" && MayBeNull(argument.Expression, context)
            ? JsExpr.Spread(JsExpr.Binary(classes, "??", JsExpr.Array([])))
            : written;

    private static bool MayBeNull(ExpressionSyntax value, ConversionContext context) => value switch
    {
        ParenthesizedExpressionSyntax inner => MayBeNull(inner.Expression, context),
        ArrayCreationExpressionSyntax or ImplicitArrayCreationExpressionSyntax or CollectionExpressionSyntax => false,
        PostfixUnaryExpressionSyntax => true,
        _ => context.SemanticHelper.GetType(value)?.NullableAnnotation != NullableAnnotation.NotAnnotated,
    };
}
