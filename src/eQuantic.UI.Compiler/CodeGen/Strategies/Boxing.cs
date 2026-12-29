using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies.Types;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// A value C# holds as <c>object</c>, <c>ValueType</c>, <c>Enum</c> or an interface whose .NET type the browser
/// cannot read from the value itself (#552, #742, #768, #954, #2499). An enum member is its key (or a flags enum's
/// number) and a float a number there, so a boxing conversion of either boxes it with its type
/// (<c>utils/box.ts</c>), and an unboxing asks the box. A list and an array are one JavaScript array with a value
/// tuple, so the conversion of either to <c>object</c> marks it as compared by reference (<c>utils/marks.ts</c>). Read by <see cref="ValueFlow.Apply"/>, where every conversion
/// the bound tree reports is applied, and by the patterns and the casts that unbox.
/// <para>
/// An int and a double, a char and a string, a long and a ulong stay unboxed: boxing every number would cost
/// every <c>object</c> of an app, and what tells them apart is a limit the wiki states.
/// </para>
/// </summary>
internal static class Boxing
{
    /// <summary>The .NET type name a box carries, which an unboxing and an equality compare.</summary>
    internal static string NameOf(ITypeSymbol type) => type switch
    {
        { SpecialType: SpecialType.System_Single } => "System.Single",
        INamedTypeSymbol named => DefaultText.FullName(named),
        _ => type.ToDisplayString(),
    };

    /// <summary>Whether a value of <paramref name="type"/> is boxed with its type: an enum or a float, or a
    /// nullable one, whose value boxes as the underlying type's.</summary>
    internal static bool Carries(ITypeSymbol? type) =>
        type?.UnwrapNullable() is { SpecialType: SpecialType.System_Single } or INamedTypeSymbol { TypeKind: TypeKind.Enum };

    /// <summary>Whether <paramref name="type"/> is one a value is boxed into: <c>object</c>, <c>ValueType</c>,
    /// <c>Enum</c> or an interface. A member held as <c>IFormattable</c> or <c>Enum</c> stayed the key the browser
    /// holds, so it printed <c>cool</c> for <c>Cool</c>, was every other enum and was refused by its own unboxing
    /// (#2499).</summary>
    internal static bool IsABox(ITypeSymbol? type) =>
        type is { SpecialType: SpecialType.System_Object or SpecialType.System_ValueType or SpecialType.System_Enum }
            or { TypeKind: TypeKind.Interface };

    /// <summary>
    /// Whether a boxing is an argument a call's own lowering reads by the value's type, which the box would hide
    /// from it: <c>Convert</c>'s <c>object</c> overloads, which read an enum and a nullable as they are written, and
    /// the BCL's <c>CompareTo(object)</c> (an enum's, a float's) and an enum's <c>HasFlag(Enum)</c>, which read a member
    /// by its value. What they answer was already .NET's. Called on a value held as <c>Enum</c>, those two ask the box
    /// (<c>$eq.enums</c>), so the argument is boxed as C# boxes it, and so is a flag or a value a cast already made an
    /// <c>Enum</c> or an <c>object</c>. An app's own <c>CompareTo(object)</c> is handed the box, as .NET hands it.
    /// </summary>
    internal static bool ReadThrough(IConversionOperation conversion) =>
        conversion.Parent is IArgumentOperation { Parent: IInvocationOperation { TargetMethod: var method } call }
        && (method.ContainingType.ToDisplayString() == "System.Convert"
            || method.Name is "CompareTo" or "HasFlag" && conversion.IsImplicit
                && method.ContainingType.ContainingNamespace?.ToDisplayString() == "System"
                && !IsHeldAsEnum(Unconverted(call.Instance)?.Type));

    /// <summary>Whether a value of <paramref name="type"/> is an enum's member held as <c>Enum</c>, a box always.</summary>
    internal static bool IsHeldAsEnum(ITypeSymbol? type) => type?.SpecialType == SpecialType.System_Enum;

    /// <summary>A receiver without the conversion C# applies to it to call a base's method.</summary>
    private static IOperation? Unconverted(IOperation? receiver) =>
        receiver is IConversionOperation { IsImplicit: true } conversion ? conversion.Operand : receiver;

