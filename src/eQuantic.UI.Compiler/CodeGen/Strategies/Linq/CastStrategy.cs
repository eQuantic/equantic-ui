using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Linq;

/// <summary>
/// <c>source.Cast&lt;T&gt;()</c>: each element as <c>(T)(object)x</c> reads it, which is what .NET's walk does. A member
/// or a float held in a box leaves it, one on its way into <c>object</c> enters one, and an enum's member asked for as
/// its number is that number. The source was handed back as it was, so <c>Cast&lt;Tone&gt;()</c> over an
/// <c>object[]</c> answered boxes and <c>Enum.GetValues&lt;Tone&gt;().Cast&lt;int&gt;()</c> the members' keys (#2626).
/// Where the cast changes nothing the browser holds, the source is still what it answers.
/// </summary>
public class CastStrategy : IExpressionIrStrategy
{
    public int Priority => 10;

    public bool CanConvert(SyntaxNode node, ConversionContext context) => context.IsLinqMethod(node, "Cast");

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var invocation = (InvocationExpressionSyntax)node;
        return Of(((MemberAccessExpressionSyntax)invocation.Expression).Expression,
            OfTypeStrategy.Written(context.SemanticHelper.Original(invocation)), context);
    }

    /// <summary>Every element of <paramref name="source"/> as the type written, which <c>OfType</c> answers too where the
    /// source is one of that type to the CLR.</summary>
    internal static JsExpr Of(ExpressionSyntax source, TypeSyntax? written, ConversionContext context)
    {
        var item = ElementFunction.Element;
        var cast = Cast(source, written, item, context);
        if (ReferenceEquals(cast, item)) return LinqSource.Ir(source, context);

        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier($"{Eq.Query}.select"), LinqSource.Lazy(source, context),
            ElementFunction.Of(cast, context));
    }

    /// <summary>The element as the type argument holds it, or <paramref name="item"/> itself where that is one value.</summary>
    private static JsExpr Cast(ExpressionSyntax source, TypeSyntax? written, JsExpr item, ConversionContext context)
    {
        if (written is null || context.SemanticHelper.GetType(written) is not { } type
            || OfTypeStrategy.ElementType(source, context) is not { } element
            || context.SemanticModel?.Compilation is not CSharpCompilation compilation)
            return item;
        var conversion = compilation.ClassifyConversion(element, type);
        // Only what a box allows: C#'s own conversion of an int to a long is none, and .NET refuses the element.
        var allowed = conversion.IsBoxing || conversion.IsUnboxing || conversion is { IsReference: true, IsImplicit: true }
            || conversion.IsEnumeration && SymbolEqualityComparer.Default.Equals(Underlying(element), Underlying(type));
        return allowed ? ValueFlow.Apply(conversion, element, type, null, null, item, context) : item;
    }

    /// <summary>The number under an enum, or the type itself.</summary>
    internal static ITypeSymbol Underlying(ITypeSymbol type) => (type as INamedTypeSymbol)?.EnumUnderlyingType ?? type;
}
