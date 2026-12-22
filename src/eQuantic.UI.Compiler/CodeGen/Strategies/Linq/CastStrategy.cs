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
        // An array of an integer read as one of the other sign, or of an enum over that sign, is handed back as it is by
        // .NET, each element the same bits. A member held in its box leaves it first.
        if (OfTypeStrategy.HeldByAnArray(source, context) is { } held && IsOneArray(held, type)
            && !SymbolEqualityComparer.Default.Equals(Underlying(held), Underlying(type)))
        {
            var member = SymbolEqualityComparer.Default.Equals(element, held)
                ? item
                : ValueFlow.Apply(compilation.ClassifyConversion(element, held), element, held, null, null, item, context);
            return ValueFlow.Apply(compilation.ClassifyConversion(held, type), held, type, null, null, member, context);
        }
        var conversion = compilation.ClassifyConversion(element, type);
        // Only what a box allows: C#'s own conversion of an int to a long is none, and .NET refuses the element.
        var allowed = conversion.IsBoxing || conversion.IsUnboxing || conversion is { IsReference: true, IsImplicit: true }
            || conversion.IsEnumeration && SymbolEqualityComparer.Default.Equals(Underlying(element), Underlying(type));
        return allowed ? ValueFlow.Apply(conversion, element, type, null, null, item, context) : item;
    }

    /// <summary>Whether an array of <paramref name="held"/> is an array of <paramref name="asked"/> to the CLR: two
    /// integers of one width, signed or not, or the enums over them.</summary>
    internal static bool IsOneArray(ITypeSymbol? held, ITypeSymbol? asked) =>
        held is not null && asked is not null && Stored(held) is { } stored && stored == Stored(asked);

    /// <summary>The integer the CLR stores a value of <paramref name="type"/> as in an array, its sign aside, or null
    /// for a type that is no integer. A <c>nint</c> is not a <c>long</c> there, nor a <c>char</c> a <c>ushort</c>.</summary>
    private static SpecialType? Stored(ITypeSymbol type) => Underlying(type).SpecialType switch
    {
        SpecialType.System_SByte or SpecialType.System_Byte => SpecialType.System_Byte,
        SpecialType.System_Int16 or SpecialType.System_UInt16 => SpecialType.System_Int16,
        SpecialType.System_Int32 or SpecialType.System_UInt32 => SpecialType.System_Int32,
        SpecialType.System_Int64 or SpecialType.System_UInt64 => SpecialType.System_Int64,
        SpecialType.System_IntPtr or SpecialType.System_UIntPtr => SpecialType.System_IntPtr,
        _ => null,
    };

    /// <summary>The number under an enum, or the type itself.</summary>
    internal static ITypeSymbol Underlying(ITypeSymbol type) => (type as INamedTypeSymbol)?.EnumUnderlyingType ?? type;
}