    /// <summary>Whether a conversion is an argument of <c>object</c>'s statics (<c>Equals</c>, <c>ReferenceEquals</c>),
    /// which compare a list by the type it had before the conversion, or an operand of a reference equality
    /// (<c>children != null</c>, which C# binds as <c>object</c>'s <c>==</c>), which JavaScript answers by identity:
    /// a mark would change nothing there, and it was written into every null test of a list.</summary>
    internal static bool PassesThrough(IConversionOperation conversion) =>
        conversion.Parent is IArgumentOperation { Parent: IInvocationOperation { TargetMethod: { IsStatic: true, ContainingType.SpecialType: SpecialType.System_Object } } }
        || conversion.Parent is IBinaryOperation { OperatorKind: BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals, OperatorMethod: null };

    /// <summary><c>$eq.box(value, type[, shape])</c>: the boxing of an enum member or a float.</summary>
    internal static JsExpr Box(ITypeSymbol type, JsExpr value, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        var underlying = type.UnwrapNullable() ?? type;
        var name = JsExpr.Literal(JsStringLiteral.Quote(NameOf(underlying)));
        return underlying is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType
            ? JsExpr.Call(JsExpr.Identifier(Eq.Box), value, name, JsExpr.Literal(EnumShape.Of(enumType)))
            : JsExpr.Call(JsExpr.Identifier(Eq.Box), value, name);
    }

    /// <summary>
    /// The unboxing to <paramref name="type"/>: an enum asks the box for its member, a primitive value type (a
    /// number, a bool, a char) for what a box of its type holds, a box of any other type and a value that cannot be
    /// one refused, and a struct or a record struct of the app's, whose twin is a class, for an instance of it
    /// (#2488). Null where the target is none of them, which the value passes through as it is.
    /// </summary>
    internal static JsExpr? Unbox(ITypeSymbol? type, JsExpr value, ConversionContext context)
    {
        var underlying = type?.UnwrapNullable();
        var nullable = type is not null && !ReferenceEquals(underlying, type);
        if (underlying is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType)
        {
            context.UsedHelpers.Add(Eq.Import);
            var shape = JsExpr.Literal(EnumShape.Of(enumType));
            var name = JsExpr.Literal(JsStringLiteral.Quote(NameOf(enumType)));
            // A nullable target lets null through, and unboxes a value.
            return nullable
                ? JsExpr.Call(JsExpr.Identifier(Eq.EnumUnbox), value, shape, name, JsExpr.Literal("true"))
                : JsExpr.Call(JsExpr.Identifier(Eq.EnumUnbox), value, shape, name);
        }
        // A struct of the app's is an instance of its twin's class, which `instanceof` reads, as a type pattern reads it.
        if (underlying is INamedTypeSymbol { TypeKind: TypeKind.Struct } structType && PatternConverter.IsAJsClass(structType))
        {
            context.UsedHelpers.Add(Eq.Import);
            var twin = JsExpr.Identifier(structType.IntroduceTwin(context));
            var structName = JsExpr.Literal(JsStringLiteral.Quote(NameOf(structType)));
            return nullable
                ? JsExpr.Call(JsExpr.Identifier(Eq.UnboxTo), value, twin, structName, JsExpr.Literal("true"))
                : JsExpr.Call(JsExpr.Identifier(Eq.UnboxTo), value, twin, structName);
        }
        if (underlying?.SpecialType is not (SpecialType.System_Boolean or SpecialType.System_Char or SpecialType.System_SByte
            or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Int32
            or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Single
            or SpecialType.System_Double or SpecialType.System_Decimal))
            return null;
        context.UsedHelpers.Add(Eq.Import);
        return nullable
            ? JsExpr.Call(JsExpr.Identifier(Eq.Unbox), value, JsExpr.Literal(JsStringLiteral.Quote(NameOf(underlying))), JsExpr.Literal("true"))
            : JsExpr.Call(JsExpr.Identifier(Eq.Unbox), value, JsExpr.Literal(JsStringLiteral.Quote(NameOf(underlying))));
    }

    /// <summary>
    /// Whether a value of <paramref name="from"/> converted to <c>object</c> is a list or an array, marked as
    /// compared by reference: an array, a <c>List&lt;T&gt;</c>, or a collection interface, which holds one of
    /// them where it holds an array. A tuple implements no collection interface, so it is never marked.
    /// </summary>
    internal static bool IsMarked(ITypeSymbol? from, ITypeSymbol? to) =>
        to?.SpecialType == SpecialType.System_Object && IsCollection(from);

