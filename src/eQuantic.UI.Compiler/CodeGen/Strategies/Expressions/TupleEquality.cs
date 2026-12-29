using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies.Linq;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// C#'s <c>==</c> and <c>!=</c> between two value tuples, which the C# compiler lowers to the
/// ELEMENTS' own operators, left to right: a number by value (a NaN element is unequal to itself,
/// where the tuple's <c>Equals</c> holds it equal), a decimal, a date or a record by its value, a
/// type with an <c>==</c> of its own by that operator, an array or a class by reference, and a
/// nested tuple the same way. A tuple and an array are both arrays on this side, so no runtime
/// helper can tell them apart: the lowering happens here, where the element types are known.
/// </summary>
internal static class TupleEquality
{
    /// <summary>The comparison of two tuples, or of two nullable tuples (equal when both are absent),
    /// each operand evaluated once and in order. Null when the operands are not both tuples.</summary>
    public static JsExpr? Lower(BinaryExpressionSyntax binary, string op, JsExpr leftIr, JsExpr rightIr,
        ConversionContext context)
    {
        if (op is not ("==" or "!=")) return null;
        // The value arrives converted to the type C# compares it as (ValueFlow). A literal that holds a bare null beside a nullable
        // value has no type, own or converted, and its items say theirs.
        var leftType = context.SemanticHelper.GetConvertedType(binary.Left) ?? context.SemanticHelper.GetType(binary.Left);
        var rightType = context.SemanticHelper.GetConvertedType(binary.Right) ?? context.SemanticHelper.GetType(binary.Right);
        var tuples = context.SemanticHelper.GetOperation(binary) as ITupleBinaryOperation;
        if (Items(leftType, tuples?.LeftOperand) is not { } left || Items(rightType, tuples?.RightOperand) is not { } right) return null;

        if (Elements(left, right, op, "$a", "$b", context) is not { } elements)
            return JsExpr.Opaque(context.Unhandled(binary, $"tuple {op} over {(leftType ?? rightType)?.ToDisplayString()}"));
        var body = leftType.IsNullableValue() || rightType.IsNullableValue()
            ? $"$a == null || $b == null ? $a == null && $b == null : {elements}"
            : elements;
        var compare = $"(($a, $b) => {body})({{0}}, {{1}})";
        return JsExpr.Template(op == "==" ? compare : $"!{compare}", new[] { leftIr, rightIr });
    }

    /// <summary>Each pair of elements by its own <c>==</c>, joined as C# joins them; null when an
    /// element has an operator of its own that no twin carries.</summary>
    private static string? Elements(IReadOnlyList<Item> left, IReadOnlyList<Item> right, string op, string a, string b, ConversionContext context)
    {
        var comparisons = new List<string>();
        for (var i = 0; i < left.Count && i < right.Count; i++)
        {
            if (Element(left[i], right[i], op, $"{a}[{i}]", $"{b}[{i}]", context) is not { } comparison) return null;
            comparisons.Add(comparison);
        }
        return comparisons.Count == 0 ? "true" : string.Join(" && ", comparisons);
    }

    /// <summary>One item of a side: its type, which a bare null beside a nullable value has none of, and the value the C# writes for it,
    /// or null for a tuple read from elsewhere.</summary>
    private readonly record struct Item(ITypeSymbol? Type, IOperation? Given);

    /// <summary>The items of one side, or null where it is no tuple.</summary>
    private static IReadOnlyList<Item>? Items(ITypeSymbol? type, IOperation? given)
    {
        while (given is IConversionOperation { OperatorMethod: null } converted) given = converted.Operand;
        var written = given is ITupleOperation literal ? literal.Elements : [];
        if (type.UnwrapNullable() is INamedTypeSymbol { IsTupleType: true } tuple)
            return [.. tuple.TupleElements.Select((item, index) => new Item(item.Type, index < written.Length ? written[index] : null))];
        return given is ITupleOperation ? [.. written.Select(item => new Item(item.Type, item))] : null;
    }

    /// <summary>
    /// The operator of this name C# applies to two items: one either item's type declares, itself or through a base, or, for a type
    /// parameter, one its constraints declare, that takes both. The one that takes them as they are goes first. Null where C#
    /// applies its own, a delegate's among them, and where the operator is a record's, which the compiler writes over its value.
    /// </summary>
    private static IMethodSymbol? Declared(string name, ITypeSymbol left, ITypeSymbol right, ConversionContext context)
    {
        if (left.TypeKind == TypeKind.Delegate && right.TypeKind == TypeKind.Delegate || context.SemanticModel?.Compilation is not { } compilation) return null;
        return Declaring(left).Concat(Declaring(right)).SelectMany(type => type.GetMembers(name)).OfType<IMethodSymbol>()
            .Where(method => !method.IsImplicitlyDeclared && method.Parameters.Length == 2)
            .Select(method => (Method: method, Left: Taken(left, method.Parameters[0].Type), Right: Taken(right, method.Parameters[1].Type)))
            .Where(candidate => candidate.Left.IsImplicit && candidate.Right.IsImplicit)
            .OrderByDescending(candidate => (candidate.Left.IsIdentity ? 1 : 0) + (candidate.Right.IsIdentity ? 1 : 0))
            .Select(candidate => candidate.Method).FirstOrDefault();

        CommonConversion Taken(ITypeSymbol given, ITypeSymbol parameter) =>
            compilation.ClassifyCommonConversion(given.UnwrapNullable() ?? given, parameter.UnwrapNullable() ?? parameter);

        static IEnumerable<ITypeSymbol> Declaring(ITypeSymbol type)
        {
            if (type.UnwrapNullable() is ITypeParameterSymbol parameter)
                return parameter.ConstraintTypes.SelectMany(constraint => Declaring(constraint).Concat(constraint.AllInterfaces));
            var declaring = new List<ITypeSymbol>();
            for (var one = type.UnwrapNullable() ?? type; one is not null; one = one.BaseType) declaring.Add(one);
            return declaring;
        }
    }

