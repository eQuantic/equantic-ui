using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// What happens to a value on its way to its PARENT in the bound tree — the one place where C#'s
/// implicit conversions live. Every syntax strategy translates a node as written; this settles
/// the translation by what the bound tree says flows around it: the implicit conversion Roslyn
/// inserted (<see cref="IConversionOperation"/> with <c>IsImplicit</c> — char to int, int to
/// long, int to decimal, a boxing on its way into a string), the interpolation hole that formats
/// it, the string concatenation that prints it. One mechanism, applied at the dispatcher after
/// every expression, so a conversion the syntax never shows is honoured at every site C# applies
/// it — arguments, returns, initializers, branches — not only where a strategy remembered to look.
/// <para>
/// The strangler rule: a syntax strategy must NOT apply a conversion this settles, or the value
/// converts twice. What it settles is listed here and nowhere else. The complement is the TYPED
/// BOUNDARY (HydrationSpec + <c>$eq.hydrate</c>): a value from the SERVER is coerced once at
/// hydration, so the conversions this table applies are the only ones anywhere — no use site
/// coerces defensively.
/// </para>
/// </summary>
public static class ValueFlow
{
    /// <summary>The translation of <paramref name="node"/>, settled for where it flows.</summary>
    public static JsExpr Settle(ExpressionSyntax node, JsExpr translated, ConversionContext context)
    {
        var operation = context.SemanticHelper.GetOperation(node);
        if (operation is null) return translated;

        // A VALUE ON ITS WAY INTO TEXT converts by C#'s rules — a null string prints as nothing, a
        // bool as "True", an enum as its member name (StringConversion). The bound tree shows the
        // three ways a value gets there: boxed into a concatenation (`"v=" + n`, `s += flag`), a
        // string operand of one (no conversion — a string is already a string), or the expression
        // of an interpolation hole, which has no conversion either (the handler is generic), in a
        // string or in one that builds a handler. Only the VALUE of a compound assignment flows; its
        // target is being written, not printed.
        if (FlowsIntoText(operation))
        {
            // A hole a FormattableString holds is its VALUE: the text is written once every hole has run.
            if (context.CapturedHoles.Contains(context.SemanticHelper.Original(node))) return translated;
            // A hole of an interpolation a call writes in the invariant culture is written in it (#839).
            return context.WritesInvariant(context.SemanticHelper.Original(node).Parent?.Parent)
                ? StringConversion.InvariantText(node, translated, context)
                : StringConversion.ToDotNetString(node, translated, context);
        }

        if (JsonNodes.Members(operation, translated, context) is { } members) return members;

        // A function is made a delegate first, which is the value that is converted, or handed on.
        if (operation.Parent is IDelegateCreationOperation { IsImplicit: true } made && ReferenceEquals(made.Target, operation)) operation = made;

        // A value handed to code of the app's that is generic over its type is held there as a T, which no conversion shows.
        if (operation.Parent is not IConversionOperation { IsImplicit: true } conversion)
            return Boxing.Handed(operation, Tested(operation, translated, context), context);
        if (!ReferenceEquals(conversion.Operand, operation)) return translated;

        // TWO CHARS COMPARED stay characters. C# promotes both to int and compares the code units;
        // JavaScript compares 1-length strings by the same code units, in the same order — so
        // `text[i] >= 'A'` is the comparison C# means, and spelling it charCodeAt on both sides
        // would only make the generated code harder to read.
        if (BothOperandsAreChars(conversion)) return translated;

        // A user-defined conversion and the standard one beside it are two conversions in the bound tree,
        // one inside the other and both on this node: `long l = new Count(5)` is the operator to an int and
        // then the int to a long, and `Ticks t = 5` the int to a long and then the operator. The one right
        // around the node was all this applied, so the other was lost (#970).
        var settled = Convert(conversion, node, translated, context);
        while (conversion.Parent is IConversionOperation { IsImplicit: true } outer && ReferenceEquals(outer.Operand, conversion))
        {
            conversion = outer;
            settled = Convert(conversion, node, settled, context);
        }
        var given = conversion is { OperatorMethod: { ReturnType.SpecialType: SpecialType.System_String } toText } && FlowsIntoText(conversion)
            ? StringConversion.OfConverted(toText, conversion.Operand.Type, settled, context)
            : settled;
        return Boxing.Handed(conversion, Tested(conversion, given, context), context);
    }

    /// <summary>
    /// A value C# asks for its truth, a condition's, through its type's own <c>operator true</c> (#2898), which is the call of
    /// that operator. The bound tree shows it around the condition of an <c>if</c>, a loop, a conditional and a
    /// <c>when</c> alike, and the value was JavaScript's truth of an object: always true.
    /// </summary>
    private static JsExpr Tested(IOperation value, JsExpr translated, ConversionContext context) =>
        TruthOf(value) is { OperatorMethod: { } method } test
            ? UserDefinedOperators.Unary(method, "true", translated, test.IsLifted, context) ?? translated
            : translated;

