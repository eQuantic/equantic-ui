using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Linq;

/// <summary>
/// <c>source.OfType&lt;T&gt;()</c>: the elements <c>x is T</c> holds for, each one handed on as a <c>T</c>. The test is
/// the one <c>is</c>, <c>as</c> and every type pattern write (<see cref="PatternConverter.TypeCheck(ExpressionSyntax, ITypeSymbol, string, ConversionContext)"/>),
/// asked over the type the source holds its elements as, and a member or a float held in a box leaves it. It had a
/// test of its own, by the type's spelling: a long was asked whether it was a number, a decimal was any number, and a
/// <c>char</c> or an exception was a class no module declares (#2626).
/// <para>
/// Where the element's own type already answers, it answers: an element that converts to <c>T</c> as it is needs only
/// to be there, and a value type is no other type than the one it says, so a list of ints holds no double, which the
/// browser could not tell apart.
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

        // To the CLR an array of an enum is a sequence of the number under it, and of every enum over that number, and
        // .NET hands such a source back before it asks any element.
        if (EnumsOfAnArray(source, context) is { } members && context.SemanticHelper.GetType(written) is { } wanted
            && SymbolEqualityComparer.Default.Equals(CastStrategy.Underlying(members), CastStrategy.Underlying(wanted)))
            return CastStrategy.Of(source, written, context);

        var element = ElementType(source, context);
        // A sequence that says nothing of its elements may hold a list's members as they are or an object's in their
        // boxes, and only the box says its type, so neither answer can be given.
        if (element is null && context.SemanticHelper.GetType(source) is not null && Boxing.Carries(context.SemanticHelper.GetType(written)))
            return JsExpr.Opaque(context.Unhandled(node, "OfType of an enum or a float over a sequence with no element type"));

        var walked = LinqSource.Lazy(source, context);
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
    /// but whether the element is there, for a type only some elements are: every <c>object</c> was a <c>Guid</c>.</summary>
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
            if (element.IsValueType) return (JsExpr.Literal("false"), item);
        }
        var test = PatternConverter.TypeCheck(written, element, ElementFunction.Name, context);
        if (test == $"{ElementFunction.Name} != null" && context.SemanticHelper.GetType(written) is { SpecialType: not SpecialType.System_Object, TypeKind: not TypeKind.Dynamic })
            return null;
        return (JsExpr.Opaque(test), Boxing.TestsABox(written, element, context) ? JsExpr.Member(item, "value") : item);
    }

    /// <summary>What the source holds its elements as, or null where nothing says. <c>Enum.GetValues(typeof(Tone))</c>
    /// answers an <c>Array</c>, whose members the runtime boxes, so each is held as an <c>object</c> is.</summary>
    internal static ITypeSymbol? ElementType(ExpressionSyntax source, ConversionContext context) =>
        context.SemanticHelper.GetType(source).GetEnumerableElementType()
        ?? (IsUntypedValues(source, context)
            ? context.SemanticModel?.Compilation.GetSpecialType(SpecialType.System_Object)
            : null);

    /// <summary>The enum an array holds, one <c>Enum.GetValues(typeof(Tone))</c> answers included; null for any other source.</summary>
    private static ITypeSymbol? EnumsOfAnArray(ExpressionSyntax source, ConversionContext context)
    {
        var held = context.SemanticHelper.GetType(source) is IArrayTypeSymbol { Rank: 1 } array
            ? array.ElementType
            : IsUntypedValues(source, context)
                && context.SemanticHelper.Original(source) is InvocationExpressionSyntax { ArgumentList.Arguments: [{ Expression: TypeOfExpressionSyntax asked }] }
                ? context.SemanticHelper.GetType(asked.Type)
                : null;
        return held is { TypeKind: TypeKind.Enum } ? held : null;
    }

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