    /// <summary>Whether a value of the type is a list, an array, or what an interface of the collections holds, which no tuple is.</summary>
    internal static bool IsCollection(ITypeSymbol? type) =>
        type is IArrayTypeSymbol
        || type is INamedTypeSymbol { OriginalDefinition: var definition } named
        && (definition.ToDisplayString() == "System.Collections.Generic.List<T>"
            || named.TypeKind == TypeKind.Interface
            && (named.SpecialType == SpecialType.System_Collections_IEnumerable
                || named.AllInterfaces.Any(face => face.SpecialType == SpecialType.System_Collections_IEnumerable)));

    /// <summary>
    /// What <paramref name="value"/> is once C# holds it as an <c>object</c>, for a value a translation hands to one
    /// with no conversion in the bound tree to apply it (a guard's <c>ActualValue</c>, which .NET boxes inside the call),
    /// or null where that is the value itself.
    /// </summary>
    internal static JsExpr? AsObject(ITypeSymbol type, JsExpr value, ConversionContext context) =>
        Carries(type) ? Box(type, value, context) : IsCollection(type) ? Mark(value, context) : null;

    /// <summary>
    /// Whether a type test of <paramref name="typeSyntax"/> (<c>o is Tone</c>, <c>Tone t =&gt;</c>, <c>case float f:</c>)
    /// meets a value boxed here: the type is one a box carries and <paramref name="input"/>, what the value is held as,
    /// is one a value is boxed into (<see cref="IsABox"/>). Over its own type the value is not boxed. A nullable type's
    /// test is its value's, which is what is boxed.
    /// </summary>
    internal static bool TestsABox(ExpressionSyntax typeSyntax, ITypeSymbol? input, ConversionContext context) =>
        IsABox(input) && Carries(context.SemanticHelper.GetType(typeSyntax));

    /// <summary>
    /// How a value held as <paramref name="input"/> is read once a test has said it is a <paramref name="type"/>: out of
    /// its box where that is a member or a float, in one where a member or a float is read as a type it is boxed into
    /// (<c>tone is Enum e</c>), and as it is otherwise.
    /// </summary>
    internal static string Read(ITypeSymbol? input, ITypeSymbol? type, string access, ConversionContext context) =>
        IsABox(input) && Carries(type) ? $"{access}.value"
        : Carries(input) && IsABox(type) ? JsExprWriter.Write(Box(input!, JsExpr.Opaque(access), context))
        : access;

    /// <summary>The type the value of a type test is held as, from the bound tree, or null where it shows none.</summary>
    internal static ITypeSymbol? InputOf(ExpressionSyntax typeSyntax, ConversionContext context)
    {
        // `o as Tone?` is asked of the type inside the `?`, and the test is written around it.
        var test = typeSyntax.Parent is NullableTypeSyntax nullable ? nullable.Parent : typeSyntax.Parent;
        return test is null ? null : context.SemanticHelper.GetOperation(test) switch
        {
            IPatternOperation pattern => pattern.InputType,
            // `case Tone:` parses as a constant label and binds as a type pattern: its clause holds the pattern.
            IPatternCaseClauseOperation { Pattern: var pattern } => pattern.InputType,
            IIsTypeOperation type => type.ValueOperand.Type,
            IConversionOperation { IsTryCast: true } cast => cast.Operand.Type,
            _ => null,
        };
    }

    /// <summary><c>$eq.isBox(value, type)</c>: the test of a boxed value for an enum or a float.</summary>
    internal static string IsBox(ITypeSymbol type, string access, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        return $"{Eq.IsBox}({access}, {JsStringLiteral.Quote(NameOf(type.UnwrapNullable()!))})";
    }

    /// <summary>
    /// The type of the constant a pattern or a case label compares with, where it is an enum member or a float and
    /// the value it is compared with is held boxed (<see cref="IsABox"/>), as the pattern's input or the switch's
    /// value types it: that value is a box, and the constant is boxed to be compared with it. Null otherwise.
    /// </summary>
    internal static ITypeSymbol? BoxedConstant(IOperation? value)
    {
        var constant = value;
        while (constant is IConversionOperation conversion) constant = conversion.Operand;
        var input = value?.Parent switch
        {
            IPatternOperation pattern => pattern.InputType,
            ISingleValueCaseClauseOperation { Parent: ISwitchCaseOperation { Parent: ISwitchOperation over } } => over.Value.Type,
            _ => null,
        };
        return constant?.Type is { } type && Carries(type) && !type.IsNullableValue() && IsABox(input) ? type : null;
    }

    /// <summary><c>$eq.reference(value)</c>: the list or the array, marked.</summary>
    internal static JsExpr Mark(JsExpr value, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.Reference), value);
    }
}
