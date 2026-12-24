using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// C#'s NON-short-circuit logical operators on <c>bool</c> — <c>|</c>, <c>&amp;</c>, <c>^</c> and
/// their compound forms — lowered to JavaScript that means the same thing.
/// <para>
/// JavaScript has no operator that is both of the things these are. Its <c>|</c> and <c>&amp;</c>
/// evaluate both operands but answer a NUMBER, so <c>typed |= Type(c)</c> stored <c>1</c> in a bool
/// and TypeScript refused to compile it at all (TS2447). Its <c>||</c> and <c>&amp;&amp;</c> answer a
/// bool but SKIP the right side, so the same line written with <c>||</c> would stop typing after the
/// first character that took. So <c>|</c> and <c>&amp;</c> become a call — whose arguments are
/// evaluated left to right before its body runs — and <c>^</c> becomes <c>!==</c>, which already
/// evaluates both and answers a bool.
/// </para>
/// <para>
/// Asked of the BOUND TREE: it is the operator's own operand types that decide, and one lifted over
/// <c>bool?</c> is three-valued logic of its own (<see cref="Lifted"/>).
/// </para>
/// </summary>
internal static class BoolLogic
{
    /// <summary>The lowering of <paramref name="op"/> (<c>|</c>, <c>&amp;</c> or <c>^</c>) when both
    /// operands are <c>bool</c>; null for anything else.</summary>
    public static JsExpr? Lower(SyntaxNode node, string op, JsExpr left, JsExpr right, ConversionContext context)
    {
        if (op is not ("|" or "&" or "^")) return null;
        if (OnNullableBools(node, context)) return Lifted(op, left, right, context);
        if (!OnBools(node, context)) return null;

        if (op == "^") return JsExpr.Binary(left, "!==", right);
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(op == "|" ? Eq.LogicOr : Eq.LogicAnd), left, right);
    }

    /// <summary>
    /// A COMPOUND assignment on a bool — <c>|=</c>, <c>&amp;=</c>, <c>^=</c> — written back as the
    /// logical operator, or null when it is not one. The TARGET is evaluated once, as C# evaluates it:
    /// <c>GetState().Flag |= Next()</c> calls <c>GetState()</c> a single time, and a dictionary entry
    /// is read through the guard that throws for a missing key (<c>$eq.mapGet</c>) with its receiver
    /// and its key each evaluated once. The template's writer does the binding; a plain name or
    /// <c>this</c> is simply inlined.
    /// </summary>
    public static JsExpr? LowerCompound(AssignmentExpressionSyntax assignment, ConversionContext context)
    {
        if (!OnBools(assignment, context)) return null;
        var op = assignment.OperatorToken.Text[..^1];
        context.UsedHelpers.Add(Eq.Import);
        var right = context.Converter.ConvertIr(assignment.Right);

        // A place (a dictionary's entry, an indexer's the twin carries, #427): read through its call and
        // written back through its call, as every read-modify-write of it is.
        if (Place.Of(assignment.Left, context) is { } place)
            return place.Modify([right], (current, operands) =>
                JsExpr.Callish(Combine(op, JsExprWriter.Write(current), JsExprWriter.Write(operands[0]))), answerOld: false);

        var left = context.Converter.ConvertIr(assignment.Left);
        return left switch
        {
            // A bound part becomes a parameter of the writer's arrow, which a type-checked module
            // refuses untyped — hence the annotation wherever the output is TypeScript.
            JsMember member => JsExpr.Template(
                $"({{0}}.{member.Name} = {Combine(op, $"{{0}}.{member.Name}", "{1}")})",
                [member.Target, right]),
            JsIndex index => JsExpr.Template(
                $"({{0}}[{{1}}] = {Combine(op, "{0}[{1}]", "{2}")})",
                [index.Target, index.IndexExpression, right]),
            // A plain name has no receiver to evaluate twice.
            _ => JsExpr.Binary(left, "=", op == "^"
                ? JsExpr.Binary(left, "!==", right)
                : JsExpr.Call(JsExpr.Identifier(op == "|" ? Eq.LogicOr : Eq.LogicAnd), left, right)),
        };
    }

    /// <summary>
    /// The operator over two <c>bool?</c> (#2907), where an absent value is one C# does not know: <c>|</c> is true where either is,
    /// <c>&amp;</c> is false where either is, whatever the other one, and any other answer over an absent value is absent.
    /// JavaScript's own operators read an absent value as 0 and answered a number.
    /// </summary>
    internal static JsExpr Lifted(string op, JsExpr left, JsExpr right, ConversionContext context)
    {
        if (op == "^") return NullableLift.Binary(left, right, (a, b) => JsExpr.Binary(a, "!==", b), context);
        JsExpr first = JsExpr.Identifier("$a"), second = JsExpr.Identifier("$b"), absent = JsExpr.Literal("null");
        var known = JsExpr.Literal(op == "|" ? "true" : "false");
        var other = JsExpr.Literal(op == "|" ? "false" : "true");
        var decided = JsExpr.Binary(JsExpr.Binary(first, "===", known), "||", JsExpr.Binary(second, "===", known));
        var unknown = JsExpr.Binary(JsExpr.Binary(first, "==", absent), "||", JsExpr.Binary(second, "==", absent));
        return JsExpr.Call(
            JsExpr.Arrow("$a, $b", JsExpr.Conditional(decided, known, JsExpr.Conditional(unknown, absent, other))),
            left, right);
    }

    /// <summary>Whether <paramref name="node"/> is one of these operators lifted over two <c>bool?</c>, a binary or a
    /// compound assignment.</summary>
    internal static bool OnNullableBools(SyntaxNode node, ConversionContext context) =>
        context.SemanticHelper.GetOperation(node) switch
        {
            IBinaryOperation { IsLifted: true, OperatorMethod: null } binary => IsNullableBool(binary.LeftOperand.Type),
            ICompoundAssignmentOperation { IsLifted: true, OperatorMethod: null } compound => IsNullableBool(compound.Target.Type),
            _ => false,
        };

    private static bool IsNullableBool(ITypeSymbol? type) => type.IsNullableValue() && IsBool(type.UnwrapNullable());

    /// <summary>The logical combination of two template operands — shared with the dictionaries a
    /// runtime map backs, whose compound assignment is theirs to write.</summary>
    internal static string Combine(string op, string left, string right) => op switch
    {
        "|" => $"{Eq.LogicOr}({left}, {right})",
        "&" => $"{Eq.LogicAnd}({left}, {right})",
        _ => $"({left} !== {right})",
    };

    internal static bool OnBools(SyntaxNode node, ConversionContext context)
    {
        var operation = context.SemanticHelper.GetOperation(node);
        return operation switch
        {
            IBinaryOperation { IsLifted: false, OperatorMethod: null } binary =>
                IsBool(binary.LeftOperand.Type) && IsBool(binary.RightOperand.Type),
            ICompoundAssignmentOperation { IsLifted: false, OperatorMethod: null } compound =>
                IsBool(compound.Target.Type) && IsBool(compound.Value.Type),
            _ => false,
        };
    }

    private static bool IsBool(ITypeSymbol? type) => type?.SpecialType == SpecialType.System_Boolean;
}
