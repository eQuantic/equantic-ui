using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// Strategy for assignment expressions.
/// Handles:
/// - x = y
/// - x += y
/// - (var a, var b) = (1, 2)
/// </summary>
public class AssignmentExpressionStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        return node is AssignmentExpressionSyntax;
    }

    /// <summary>
    /// A deconstruction a record, a struct or any type with a Deconstruct takes part in, or one whose
    /// targets capture (<see cref="DeconstructionPattern.Captures"/>), or null for any other of tuples
    /// alone. A declaration is one <c>let</c>, a level whose <c>Deconstruct</c> the app wrote one more
    /// declarator of it, and so is a part its type converts. An assignment is one destructuring when
    /// nothing reads its value, no level needs a call, no target captures and no part converts;
    /// otherwise each part is bound to a temporary, inside an arrow that runs any such call, writes the
    /// targets as each takes its part (a dictionary's entry through its class, #542), and answers the
    /// tuple of the parts, which is the value C# gives it (an assignment's destructuring answered its
    /// right-hand side, a record).
    /// What the targets capture is its first arguments, evaluated before the value, as C# evaluates
    /// them.
    /// </summary>
    private static string? Deconstruction(AssignmentExpressionSyntax assignment, ConversionContext context)
    {
        var info = context.SemanticHelper.GetDeconstructionInfo(assignment);
        var type = context.SemanticHelper.GetType(assignment.Right);
        var captures = assignment.Left is TupleExpressionSyntax && DeconstructionPattern.Captures(assignment.Left, context);
        if (DeconstructionPattern.Of(assignment.Left, info, type, context, capture: captures) is not { } lowered) return null;
        var value = context.Converter.ConvertIr(assignment.Right);
        if (lowered.Called is { } called) value = DeconstructionPattern.Through(called, lowered.Receiver, assignment.Left, value, context);
        var written = JsExprWriter.Write(value);
        if (ExpressionVariableScanner.DeclaresItself(assignment))
            return $"let {lowered.Pattern} = {written}{DeconstructionPattern.StepDeclarators(lowered, context)}";
        if (lowered.Steps.Count == 0 && !ValueIsRead(assignment) && !captures && !lowered.Converts)
            return $"({lowered.Pattern} = {written})";

        var bound = DeconstructionPattern.Of(assignment.Left, info, type, context, temporaries: true, capture: captures)!;
        var subject = $"$v{assignment.SpanStart}";
        var body = new System.Text.StringBuilder();
        body.Append($"let {ExpressionVariableScanner.List(bound.Temporaries, context.TypeAnnotations)}; ");
        body.Append($"({bound.Pattern} = {subject}); ");
        foreach (var step in bound.Steps)
            body.Append($"({step.Pattern} = {DeconstructionPattern.StepValue(step, context)}); ");
        foreach (var (_, write) in bound.Assignments) body.Append($"{write}; ");
        body.Append($"return {bound.Tuple}; ");
        var parameters = bound.Captures.Select(capture => capture.Name).Append(subject);
        var arguments = bound.Captures.Select(capture => capture.Value).Append(written);
        return $"(({string.Join(", ", parameters)}) => {{ {body}}})({string.Join(", ", arguments)})";
    }

    /// <summary>Whether something reads an assignment's value: anything but a statement of its own
    /// and a for loop's initializer or incrementor.</summary>
    private static bool ValueIsRead(AssignmentExpressionSyntax assignment) => assignment.Parent switch
    {
        ExpressionStatementSyntax => false,
        ForStatementSyntax loop => !(loop.Incrementors.Contains(assignment) || loop.Initializers.Contains(assignment)),
        _ => true,
    };

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var assignment = (AssignmentExpressionSyntax)node;

        // `this = value` in a struct replaces every field of the instance with the value's (the C#
        // before 11 assigned a whole struct that way): the value's state is copied onto the instance.
        // Written as itself, `this = P.$zero()` is no assignment target, and the module did not parse
        // once a struct constructor's body ran (#413).
        if (assignment.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.SimpleAssignmentExpression) && assignment.Left is ThisExpressionSyntax)
            return JsExpr.Call(JsExpr.Identifier("Object.assign"), JsExpr.This, context.Converter.ConvertIr(assignment.Right));

        // A deconstruction a record, a struct or any type with a Deconstruct takes part in, declared
        // (`var (a, b) = point` -> `let { x: a, y: b } = point`) or assigned (`(a, b) = point`,
        // `(var a, b) = point` -> `({ x: a, y: b } = point)`, what the statement declares in front of
        // itself). One made of tuples alone keeps the array destructuring below. See
        // DeconstructionPattern, which the foreach goes through too (#486).
        if (assignment.Left is TupleExpressionSyntax or DeclarationExpressionSyntax { Designation: ParenthesizedVariableDesignationSyntax }
            && Deconstruction(assignment, context) is { } deconstruction)
            return deconstruction;

        // A PLACE JavaScript cannot assign (a dictionary's entry, an entry of an indexer the twin
        // carries, #427) is written through its call, which answers the value as the assignment does,
        // and a compound reads it first: a dictionary's through the guard that throws for a key that is
        // not there, as .NET's read does, where `map[k] op= v` answered undefined into the arithmetic.
        // Its receiver and its keys are evaluated once each, before the value, as C# does. That is only
        // how the place is read and written: the value it takes follows every rule below, as any
        // compound target's does. A template of its own had returned ahead of them, so a float entry's
        // `+=` added doubles, a decimal's glued two texts together and a byte's never wrapped. A plain
        // write to a dictionary's entry is the dictionary strategy's.
        var place = Place.Of(assignment.Left, context);
        if (place is not null && assignment.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.SimpleAssignmentExpression))
            return place.Write(context.Converter.ConvertIr(assignment.Right));

        var leftIr = place is null ? context.Converter.ConvertIr(assignment.Left) : null;
        var rightIr = context.Converter.ConvertIr(assignment.Right);
        var left = leftIr is null ? "" : JsExprWriter.Write(leftIr);
        var right = JsExprWriter.Write(rightIr);
        var op = assignment.OperatorToken.Text;

        // Handle discard _ = ...
        if (left == "_" || left == "this._") return rightIr;

        // If it's a declaration deconstruction, prefix with 'let ' if not already handled
        if (ExpressionVariableScanner.DeclaresItself(assignment) && !left.StartsWith("let "))
        {
            return $"let {left} {op} {right}";
        }

        // Every compound this strategy spells out as `target = next(target, value)` evaluates the
        // target once, as JavaScript's own `op=` and C# both do (ReadModifyWrite): the text names it
        // twice, so `values[i++] += x` would otherwise step `i` twice.
        JsExpr Compound(Func<JsExpr, JsExpr, JsExpr> next) => place is not null
            ? place.Modify([rightIr], (current, operands) => next(current, operands[0]), answerOld: false)
            : ReadModifyWrite.Assign(
                leftIr!, [rightIr], (current, operands) => next(current, operands[0]), answerOld: false, context, assignment.Left);

        if (Next(assignment, context) is { } computed) return Compound(computed);

        // A place has no operator of its own to fall back on: a dictionary entry's read is the guard,
        // and an indexer's read and write are methods.
        if (place is not null)
            return Compound((current, operand) => JsExpr.Binary(current, op[..^1], operand));

        if (op == "=" && VariableReference.LeavesANull(assignment, context))
            rightIr = JsExpr.Opaque($"{JsExprWriter.WriteIn(rightIr, JsPrecedence.Call)}!");

        // An assignment NODE: right-associative at the loosest level, so `a = b = c` chains and
        // an assignment used as an operand is fenced by whoever places it.
        return JsExpr.Binary(leftIr!, op, rightIr);
    }

    /// <summary>
    /// The value a compound assignment writes, over the one its target holds and the operand, or null where JavaScript's own
    /// <c>op=</c> writes C#'s. The one decision for every target, a name, a member, a <see cref="Place"/> and one behind
    /// <c>?.</c> (<see cref="NullConditionalAssignment"/>), which wrote JavaScript's operator for all of them but a decimal's.
    /// </summary>
    internal static Func<JsExpr, JsExpr, JsExpr>? Next(AssignmentExpressionSyntax assignment, ConversionContext context)
    {
        var op = assignment.OperatorToken.Text;

        // COMPOUND assignment through a USER-DEFINED operator: `m += other` is `m = Money.opAdd(m, other)`,
        // lifted where the bound tree lifts it, a nullable target or value answering null (#948). The call is
        // decided once and written over what the place reads.
        if (context.SemanticHelper.GetOperation(assignment) is Microsoft.CodeAnalysis.Operations.ICompoundAssignmentOperation
            { OperatorMethod: { } compoundMethod } compound
            && UserDefinedOperators.BinaryCall(compoundMethod, op[..^1], compound.IsLifted, context) is { } compoundCall)
            return Converted(compound, compoundMethod, compoundCall, context);

        // `flag |= Next()` on a bool: the logical operator, both sides evaluated, the bool written
        // back — never JavaScript's `|=`, which stores a NUMBER. See BoolLogic.
        if (op is "|=" or "&=" or "^=" && BoolLogic.OnBools(assignment, context))
            return (current, operand) => BoolLogic.Combined(op[..^1], current, operand, context);

        var leftType = context.SemanticHelper.GetType(assignment.Left);

        // A DELEGATE's `+=` and `-=` compose its list, which JavaScript's own glued into a text. An event is
        // EventSubscriptionStrategy's, whose accessors are called.
        if (op is "+=" or "-=" && leftType is { TypeKind: TypeKind.Delegate })
        {
            context.UsedHelpers.Add(Eq.Import);
            var composed = JsExpr.Identifier(op == "+=" ? Eq.CombineDelegate : Eq.RemoveDelegate);
            return (current, operand) => JsExpr.Call(composed, current, operand);
        }

        // A COMPOUND over a date, an offset or a time span: their operators are methods of the
        // runtime's twins, which JavaScript's `op=` cannot call, so `d -= span` subtracted two objects
        // into NaN and never refused a date leaving the calendar (#424). A nullable operand is lifted,
        // as C#'s operator is: a null on either side answers null. A span scaled or divided in place is the
        // same, `t *= 2.5` and `t /= 4`, which JavaScript's `op=` turned into NaN (Copilot's review of #958).
        if (op is "+=" or "-=" or "*=" or "/=")
        {
            var rightType = context.SemanticHelper.GetType(assignment.Right);
            // The operator C# bound decides, as for the binary operator: a value its own type converts to a
            // double scales a span in place too (Copilot's second review of #958).
            var (bound, liftedBound) = BinaryExpressionStrategy.BoundOperands(assignment, leftType, rightType, context);
            if (BinaryExpressionStrategy.ConvertDateTimeOrTimeSpan("{0}", "{1}", op[..^1], bound.Left, bound.Right) is { } compat)
            {
                if (leftType is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T }
                    || rightType is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T }
                    || liftedBound)
                {
                    context.UsedHelpers.Add(Eq.Import);
                    // The operator over the two values the lift hands it, and nothing else: an IR arrow,
                    // whose writer is the one that writes every arrow, holding no C# of its own.
                    var body = BinaryExpressionStrategy.ConvertDateTimeOrTimeSpan("$a", "$b", op[..^1], bound.Left, bound.Right);
                    var lifted = JsExpr.Arrow("$a, $b", JsExpr.Opaque(body!));
                    return (current, operand) => JsExpr.Call(JsExpr.Identifier(Eq.LiftArith), current, operand, lifted);
                }
                return (current, operand) => JsExpr.Template(compat, [current, operand]);
            }
        }

        if (op.Length >= 2 && op[^1] == '=' && op is not ("==" or "!=" or "<=" or ">=" or "??="))
        {
            var binaryOp = op[..^1];
            // An ENUM target computes as the enum's operator does (Types.EnumOperators), a nullable one's
            // inside the lift: JavaScript's `|=` answered a uint flag's high bit negative and `+=` on a
            // non-flags enum concatenated its key (#555).
            if (Types.EnumOperators.Compound(binaryOp, leftType, assignment, context) is { } enumRule)
                return leftType.IsNullableValue()
                    ? (current, operand) => NullableLift.Binary(current, operand, enumRule, context)
                    : enumRule;
            // Over a `bool?`, `|=`, `&=` and `^=` are C#'s three-valued logic (BoolLogic.Lifted, #2907).
            if (binaryOp is "|" or "&" or "^" && BoolLogic.OnNullableBools(assignment, context))
                return (current, operand) => BoolLogic.Lifted(binaryOp, current, operand, context);
            // A NULLABLE number follows its type's rule inside the lift, as C#'s lifted operator
            // does (#372): a null target or a null value answers null, and a value is computed
            // exactly as the underlying type computes it. JavaScript's own `op=` read a null target
            // as 0, and no rule below reached a nullable target: a float? added doubles, a byte?
            // never wrapped, and a decimal?'s `+=` called a method on null.
            if (NullableLift.IsNullableNumber(leftType, out var value))
            {
                var rule = Rule(binaryOp, value, assignment, context)
                    ?? ((current, operand) => JsExpr.Binary(current, binaryOp, operand));
                return (current, operand) => NullableLift.Binary(current, operand, rule, context);
            }
            if (Rule(binaryOp, leftType, assignment, context) is { } typed) return typed;
        }

        // A text added to a target that may hold none starts from the empty one, as C#'s does (#2665).
        return StringConversion.Appending(assignment, context);
    }

    /// <summary>
    /// The operator's call between the two conversions C# makes around it: the value the target holds on its way to the
    /// operator's first parameter, and the operator's answer on its way back to the target. <c>c &lt;&lt;= 2</c> over an
    /// operator that answers an int stored the int where the target is a type an int converts to. The bound tree holds the two
    /// beside the assignment, and no node of the tree shows them (<see cref="ValueFlow"/>).
    /// </summary>
    private static Func<JsExpr, JsExpr, JsExpr> Converted(Microsoft.CodeAnalysis.Operations.ICompoundAssignmentOperation compound,
        IMethodSymbol method, Func<JsExpr, JsExpr, JsExpr> call, ConversionContext context)
    {
        var target = compound.Target.Type;
        var (taken, answered) = (Lifted(method.Parameters[0].Type), Lifted(method.ReturnType));
        return (current, operand) => Apply(compound.GetOutConversion(), answered, target,
            call(Apply(compound.GetInConversion(), target, taken, current), operand));

        JsExpr Apply(Conversion conversion, ITypeSymbol? from, ITypeSymbol? to, JsExpr value) => conversion.IsIdentity
            ? value
            : ValueFlow.Apply(conversion, from, to, null, null, value, context, compound.IsChecked);

        ITypeSymbol Lifted(ITypeSymbol type) =>
            compound.IsLifted && type.IsValueType && !type.IsNullableValue() && context.SemanticModel is { } model
                ? model.Compilation.GetSpecialType(SpecialType.System_Nullable_T).Construct(type)
                : type;
    }

    /// <summary>
    /// The value a compound computes on a target of <paramref name="type"/> where JavaScript's own
    /// operator would compute another, or null where it computes C#'s. The rule is written over the
    /// current value and the operand, so a nullable target applies it to what the lift hands it.
    /// </summary>
    private static Func<JsExpr, JsExpr, JsExpr>? Rule(string binaryOp, ITypeSymbol? type,
        AssignmentExpressionSyntax assignment, ConversionContext context)
    {
        // A DECIMAL is arithmetic on the runtime Decimal: `total += amount` emitted bare concatenates
        // their text. A running money total read "R$ 01240.5089.90640.00": the seed, then each
        // amount, glued end to end. The target IS a Decimal (typed world) and the VALUE arrives
        // converted: the bound tree wraps a mixed value in the conversion, and ValueFlow settles it
        // like any other flow.
        if (binaryOp is "+" or "-" or "*" or "/" or "%" && type.IsDecimal())
        {
            var method = binaryOp switch { "+" => "add", "-" => "sub", "*" => "mul", "/" => "div", _ => "mod" };
            return (current, operand) => JsExpr.Callish(
                $"{JsExprWriter.WriteIn(current, JsPrecedence.Call)}.{method}({JsExprWriter.Write(operand)})");
        }

        // A CHAR target writes a character back: `c += 1` steps it. A char on the RIGHT arrives as
        // its code unit already: ValueFlow settles the promotion the bound tree records, wherever C#
        // applies it.
        if (type is { SpecialType: SpecialType.System_Char } && binaryOp is "+" or "-")
            return (current, operand) => JsExpr.Callish(
                $"String.fromCharCode({JsExprWriter.WriteIn(current, JsPrecedence.Call)}.charCodeAt(0) {binaryOp} {JsExprWriter.WriteIn(operand, JsPrecedence.Additive)})");

        // A 64-bit target shifts as C# shifts a long (IntegerWidth.LongShift): the count, an int,
        // became a BigInt nowhere, so `l >>= 1` threw a TypeError.
        if (binaryOp is "<<" or ">>" or ">>>" && IntegerWidth.Of(type) is { Bits: 64 } wide)
        {
            context.SemanticHelper.TryGetConstantValue(assignment.Right, out var count);
            return (current, operand) => IntegerWidth.LongShift(binaryOp, current, operand, count, wide.Unsigned, context);
        }

        // A fixed-width target settles the compound result by its type (IntegerWidth), and a float
        // target rounds it to single precision, every one of the five, because a double on the
        // right makes it `(float)(x op y)`, and a remainder by a double is not a single.
        if (binaryOp is "+" or "-" or "*" or "<<" && IntegerWidth.Of(type) is { } width)
        {
            var arithmetic = ArithmeticContext.Of(assignment, context);
            // An int's `<<=` is JavaScript's own, which shifts in signed 32 bits as C# does.
            if (binaryOp == "<<" && width is (32, false) && !arithmetic.IsChecked) return null;
            return (current, operand) => IntegerWidth.Arithmetic(binaryOp, current, operand, width, arithmetic, context);
        }
        // A bitwise compound writes the target's width back (IntegerWidth.Bitwise): a uint's `&=`
        // stored -1 for uint.MaxValue, and its `>>=` shifted a sign in.
        if (binaryOp is "&" or "|" or "^" or ">>" or ">>>" && IntegerWidth.Of(type) is { } bits
            && IntegerWidth.Bitwise(binaryOp, JsExpr.Identifier("a"), JsExpr.Identifier("b"), bits) is not null)
            return (current, operand) => IntegerWidth.Bitwise(binaryOp, current, operand, bits)!;
        if (binaryOp is "+" or "-" or "*" or "/" or "%" && SinglePrecision.Is(type))
            return (current, operand) => SinglePrecision.Round(JsExpr.Binary(current, binaryOp, operand));

        // `x /= y` on integers is integer division, exactly like `x = x / y`: the compound form
        // used to reach JavaScript's `/=`, which divides as a double. Built as IR, not as a
        // template: a right-hand side that is a ternary (`x /= c ? 4 : 1`) has to be fenced under
        // the `/`, and the writer is the one that knows. The quotient goes back into the TARGET's
        // width, as C#'s `x = (T)(x / y)` does: `sbyte s = -128; s /= -1` is -128, not 128.
        // `%=` joins it where the divisor could throw (#333), and so do a long's two, whose BigInt
        // operators answer a zero divisor with a RangeError of their own and long.MinValue / -1 with
        // a quotient no long holds; a long's `/` already truncates. A divisor that settles it keeps
        // JavaScript's own operator.
        if (binaryOp is "/" or "%" && type.IsIntegral())
        {
            var check = IntegerDivision.NeedsCheck(assignment.Right, context);
            if (type.IsLong())
                return check ? (current, operand) => IntegerDivision.OfLongs(binaryOp, current, operand, check: true, context) : null;
            if (binaryOp == "/" || check)
            {
                var arithmetic = ArithmeticContext.Of(assignment, context);
                return (current, operand) => IntegerWidth.Quotient(
                    IntegerDivision.OfNumbers(binaryOp, current, operand, check, context), type, arithmetic, context);
            }
        }
        return null;
    }

    public int Priority => 10;
}

