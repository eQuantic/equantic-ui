using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Primitives;

/// <summary>
/// `a.CompareTo(b)` on a number or a string — the ordering idiom every comparable type is written
/// with. JavaScript numbers and strings have no such method, so the call reached the browser
/// verbatim: `Property 'compareTo' does not exist on type 'number'`, and every sort or ordering
/// comparison built on it was dead.
/// <para>
/// The contract is only the SIGN, which is what every call site reads (`&lt; 0`, `&gt; 0`, `== 0`),
/// so a subtraction is the faithful translation for numbers. A string compares by the current
/// culture, through the runtime's <c>string.Compare</c>. A user type keeps its own `compareTo` —
/// the emitter gives it one.
/// </para>
/// <para>
/// A member held as <c>Enum</c> compares as its box does, and so does a member, a float or a char handed a value held as
/// <c>object</c>, <c>Enum</c> or an interface, which is a box, or a value of another type, which .NET refuses (#2499, #3169).
/// <c>IComparable.CompareTo</c> stays refused: the values it is called on compare themselves in a sort and in a sorted
/// collection (<c>'boxed'</c>, <see cref="ValueOrdering"/>), and a call of it is no construct this maps.
/// </para>
/// </summary>
public class CompareToStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context) =>
        node is InvocationExpressionSyntax
        {
            Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "CompareTo" },
            ArgumentList.Arguments.Count: 1,
        } invocation
        && (ReceiverKind(invocation, context) is not null || IsHeldAsEnum(invocation, context));

    /// <summary>Whether the receiver is a member held as <c>Enum</c>, whose box says which enum it is.</summary>
    private static bool IsHeldAsEnum(InvocationExpressionSyntax invocation, ConversionContext context) =>
        Boxing.IsHeldAsEnum(context.SemanticHelper.GetType(((MemberAccessExpressionSyntax)invocation.Expression).Expression));

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var invocation = (InvocationExpressionSyntax)node;
        var access = (MemberAccessExpressionSyntax)invocation.Expression;
        var argument = invocation.ArgumentList.Arguments[0].Expression;
        if (IsHeldAsEnum(invocation, context))
        {
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Call(JsExpr.Identifier(Eq.EnumCompareTo),
                context.Converter.ConvertIr(access.Expression), context.Converter.ConvertIr(argument));
        }
        // `CompareTo(object)` asks the value its type before it compares it, and the receiver is boxed to ask it. One of the
        // receiver's own type says it, and is read as it is (Boxing.ReadThrough).
        var receiverType = context.SemanticHelper.GetType(access.Expression);
        if (Boxing.Carries(receiverType)
            && context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol { Parameters: [{ Type.SpecialType: SpecialType.System_Object }] }
            && !SymbolEqualityComparer.Default.Equals(context.SemanticHelper.GetType(argument).UnwrapNullable(), receiverType.UnwrapNullable()))
        {
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Call(JsExpr.Identifier(Eq.EnumCompareTo),
                Boxing.Box(receiverType!, context.Converter.ConvertIr(access.Expression), context), context.Converter.ConvertIr(argument));
        }
        // An enum compares by its value at its width (Types.EnumOperators), anything else as itself.
        var left = Types.EnumOperators.Value(context.Converter.ConvertIr(access.Expression),
            context.SemanticHelper.GetType(access.Expression), context);
        var right = Types.EnumOperators.Value(context.Converter.ConvertIr(argument), context.SemanticHelper.GetType(argument), context);

        // A string compares by the current culture, as string.Compare(a, b) does. The ordinal
        // three-way put every capital before every small letter, so a sort written with CompareTo
        // answered A,B,a,b where .NET answers a,A,b,B (#528). CompareTo(object) is refused: nothing here asks
        // the value whether it is a string, where .NET throws for one that is not.
        if (context.SemanticHelper.GetType(access.Expression) is { SpecialType: SpecialType.System_String })
        {
            if (context.SemanticHelper.GetSymbol(invocation) is not IMethodSymbol
                { Parameters: [{ Type.SpecialType: SpecialType.System_String }] })
            {
                return JsExpr.Opaque(context.Unhandled(invocation, "string.CompareTo(object)"));
            }
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Template($"{Eq.StringCompareTo}({{0}}, {{1}})", new[] { left, right });
        }

        // Numbers subtract; everything else ordered (chars by code unit, longs-as-BigInts) is a
        // three-way the WRITER evaluates once per operand. Booleans order false < true. (Number
        // CompareTo keeps its known NaN caveat: C# orders NaN below everything; a subtraction
        // answers NaN.)
        var kind = ReceiverKind(invocation, context);
        var template = kind switch
        {
            SpecialType.System_Boolean => "({0} === {1} ? 0 : {0} ? 1 : -1)",
            SpecialType.System_Int32 => "Math.sign({0} - {1})",
            // char.CompareTo is the raw code-unit SUBTRACTION — 'z'.CompareTo('a') is 25, not 1.
            SpecialType.System_Char => "({0}.charCodeAt(0) - {1}.charCodeAt(0))",
            _ => "({0} < {1} ? -1 : {0} > {1} ? 1 : 0)",
        };
        // CompareTo(object) answers 1 for a null, a null being less than every value, as each of these
        // types' does: the char's subtraction read it through null, and `false` and a negative number
        // answered -1 (#569). Each of them reads its receiver TWICE, which is what makes the writer bind
        // a receiver with an effect and run it first, as C# does: around a comparison that reads it
        // once (a number's subtraction, a char's), the null test answered before it reached the
        // receiver, so `Next().CompareTo((object)null)` never called Next (found by Copilot's review of
        // #715). So a number takes the ordered three-way here, and a char answers a null as the code
        // unit before its own, which keeps its subtraction and makes it 1.
        if (context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol { Parameters: [{ Type.SpecialType: SpecialType.System_Object }] })
            template = kind switch
            {
                SpecialType.System_Boolean => $"({{1}} == null ? 1 : {template})",
                SpecialType.System_Char => "({0}.charCodeAt(0) - ({1} == null ? {0}.charCodeAt(0) - 1 : {1}.charCodeAt(0)))",
                _ => "({1} == null ? 1 : ({0} < {1} ? -1 : {0} > {1} ? 1 : 0))",
            };
        return JsExpr.Template(template, new[] { left, right });
    }

    /// <summary>The receiver's comparison FAMILY (subtraction, ordered, boolean), or null when it
    /// is a type that carries its own comparison (a record the compiler emits, an enum) and must
    /// keep the call.</summary>
    private static SpecialType? ReceiverKind(InvocationExpressionSyntax invocation, ConversionContext context)
    {
        var access = (MemberAccessExpressionSyntax)invocation.Expression;
        var type = context.SemanticHelper.GetType(access.Expression);
        // A Guid rides as its lowercase text, whose digits stand in the order .NET compares its fields
        // (ValueOrdering), so two of them take the ordered three-way. Handed an object, whose text may be
        // no Guid's, the call stays refused.
        if (type.IsNamed("System.Guid"))
            return context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol { Parameters: [{ Type: var other }] } && other.IsNamed("System.Guid")
                ? SpecialType.System_Int64
                : null;
        // An enum compares by its underlying value, its member's key looked up: a number, a 64-bit enum's a
        // BigInt, which takes the ordered three-way as a long does (#551). A flags enum kept the call, a
        // method no number has.
        if (type is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType)
            return Types.EnumShape.IsWide(enumType) ? SpecialType.System_Int64 : SpecialType.System_Int32;
        return type?.SpecialType switch
        {
            // Decimal is deliberately ABSENT: it rides as a runtime Decimal object, and the old
            // subtraction claim answered Math.sign(object - object) = NaN, silently. Fenced until
            // the Decimal twin grows a comparison.
            SpecialType.System_Int32 or SpecialType.System_Double
                or SpecialType.System_Single or SpecialType.System_Int16
                or SpecialType.System_Byte => SpecialType.System_Int32,
            // A long is a BigInt: subtraction answers a BigInt, so it takes the ordered arrow.
            SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_IntPtr or SpecialType.System_UIntPtr
                => SpecialType.System_String,
            SpecialType.System_String => SpecialType.System_String,
            SpecialType.System_Char => SpecialType.System_Char,
            SpecialType.System_Boolean => SpecialType.System_Boolean,
            _ => null,
        };
    }

    /// <summary>Above the general invocation fallback, which would emit the call verbatim.</summary>
    public int Priority => 30;
}