    /// <summary>The test C# makes of <paramref name="value"/>'s truth through an operator its type declares, past the implicit
    /// conversions around it, or null where nothing asks it. No syntax says it: a default member of a generic interface asks
    /// here too, whose copy in a class cannot call the interface's operator (<see cref="DefaultInterfaceMembers"/>).</summary>
    internal static IUnaryOperation? TruthOf(IOperation? value)
    {
        while (value?.Parent is IConversionOperation { IsImplicit: true } outer && ReferenceEquals(outer.Operand, value)) value = outer;
        return value?.Parent is IUnaryOperation { OperatorKind: UnaryOperatorKind.True, OperatorMethod: not null } test
            && ReferenceEquals(test.Operand, value) ? test : null;
    }

    /// <summary>Whether this conversion is one side of a comparison whose BOTH sides are chars.</summary>
    private static bool BothOperandsAreChars(IConversionOperation conversion)
    {
        if (conversion.Operand.Type is not { SpecialType: SpecialType.System_Char }) return false;
        if (conversion.Parent is not IBinaryOperation binary) return false;
        if (binary.OperatorKind is not (BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals
            or BinaryOperatorKind.LessThan or BinaryOperatorKind.LessThanOrEqual
            or BinaryOperatorKind.GreaterThan or BinaryOperatorKind.GreaterThanOrEqual)) return false;
        return Unconverted(binary.LeftOperand) is { SpecialType: SpecialType.System_Char }
            && Unconverted(binary.RightOperand) is { SpecialType: SpecialType.System_Char };
    }

    /// <summary>The type of an operand BEFORE the implicit conversion wrapping it.</summary>
    private static ITypeSymbol? Unconverted(IOperation operand) =>
        operand is IConversionOperation { IsImplicit: true } conversion ? conversion.Operand.Type : operand.Type;

    /// <summary>Whether this operation's value is on its way into TEXT: through the boxing a
    /// concatenation wraps it in, directly as a string operand of one, or as a plain hole of an
    /// interpolated string (a hole with a format or an alignment hands the raw value to the
    /// formatter instead). A hole of an interpolated string a HANDLER takes
    /// (<c>sb.Append($"{d}")</c> builds StringBuilder's) is the argument of the handler's
    /// <c>AppendFormatted</c> rather than of an interpolation, and plain when it is that call's only
    /// argument: it printed an enum as its camelCase key (#679's review), and <c>1.5</c> and
    /// <c>true</c> on a pt-BR page where the server printed <c>1,5</c> and <c>True</c> (#454).</summary>
    internal static bool FlowsIntoText(IOperation operation)
    {
        var parent = operation.Parent;
        // An operator of the type's own to a text is what C# adds, so it is applied and never read through.
        if (parent is IConversionOperation { IsImplicit: true, OperatorMethod: null } boxing && ReferenceEquals(boxing.Operand, operation))
        {
            operation = boxing;
            parent = boxing.Parent;
        }
        return parent switch
        {
            // An operator of the type's own that answers a text takes its operands as they are.
            IBinaryOperation sum => StringConversion.AddsText(sum),
            ICompoundAssignmentOperation compound => StringConversion.AddsText(compound) && ReferenceEquals(compound.Value, operation),
            IInterpolationOperation { FormatString: null, Alignment: null } hole => ReferenceEquals(hole.Expression, operation),
            IArgumentOperation { Parent: IInvocationOperation { Parent: IInterpolatedStringAppendOperation } call } argument
                => ReferenceEquals(argument.Value, operation)
                    && call.Arguments.All(other => ReferenceEquals(other, argument) || other.ArgumentKind == ArgumentKind.DefaultValue),
            _ => false,
        };
    }

    /// <summary>An implicit conversion, by what Roslyn classified it as.</summary>
    private static JsExpr Convert(IConversionOperation conversion, ExpressionSyntax node, JsExpr translated,
        ConversionContext context)
    {
        // An int PROVABLY a single already flows into a float — or a float? — as the author wrote
        // it: `x * 2` stays `x * 2` and `ring ? 12 : 8` stays itself (SinglePrecision). Only here,
        // where the bound tree shows the operand: a nullable conversion carries no constant value.
        if (SinglePrecision.Is(conversion.Type.UnwrapNullable())
            && conversion.Operand.Type?.SpecialType is SpecialType.System_Int32 or SpecialType.System_UInt32
            && SinglePrecision.HoldsExactly(conversion.Operand))
            return translated;

        // A boxing a call's own lowering reads through, by the value's type (Boxing.ReadThrough), is left to it,
        // and so is a list, or a tuple that holds one and nothing else a box carries, that only passes through object's statics,
        // which compare it by its type.
        if (conversion.GetConversion().IsBoxing && (Boxing.ReadThrough(conversion) || Boxing.IsPrinted(conversion)
                || !Boxing.IsBoxed(conversion.Operand.Type) && Boxing.PassesThrough(conversion))) return translated;
        if (conversion.GetConversion().IsReference && Boxing.PassesThrough(conversion)) return translated;

        return Apply(conversion.GetConversion(), conversion.Operand.Type, conversion.Type,
            conversion.ConstantValue.HasValue ? conversion.ConstantValue.Value : null,
            conversion.Operand.ConstantValue.HasValue ? conversion.Operand.ConstantValue.Value : null,
            translated, context, conversion.IsChecked, conversion);
    }