/// <summary>
/// C# 14 null-conditional assignment: <c>a?.B = v</c>, <c>a?.B += v</c>, <c>a?[i] = v</c>. The
/// PARSE shape is a conditional access whose WhenNotNull is the assignment (the target binding on
/// the left), so <see cref="ConditionalAccessStrategy"/> owns the entry point. JavaScript rejects
/// <c>?.</c> on an assignment target outright (SyntaxError — the whole emitted module dies), so
/// the guard lowers to an arrow that evaluates the receiver exactly once and assigns only when it
/// is non-null. The right side is evaluated ONLY behind the guard, which is the C# rule:
/// <c>customer?.Order = GetCurrent()</c> must not call GetCurrent() for a null customer.
/// </summary>
internal static class NullConditionalAssignment
{
    /// <summary>The guarded lowering, or null when the target shape is one this does not model —
    /// the caller reports EQ1004 instead of emitting broken JS.</summary>
    public static string? Convert(ExpressionSyntax receiver, AssignmentExpressionSyntax assignment,
        ConversionContext context, int depth = 0)
    {
        return Guarded(context.Converter.ConvertExpression(receiver), assignment, context, depth);
    }

    private static string? Guarded(string receiver, AssignmentExpressionSyntax assignment,
        ConversionContext context, int depth)
    {
        var t = depth == 0 ? "$t" : $"$t{depth}";
        var parameter = context.TypeAnnotations ? $"({t}: any)" : t;

        // An entry written by its key, a Place over the guarded value: a dictionary's through its
        // class's `set`, by $eq.mapSet, never by index, and one an indexer the twin carries holds
        // through its `setItem` (#427), as an element of a rectangular array is (#2651). Its keys and its value are
        // evaluated behind the guard, as C# evaluates them only for a value that is there, and a compound reads the
        // entry first, the keys once.
        if (assignment.Left is ElementBindingExpressionSyntax entry
            && Place.Of(entry, JsExpr.Identifier(t), context) is { } place)
        {
            var value = context.Converter.ConvertIr(assignment.Right);
            return Guard(parameter, t, JsExprWriter.Write(assignment.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.SimpleAssignmentExpression)
                ? place.Write(value)
                : place.Modify([value], (current, operands) => Entered(assignment, current, operands[0], context), answerOld: false)), receiver);
        }

