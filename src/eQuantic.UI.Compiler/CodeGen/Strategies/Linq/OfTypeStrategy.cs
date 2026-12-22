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
    /// <summary>The element, under a name no C# holds.</summary>
    internal const string Element = "$x";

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

        var element = ElementType(source, context);
        // A sequence that says nothing of its elements may hold a list's members as they are or an object's in their
        // boxes, and only the box says its type, so neither answer can be given.
        if (element is null && context.SemanticHelper.GetType(source) is not null && Boxing.Carries(context.SemanticHelper.GetType(written)))
            return JsExpr.Opaque(context.Unhandled(node, "OfType of an enum or a float over a sequence with no element type"));

        var walked = LinqSource.Lazy(source, context);
        var (test, value) = Read(written, element, context);
        context.UsedHelpers.Add(Eq.Import);
        // The runtime walks it one element at a time, as .NET's iterator does (#685).
        var kept = JsExpr.Call(JsExpr.Identifier($"{Eq.Query}.where"), walked, Function(test, context));
        return value is JsIdentifier { Name: Element }
            ? kept
            : JsExpr.Call(JsExpr.Identifier($"{Eq.Query}.select"), kept, Function(value, context));
    }

    /// <summary>Whether an element is a <c>T</c>, and the element as one.</summary>
    private static (JsExpr Test, JsExpr Value) Read(ExpressionSyntax written, ITypeSymbol? element, ConversionContext context)
    {
        var item = JsExpr.Identifier(Element);
        if (element is not null && context.SemanticHelper.GetType(written) is { } type
            && context.SemanticModel?.Compilation is CSharpCompilation compilation)
        {
            var conversion = compilation.ClassifyConversion(element, type);
            if (conversion.IsIdentity || conversion.IsBoxing || conversion is { IsReference: true, IsImplicit: true })
                return (JsExpr.Literal($"{Element} != null"), ValueFlow.Apply(conversion, element, type, null, null, item, context));
            // An `int?` that holds a value is an int, and an int is an `int?`: one value in the browser either way.
            if (SymbolEqualityComparer.Default.Equals(element.UnwrapNullable(), type.UnwrapNullable()))
                return (JsExpr.Literal($"{Element} != null"), item);
            if (element.IsValueType) return (JsExpr.Literal("false"), item);
        }
        var test = JsExpr.Opaque(PatternConverter.TypeCheck(written, element, Element, context));
        return (test, Boxing.TestsABox(written, element, context) ? JsExpr.Member(item, "value") : item);
    }

    /// <summary>What the source holds its elements as, or null where nothing says. <c>Enum.GetValues(typeof(Tone))</c>
    /// answers an <c>Array</c>, and its argument says what is in it.</summary>
    internal static ITypeSymbol? ElementType(ExpressionSyntax source, ConversionContext context) =>
        context.SemanticHelper.GetType(source).GetEnumerableElementType()
        ?? (context.SemanticHelper.Original(source) is InvocationExpressionSyntax { ArgumentList.Arguments: [{ Expression: TypeOfExpressionSyntax asked }] } call
            && context.SemanticHelper.GetSymbol(call) is IMethodSymbol { Name: "GetValues", ContainingType.SpecialType: SpecialType.System_Enum }
                ? context.SemanticHelper.GetType(asked.Type)
                : null);

    /// <summary>The type argument, where the call is written.</summary>
    internal static TypeSyntax? Written(SyntaxNode call) =>
        (call as InvocationExpressionSyntax)?.Expression switch
        {
            MemberAccessExpressionSyntax { Name: GenericNameSyntax { TypeArgumentList.Arguments: [var type] } } => type,
            MemberBindingExpressionSyntax { Name: GenericNameSyntax { TypeArgumentList.Arguments: [var type] } } => type,
            _ => null,
        };

    /// <summary>The function of one element a walk is handed.</summary>
    internal static JsExpr Function(JsExpr body, ConversionContext context) =>
        JsExpr.Arrow(context.TypeAnnotations ? $"{Element}: any" : Element, body);
}