    /// <summary>
    /// What an item's own operator answered, as whether the two are equal. One that answers a type of its own is asked for its truth
    /// as C# asks it: by the type's conversion to a bool, or by its <c>operator false</c> after a <c>==</c> and its <c>operator true</c>
    /// after a <c>!=</c>. An object is always true in JavaScript.
    /// </summary>
    private static string? AreEqual(ITypeSymbol answered, string op, JsExpr call, ConversionContext context)
    {
        if (answered.SpecialType == SpecialType.System_Boolean) return JsExprWriter.Write(op == "==" ? call : JsExpr.Prefix("!", call));
        if (context.SemanticModel?.Compilation is not { } compilation) return null;
        if (compilation.ClassifyCommonConversion(answered, compilation.GetSpecialType(SpecialType.System_Boolean)) is { IsImplicit: true, MethodSymbol: { } toBool })
            return UserDefinedOperators.Conversion(toBool, call, false, context) is { } truth
                ? JsExprWriter.Write(op == "==" ? truth : JsExpr.Prefix("!", truth))
                : null;
        var (asked, name) = op == "==" ? ("false", "op_False") : ("true", "op_True");
        for (ITypeSymbol? type = answered; type is not null; type = type.BaseType)
            if (type.GetMembers(name).OfType<IMethodSymbol>().FirstOrDefault() is { } method)
                return UserDefinedOperators.Unary(method, asked, call, false, context) is { } answer ? JsExprWriter.Write(JsExpr.Prefix("!", answer)) : null;
        return null;
    }

    private static string? Element(Item one, Item other, string op, string a, string b, ConversionContext context)
    {
        if (Items(one.Type, one.Given) is { } nestedLeft && Items(other.Type, other.Given) is { } nestedRight)
        {
            return Elements(nestedLeft, nestedRight, op, a, b, context) is { } nested
                ? one.Type.IsNullableValue() || other.Type.IsNullableValue()
                    ? $"({a} == null || {b} == null ? {a} == null && {b} == null : {nested})"
                    : $"({nested})"
                : null;
        }

        // C# gives a bare null no type where it only asks whether the item beside it is there, and no operator answers that.
        if (one.Type is not { } left || other.Type is not { } right) return $"{a} == {b}";
        // A type of the app's own with an == it wrote: that operator, which its twin carries. A
        // record's == is written by the compiler, and is its value, below. An element of a nullable
        // type compares through C#'s lift of an operator declared over values, two absent values equal
        // and an absent one unequal to any value, without the operator (#948); one declared over the
        // nullable values takes them as they are.
        // The items are joined as equal ones, so a != is called for each and turned around.
        var applied = Declared(op == "==" ? "op_Equality" : "op_Inequality", left, right, context);
        if (applied is not null && UserDefinedOperators.IsInSource(applied))
        {
            var lifted = (left.IsNullableValue() || right.IsNullableValue())
                && !applied.Parameters.Any(parameter => parameter.Type.IsNullableValue());
            return UserDefinedOperators.Binary(applied, op, JsExpr.Opaque(a), JsExpr.Opaque(b), lifted, context) is { } call
                ? AreEqual(applied.ReturnType, op, call, context)
                : null;
        }
        // One of .NET's own that C# applies itself (a number's, a text's) is JavaScript's, below. Any other compiled type's is
        // translated or refused, as where it stands alone, by the operator the C# writes.
        if (context.Converting is { } at
            && applied?.ContainingType.SpecialType is SpecialType.None or SpecialType.System_DateTime
                or SpecialType.System_Delegate or SpecialType.System_MulticastDelegate
            && TranslatedOperators.ReportIfUntranslated(applied, at, one.Given, other.Given, context))
            return "undefined";
        // Whether there is an item, as where it stands alone: a null and nothing at all are both none.
        if (TranslatedOperators.IsNull(one.Given) || TranslatedOperators.IsNull(other.Given)) return $"{a} == {b}";
        // A decimal, a date, a record or a struct is an object here whose == is its value.
        if (LinqKeys.ComparesByValue(left.UnwrapNullable() ?? left) || LinqKeys.ComparesByValue(right.UnwrapNullable() ?? right))
        {
            context.UsedHelpers.Add(Eq.Import);
            return $"{Eq.Equals}({a}, {b})";
        }
        // A number, a bool, a char, a string, an enum's name, a long, and every reference.
        return $"{a} === {b}";
    }
}
