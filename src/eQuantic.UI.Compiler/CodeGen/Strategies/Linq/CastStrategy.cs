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
/// <c>object[]</c> answered boxes and <c>Enum.GetValues&lt;Tone&gt;().Cast&lt;int&gt;()</c> the members' keys (#2626). One of
/// another reference type is refused as the walk reaches it (<see cref="ReferenceCast"/>).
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
    /// source is one of that type to the CLR. That one is a <paramref name="query"/> whatever the elements convert to,
    /// since a source that is null is refused by the call.</summary>
    internal static JsExpr Of(ExpressionSyntax source, TypeSyntax? written, ConversionContext context, bool query = false)
    {
        var item = ElementFunction.Element;
        if (OfTypeStrategy.ElementType(source, context) is null && UntypedCast(source, written, context) is { } untyped) return untyped;
        var cast = Cast(source, written, item, context);
        if (ReferenceEquals(cast, item) && !query) return LinqSource.Ir(source, context);

        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier($"{Eq.Query}.select"), LinqSource.Lazy(source, context),
            ElementFunction.Of(cast, context));
    }

    /// <summary>
    /// The elements of a sequence that says nothing of them, each an <c>object</c>: in its box where one is asked for as an <c>object</c>
    /// or an interface, and out of it as a member, a float, a char, a tuple of them or a type parameter's (#3169). None of those is
    /// refused, as before, since what generic code or a server put in the sequence is in no box; an element cast to a reference type
    /// is checked as any cast to one is (<see cref="ReferenceCast"/>). Null where nothing is asked of an element.
    /// </summary>
    private static JsExpr? UntypedCast(ExpressionSyntax source, TypeSyntax? written, ConversionContext context)
    {
        if (written is null || context.SemanticHelper.GetType(written) is not { } type || !Boxing.SaysNoItem(context.SemanticHelper.GetType(source))) return null;
        if (Boxing.IsABox(type))
        {
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Call(JsExpr.Identifier(Eq.LinqSeq), LinqSource.Untyped(source, context));
        }
        var item = ElementFunction.Element;
        var held = type is not ITypeParameterSymbol && type.IsReferenceType
            ? ReferenceCast.Checked(type, item, context) ?? item
            : Boxing.Unboxed(type, item, context);
        if (ReferenceEquals(held, item)) return null;
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier($"{Eq.Query}.select"), LinqSource.Untyped(source, context), ElementFunction.Of(held, context));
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
        var allowed = conversion.IsBoxing || conversion.IsUnboxing || conversion.IsReference
            || conversion.IsEnumeration && SymbolEqualityComparer.Default.Equals(Underlying(element), Underlying(type));
        return allowed ? ValueFlow.Apply(conversion, element, type, null, null, item, context) : item;
    }

    /// <summary>Whether an array of <paramref name="held"/> is an array of <paramref name="asked"/> to the CLR: two
    /// integers of one width, signed or not, or the enums over them.</summary>
    internal static bool IsOneArray(ITypeSymbol? held, ITypeSymbol? asked) =>
        held is not null && asked is not null && Stored(held) is { } stored && stored == Stored(asked);

    /// <summary>Whether they are two such types and not one, so the browser may hold the elements of each another way.</summary>
    internal static bool IsAnotherOfOneArray(ITypeSymbol? held, ITypeSymbol? asked) =>
        IsOneArray(held, asked) && !SymbolEqualityComparer.Default.Equals(held, asked);

    /// <summary>Whether a value held as <paramref name="held"/> may be an array of a number that the CLR reads as
    /// <paramref name="asked"/>, which names another of its width: an <c>int[]</c> as an <c>IEnumerable&lt;uint&gt;</c>,
    /// and an <c>int[][]</c> as a <c>uint[][]</c>.</summary>
    internal static bool HoldOneArray(ITypeSymbol? held, ITypeSymbol? asked) =>
        InAnArray(held) is { } one && InAnArray(asked) is { } other
        && (IsAnotherOfOneArray(one, other) || HoldOneArray(one, other));

    /// <summary>What an array holds that a value of <paramref name="type"/> is or may be: the element of an array and
    /// of an interface every array implements, null for any other type.</summary>
    private static ITypeSymbol? InAnArray(ITypeSymbol? type) => type switch
    {
        IArrayTypeSymbol array => array.ElementType,
        INamedTypeSymbol
        {
            OriginalDefinition.SpecialType: SpecialType.System_Collections_Generic_IEnumerable_T
                or SpecialType.System_Collections_Generic_ICollection_T or SpecialType.System_Collections_Generic_IList_T
                or SpecialType.System_Collections_Generic_IReadOnlyCollection_T or SpecialType.System_Collections_Generic_IReadOnlyList_T,
            TypeArguments: [var element],
        } => element,
        _ => null,
    };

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