    /// <summary>
    /// A conversion APPLIED to a translated value — the one table, usable wherever the bound tree
    /// reports a conversion: the implicit conversion around an expression, the element conversion
    /// of a <c>foreach</c>, the explicit conversion a cast spells out. Implicit and explicit are
    /// the same table because the PAIR of types decides — a narrowing pair only ever arrives from
    /// an explicit conversion, so no flag is needed; <paramref name="isChecked"/> is the one thing
    /// the pair cannot say (a checked cast throws where the unchecked one wraps). <paramref name="at"/>, the
    /// conversion in the bound tree where there is one, says where its value lands, which decides whether a
    /// pass-through conversion passes through (<see cref="UserDefinedOperators.ConversionCrosses"/>).
    /// </summary>
    public static JsExpr Apply(Conversion kind, ITypeSymbol? from, ITypeSymbol? to, object? convertedConstant,
        object? operandConstant, JsExpr translated, ConversionContext context, bool isChecked = false, IOperation? at = null,
        bool printed = false)
    {
        // A constant converts at compile time ONLY where the JavaScript REPRESENTATION changes —
        // `1` flowing into a long is `1n`. An int constant flowing into a byte or a double is
        // already the number JavaScript wants, and folding it would rewrite the author's notation
        // (0x10 is not 16 to a reader) for no gain.
        if (convertedConstant is not null && Constant(convertedConstant, to) is { } folded)
            return folded;

        // A VALUE HELD AS OBJECT keeps the type the browser cannot read from it (Boxing): an enum member, a float and a
        // char are boxed with it, alone and inside a tuple, an unboxing asks the box, any other whose type alone says how it is
        // compared or what .NET writes for it carries that, and a sequence of what is boxed keeps the box its elements go into
        // (#552, #768, #954, #2883, #3169).
        if (kind.IsUnboxing && Boxing.Unbox(to, translated, context, from) is { } unboxed) return unboxed;
        if (kind is { IsReference: true, IsExplicit: true } && to?.SpecialType == SpecialType.System_String && Boxing.IsABox(from))
            return Boxing.AText(translated, context);
        // An object of a generic type that says no text of its own keeps its name where the type it goes into no longer
        // says the arguments, for what prints it there (#3313).
        if ((kind.IsReference || kind.IsBoxing) && DefaultText.NameKept(from, to) is { } kept && !DefaultText.IsOnlyWalked(at))
            translated = DefaultText.Keeping(kept, from!, translated, context);
        // A collection handed on as a sequence of a base of what it holds is no ICollection<T> of that base, which LINQ asks (#3315).
        if (kind is { IsReference: true, IsImplicit: true } && Linq.SequenceOfABase.ItemNoLongerSaid(from, to) is { } ofABase)
            translated = Linq.SequenceOfABase.Kept(ofABase, translated, context);
        if ((kind.IsReference || kind.IsBoxing)
            && Boxing.AsHeld(from, to, Boxing.IsKept(from, to, at, printed),
                value => Sized(kind, from, to, at is IConversionOperation boxing ? ValueCopies.Boxed(boxing, value, context) : value, context),
                translated, context) is { } held)
            return held;

        // A null array, or a null text, is a segment or a span of NOTHING in .NET, and no array at all here, whose length nothing reads.
        // What converts an element of something else says no operation, and may be one.
        if (HoldsNothingForANull(from, to) && !IsMadeHere(at))
            return JsExpr.Callish($"({JsExprWriter.Write(JsExpr.Binary(translated, "??", JsExpr.Literal(from is IArrayTypeSymbol ? "[]" : "''")))})");

        // A cast of a floating constant the COMPILER folded is the compiler's value, which is no run-time
        // conversion's: `unchecked((int)1e12)` is 0 where the same cast of a variable saturates (#1015).
        if (convertedConstant is not null && operandConstant is double or float && IntegerWidth.Of(to) is not null)
            return JsExpr.Literal(System.Convert.ToString(convertedConstant, CultureInfo.InvariantCulture)!);

        // A DATE becoming an INSTANT is the twin's own conversion, at the offset its kind gives, as .NET's
        // implicit operator converts it: an instant's operator over a date, `instant - date`, bound that
        // conversion and handed the operator the date as it was (#961).
        if (kind.IsUserDefined && kind.MethodSymbol is { Name: "op_Implicit", Parameters: [{ Type: var date }] } toInstant
            && toInstant.ContainingType.IsNamed("System.DateTimeOffset") && date.IsNamed("System.DateTime"))
        {
            context.UsedHelpers.Add(Eq.Import);
            JsExpr Instant(JsExpr value) => JsExpr.Call(JsExpr.Member(JsExpr.Identifier(Eq.DateTimeOffset), "fromDateTime"), value);
            // A nullable date is the LIFTED conversion, which names the same operator: a null one stays null and
            // only a present one is converted, the operand read once (Copilot's first review of #964).
            return from.IsNullableValue() ? NullableLift.Unary(translated, Instant, context) : Instant(translated);
        }

        // An integer CONSTANT flowing into a float settles at compile time: the author's literal
        // when the single holds it exactly — `x * 2` stays `x * 2` — and the single it rounds to
        // otherwise. A long's literal is a BigInt here, so it always becomes the plain number.
        if (SinglePrecision.Is(to) && convertedConstant is float single && operandConstant is not null
            && IntegerWidth.Of(from) is not null)
        {
            var exact = (double)single == System.Convert.ToDouble(operandConstant, CultureInfo.InvariantCulture);
            return exact && from is not { SpecialType: SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_IntPtr or SpecialType.System_UIntPtr }
                ? translated
                : JsExpr.Literal(((double)single).ToString("R", CultureInfo.InvariantCulture));
        }

        // A user-defined conversion from a nullable value to a nullable value, through an operator declared
        // over the values, is LIFTED: it converts only a value, and null to null (#948). The bound tree names
        // the operator and the two types, which say so; the operator was handed the null itself.
        // Read from the types because Roslyn says it nowhere public: measured, a lifted user-defined
        // conversion's C# Conversion is IsUserDefined with IsNullable false and no IsLifted, the lifted form
        // living only in its internal BestUserDefinedConversionAnalysis.
        if (kind.IsUserDefined)
        {
            if (kind.MethodSymbol is not { Parameters: [var parameter] } method) return translated;
            // A text, or any reference type, is lifted to as a nullable value is: a null `Email?` is a null string.
            var lifted = from.IsNullableValue() && (to.IsNullableValue() || to is { IsReferenceType: true }) && !parameter.Type.IsNullableValue();
            if (!lifted) return Converted(method, from, to, translated, isChecked, context, at);
            var value = JsExpr.Identifier("$a");
            var made = Converted(method, from.UnwrapNullable(), to.UnwrapNullable(), value, isChecked, context, at);
            return ReferenceEquals(made, value) ? translated : NullableLift.Unary(translated, _ => made, context);
        }

        // A NULLABLE conversion converts the underlying value and lets null pass: `(int?)aDouble?`
        // is null for a null, the numeric narrowing otherwise. The bound tree names only the
        // lifted conversion; the unwrapped types say what happens under it. A non-nullable SOURCE
        // cannot be null, so its value converts directly. A nullable source into a type that is NOT
        // nullable is the UNWRAP (Unwraps), which converts only a value and throws for an empty one.
        if (kind.IsNullable)
        {
            var fromUnwrapped = from.UnwrapNullable();
            var toUnwrapped = to.UnwrapNullable();
            if (Unwraps(kind, from, to))
                return Numeric(fromUnwrapped, to, Unwrapped(translated, context), null, isChecked, context);
            if (!ReferenceEquals(fromUnwrapped, from))
            {
                var name = JsExpr.Identifier("$v");
                var converted = Numeric(fromUnwrapped, toUnwrapped, name, null, isChecked, context);
                if (ReferenceEquals(converted, name)) return translated;   // identity under the lift
                return JsExpr.Callish($"(($v) => $v == null ? null : {JsExprWriter.Write(converted)})"
                    + $"({JsExprWriter.Write(translated)})");
            }
            return Numeric(fromUnwrapped, toUnwrapped, translated, operandConstant, isChecked, context);
        }

        if (kind.IsNumeric) return Numeric(from, to, translated, operandConstant, isChecked, context);

        if (kind.IsTupleConversion) return Numeric(from, to, translated, null, isChecked, context);

        // An ENUMERATION conversion, the literal 0 into an enum or a foreach element read as one, converts
        // the underlying value and holds it as the target does: the member that is 0 by its key, where every
        // element of `foreach (Status s in numbers)` became that member (#551).
        if (kind.IsEnumeration)
            return Types.EnumConversion.Convert(from, to, convertedConstant, translated, isChecked, context) ?? translated;

        // Identity, reference, boxing, null/default literals, method groups, lambdas,
        // interpolated strings, tuples: the value is already what JavaScript needs.
        return Sized(kind, from, to, translated, context);
    }

