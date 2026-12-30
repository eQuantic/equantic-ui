using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Linq;

/// <summary>
/// <c>source.OfType&lt;T&gt;()</c>: the elements <c>x is T</c> holds for, each one handed on as a <c>T</c>. The test is
/// the one <c>is</c>, <c>as</c> and every type pattern write (<see cref="PatternConverter.TypeCheck(ExpressionSyntax, ITypeSymbol, string, ConversionContext)"/>),
/// asked over the type the source holds its elements as, and a member, a float or a char held in a box leaves it, alone or
/// in a tuple. It had a test of its own, by the type's spelling: a long was asked whether it was a number, a decimal was any number, and a
/// <c>char</c> or an exception was a class no module declares (#2626).
/// <para>
/// Where the element's own type already answers, it answers: an element that converts to <c>T</c> as it is needs only
/// to be there, a value type is no other type than the one it says, so a list of ints holds no double, which the
/// browser could not tell apart, and a type C# converts to <c>T</c> in no way holds none, so a list of strings holds no
/// char. A type that names a type parameter says nothing here: what it is, the call says.
/// </para>
/// </summary>
public class OfTypeStrategy : IExpressionIrStrategy
{
    public int Priority => 10;

    public bool CanConvert(SyntaxNode node, ConversionContext context) => context.IsLinqMethod(node, "OfType");

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var invocation = (InvocationExpressionSyntax)node;
        var source = ((MemberAccessExpressionSyntax)invocation.Expression).Expression;
        // C# infers no type argument here, since no parameter says it, so a call it compiles writes one. A call a
        // null-conditional rebuilt is a copy, and the type is read where the C# wrote it.
        if (Written(context.SemanticHelper.Original(invocation)) is not { } written)
            return JsExpr.Opaque(context.Unhandled(node, "OfType"));

        var wanted = context.SemanticHelper.GetType(written);
        // To the CLR an array of an integer is a sequence of the other sign of its width and of every enum over either,
        // and .NET hands such a source back before it asks any element. One of its own type is walked as any other is.
        if (CastStrategy.IsAnotherOfOneArray(HeldByAnArray(source, context), wanted)) return CastStrategy.Of(source, written, context, query: true);

        var element = ElementType(source, context);
        // A sequence that says nothing of its elements may hold a list's members as they are or an object's in their
        // boxes, and only the box says its type, so neither answer can be given.
        // Nor can it over a type parameter's, which is a member as it is or a face over its box by what the call gives it.
        if (element is null or ITypeParameterSymbol && context.SemanticHelper.GetType(source) is not null && Boxing.IsBoxed(wanted))
            return JsExpr.Opaque(context.Unhandled(node, element is null
                ? "OfType of an enum, a float, a char or a Guid over a sequence with no element type"
                : $"OfType of an enum, a float, a char or a Guid over elements of the type parameter '{element.Name}'"));
        // An `IEnumerable<int>` may be an array, which is a sequence of uints too, or a list, which holds none.
        if (context.SemanticHelper.GetType(source) is { TypeKind: TypeKind.Interface } && CastStrategy.IsAnotherOfOneArray(element, wanted))
            return JsExpr.Opaque(context.Unhandled(node,
                $"OfType<{written.ValueText()}> over a sequence of {element!.Name} that may be an array, whose elements are {written.ValueText()} to .NET, or a list, whose elements are not"));
        // So is each element that is an array, or a sequence that may be one: an `int[]` is an `IEnumerable<uint>`, whose
        // elements the browser may hold another way, and C# itself has no conversion between the two.
        if (CastStrategy.HoldOneArray(element, wanted))
            return JsExpr.Opaque(context.Unhandled(node,
                $"OfType<{written.ValueText()}> over elements held as {element!.ToDisplayString()}, an array of which is one of the other's numbers to .NET"));

