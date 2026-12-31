using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// Strategy for binary expressions (operators).
/// Handles:
/// - == -> === (strict)
/// - != -> !==
/// - <c>&amp;&amp;</c>, <c>||</c> pass through
/// </summary>
public class BinaryExpressionStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        return node is BinaryExpressionSyntax;
    }

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var binary = (BinaryExpressionSyntax)node;
        // Both forms of each operand: the IR for the composition at the tail (where the writer
        // decides the punctuation) and its text for the branches that splice it into a template.
        var leftIr = context.Converter.ConvertIr(binary.Left);
        var rightIr = context.Converter.ConvertIr(binary.Right);
        var left = JsExprWriter.Write(leftIr);
        var right = JsExprWriter.Write(rightIr);
        var op = binary.OperatorToken.Text;

        // Delegates add and subtract as `Delegate.Combine` and `Remove` do: JavaScript's `+` wrote their text.
        if (op is "+" or "-" && context.SemanticHelper.GetType(binary) is { TypeKind: TypeKind.Delegate })
        {
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Call(JsExpr.Identifier(op == "+" ? Eq.CombineDelegate : Eq.RemoveDelegate), leftIr, rightIr);
        }

        // A USER-DEFINED operator: JavaScript cannot overload `+`, so the emitted class carries the
        // operator as a static method and the call site has to reach it. Left alone, `a + b` on two
        // objects concatenated their toString()s — wrong output, nothing to see, no error.
        //
        // …and a FRAMEWORK operator the runtime ships no twin for would fall out of that branch into
        // JavaScript's own `+`, which is the silent half of the same defect: two objects concatenate,
        // an object times a number is NaN, and the page compiled. A framework value whose twin IS a
        // primitive (SizeValue, Index) passes through correctly and is not fenced; one whose twin is an
        // object carries the operator as a static, as an emitted twin does (`Space.opMultiply`), or says
        // it stays on the server with [ServerOnly] (`Point`'s). The one lowering every user-defined operator goes through
        // asks the fence of both, and answers a refused one as nothing, never as the native operator.
        //
        // The bound tree says which operator applies and whether C# LIFTS it, over two nullable values
        // (#948): the static then runs only over two values, and an absent one answers as C#'s lift does.
        // It was handed the null itself, and threw reading a member of it.
        var bound = context.SemanticHelper.GetOperation(binary) as IBinaryOperation;
        if (bound is { OperatorKind: BinaryOperatorKind.Add, Type.TypeKind: TypeKind.Dynamic })
        {
            // Both sides are text already (ValueFlow), whatever the type of each says of its own operators.
            if (StringConversion.AddsText(bound)) return JsExpr.Binary(leftIr, "+", rightIr);
            StringConversion.ReportUndecided(binary, bound.LeftOperand, bound.RightOperand, context);
        }
        if (bound is { OperatorKind: BinaryOperatorKind.ConditionalAnd or BinaryOperatorKind.ConditionalOr, OperatorMethod: { } logicalMethod })
            return UserDefinedOperators.Conditional(logicalMethod, op, leftIr, rightIr, bound.IsLifted, context);
        if (bound is { OperatorMethod: { MethodKind: MethodKind.UserDefinedOperator, IsImplicitlyDeclared: false } operatorMethod }
            && UserDefinedOperators.Binary(operatorMethod, op, leftIr, rightIr, bound.IsLifted, context) is { } userDefined)
            return userDefined;
        // C# counts the == of two Delegates as its own, so the bound tree names no method, and .NET answers no for two of different
        // delegate types, which no function here says it is. Two of one type C# compares as that type, by the identity the browser holds
        // each by (boundDelegate). One of a type beside a Delegate it compares by reference, and so two MulticastDelegates: a method
        // taken twice is two objects there and one function here, as ReferenceEquals has it (delegates.ts).
        if (bound is { OperatorMethod: null, OperatorKind: BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals,
                LeftOperand.Type: { SpecialType: SpecialType.System_Delegate } anyDelegate }
            && anyDelegate.GetMembers(op == "==" ? "op_Equality" : "op_Inequality").OfType<IMethodSymbol>().FirstOrDefault() is { } ofDelegates
            && TranslatedOperators.ReportIfUntranslated(ofDelegates, binary, context))
            return JsExpr.Callish("undefined");

        if (bound is { OperatorMethod: null, OperatorKind: BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals }
            && JsonNodes.ReportIfCompared(binary, bound.LeftOperand, bound.RightOperand, context))
            return JsExpr.Callish("undefined");

        // `|`, `&` and `^` on two BOOLS are C#'s non-short-circuit logical operators, and JavaScript
        // has no operator that is both: its `|`/`&` answer a number, its `||`/`&&` skip the right
        // side. See BoolLogic.
        if (BoolLogic.Lower(binary, op, leftIr, rightIr, context) is { } logical) return logical;

        // A LIFTED operator over nullable numbers takes its value's rule inside the lift (#372):
        // the decimal and long branches below compute on their runtime types and never saw a null.
        if (Lifted(binary, op, leftIr, rightIr, context) is { } liftedOperator) return liftedOperator;

        // An ENUM's operators compute on its values at its underlying type's width (Types.EnumOperators,
        // #555): JavaScript's own computed a flags enum's in signed 32 bits, so a uint flag's high bit read
        // negative and a long's flags past bit 31 vanished, and a non-flags enum's applied to its keys.
        if (Types.EnumOperators.Binary(binary, op, leftIr, rightIr, context) is { } enumOperator) return enumOperator;

        // CHAR ARITHMETIC moved to ValueFlow: a char promoting to a number is an implicit
        // conversion in the bound tree, so it is settled wherever C# applies it — an argument, a
        // return, an initializer — not only in a binary expression.

        // decimal is an exact base-10 type implemented by the runtime Decimal class; route its
        // operators to method calls. The operands ARE Decimals — literals construct one, a mixed
        // operand converts at the bound tree's seam (ValueFlow), a server value hydrates at the
        // typed boundary. (Null comparisons fall through to the loose-equality logic.)
        // Not a CONCATENATION: `"v=" + amount` is text, whose decimal operand ValueFlow already
        // turned into its string — routed here it became `'v='.add(amount)`, a method a string
        // does not have.
        if (left != "null" && right != "null"
            && context.SemanticHelper.GetType(binary) is not { SpecialType: SpecialType.System_String }
            && (context.SemanticHelper.GetType(binary.Left).IsDecimal()
                || context.SemanticHelper.GetType(binary.Right).IsDecimal()))
        {
            var decResult = ConvertDecimal(leftIr, rightIr, op);
            if (decResult != null) return decResult;
        }

        // A LONG quotient or remainder throws where .NET's 64-bit division does (#333). Decided by
        // the RESULT, not by an operand: C# promotes a uint beside an int to long, so `u / i`
        // divides longs with neither operand one (ValueFlow has already made both BigInts), and
        // `aLong / 2.0` has a long operand and divides doubles. A nullable long divides only what
        // it holds, through the lift every other nullable operator takes: `IsLong()` unwraps
        // Nullable, so `long?` arrives here too. A literal null divisor falls through to that lift.
        if (op is "/" or "%" && left != "null" && right != "null"
            && context.SemanticHelper.GetType(binary) is var divided && divided.IsLong())
        {
            var check = IntegerDivision.NeedsCheck(binary.Right, context);
            return divided.IsNullableValue()
                ? NullableLift.Binary(leftIr, rightIr, (a, b) => IntegerDivision.OfLongs(op, a, b, check, context), context)
                : IntegerDivision.OfLongs(op, leftIr, rightIr, check, context);
        }

        // long/ulong are exact 64-bit via BigInt, and the operands ARE BigInts: literals carry the
        // suffix, conversions settle at the bound tree's seams (ValueFlow), and a value from the
        // server is hydrated at the typed boundary — so the native operators apply directly.
        // Null comparisons fall through to the loose-equality logic. A span scaled by a long or a ulong is the
        // span's, below: the long is a factor C# converts to a double, and BigInt arithmetic over a span was NaN
        // (Copilot's review of #958).
        if (left != "null" && right != "null" && op != "&&" && op != "||"
            && (context.SemanticHelper.GetType(binary.Left).IsLong()
                || context.SemanticHelper.GetType(binary.Right).IsLong())
            && !context.SemanticHelper.GetType(binary).IsNamed("System.TimeSpan"))
        {
            var jsOp = op switch { "==" => "===", "!=" => "!==", _ => op };
            // A SHIFT keeps its count an int in C# (no conversion for the bound tree to record): the
            // count, the mask and the discarded bits are IntegerWidth.LongShift's, in any context.
            if (op is "<<" or ">>" or ">>>" && context.SemanticHelper.GetType(binary.Left) is var shifted && shifted.IsLong())
            {
                context.SemanticHelper.TryGetConstantValue(binary.Right, out var count);
                return IntegerWidth.LongShift(op, leftIr, rightIr, count,
                    IntegerWidth.Of(shifted.UnwrapNullable()) is { Unsigned: true }, context);
            }
            var longResult = JsExpr.Binary(leftIr, jsOp, rightIr);
            // A 64-bit result settles like any fixed-width one: it wraps where C# wraps, which a
            // BigInt never does on its own, and a checked context throws.
            if (op is "+" or "-" or "*")
                return IntegerWidth.Settle(longResult, context.SemanticHelper.GetType(binary),
                    ArithmeticContext.Of(binary, context), context);
            return longResult;
        }

        // Lifted Nullable<T> operators for primitive-numeric T (int/double/short/… — decimal and
        // long/ulong are handled by their own branches above). .NET evaluates both operands, then:
        // arithmetic -> null if either is null; relational -> FALSE if either is null. Naive JS would
        // coerce null to 0 (so `null < 5` is `true`), diverging — route through the runtime lift.
        // (Not for a string CONCATENATION with a nullable operand — that is a ToString, below.)
        if (op != "&&" && op != "||"
            && context.SemanticHelper.GetType(binary) is not { SpecialType: SpecialType.System_String })
        {
            // The bound tree SAYS whether an operator is lifted (IsLifted) — the operand-type
            // guess stays only for the worlds where the model cannot answer. A lifted operator
            // with an OperatorMethod is a user-defined one on a nullable struct, not this lift.
            var nlt = context.SemanticHelper.GetType(binary.Left);
            var nrt = context.SemanticHelper.GetType(binary.Right);
            var lifted = bound is not null
                // A Guid is its text, whose relation is JavaScript's own over two of them, and false over none.
                ? bound.IsLifted && (bound.OperatorMethod is null || bound.OperatorMethod.ContainingType.IsNamed("System.Guid"))
                : nlt.IsNullablePrimitiveNumeric() || nrt.IsNullablePrimitiveNumeric();
            if (lifted)
            {
                if (op is "<" or ">" or "<=" or ">=")
                {
                    context.UsedHelpers.Add(Eq.Import);
                    return JsExpr.Callish($"{Eq.LiftCmp}({left}, {right}, ($a, $b) => $a {op} $b)");
                }
                if (op is "+" or "-" or "*" or "/" or "%")
                {
                    context.UsedHelpers.Add(Eq.Import);
                    // Integer division/remainder truncates toward zero in C#; preserve it inside the lift.
                    // A float? result is a single where it is produced, like any float (SinglePrecision).
                    var underlying = context.SemanticHelper.GetType(binary).UnwrapNullable();
                    var body = (op is "/" or "%") && underlying.IsIntegral()
                        ? IntegerDivision.NeedsCheck(binary.Right, context)
                            ? $"{(op == "/" ? Eq.IntDiv : Eq.IntRem)}($a, $b)"
                            : (op == "/" ? "Math.trunc($a / $b)" : "($a % $b)")
                        : op is not "%" && SinglePrecision.Is(underlying)
                            ? $"Math.fround($a {op} $b)"
                            : $"$a {op} $b";
                    return JsExpr.Callish($"{Eq.LiftArith}({left}, {right}, ($a, $b) => {body})");
                }
                // == != fall through: strict ===/!== already match .NET nullable equality
                // (null===null is true; value===null is false).
            }
        }

        // DateTime/TimeSpan are runtime compat classes with operator overloads (+ - and comparisons).
        // Route to their methods based on the operand types.
        //
        // The "not the literal null" guard is about the operand's TEXT, and it is there so that
        // `date == null` keeps the loose equality that already answers correctly. A TYPED null
        // still carries its type, though: `((DateTime?)null) + TimeSpan.Zero` is a nullable
        // DateTime to the model and reached the native `+`, which coerces instead of propagating
        // the absence. So the guard yields to what the TYPES say whenever the lift below would
        // claim the expression.
        var lt = context.SemanticHelper.GetType(binary.Left);
        var rt = context.SemanticHelper.GetType(binary.Right);
        var typedNullOperand = (left == "null" || right == "null")
            && (lt.IsNullableValue() || rt.IsNullableValue());
        if ((left != "null" && right != "null" || typedNullOperand) && op != "&&" && op != "||")
        {
            // Several of these put an operand in RECEIVER position (`{left}.diff(…)`), where a
            // loose operand rebinds silently: `a + b.diff(c)` is not `(a + b).diff(c)`.
            var leftText = JsExprWriter.WriteIn(leftIr, JsPrecedence.Call);
            var rightText = JsExprWriter.WriteIn(rightIr, JsPrecedence.Call);

            // A NULLABLE operand lifts the whole thing. In C# these comparisons answer rather than
            // throw — `null == date` is false, `null == null` is true, every relational with an
            // absent operand is false — and nothing in the source reads as dangerous, which is why
            // this went unnoticed until a calendar rendered on the server and died on hydration:
            // the emitted `left.equals(right)` and `left.compareTo(right)` are METHOD calls on a
            // runtime class, and null has no methods.
            // The per-type templates below are reused verbatim, built over `$a`/`$b` and wrapped —
            // one lift for every compat type instead of a null branch in each of the five.
            var (operands, liftedOperands) = BoundOperands(binary, lt, rt, context);
            if (lt.IsNullableValue() || rt.IsNullableValue() || liftedOperands)
            {
                var lifted = LiftNullableCompat(leftText, rightText, op, operands.Left, operands.Right, context);
                if (lifted != null) return lifted;
            }

            // A number times a span is the span's multiply, the number still read first, as C# reads it.
            if (op == "*" && IsNumber(operands.Left) && operands.Right.IsNamed("System.TimeSpan") && !operands.Right.IsNullableValue())
                return JsExpr.Template("{1}.multiply({0})", leftIr, rightIr);

            var dtResult = ConvertDateTimeOrTimeSpan(leftText, rightText, op, operands.Left, operands.Right);
            if (dtResult != null) return JsExpr.Opaque(dtResult);
        }

        // Two value tuples compare by their ELEMENTS' own operators, which is not their Equals: a NaN
        // element is unequal to itself, an array element compares by reference. See TupleEquality.
        if (TupleEquality.Lower(binary, op, leftIr, rightIr, context) is { } tuples) return tuples;

        // Records and structs compare by VALUE in C# (not reference). Route ==/!= to the
        // structural helper. (Null comparisons fall through to the loose ==/!= below — correct, since
        // `record == null` is a plain null check.) So does a struct's equality LIFTED over two nullable
        // values, which the bound tree names (#948): a record struct's, which C# writes, and a vocabulary
        // value's, whose twin carries no operator. `$eq.equals` finds two absent values equal and an absent
        // one unequal to any value, which is C#'s lift itself; the operand types are nullable, and `===`
        // compared two equal values built apart as two references.
        if ((op == "==" || op == "!=") && left != "null" && right != "null"
            && (context.SemanticHelper.GetType(binary.Left).IsStructuralValueType()
                || context.SemanticHelper.GetType(binary.Right).IsStructuralValueType()
                || bound is { IsLifted: true, OperatorMethod.ContainingType: var declaring } && declaring.IsStructuralValueType()))
        {
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Opaque(op == "==" ? $"{Eq.Equals}({left}, {right})" : $"!{Eq.Equals}({left}, {right})");
        }

        // C# integer division truncates toward zero; JS `/` is always float division.
        // When the result type is integral, emit Math.trunc to preserve C# semantics
        // (7 / 2 == 3, not 3.5). Chained divisions nest correctly. A divisor that can be zero, or
        // -1 beside int.MinValue, goes through the runtime's check, and so does a remainder's (#333).
        if (op is "/" or "%" && context.SemanticHelper.GetType(binary).IsIntegral())
        {
            var check = IntegerDivision.NeedsCheck(binary.Right, context);
            if (op == "/" && !check) return JsExpr.Callish($"Math.trunc({left} / {right})");
            if (check) return IntegerDivision.OfNumbers(op, leftIr, rightIr, check: true, context);
        }

        // Convert C# operators to JS equivalents
        // Use loose equality for null checks to catch both null and undefined
        if ((left == "null" || right == "null") && (op == "==" || op == "!="))
        {
            // Keep op as == or != (loose)
        }
        else
        {
            op = op switch
            {
                "&&" => "&&",
                "||" => "||",
                "==" => "===", // Use strict equality in JS for non-null
                "!=" => "!==",
                _ => op
            };
        }

        var resultType = context.SemanticHelper.GetType(binary);

        // A FIXED-WIDTH result settles by its type (IntegerWidth.Arithmetic): every width wraps
        // where C# wraps in its default context, a checked context throws, and a constant C# proved
        // in range is left as written.
        if (op is "+" or "-" or "*" or "<<" && IntegerWidth.Of(resultType) is { } width)
            return IntegerWidth.Arithmetic(op, leftIr, rightIr, width, ArithmeticContext.Of(binary, context), context);

        // A BITWISE result keeps its width (IntegerWidth.Bitwise): JavaScript's operators compute in
        // signed 32 bits, so `uint.MaxValue & uint.MaxValue` was -1 and a uint's `>>` shifted a sign in.
        if (op is "&" or "|" or "^" or ">>" or ">>>" && IntegerWidth.Of(resultType) is { } bitwiseWidth
            && IntegerWidth.Bitwise(op, leftIr, rightIr, bitwiseWidth) is { } bitwise)
            return bitwise;

        // A FLOAT result is a single where it is PRODUCED (SinglePrecision): RyuJIT rounds every
        // float operation, so `a*x - b*x` is three roundings here too, not one at a store — and a
        // comparison, a return or an argument then receives a single with nothing left to do. A
        // remainder of two singles is exact and stays bare.
        if (op is "+" or "-" or "*" or "/" && SinglePrecision.Is(resultType))
            return SinglePrecision.Round(JsExpr.Binary(leftIr, op, rightIr));

        // STRING CONCATENATION operands arrive converted the way C# converts them — `"a" + null`
        // is "a", `"v=" + flag` is "v=True" — because ValueFlow settles a value on its way into
        // text wherever the bound tree shows one, `s += flag` included.
        return JsExpr.Binary(leftIr, op, rightIr);
    }

    /// <summary>
    /// C#'s own operator over Nullable&lt;T&gt; operands, for any number T (#372). The decimal and long
    /// branches compute on their runtime types and never saw a null: <c>null + 1m</c> called
    /// <c>add</c> on null, a long?'s <c>null &lt;&lt; 1</c> mixed a null into a BigInt and its
    /// <c>null &lt; 7</c> answered true, and an int?'s <c>&amp;</c> or <c>&lt;&lt;</c> read null as 0. Here the
    /// value's own rule runs inside the runtime's lift: arithmetic, bitwise and shifts answer null
    /// for an absent operand, a relation answers false, and a decimal's equality is
    /// <c>$eq.equals</c>, for which null equals null. Null otherwise: a user-defined operator, a
    /// bool's logic and every non-numeric operand are someone else's.
    /// </summary>
    private static JsExpr? Lifted(BinaryExpressionSyntax binary, string op, JsExpr leftIr, JsExpr rightIr,
        ConversionContext context)
    {
        if (context.SemanticHelper.GetOperation(binary) is not IBinaryOperation { IsLifted: true, OperatorMethod: null } bound
            || !NullableLift.IsNullableNumber(bound.LeftOperand.Type, out var operand)
            || !NullableLift.IsNullableNumber(bound.RightOperand.Type, out _))
            return null;

        switch (op)
        {
            case "==" or "!=":
                if (!operand.IsDecimal()) return null;   // === already answers C#'s lifted equality
                context.UsedHelpers.Add(Eq.Import);
                var equals = JsExpr.Call(JsExpr.Identifier(Eq.Equals), leftIr, rightIr);
                return op == "==" ? equals : JsExpr.Prefix("!", equals);
            case "<" or ">" or "<=" or ">=":
                return NullableLift.Relation(leftIr, rightIr,
                    (a, b) => operand.IsDecimal() ? ConvertDecimal(a, b, op)! : JsExpr.Binary(a, op, b), context);
            case "+" or "-" or "*" or "/" or "%" or "&" or "|" or "^" or "<<" or ">>" or ">>>":
                var result = bound.Type.UnwrapNullable();
                return NullableLift.Binary(leftIr, rightIr,
                    (a, b) => LiftedRule(op, a, b, operand, result, binary, context) ?? JsExpr.Binary(a, op, b), context);
            default:
                return null;
        }
    }

    /// <summary>The rule an operator computes on the VALUES of a lifted operation, by the type it
    /// computes in: a decimal's methods, a long's settle, division and shift, a width's settle and
    /// bitwise rule, a single's rounding. Null where JavaScript's own operator is C#'s.</summary>
    private static JsExpr? LiftedRule(string op, JsExpr a, JsExpr b, ITypeSymbol operand, ITypeSymbol? result,
        BinaryExpressionSyntax binary, ConversionContext context)
    {
        if (operand.IsDecimal()) return ConvertDecimal(a, b, op);
        var arithmetic = ArithmeticContext.Of(binary, context);
        if (op is "/" or "%" && result.IsIntegral())
        {
            var check = IntegerDivision.NeedsCheck(binary.Right, context);
            return result.IsLong()
                ? IntegerDivision.OfLongs(op, a, b, check, context)
                : IntegerWidth.Quotient(IntegerDivision.OfNumbers(op, a, b, check, context), result, arithmetic, context);
        }
        if (op is "<<" or ">>" or ">>>" && result.IsLong())
        {
            context.SemanticHelper.TryGetConstantValue(binary.Right, out var count);
            return IntegerWidth.LongShift(op, a, b, count, IntegerWidth.Of(result) is { Unsigned: true }, context);
        }
        if (op is "&" or "|" or "^" or ">>" or ">>>" && IntegerWidth.Of(result) is { } bits)
            return IntegerWidth.Bitwise(op, a, b, bits);
        if (op is "+" or "-" or "*" or "<<" && IntegerWidth.Of(result) is { } width)
            return IntegerWidth.Arithmetic(op, a, b, width, arithmetic, context);
        return op is "+" or "-" or "*" or "/" && SinglePrecision.Is(result)
            ? SinglePrecision.Round(JsExpr.Binary(a, op, b))
            : null;
    }

    /// <summary>
    /// Routes a decimal binary operation to the runtime Decimal class — directly on the operands,
    /// which the typed world guarantees ARE Decimals. Returns null for operators not modelled
    /// (falls back to the default).
    /// </summary>
    private static JsExpr? ConvertDecimal(JsExpr leftIr, JsExpr rightIr, string op)
    {
        // The LEFT lands in receiver position, where a loose operand rebinds silently
        // (`a + b`.add(c) is not `(a + b).add(c)`); the writer fences by precedence.
        var l = JsExprWriter.WriteIn(leftIr, JsPrecedence.Call);
        var r = JsExprWriter.Write(rightIr);

        return op switch
        {
            "+" => JsExpr.Callish($"{l}.add({r})"),
            "-" => JsExpr.Callish($"{l}.sub({r})"),
            "*" => JsExpr.Callish($"{l}.mul({r})"),
            "/" => JsExpr.Callish($"{l}.div({r})"),
            "%" => JsExpr.Callish($"{l}.mod({r})"),
            "==" => JsExpr.Callish($"{l}.equals({r})"),
            "!=" => JsExpr.Prefix("!", JsExpr.Callish($"{l}.equals({r})")),
            "<" => JsExpr.Callish($"({l}.compareTo({r}) < 0)"),
            ">" => JsExpr.Callish($"({l}.compareTo({r}) > 0)"),
            "<=" => JsExpr.Callish($"({l}.compareTo({r}) <= 0)"),
            ">=" => JsExpr.Callish($"({l}.compareTo({r}) >= 0)"),
            _ => null
        };
    }

    /// <summary>
    /// Routes a binary operation involving DateTime/TimeSpan to the runtime compat methods:
    /// <c>DateTime - DateTime -> TimeSpan</c> (diff), <c>DateTime ± TimeSpan -> DateTime</c> (add/subtract),
    /// <c>TimeSpan ± TimeSpan</c>, and comparisons via <c>compareTo</c>/<c>equals</c>. Returns null for
    /// any combination not modelled (falls back to the default operator handling).
    /// </summary>
    /// <summary>
    /// The compat comparison, LIFTED — C#'s own answer when an operand is absent, which is an
    /// answer and never a throw.
    /// <para>
    /// Equality goes through <c>$eq.equals</c> rather than the relational lift because the two
    /// disagree on the one case that matters: <c>null == null</c> is TRUE in C#, where every
    /// relational with an absent operand is false. Arithmetic propagates the absence instead of
    /// answering a bool, which is the third rule and the reason this is not one helper.
    /// </para>
    /// </summary>
    private static JsExpr? LiftNullableCompat(string left, string right, string op,
        ITypeSymbol? lt, ITypeSymbol? rt, ConversionContext context)
    {
        // The body over placeholder operands: whatever the per-type branch would have emitted.
        var body = ConvertDateTimeOrTimeSpan("$a", "$b", op, lt, rt);
        if (body is null) return null;

        context.UsedHelpers.Add(Eq.Import);
        return op switch
        {
            "==" => JsExpr.Callish($"{Eq.Equals}({left}, {right})"),
            "!=" => JsExpr.Prefix("!", JsExpr.Callish($"{Eq.Equals}({left}, {right})")),
            "<" or ">" or "<=" or ">=" =>
                JsExpr.Callish($"{Eq.LiftCmp}({left}, {right}, ($a, $b) => {body})"),
            _ => JsExpr.Callish($"{Eq.LiftArith}({left}, {right}, ($a, $b) => {body})"),
        };
    }

    internal static string? ConvertDateTimeOrTimeSpan(string left, string right, string op, ITypeSymbol? lt, ITypeSymbol? rt)
    {
        const string dt = "System.DateTime";
        const string ts = "System.TimeSpan";
        bool lDt = lt.IsNamed(dt), rDt = rt.IsNamed(dt);
        bool lTs = lt.IsNamed(ts), rTs = rt.IsNamed(ts);

        if (lDt && rDt)
        {
            return op switch
            {
                "-" => $"{left}.diff({right})",          // -> TimeSpan
                "==" => $"{left}.equals({right})",
                "!=" => $"!{left}.equals({right})",
                "<" => $"({left}.compareTo({right}) < 0)",
                ">" => $"({left}.compareTo({right}) > 0)",
                "<=" => $"({left}.compareTo({right}) <= 0)",
                ">=" => $"({left}.compareTo({right}) >= 0)",
                _ => null,
            };
        }

        // The operators name their parameter `t`, which a date leaving the calendar reports, where
        // `Add` and `Subtract` name it `value`.
        if (lDt && rTs)
        {
            return op switch
            {
                "+" => $"{left}.add({right}, 't')",
                "-" => $"{left}.subtract({right}, 't')",
                _ => null,
            };
        }

        // DateTimeOffset: like DateTime — DTO - DTO -> TimeSpan, DTO ± TimeSpan -> DTO, comparisons by instant.
        bool lDto = lt.IsNamed("System.DateTimeOffset"), rDto = rt.IsNamed("System.DateTimeOffset");
        if (lDto && rDto)
        {
            return op switch
            {
                "-" => $"{left}.diff({right})",
                "==" => $"{left}.equals({right})",
                "!=" => $"!{left}.equals({right})",
                "<" => $"({left}.compareTo({right}) < 0)",
                ">" => $"({left}.compareTo({right}) > 0)",
                "<=" => $"({left}.compareTo({right}) <= 0)",
                ">=" => $"({left}.compareTo({right}) >= 0)",
                _ => null,
            };
        }
        if (lDto && rTs)
        {
            return op switch { "+" => $"{left}.add({right}, 't')", "-" => $"{left}.subtract({right}, 't')", _ => null };
        }

        // DateOnly/TimeOnly: comparisons and equality, and the time from one time of day to another, across midnight where it has to.
        bool lDo = lt.IsNamed("System.DateOnly"), rDo = rt.IsNamed("System.DateOnly");
        bool lTo = lt.IsNamed("System.TimeOnly"), rTo = rt.IsNamed("System.TimeOnly");
        if ((lDo && rDo) || (lTo && rTo))
        {
            return op switch
            {
                "-" when lTo => $"{left}.diff({right})",
                "==" => $"{left}.equals({right})",
                "!=" => $"!{left}.equals({right})",
                "<" => $"({left}.compareTo({right}) < 0)",
                ">" => $"({left}.compareTo({right}) > 0)",
                "<=" => $"({left}.compareTo({right}) <= 0)",
                ">=" => $"({left}.compareTo({right}) >= 0)",
                _ => null,
            };
        }

        // A span scaled by a number, on either side, or divided by one: the twin's multiply and divide,
        // which round the ticks as .NET's operators do, where JavaScript's own answered NaN (#839). A
        // number on the left is handed to the span's multiply (the lift's operands are plain names; the
        // direct form keeps C#'s order through a template).
        if (lTs && IsNumber(rt))
            return op switch { "*" => $"{left}.multiply({right})", "/" => $"{left}.divide({right})", _ => null };
        if (IsNumber(lt) && rTs && op == "*")
            return $"{right}.multiply({left})";

        if (lTs && rTs)
        {
            return op switch
            {
                "+" => $"{left}.add({right})",
                "-" => $"{left}.sub({right})",
                "/" => $"{left}.divide({right})",
                "==" => $"{left}.equals({right})",
                "!=" => $"!{left}.equals({right})",
                "<" => $"({left}.compareTo({right}) < 0)",
                ">" => $"({left}.compareTo({right}) > 0)",
                "<=" => $"({left}.compareTo({right}) <= 0)",
                ">=" => $"({left}.compareTo({right}) >= 0)",
                _ => null,
            };
        }

        return null;
    }

    /// <summary>
    /// The types the operator C# BOUND takes, where it is a date's, an instant's, a time's or a span's own,
    /// and whether it is lifted: the operands arrive converted to them (ValueFlow), so the operator decides,
    /// whatever the operands' own types. A <c>Factor</c> with an implicit conversion to double scaled a span
    /// by JavaScript's own `*`, decided from <c>Factor</c> (Copilot's second review of #958). Any other
    /// operator, or none, leaves the operands' own types.
    /// </summary>
    internal static ((ITypeSymbol? Left, ITypeSymbol? Right) Types, bool Lifted) BoundOperands(SyntaxNode operation,
        ITypeSymbol? left, ITypeSymbol? right, ConversionContext context) =>
        context.SemanticHelper.GetOperation(operation) switch
        {
            IBinaryOperation { OperatorMethod: { Parameters: [{ Type: var l }, { Type: var r }] } method } bound
                when IsCompat(method.ContainingType) => ((l, r), bound.IsLifted),
            ICompoundAssignmentOperation { OperatorMethod: { Parameters: [{ Type: var l }, { Type: var r }] } method } bound
                when IsCompat(method.ContainingType) => ((l, r), bound.IsLifted),
            _ => ((left, right), false),
        };

    /// <summary>The types whose operators are their twins' methods.</summary>
    private static bool IsCompat(ITypeSymbol type) =>
        type.IsNamed("System.TimeSpan") || type.IsNamed("System.DateTime") || type.IsNamed("System.DateTimeOffset")
        || type.IsNamed("System.DateOnly") || type.IsNamed("System.TimeOnly");

    /// <summary>Whether an operand of <paramref name="type"/> is a number a span is scaled by: a
    /// <c>double</c>, which the operators take, or a type C# converts to one, a char among them, which
    /// arrives as its code. A nullable one is the lifted operator's, which answers null for a null factor
    /// (Copilot's review of #958).</summary>
    private static bool IsNumber(ITypeSymbol? type) =>
        type.UnwrapNullable()?.SpecialType is SpecialType.System_Double or SpecialType.System_Single
            or SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Int16 or SpecialType.System_Byte
            or SpecialType.System_SByte or SpecialType.System_UInt16 or SpecialType.System_UInt32
            or SpecialType.System_UInt64 or SpecialType.System_IntPtr or SpecialType.System_UIntPtr or SpecialType.System_Char;

    /// <summary>A char operand's CODE UNIT: constant literals fold to the number, expressions
    /// read charCodeAt(0). The parentheses keep a compound operand intact.</summary>
    private static string CharCode(ExpressionSyntax operand, string emitted, ConversionContext context)
    {
        if (context.SemanticHelper.TryGetConstantValue(operand, out var constant) && constant is char ch)
            return ((int)ch).ToString();
        return $"({emitted}).charCodeAt(0)";
    }

    public int Priority => 0;
}