    /// <summary>A <c>T[]</c> behind a face that can change a size, marked where the static type still says it is one: a list and an
    /// array are one JavaScript array here, and a call through the face grew it (#711). Any other value is itself.</summary>
    private static JsExpr Sized(Conversion kind, ITypeSymbol? from, ITypeSymbol? to, JsExpr translated, ConversionContext context)
    {
        if (!kind.IsReference || from is not IArrayTypeSymbol || to is not INamedTypeSymbol { IsGenericType: true } face
            || face.OriginalDefinition.ToDisplayString() is not ("System.Collections.Generic.ICollection<T>" or "System.Collections.Generic.IList<T>"))
            return translated;
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.FixedSize), translated);
    }

    /// <summary>
    /// A value through a type's own conversion, and the standard ones C# applies on each side of it: to what the operator
    /// takes, and from what it answers to what is asked for. A tuple's element, a <c>foreach</c>'s and the left of a
    /// <c>??</c> have no bound tree of their own to show them, as an operator's operand has (Settle), so they are asked of
    /// the types.
    /// </summary>
    internal static JsExpr Converted(IMethodSymbol method, ITypeSymbol? from, ITypeSymbol? to, JsExpr value, bool isChecked,
        ConversionContext context, IOperation? at = null)
    {
        var operand = Beside(from, method.Parameters[0].Type, value, isChecked, context);
        return Beside(method.ReturnType, to, UserDefinedOperators.Conversion(method, operand, false, context, at) ?? operand, isChecked, context);
    }

    /// <summary>The standard conversion beside a user-defined one, between the two types it joins; the
    /// bound tree's own, where it shows one, joins equal types here and converts nothing.</summary>
    private static JsExpr Beside(ITypeSymbol? from, ITypeSymbol? to, JsExpr value, bool isChecked, ConversionContext context) =>
        from is not null && to is not null && !SymbolEqualityComparer.Default.Equals(from, to)
        && context.SemanticModel?.Compilation is CSharpCompilation compilation
            ? Apply(compilation.ClassifyConversion(from, to), from, to, null, null, value, context, isChecked)
            : value;

    /// <summary>Whether the conversion makes a segment or a span of an array or a text, which .NET makes of a null one too.</summary>
    private static bool HoldsNothingForANull(ITypeSymbol? from, ITypeSymbol? to) =>
        from is IArrayTypeSymbol or { SpecialType: SpecialType.System_String }
        && to?.OriginalDefinition.ToDisplayString() is "System.ArraySegment<T>" or "System.Span<T>" or "System.ReadOnlySpan<T>";

    /// <summary>Whether the value converted is one the C# makes where it stands, an array or a text it writes. What the flow analysis
    /// says of any other is no proof: a <c>none!</c> is null when it runs.</summary>
    private static bool IsMadeHere(IOperation? conversion) =>
        conversion is IConversionOperation { Operand: IArrayCreationOperation or { ConstantValue: { HasValue: true, Value: not null } } };

    /// <summary>
    /// Whether a conversion UNWRAPS a nullable value: C#'s explicit nullable conversion from a <c>T?</c> into
    /// a type that is not nullable, <c>T</c> itself or another, which reads <c>Nullable&lt;T&gt;.Value</c>
    /// first. The bound tree applies it at a cast (<c>(int)n</c>), around the value a struct's own
    /// conversion operator takes (<c>(Cents)n</c> over <c>explicit operator Cents(int)</c>, the inner
    /// conversion of the user-defined one), and to a <c>foreach</c> element.
    /// </summary>
    internal static bool Unwraps(Conversion kind, ITypeSymbol? from, ITypeSymbol? to) =>
        kind.IsNullable && from.IsNullableValue() && to is not null && !to.IsNullableValue();

    /// <summary>
    /// The value of a nullable one, as <c>Nullable&lt;T&gt;.Value</c> reads it: an empty one throws the
    /// <c>InvalidOperationException</c> .NET throws, before anything converts it (#967). The unwrap let the
    /// null pass, as the lift does, and a struct's operator built a value holding it.
    /// </summary>
    internal static JsExpr Unwrapped(JsExpr nullable, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(Eq.NullableValue), nullable);
    }

    /// <summary>A numeric conversion between the primitives JavaScript represents differently:
    /// a char is a 1-length string, a long a BigInt, a decimal a Decimal, a float a rounded
    /// double, and every fixed-width integer a plain number that must wrap (or throw, checked)
    /// where C# says it does. An enum on either side converts its underlying value
    /// (<see cref="Types.EnumConversion"/>), a lifted one's included.</summary>
    internal static JsExpr Numeric(ITypeSymbol? from, ITypeSymbol? to, JsExpr translated, object? constant,
        bool isChecked, ConversionContext context)
    {
        if (Types.EnumConversion.Convert(from, to, null, translated, isChecked, context) is { } enumeration)
            return enumeration;

        // An IDENTITY needs nothing: a T flowing into a T? is the same value. Through the table
        // below a decimal went through its double and back, keeping 15 digits (`decimal? m =
        // 1234567890.123456789012m` was 1234567890.12346), and a char through its code unit.
        if (from is not null && SymbolEqualityComparer.Default.Equals(from, to)) return translated;

        if (from is INamedTypeSymbol { IsTupleType: true } tuple && to is INamedTypeSymbol { IsTupleType: true } target)
            return TupleElements(tuple, target, translated, isChecked, context);

        var value = translated;
        var fromSpecial = HeldAs(from?.SpecialType ?? SpecialType.None);

        // A DECIMAL SOURCE is a runtime Decimal (the typed world guarantees it). Into an integer or a
        // char it is cut toward zero from its own digits and then checked against the target's range,
        // in .NET's words, checked context or not (#1766): through its double first, a long past 2^53
        // lost its last digits and `(int)0.99999999999999999m` was 1. Into a double or a float its number
        // is asked for once, and narrows like any double. (Only an explicit cast gets here — implicit
        // decimal conversions all go INTO decimal, settled below.)
        if (fromSpecial == SpecialType.System_Decimal)
        {
            if (DecimalCastTarget(HeldAs(to?.SpecialType ?? SpecialType.None)) is { } cutInto)
            {
                context.UsedHelpers.Add(Eq.Import);
                return JsExpr.Call(JsExpr.Identifier(Eq.TruncatedFromDecimal), value, JsExpr.Literal($"'{cutInto}'"));
            }
            value = JsExpr.Callish($"{JsExprWriter.WriteIn(value, JsPrecedence.Call)}.toNumber()");
            fromSpecial = SpecialType.System_Double;
            isChecked = true;
        }

        // A char is a 1-length string: its number is the code unit. A constant char folds to it:
        // `'A' + col` reads as 65 + col, the way the hand-written rule this replaced emitted it.
        if (fromSpecial == SpecialType.System_Char)
        {
            value = constant is char c
                ? JsExpr.Literal(((int)c).ToString(CultureInfo.InvariantCulture))
                : JsExpr.Callish($"{JsExprWriter.WriteIn(value, JsPrecedence.Call)}.charCodeAt(0)");
        }

        // A value FLOWING INTO A DECIMAL becomes the runtime Decimal at the conversion seam — the
        // bound tree's word, at every site C# applies it — so decimal arithmetic and calls receive
        // real Decimals and need no defensive coercion of their own. An integer converts exactly; a
        // double or a float by .NET's own steps, to 15 or 7 digits (#358): through its shortest
        // text, `(decimal)(0.1 + 0.2)` was 0.30000000000000004 where .NET's is 0.3, and 1e21 was
        // no decimal at all.
        if (to is { SpecialType: SpecialType.System_Decimal })
        {
            context.UsedHelpers.Add(Eq.Import);
            var into = fromSpecial switch
            {
                SpecialType.System_Double => Eq.DecFromDouble,
                SpecialType.System_Single => Eq.DecFromSingle,
                _ => Eq.Dec,
            };
            return JsExpr.Callish($"{into}({JsExprWriter.WriteIn(value, JsPrecedence.Call)})");
        }

        return fromSpecial is SpecialType.System_Int64 or SpecialType.System_UInt64
            ? FromLong(fromSpecial, to, value, isChecked, context)
            : FromNumber(fromSpecial, to, value, isChecked, context);
    }

    /// <summary>
    /// A tuple into a tuple of other element types: each element converted as C# converts it, at an
    /// assignment, an argument and a return alike, the value read once (#911). It passed through as it
    /// was, so a <c>(long, long)</c> made from a <c>(int, int)</c> held numbers, and arithmetic on its
    /// elements threw for mixing them with a BigInt. Roslyn keeps the elements' conversions to itself, so
    /// each is classified again from the pair of types. A tuple literal never gets here: it converts its
    /// elements itself.
    /// </summary>
    private static JsExpr TupleElements(INamedTypeSymbol from, INamedTypeSymbol to, JsExpr value, bool isChecked,
        ConversionContext context)
    {
        if (context.SemanticModel?.Compilation is not CSharpCompilation compilation) return value;
        var (sources, targets) = (from.TupleElements, to.TupleElements);
        if (sources.Length != targets.Length) return value;
        var converts = false;
        var elements = new List<string>(sources.Length);
        for (var i = 0; i < sources.Length; i++)
        {
            var element = JsExpr.Callish($"{{0}}[{i}]");
            var converted = Apply(compilation.ClassifyConversion(sources[i].Type, targets[i].Type), sources[i].Type, targets[i].Type,
                null, null, element, context, isChecked, printed: true);
            converts |= !ReferenceEquals(converted, element);
            elements.Add(JsExprWriter.Write(converted));
        }
        return converts ? JsExpr.Template($"[{string.Join(", ", elements)}]", [value]) : value;
    }

    /// <summary>A BigInt on its way to another representation: a plain number for the double
    /// family, the width's slice of its bits for a narrower integer, the code unit's character
    /// for char — or the overflow a checked context throws.</summary>
    private static JsExpr FromLong(SpecialType from, ITypeSymbol? to, JsExpr value, bool isChecked,
        ConversionContext context)
    {
        var text = JsExprWriter.WriteIn(value, JsPrecedence.Call);
        var target = HeldAs(to?.SpecialType ?? SpecialType.None);
        switch (target)
        {
            // DIRECTLY to a single, as .NET's conversion does: through the double, a long past 2^53
            // rounds twice, and one exactly above a midpoint between two singles lands on the
            // midpoint first and on the even single second (4611686293305294849L did).
            case SpecialType.System_Single:
                context.UsedHelpers.Add(Eq.Import);
                return JsExpr.Callish($"{Eq.SingleFromLong}({JsExprWriter.Write(value)})");
            case SpecialType.System_Double:
                return JsExpr.Callish($"Number({text})");
            case SpecialType.System_Char:
                return JsExpr.Callish(isChecked
                    ? $"String.fromCharCode(Number({Checked(value, (16, true), context)}))"
                    : $"String.fromCharCode(Number(BigInt.asUintN(16, {text})))");
            case SpecialType.System_Int64 or SpecialType.System_UInt64 when target != from:
                // long ↔ ulong reinterprets the same 64 bits; a checked context throws instead.
                var toUnsigned = target == SpecialType.System_UInt64;
                return isChecked
                    ? IntegerWidth.Checked(value, (64, toUnsigned), context)
                    : IntegerWidth.Wrap(value, (64, toUnsigned));
            default:
                if (IntegerWidth.Of(target) is { Bits: < 64 } width)
                    return JsExpr.Callish(isChecked
                        ? $"Number({Checked(value, width, context)})"
                        : $"Number(BigInt.{(width.Unsigned ? "asUintN" : "asIntN")}({width.Bits}, {text}))");
                return value;
        }
    }

    /// <summary>A plain number on its way to another representation: a BigInt for the long
    /// family, wrapped into a narrower width (a widening pair passes through untouched) or, from a
    /// double or a float, saturated (<see cref="Saturated"/>), the code unit's character for char,
    /// rounded once for a genuine loss of float precision — or the overflow a checked context throws.</summary>
    private static JsExpr FromNumber(SpecialType from, ITypeSymbol? to, JsExpr value, bool isChecked,
        ConversionContext context)
    {
        // A fractional source truncates toward zero FIRST — C# rounds the value before it checks
        // or wraps it, so `checked((byte)255.9)` is 255, not an overflow.
        var fractional = from is SpecialType.System_Single or SpecialType.System_Double;
        var target = HeldAs(to?.SpecialType ?? SpecialType.None);

        switch (target)
        {
            case SpecialType.System_Int64 or SpecialType.System_UInt64:
                context.UsedHelpers.Add(Eq.Import);
                var unsigned64 = target == SpecialType.System_UInt64;
                if (fractional && !isChecked)
                    return JsExpr.Callish($"{Eq.SaturateLong}({JsExprWriter.Write(value)}{(unsigned64 ? ", true" : "")})");
                var range = isChecked
                    ? Checked(value, (64, unsigned64), context)
                    : JsExprWriter.WriteIn(value, JsPrecedence.Call);
                var asLong = JsExpr.Callish($"{Eq.Long}({range})");
                // A signed (or fractional) source reinterprets into ulong's 64 bits — `(ulong)-1`
                // is 2^64-1, not -1n. A checked context threw instead; an unsigned source fits.
                return !isChecked && unsigned64 && (fractional || WidthOfSource(from) is not { Unsigned: true })
                    ? IntegerWidth.Wrap(asLong, (64, true))
                    : asLong;
            case SpecialType.System_Char:
                var unit = !fractional ? value : isChecked ? Truncate(value) : Saturated(value, (32, false), context);
                return JsExpr.Callish(isChecked
                    ? $"String.fromCharCode({Checked(unit, (16, true), context)})"
                    : $"String.fromCharCode({JsExprWriter.WriteIn(unit, JsPrecedence.Call)})");
            // A float receives a SINGLE (SinglePrecision). A double narrowing to one rounds, and so
            // does an integer too wide for 24 bits of significand: RyuJIT's conversion rounds every
            // int past 2^24, and a twin that kept the int would compute on a different number.
            // The narrow widths and char hold exactly and stay bare.
            case SpecialType.System_Single when from is SpecialType.System_Double
                || (IntegerWidth.Of(from) is not null && !SinglePrecision.HoldsExactly(from)):
                return SinglePrecision.Round(value);
            default:
                if (IntegerWidth.Of(target) is not { } width) return value;
                if (fractional && !isChecked) return Saturated(value, width, context);
                var whole = fractional ? Truncate(value) : value;
                if (isChecked) return IntegerWidth.Checked(whole, width, context);
                // The same masks every wrapped RESULT uses (IntegerWidth) — a pair whose source
                // range already fits the target needs none: char into an int is its code unit.
                return !fractional && WidthOfSource(from) is { } source && Fits(source, width)
                    ? whole
                    : IntegerWidth.Wrap(whole, width);
        }
    }

    /// <summary>
    /// An unchecked double or float into an integer narrower than 64 bits, as .NET 9 and later cast it on
    /// every platform (#1015): an int and a uint saturate, a NaN is 0, and a narrower width takes the low
    /// bits of the saturated int, so <c>(byte)300.0</c> is 44 and <c>(byte)1e12</c> is 255. It was the whole
    /// part wrapped, and JavaScript's <c>| 0</c> wraps a double modulo 2^32.
    /// </summary>
    internal static JsExpr Saturated(JsExpr value, (int Bits, bool Unsigned) width, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        if (width == (32, true)) return JsExpr.Callish($"{Eq.SaturateUnsigned}({JsExprWriter.Write(value)})");
        var saturated = JsExpr.Callish($"{Eq.Saturate}({JsExprWriter.Write(value)})");
        return width.Bits == 32 ? saturated : IntegerWidth.Wrap(saturated, width);
    }

    /// <summary>The value truncated toward zero — the integer part C# takes from a double.</summary>
    private static JsExpr Truncate(JsExpr value) =>
        JsExpr.Callish($"Math.trunc({JsExprWriter.WriteIn(value, JsPrecedence.Call)})");

    /// <summary>The checked-cast call: the value, or the OverflowException C# throws.</summary>
    private static string Checked(JsExpr value, (int Bits, bool Unsigned) width, ConversionContext context) =>
        JsExprWriter.Write(IntegerWidth.Checked(value, width, context));

    /// <summary>The width whose RANGE bounds a source value: a char is a 16-bit unsigned code
    /// unit, the fixed-width integers are themselves, anything else is unbounded (null).</summary>
    private static (int Bits, bool Unsigned)? WidthOfSource(SpecialType from) => from == SpecialType.System_Char
        ? (16, true)
        : IntegerWidth.Of(from);

    /// <summary>Whether every value of the source width is already a value of the target width —
    /// the wrap would be a no-op mask on half the arithmetic in a page.</summary>
    private static bool Fits((int Bits, bool Unsigned) from, (int Bits, bool Unsigned) to) => from.Unsigned
        ? to.Bits > from.Bits || (to.Bits == from.Bits && to.Unsigned)
        : !to.Unsigned && to.Bits >= from.Bits;

    /// <summary>The runtime's name of an integer type or a char a decimal is cut into, as
    /// <c>truncatedFromDecimal</c> takes it, or null for a type a decimal reaches through its number.</summary>
    private static string? DecimalCastTarget(SpecialType type) => type switch
    {
        SpecialType.System_SByte => "sbyte",
        SpecialType.System_Byte => "byte",
        SpecialType.System_Int16 => "short",
        SpecialType.System_UInt16 => "ushort",
        SpecialType.System_Int32 => "int",
        SpecialType.System_UInt32 => "uint",
        SpecialType.System_Int64 => "long",
        SpecialType.System_UInt64 => "ulong",
        SpecialType.System_Char => "char",
        _ => null,
    };

    /// <summary>The primitive a number of this type is held as here: a native integer is a long or a ulong
    /// on every target this SDK ships to (#649), and every other type is itself.</summary>
    private static SpecialType HeldAs(SpecialType type) => type switch
    {
        SpecialType.System_IntPtr => SpecialType.System_Int64,
        SpecialType.System_UIntPtr => SpecialType.System_UInt64,
        _ => type,
    };

    private static JsExpr? Constant(object? constant, ITypeSymbol? to) => to?.SpecialType switch
    {
        // A long is a BigInt: the literal carries the suffix, or nothing else will.
        SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_IntPtr or SpecialType.System_UIntPtr =>
            JsExpr.Literal(System.Convert.ToString(constant, CultureInfo.InvariantCulture) + "n"),
        _ => null,
    };
}