        var walked = element is null ? LinqSource.Untyped(source, context) : LinqSource.Lazy(source, context);
        if (Read(written, element, context) is not var (test, value))
            return JsExpr.Opaque(context.Unhandled(node, $"OfType<{written.ValueText()}> over elements of any type"));
        context.UsedHelpers.Add(Eq.Import);
        // The runtime walks it one element at a time, as .NET's iterator does (#685).
        var kept = JsExpr.Call(JsExpr.Identifier($"{Eq.Query}.where"), walked, ElementFunction.Of(test, context));
        return ReferenceEquals(value, ElementFunction.Element)
            ? kept
            : JsExpr.Call(JsExpr.Identifier($"{Eq.Query}.select"), kept, ElementFunction.Of(value, context));
    }

    /// <summary>Whether an element is a <c>T</c>, and the element as one. Null where the shared test has nothing to ask
    /// but whether the element is there, for a type only some elements are: every <c>object</c> was a <c>Uri</c>.</summary>
    private static (JsExpr Test, JsExpr Value)? Read(ExpressionSyntax written, ITypeSymbol? element, ConversionContext context)
    {
        var item = ElementFunction.Element;
        if (element is not null && context.SemanticHelper.GetType(written) is { } type
            && context.SemanticModel?.Compilation is CSharpCompilation compilation)
        {
            var conversion = compilation.ClassifyConversion(element, type);
            if (conversion.IsIdentity || conversion.IsBoxing || conversion is { IsReference: true, IsImplicit: true })
                return (JsExpr.Literal($"{ElementFunction.Name} != null"), ValueFlow.Apply(conversion, element, type, null, null, item, context));
            // An `int?` that holds a value is an int, and an int is an `int?`: one value in the browser either way.
            if (SymbolEqualityComparer.Default.Equals(element.UnwrapNullable(), type.UnwrapNullable()))
                return (JsExpr.Literal($"{ElementFunction.Name} != null"), item);
            // A type parameter is whatever the call gives it, so neither type answers for it (#1846).
            if (element.TypeKind != TypeKind.Error && type.TypeKind != TypeKind.Error && !element.MentionsTypeParameter() && !type.MentionsTypeParameter()
                && (element.IsValueType || !conversion.Exists || conversion.IsUserDefined))
                return (JsExpr.Literal("false"), item);
        }
        var test = PatternConverter.TypeCheck(written, element, ElementFunction.Name, context);
        if (test == $"{ElementFunction.Name} != null" && context.SemanticHelper.GetType(written) is { SpecialType: not SpecialType.System_Object, TypeKind: not TypeKind.Dynamic })
            return null;
        var held = Boxing.Read(element, context.SemanticHelper.GetType(written), ElementFunction.Name, context);
        return (JsExpr.Opaque(test), held == ElementFunction.Name ? item : JsExpr.Opaque(held));
    }

    /// <summary>What the source holds its elements as, or null where nothing says. <c>Enum.GetValues(typeof(Tone))</c>
    /// answers an <c>Array</c>, whose members the runtime boxes, so each is held as an <c>object</c> is. A type that is a
    /// sequence of two types says neither: <c>OfType</c> and <c>Cast</c> walk its enumerator of <c>object</c>, and a
    /// match's groups are a sequence of groups and of pairs of a name and a group, read from a reference assembly the
    /// pairs first, so <c>match.Groups.OfType&lt;Group&gt;()</c> held none.</summary>
    internal static ITypeSymbol? ElementType(ExpressionSyntax source, ConversionContext context) =>
        context.SemanticHelper.GetType(source) is { } type && !IsOfTwoTypes(type) && type.GetEnumerableElementType() is { } element
            ? element
            : IsUntypedValues(source, context)
                ? context.SemanticModel?.Compilation.GetSpecialType(SpecialType.System_Object)
                : null;

    private static bool IsOfTwoTypes(ITypeSymbol type) =>
        type.AllInterfaces.Count(face => face.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T) > 1;

    /// <summary>What an array holds, one <c>Enum.GetValues(typeof(Tone))</c> answers included; null for any other source.</summary>
    internal static ITypeSymbol? HeldByAnArray(ExpressionSyntax source, ConversionContext context) =>
        context.SemanticHelper.GetType(source) is IArrayTypeSymbol { Rank: 1 } array
            ? array.ElementType
            : IsUntypedValues(source, context)
                && context.SemanticHelper.Original(source) is InvocationExpressionSyntax { ArgumentList.Arguments: [{ Expression: TypeOfExpressionSyntax asked }] }
                ? context.SemanticHelper.GetType(asked.Type)
                : null;

    /// <summary>Whether the source is a call of <c>Enum.GetValues(Type)</c>, which answers an <c>Array</c>.</summary>
    private static bool IsUntypedValues(ExpressionSyntax source, ConversionContext context) =>
        context.SemanticHelper.GetSymbol(source) is IMethodSymbol { Name: "GetValues", IsGenericMethod: false, ContainingType.SpecialType: SpecialType.System_Enum };

    /// <summary>The type argument, where the call is written.</summary>
    internal static TypeSyntax? Written(SyntaxNode call) =>
        (call as InvocationExpressionSyntax)?.Expression switch
        {
            MemberAccessExpressionSyntax { Name: GenericNameSyntax { TypeArgumentList.Arguments: [var type] } } => type,
            MemberBindingExpressionSyntax { Name: GenericNameSyntax { TypeArgumentList.Arguments: [var type] } } => type,
            _ => null,
        };
}