        // `s?.Fired += h`: the subscription a plain `+=` on the event is, read off the guarded value (#1445).
        if (assignment.Left is MemberBindingExpressionSyntax subscribed
            && !assignment.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.SimpleAssignmentExpression)
            && context.SemanticHelper.GetSymbol(subscribed) is IEventSymbol handled)
        {
            var subscription = EventSubscriptionStrategy.Subscription(handled, assignment,
                $"{t}.{subscribed.Name.MemberSlot(context)}", () => t, context);
            return Guard(parameter, t, $"({subscription})", receiver);
        }

        var once = ValueCopies.ReadOnce(assignment, context);
        if (Bound(assignment.Left, t, once, context) is not { } target) return null;
        var write = ValueCopies.BehindAGuard(assignment, ValueCopies.WholeBehindAGuard(assignment, Written(assignment, target, context), context),
            part => Held(part, t, once, context), context);
        if (once is null) return Guard(parameter, t, $"({JsExprWriter.Write(write)})", receiver);
        var read = JsExpr.Binary(JsExpr.Identifier(Once), "=", Bound(once, t, null, context) ?? Position(once, t, context));
        return Guard(context.TypeAnnotations ? $"({t}: any, {Once}?: any)" : $"({t}, {Once})", t,
            $"({JsExprWriter.Write(JsExpr.Binary(read, ",", write))})", receiver);
    }

    /// <summary>What a compound writes to an entry behind the guard, over the value read: the plain place's own, a bool's
    /// logical operator among them.</summary>
    private static JsExpr Entered(AssignmentExpressionSyntax assignment, JsExpr current, JsExpr operand, ConversionContext context)
    {
        var op = assignment.OperatorToken.Text[..^1];
        return BoolLogic.OnBools(assignment, context)
            ? BoolLogic.Lower(assignment, op, current, operand, context)!
            : AssignmentExpressionStrategy.Next(assignment, context)?.Invoke(current, operand) ?? JsExpr.Binary(current, op, operand);
    }

    /// <summary>A part of the path that holds a value, and what writes it where JavaScript assigns no such one: an element of a
    /// rectangular array, through the class that holds it.</summary>
    private static (JsExpr Read, Place? Writer)? Held(ExpressionSyntax part, string t, ExpressionSyntax? once, ConversionContext context) =>
        Bound(part, t, once, context) is { } read
            ? (read, part is ElementBindingExpressionSyntax { ArgumentList.Arguments.Count: > 1 } cell ? Place.Of(cell, JsExpr.Identifier(t), context) : null)
            : null;

    /// <summary>What a write of a value reads once (<see cref="ValueCopies.ReadOnce"/>), a parameter of the guard's own that
    /// nothing is passed for, so the write needs no function of its own around it.</summary>
    private const string Once = "$o";

    /// <summary>The position an index names, one counted from the end over the guarded value.</summary>
    private static JsExpr Position(ExpressionSyntax index, string t, ConversionContext context) =>
        index is PrefixUnaryExpressionSyntax { RawKind: (int)Microsoft.CodeAnalysis.CSharp.SyntaxKind.IndexExpression, Operand: var back }
            ? JsExpr.Binary(JsExpr.Member(JsExpr.Identifier(t), "length"), "-", context.Converter.ConvertIr(back))
            : context.Converter.ConvertIr(index);

    /// <summary>
    /// What an assignment behind the guard writes, over the guarded value: the member at the end of a path, or an element.
    /// Null where the path roots anywhere else (a call, say, which is no assignable target). It is a node at each step, so
    /// a compound that reads its target before it writes it runs the path once: written as text, <c>b?.Current.Field += "a"</c>
    /// read <c>Current</c> twice, one object's text written to another's. <paramref name="once"/> is what was read already.
    /// </summary>
    private static JsExpr? Bound(ExpressionSyntax target, string t, ExpressionSyntax? once, ConversionContext context) => target switch
    {
        _ when target == once => JsExpr.Identifier(Once),
        ElementBindingExpressionSyntax { ArgumentList.Arguments: [{ Expression: var index }] } when index == once =>
            JsExpr.Index(JsExpr.Identifier(t), JsExpr.Identifier(Once)),
        MemberBindingExpressionSyntax binding => JsExpr.Member(JsExpr.Identifier(t), binding.Name.MemberSlot(context)),
        MemberAccessExpressionSyntax { Expression: var owner } access when Bound(owner, t, once, context) is { } held =>
            Types.TupleMemberAccessStrategy.Element(access, context) is { } element
                ? JsExpr.Index(held, element)
                : JsExpr.Member(held, access.Name.MemberSlot(context)),
        // An entry a dictionary or an indexer of the app's holds is read through it, on the way to what is written.
        ElementBindingExpressionSyntax entry when Place.Of(entry, JsExpr.Identifier(t), context) is { } place => place.Read(),
        ElementBindingExpressionSyntax { ArgumentList.Arguments: [var index] } =>
            JsExpr.Index(JsExpr.Identifier(t), context.Converter.ConvertIr(index.Expression)),
        // One key of its own, which a compound reads and writes by and evaluates once.
        ElementBindingExpressionSyntax element => JsExpr.Index(JsExpr.Identifier(t), JsExpr.Callish(
            $"({string.Join(", ", element.ArgumentList.Arguments.Select(a => context.Converter.ConvertExpression(a.Expression)))})")),
        _ => null,
    };

    /// <summary>The write behind the guard, over the receiver read once. A value that awaits runs behind
    /// the guard too, as C# skips it for a null receiver, so the arrow is async and the assignment awaits
    /// it, in the method around it, at every level of a chain.</summary>
    private static string Guard(string parameter, string t, string write, string receiver)
    {
        var suspends = JsExprWriter.Suspends(JsExpr.Callish(write));
        var arrow = $"{parameter} => {(suspends ? "[" : "")}{t} == null ? null : {write}{(suspends ? "]" : "")}";
        return suspends ? JsExprWriter.Awaited(arrow, receiver) : $"({arrow})({receiver})";
    }

    /// <summary>
    /// The nested form <c>a?.b?.c = v</c>: the conditional TAIL is another conditional access
    /// carrying the assignment. Guards the outer receiver, then recurses with <c>$t.b</c>.
    /// </summary>
    public static string? ConvertNested(ExpressionSyntax receiver,
        ConditionalAccessExpressionSyntax tail, ConversionContext context, int depth = 0)
    {
        if (tail.Expression is not MemberBindingExpressionSyntax binding) return null;

        var t = depth == 0 ? "$t" : $"$t{depth}";
        var parameter = context.TypeAnnotations ? $"({t}: any)" : t;
        var innerReceiver = $"{t}.{binding.Name.MemberSlot(context)}";
        var inner = tail.WhenNotNull switch
        {
            AssignmentExpressionSyntax assignment => Guarded(innerReceiver, assignment, context, depth + 1),
            ConditionalAccessExpressionSyntax deeper => NestedFrom(innerReceiver, deeper, context, depth + 1),
            _ => null,
        };
        if (inner is null) return null;

        return Guard(parameter, t, inner, context.Converter.ConvertExpression(receiver));
    }

    private static string? NestedFrom(string receiver, ConditionalAccessExpressionSyntax tail,
        ConversionContext context, int depth)
    {
        if (tail.Expression is not MemberBindingExpressionSyntax binding) return null;
        var t = $"$t{depth}";
        var parameter = context.TypeAnnotations ? $"({t}: any)" : t;
        var innerReceiver = $"{t}.{binding.Name.MemberSlot(context)}";
        var inner = tail.WhenNotNull switch
        {
            AssignmentExpressionSyntax assignment => Guarded(innerReceiver, assignment, context, depth + 1),
            ConditionalAccessExpressionSyntax deeper => NestedFrom(innerReceiver, deeper, context, depth + 1),
            _ => null,
        };
        return inner is null ? null : Guard(parameter, t, inner, receiver);
    }

    /// <summary>The assignment itself: a compound writes what the plain target's does (<see cref="AssignmentExpressionStrategy.Next"/>),
    /// the receiver behind the guard read once.</summary>
    private static JsExpr Written(AssignmentExpressionSyntax assignment, JsExpr target, ConversionContext context)
    {
        var value = context.Converter.ConvertIr(assignment.Right);
        return AssignmentExpressionStrategy.Next(assignment, context) is { } next
            ? ReadModifyWrite.Assign(target, [value], (current, operands) => next(current, operands[0]), answerOld: false, context, assignment.Left)
            : JsExpr.Binary(target, assignment.OperatorToken.Text, value);
    }
}
