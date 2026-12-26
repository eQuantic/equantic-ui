using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Primitives;

/// <summary>
/// The static surface of the primitive types themselves — <c>double.IsNaN</c>, <c>int.Clamp</c>,
/// <c>char.IsAsciiLetter</c>, <c>bool.TrueString</c> — which .NET 7+ made the idiomatic home of
/// what used to live only on <c>Math</c>. Their constants (<c>double.MaxValue</c>) are
/// InlinedConstantStrategy's. Symbol-first and TABLE-driven: a member is translated
/// only when the table names it AND the bound symbol's containing type is the primitive, so a
/// user method that merely shares a name never routes here, and everything outside the table
/// stays visibly fenced in the BCL audit baseline instead of silently guessed.
/// <para>
/// The table admits only translations that are FAITHFUL and evaluate every argument exactly once:
/// char predicates go through single-evaluation regexes, template parts the writer binds to
/// temps, and what needs bit access or exact argument reduction goes through a runtime helper
/// (<c>$eq.math.sinPi</c> is 0 at integers where <c>Math.sin(Math.PI)</c> is 1.22e-16;
/// <c>$eq.bits.rotateLeft64</c> rotates the long's two's-complement bits). One generated
/// conformance case per entry proves each mapping against .NET (NumericBclConformanceTests).
/// What stays fenced is impossible BY CONSTRUCTION or deliberately out of scope:
/// <c>Int64.BigMul</c> returns an Int128 (a type with no twin), <c>Char.GetNumericValue</c>
/// needs the Unicode numeric-value table (data, not a function), <c>String.IsInterned</c> asks
/// about an intern pool JavaScript does not have, and
/// the <c>ReciprocalEstimate</c> pair answers with the PLATFORM's hardware estimate (.NET on
/// ARM64 uses FRECPE — there is no number this side could faithfully produce).
/// <c>Parse</c>/<c>TryParse</c> stay with <see cref="NumberMethodStrategy"/>.
/// </para>
/// </summary>
public class PrimitiveStaticStrategy : IExpressionIrStrategy
{
    public int Priority => 12;

    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        switch (node)
        {
            case InvocationExpressionSyntax invocation:
                return context.SemanticHelper.GetSymbol(invocation) is IMethodSymbol
                {
                    IsStatic: true, ContainingType: { } home
                } method && TemplateFor(method, home.SpecialType, invocation.ArgumentList.Arguments.Count) is not null;

            case MemberAccessExpressionSyntax access:
                return context.SemanticHelper.GetSymbol(access) is { IsStatic: true, ContainingType: { } owner } member
                    && member is IFieldSymbol or IPropertySymbol
                    && StaticValueTable(owner.SpecialType, member.Name) is not null;

            default:
                return false;
        }
    }

    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        if (node is MemberAccessExpressionSyntax access)
        {
            var member = context.SemanticHelper.GetSymbol(access)!;
            return StaticValueTable(member.ContainingType!.SpecialType, member.Name)!;
        }

        var invocation = (InvocationExpressionSyntax)node;
        var method = (IMethodSymbol)context.SemanticHelper.GetSymbol(invocation)!;
        var args = invocation.ArgumentList.Arguments
            .Select(a => context.Converter.ConvertIr(a.Expression))
            .ToArray();

        // Templates say what they compute; the writer decides what to evaluate once.
        var emit = BindNamedArguments(TemplateFor(method, method.ContainingType.SpecialType, args.Length)!,
            invocation, method);
        if (emit.Contains("$eq.")) context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Template(emit, args);
    }

    /// <summary>
    /// The emission template for a numeric member ({0}, {1}, … are the converted arguments), or
    /// null = fenced — the table, settled by what only the bound METHOD says: which overload of
    /// <c>Round</c> this is, and whether the answer is a single. Shared with the <c>Math</c> and
    /// <c>MathF</c> surface (MathStrategy), which spells the same functions on another type: one
    /// table, so <c>MathF.Sqrt</c> and <c>float.Sqrt</c> cannot drift apart.
    /// </summary>
    internal static string? TemplateFor(IMethodSymbol method, SpecialType home, int argCount)
    {
        if (method.Name == "Round" && (IsFloating(home) || home == SpecialType.System_Decimal))
            return RoundTemplate(method, home);
        return Answered(method.Name, home, argCount, SinglePrecision.Is(method.ReturnType), Indexed(method));
    }

    /// <summary>
    /// The same table for a call NO MODEL bound (<c>MathStrategy</c>'s fallback), by name, on the
    /// home the class spells: <c>Math</c> computes on doubles and <c>MathF</c> on singles. Every
    /// <c>MathF</c> member answers a float but the three that answer an integer or a pair. Round is
    /// settled by its overload, which only a bound method says, so it is not answered here.
    /// </summary>
    internal static string? TemplateByName(string name, SpecialType home, int argCount) =>
        name == "Round"
            ? null
            : Answered(name, home, argCount, answersSingle: name is not ("Sign" or "ILogB" or "SinCos"), indexed: false);

    private static string? Answered(string name, SpecialType home, int argCount, bool answersSingle, bool indexed)
    {
        var emit = MethodTable(home, name, argCount, indexed);
        if (emit is null || home != SpecialType.System_Single || !answersSingle) return emit;

        // A SINGLE answer (SinglePrecision): the shared templates compute in doubles, so a member
        // whose float answer is not exact rounds once — unless its single form already says how.
        return SingleTable(name, argCount) is not null || ExactOnSingles.Contains(name)
            ? emit
            : $"Math.fround({emit})";
    }

    /// <summary>
    /// The template with each PARAMETER hole pointed at the argument that fills it. A table's holes
    /// are parameter slots, and the arguments arrive in the order they were WRITTEN — the same
    /// thing until one is named: <c>float.Round(mode: m, x: v)</c> put the mode in the value's slot.
    /// The arguments stay in written order, which is the order C# evaluates them, and the writer
    /// keeps that order when the holes no longer follow it.
    /// </summary>
    internal static string BindNamedArguments(string template, InvocationExpressionSyntax invocation, IMethodSymbol method)
    {
        var arguments = invocation.ArgumentList.Arguments;
        if (arguments.All(argument => argument.NameColon is null)) return template;
        var argumentForSlot = Enumerable.Repeat(-1, method.Parameters.Length).ToArray();
        for (var i = 0; i < arguments.Count; i++)
        {
            var name = arguments[i].NameColon?.Name.Identifier.ValueText;
            var slot = name is null ? i : method.Parameters.FirstOrDefault(p => p.Name == name)?.Ordinal ?? -1;
            if (slot < 0 || slot >= argumentForSlot.Length) return template;
            argumentForSlot[slot] = i;
        }
        var holes = new System.Text.RegularExpressions.Regex(@"\{(\d)\}");
        if (holes.Matches(template).Any(hole => argumentForSlot[int.Parse(hole.Groups[1].Value)] < 0)) return template;
        return holes.Replace(template, hole => "{" + argumentForSlot[int.Parse(hole.Groups[1].Value)] + "}");
    }

    /// <summary>.NET's <c>DivRem</c> for an integer that is a plain number here, by its width: the
    /// runtime helper throws for a zero divisor and for <c>int.MinValue / -1</c>, and converts a
    /// narrow quotient back into its width, as the BCL's own cast does.</summary>
    private static string DivRem(SpecialType home) => home switch
    {
        SpecialType.System_SByte => "$eq.num.divRem({0}, {1}, 8)",
        SpecialType.System_Byte => "$eq.num.divRem({0}, {1}, 8, true)",
        SpecialType.System_Int16 => "$eq.num.divRem({0}, {1}, 16)",
        SpecialType.System_UInt16 => "$eq.num.divRem({0}, {1}, 16, true)",
        SpecialType.System_UInt32 => "$eq.num.divRem({0}, {1}, 32, true)",
        _ => "$eq.num.divRem({0}, {1}, 32)",
    };

    /// <summary>The float members whose answer on a single IS a single, with nothing to round: a
    /// sign, a magnitude, a whole number, one of the operands.</summary>
    private static readonly HashSet<string> ExactOnSingles = new(StringComparer.Ordinal)
    {
        "Abs", "Max", "Min", "Clamp", "Floor", "Ceiling", "Truncate", "CopySign",
        "MaxNative", "MinNative", "ClampNative", "MaxMagnitude", "MinMagnitude",
        "MaxMagnitudeNumber", "MinMagnitudeNumber", "MaxNumber", "MinNumber",
    };

    /// <summary>
    /// <c>Round</c> by its overload — which the argument COUNT cannot say: <c>(x, 2)</c> and
    /// <c>(x, MidpointRounding.AwayFromZero)</c> both have two. A mode crosses as its member name
    /// (enums are names on this side), and digits and mode go in .NET's order: to the number helper
    /// for a float or a double, and to the value itself for a decimal, which rounds as a decimal.
    /// </summary>
    private static string RoundTemplate(IMethodSymbol method, SpecialType home)
    {
        var parameters = method.Parameters;
        var hasDigits = parameters.Length > 1 && parameters[1].Type.SpecialType == SpecialType.System_Int32;
        var hasMode = parameters.Length > 1 && parameters[^1].Type.TypeKind == TypeKind.Enum;
        var rest = hasMode ? (hasDigits ? "{1}, {2}" : "0, {1}") : hasDigits ? "{1}" : "";
        if (home == SpecialType.System_Decimal) return $"{{0}}.round({rest})";
        var single = home == SpecialType.System_Single;
        // The overload with a mode and no digits reads the mode before the value, where the digits
        // overload returns a value too large to round unread: its own helper, measured on .NET.
        if (hasMode && !hasDigits) return $"{(single ? Eq.RoundSingleWithMode : Eq.RoundWithMode)}({{0}}, {{1}})";
        var helper = single ? Eq.RoundSingle : Eq.Round;
        return rest.Length == 0 ? $"{helper}({{0}})" : $"{helper}({{0}}, {rest})";
    }

    /// <summary>
    /// The float members whose SINGLE answer is not the double template rounded once: .NET computes
    /// them as a sequence of float operations (<c>float.ExpM1</c> is <c>MathF.Exp(x) - 1</c>, two
    /// roundings), a classification against the single's own range, or a step of the single's own
    /// last bit. Each line is the float source in dotnet/runtime, transcribed.
    /// </summary>
    private static string? SingleTable(string name, int argCount) => name switch
    {
        "BitIncrement" => "$eq.math.bitIncrementSingle({0})",
        "BitDecrement" => "$eq.math.bitDecrementSingle({0})",
        "IsNormal" => "(Number.isFinite({0}) && {0} !== 0 && Math.abs({0}) >= 1.1754943508222875e-38)",
        "IsSubnormal" => "({0} !== 0 && Math.abs({0}) < 1.1754943508222875e-38)",
        "ExpM1" => "Math.fround(Math.fround(Math.exp({0})) - 1)",
        "Exp2M1" => "Math.fround(Math.fround(Math.pow(2, {0})) - 1)",
        "Exp10M1" => $"Math.fround(Math.fround({Eq.Pow}(10, {{0}})) - 1)",
        "LogP1" => "Math.fround(Math.log(Math.fround({0} + 1)))",
        "Log2P1" => "Math.fround(Math.log2(Math.fround({0} + 1)))",
        "Log10P1" => "Math.fround(Math.log10(Math.fround({0} + 1)))",
        "Log" when argCount == 2 => "$eq.math.logBase({0}, {1}, true)",
        "AcosPi" => $"Math.fround(Math.fround(Math.acos({{0}})) / {SinglePi})",
        "AsinPi" => $"Math.fround(Math.fround(Math.asin({{0}})) / {SinglePi})",
        "AtanPi" => $"Math.fround(Math.fround(Math.atan({{0}})) / {SinglePi})",
        "Atan2Pi" => $"Math.fround(Math.fround(Math.atan2({{0}}, {{1}})) / {SinglePi})",
        "DegreesToRadians" => $"Math.fround(Math.fround({{0}} * {SinglePi}) / 180)",
        "RadiansToDegrees" => $"Math.fround(Math.fround({{0}} * 180) / {SinglePi})",
        "SinCos" => "[Math.fround(Math.sin({0})), Math.fround(Math.cos({0}))]",
        "SinCosPi" => "[Math.fround($eq.math.sinPi({0})), Math.fround($eq.math.cosPi({0}))]",
        "Hypot" => "$eq.math.hypotSingle({0}, {1})",
        "FusedMultiplyAdd" or "MultiplyAddEstimate" => "$eq.math.fmaSingle({0}, {1}, {2})",
        "Lerp" => "$eq.math.fmaSingle({0}, Math.fround(1 - {2}), Math.fround({1} * {2}))",
        "Ieee754Remainder" or "IEEERemainder" => "$eq.math.ieeeRemainder({0}, {1}, true)",
        _ => null,
    };

    /// <summary><c>float.Pi</c> as the double it is: (double)3.14159274f, not Math.PI.</summary>
    private const string SinglePi = "3.1415927410125732";

    private static bool IsSmallInteger(SpecialType type) => type is SpecialType.System_Int32
        or SpecialType.System_Int16 or SpecialType.System_Byte or SpecialType.System_SByte
        or SpecialType.System_UInt16;

    private static bool IsFloating(SpecialType type) =>
        type is SpecialType.System_Double or SpecialType.System_Single;

    /// <summary>
    /// Whether the call is one of the (string, index) overloads, which ask about the character AT an
    /// index. The count of arguments cannot tell: <c>char.IsSurrogatePair</c> and
    /// <c>char.ConvertToUtf32</c> each have a (char, char) overload of the same length, and the table
    /// read each pair as the other's.
    /// </summary>
    private static bool Indexed(IMethodSymbol method) =>
        method.Parameters is [{ Type.SpecialType: SpecialType.System_String }, { Type.SpecialType: SpecialType.System_Int32 }];

    /// <summary>Emission template ({0}, {1}, … are the converted arguments), or null = fenced.</summary>
    private static string? MethodTable(SpecialType home, string name, int argCount, bool indexed)
    {
        // A decimal is the runtime's Decimal, which answers every member Math has for a decimal itself,
        // the scale .NET keeps included: it rounds to whole units in any of .NET's directions (#1765,
        // where a money field asks whether an amount has more digits than its currency), and its
        // magnitude, sign, larger, smaller and clamp are its own (#1767), where JavaScript's Math read
        // the object as NaN. decimal's own statics of the same names reach this row, and so do its
        // conversions to an integer, toward zero from its digits as a cast converts it (#1766).
        if (home == SpecialType.System_Decimal)
            return (name, argCount) switch
            {
                ("Truncate", 1) => "{0}.round(0, 'toZero')",
                ("Floor", 1) => "{0}.round(0, 'toNegativeInfinity')",
                ("Ceiling", 1) => "{0}.round(0, 'toPositiveInfinity')",
                ("Abs", 1) => "{0}.abs()",
                ("Sign", 1) => "{0}.sign()",
                ("Max", 2) => "{0}.max({1})",
                ("Min", 2) => "{0}.min({1})",
                ("Clamp", 3) => $"{Eq.DecClamp}({{0}}, {{1}}, {{2}})",
                ("ToSByte", 1) => $"{Eq.TruncatedFromDecimal}({{0}}, 'sbyte')",
                ("ToByte", 1) => $"{Eq.TruncatedFromDecimal}({{0}}, 'byte')",
                ("ToInt16", 1) => $"{Eq.TruncatedFromDecimal}({{0}}, 'short')",
                ("ToUInt16", 1) => $"{Eq.TruncatedFromDecimal}({{0}}, 'ushort')",
                ("ToInt32", 1) => $"{Eq.TruncatedFromDecimal}({{0}}, 'int')",
                ("ToUInt32", 1) => $"{Eq.TruncatedFromDecimal}({{0}}, 'uint')",
                ("ToInt64", 1) => $"{Eq.TruncatedFromDecimal}({{0}}, 'long')",
                ("ToUInt64", 1) => $"{Eq.TruncatedFromDecimal}({{0}}, 'ulong')",
                _ => null,
            };
        if (home == SpecialType.System_Single && SingleTable(name, argCount) is { } single) return single;
        if (IsFloating(home))
        {
            var shared = SharedNumeric(home, name, argCount);
            if (shared is not null) return shared;
            return name switch
            {
                // The Math surface, on the type where .NET 7 put it.
                "Acos" => "Math.acos({0})",
                "Acosh" => "Math.acosh({0})",
                "Asin" => "Math.asin({0})",
                "Asinh" => "Math.asinh({0})",
                "Atan" => "Math.atan({0})",
                "Atan2" => "Math.atan2({0}, {1})",
                "Atanh" => "Math.atanh({0})",
                "Cbrt" => "Math.cbrt({0})",
                "Ceiling" => "Math.ceil({0})",
                "Cos" => "Math.cos({0})",
                "Cosh" => "Math.cosh({0})",
                "Exp" => "Math.exp({0})",
                // .NET's own composition, not the more precise JS primitive: ExpM1 is Exp(x) - 1.
                "ExpM1" => "(Math.exp({0}) - 1)",
                "Exp2" => "Math.pow(2, {0})",
                "Exp10" => $"{Eq.Pow}(10, {{0}})",
                "Floor" => "Math.floor({0})",
                "Hypot" => "Math.hypot({0}, {1})",
                "Log" when argCount == 1 => "Math.log({0})",
                // A base of 1, 0 or +∞ answers NaN in .NET where the quotient would answer a number.
                "Log" when argCount == 2 => "$eq.math.logBase({0}, {1})",
                "Log10" => "Math.log10({0})",
                "Log2" => "Math.log2({0})",
                "LogP1" => "Math.log({0} + 1)",
                "Pow" => $"{Eq.Pow}({{0}}, {{1}})",
                // Round is settled by its OVERLOAD, which only the bound method says (RoundTemplate).
                "Sin" => "Math.sin({0})",
                "Sinh" => "Math.sinh({0})",
                "Sqrt" => "Math.sqrt({0})",
                "Tan" => "Math.tan({0})",
                "Tanh" => "Math.tanh({0})",
                "Truncate" => "Math.trunc({0})",
                // .NET's association, which rounds differently from `x * (π / 180)`.
                "DegreesToRadians" => "(({0} * Math.PI) / 180)",
                "RadiansToDegrees" => "(({0} * 180) / Math.PI)",
                // Classification predicates with faithful single-evaluation forms.
                "IsNaN" => "Number.isNaN({0})",
                "IsFinite" => "Number.isFinite({0})",
                "IsInfinity" => "(Math.abs({0}) === Infinity)",
                "IsPositiveInfinity" => "({0} === Infinity)",
                "IsNegativeInfinity" => "({0} === -Infinity)",
                "IsInteger" => "Number.isInteger({0})",
                // The *Pi family reduces its argument EXACTLY before the plain function — the
                // point of these members is SinPi(1) being 0 where Math.sin(Math.PI) is 1.22e-16.
                "SinPi" => "$eq.math.sinPi({0})",
                "CosPi" => "$eq.math.cosPi({0})",
                "TanPi" => "$eq.math.tanPi({0})",
                "AcosPi" => "(Math.acos({0}) / Math.PI)",
                "AsinPi" => "(Math.asin({0}) / Math.PI)",
                "AtanPi" => "(Math.atan({0}) / Math.PI)",
                "Atan2Pi" => "(Math.atan2({0}, {1}) / Math.PI)",
                // Tuples cross as arrays; the shared argument binds once (JsTemplate).
                "SinCos" => "[Math.sin({0}), Math.cos({0})]",
                "SinCosPi" => "[$eq.math.sinPi({0}), $eq.math.cosPi({0})]",
                // Composed exponentials and logs.
                "Exp10M1" => $"({Eq.Pow}(10, {{0}}) - 1)",
                "Exp2M1" => "(Math.pow(2, {0}) - 1)",
                "Log10P1" => "Math.log10(1 + {0})",
                "Log2P1" => "Math.log2(1 + {0})",
                // Sign and classification over the double's ACTUAL semantics: the sign BIT decides
                // for ±0 (CopySign(3.5, -0.0) is -3.5). NaN's sign bit stays out of reach — the
                // one corner these forms concede.
                "CopySign" => "(({1} < 0 || Object.is({1}, -0)) ? -Math.abs({0}) : Math.abs({0}))",
                "IsNegative" => "({0} < 0 || Object.is({0}, -0))",
                "IsPositive" => "(!({0} < 0) && !Object.is({0}, -0))",
                "IsEvenInteger" => "(Number.isInteger({0}) && {0} % 2 === 0)",
                "IsOddInteger" => "(Number.isInteger({0}) && Math.abs({0} % 2) === 1)",
                "IsNormal" => "(Number.isFinite({0}) && {0} !== 0 && Math.abs({0}) >= 2.2250738585072014e-308)",
                "IsSubnormal" => "({0} !== 0 && Math.abs({0}) < 2.2250738585072014e-308)",
                "IsRealNumber" => "(!Number.isNaN({0}))",
                // A power of two round-trips through its own log — exact for every power,
                // subnormals included, and off-by-anything for every non-power.
                "IsPow2" => "({0} > 0 && Number.isFinite({0}) && Math.pow(2, Math.round(Math.log2({0}))) === {0})",
                // The bit-adjacent surface rides the runtime's Float64 view.
                "BitIncrement" => "$eq.math.bitIncrement({0})",
                "BitDecrement" => "$eq.math.bitDecrement({0})",
                "ILogB" => "$eq.math.ilogb({0})",
                // One rounding, per contract: FMA via TwoProduct/TwoSum; the ESTIMATE member's
                // contract allows any of its implementations, and the fused one matches .NET
                // wherever the host has hardware FMA (this Mac does).
                "FusedMultiplyAdd" => "$eq.math.fma({0}, {1}, {2})",
                "MultiplyAddEstimate" => "$eq.math.fma({0}, {1}, {2})",
                // .NET's IEEE remainder, ported: from the exact `x % y`, never from x - y·round(x/y),
                // which rounds three times and answers a different last bit.
                "Ieee754Remainder" or "IEEERemainder" => "$eq.math.ieeeRemainder({0}, {1})",
                // .NET's formula: MultiplyAddEstimate(v1, 1 - t, v2 * t) — fused wherever the host
                // has FMA, which is every host this SDK runs on.
                "Lerp" => "$eq.math.fma({0}, 1 - {2}, {1} * {2})",
                "ScaleB" => $"{Eq.ScaleB}({{0}}, {{1}})",
                "RootN" => "$eq.math.rootN({0}, {1})",
                // Native = the platform's plain comparison; no NaN promises to keep.
                "MaxNative" => "Math.max({0}, {1})",
                "MinNative" => "Math.min({0}, {1})",
                // Refused as Clamp refuses a minimum above the maximum, measured on .NET 10 (#1824).
                "ClampNative" when argCount == 3 => Clamp(home),
                // The tie-and-NaN rule set lives once, in the runtime.
                "MaxMagnitude" => "$eq.math.maxMagnitude({0}, {1})",
                "MinMagnitude" => "$eq.math.minMagnitude({0}, {1})",
                "MaxMagnitudeNumber" => "$eq.math.maxMagnitudeNumber({0}, {1})",
                "MinMagnitudeNumber" => "$eq.math.minMagnitudeNumber({0}, {1})",
                "MaxNumber" => "$eq.math.maxNumber({0}, {1})",
                "MinNumber" => "$eq.math.minNumber({0}, {1})",
                _ => null,
            };
        }

        // A uint is a plain number like the small widths, but it has no sign and no Abs: only what
        // .NET declares on it. BigMul answers a ulong, which is a BigInt here, exactly — two uints
        // multiply past 2^53, where the double would round.
        if (home == SpecialType.System_UInt32)
        {
            return name switch
            {
                "Max" when argCount == 2 => "Math.max({0}, {1})",
                "Min" when argCount == 2 => "Math.min({0}, {1})",
                "Clamp" when argCount == 3 => Clamp(home),
                "BigMul" when argCount == 2 => $"({Eq.Long}({{0}}) * {Eq.Long}({{1}}))",
                "DivRem" when argCount == 2 => DivRem(home),
                _ => null,
            };
        }

        if (IsSmallInteger(home))
        {
            // A signed width's MinValue has no magnitude in its type, so Abs and CopySign throw for it,
            // in an unchecked context too, where Math.abs answered 2147483648 for an int (#1808).
            if (SignedBits(home) is { } bits)
            {
                var signed = name switch
                {
                    "Abs" => $"$eq.num.abs({{0}}, {bits})",
                    "CopySign" when argCount == 2 => $"$eq.num.copySign({{0}}, {{1}}, {bits})",
                    _ => null,
                };
                if (signed is not null) return signed;
            }

            var shared = SharedNumeric(home, name, argCount);
            if (shared is not null) return shared;

            // The BIT surface is width-specific — a short rotates 16 bits, not 32 — so only
            // Int32's members are admitted; the narrower widths stay fenced until someone needs
            // them with their own masks.
            if (home == SpecialType.System_Int32)
            {
                var int32 = name switch
                {
                    // Exact past 2^32: the product IS a long, so it computes as one.
                    "BigMul" when argCount == 2 => $"({Eq.Long}({{0}}) * {Eq.Long}({{1}}))",
                    "IsPow2" => "({0} > 0 && ({0} & ({0} - 1)) === 0)",
                    "LeadingZeroCount" => "Math.clz32({0})",
                    "Log2" => "({0} === 0 ? 0 : 31 - Math.clz32({0}))",
                    "PopCount" => "$eq.bits.popCount32({0})",
                    // JS masks shift counts to 5 bits exactly as the IL does, so the count wraps
                    // for free, and `|` lands the result back in signed int32.
                    "RotateLeft" when argCount == 2 => "(({0} << {1}) | ({0} >>> (32 - {1})))",
                    "RotateRight" when argCount == 2 => "(({0} >>> {1}) | ({0} << (32 - {1})))",
                    "TrailingZeroCount" => "({0} === 0 ? 32 : 31 - Math.clz32({0} & -{0}))",
                    _ => null,
                };
                if (int32 is not null) return int32;
            }

            return name switch
            {
                // Small ints have no -0 and no NaN, so the plain comparisons are exact.
                "IsPositive" => "({0} >= 0)",
                "IsNegative" => "({0} < 0)",
                "IsEvenInteger" => "({0} % 2 === 0)",
                "IsOddInteger" => "(Math.abs({0} % 2) === 1)",
                // An unsigned width's magnitude is itself (the signed widths are settled above).
                "CopySign" when argCount == 2 => "({1} < 0 ? -Math.abs({0}) : Math.abs({0}))",
                // A tuple crosses as an array, and the division throws where .NET's does (DivRem).
                "DivRem" when argCount == 2 => DivRem(home),
                // Ties: the larger magnitude wins; an exact tie goes to the greater value for
                // Max and the lesser for Min — which is what max/min of the pair says.
                "MaxMagnitude" when argCount == 2 =>
                    "(Math.abs({0}) > Math.abs({1}) ? {0} : Math.abs({0}) < Math.abs({1}) ? {1} : Math.max({0}, {1}))",
                "MinMagnitude" when argCount == 2 =>
                    "(Math.abs({0}) > Math.abs({1}) ? {1} : Math.abs({0}) < Math.abs({1}) ? {0} : Math.min({0}, {1}))",
                _ => null,
            };
        }

        if (home is SpecialType.System_Int64 or SpecialType.System_IntPtr or SpecialType.System_UInt64 or SpecialType.System_UIntPtr)
        {
            // A long IS a BigInt on this side, so the shared Math.* table cannot serve — BigInt
            // has no Math. Templates keep every argument single-evaluation; Sign answers a NUMBER
            // (C#'s long.Sign returns int). The 64-bit bit surface rides $eq.bits, which counts
            // and rotates the two's-complement bits .NET sees. BigMul stays fenced: it returns an
            // Int128, a type with no twin. A ulong is a BigInt too and never negative, so every template
            // answers it as it answers a long but the rotations, which hand back a signed long.
            if (home is SpecialType.System_UInt64 or SpecialType.System_UIntPtr && name is "RotateLeft" or "RotateRight")
                return null;
            // A long's and an nint's MinValue has no magnitude in its type, so Abs and CopySign throw for it,
            // where the BigInt answered 2^63 (#1808).
            var unsigned64 = home is SpecialType.System_UInt64 or SpecialType.System_UIntPtr;
            return name switch
            {
                "Abs" when !unsigned64 => "$eq.num.absLong({0})",
                "CopySign" when argCount == 2 && !unsigned64 => "$eq.num.copySignLong({0}, {1})",
                "Abs" => "({0} < 0n ? -{0} : {0})",
                "Max" when argCount == 2 => "({0} > {1} ? {0} : {1})",
                "Min" when argCount == 2 => "({0} < {1} ? {0} : {1})",
                "Clamp" when argCount == 3 => "$eq.num.clampLong({0}, {1}, {2})",
                "Sign" => "({0} < 0n ? -1 : {0} > 0n ? 1 : 0)",
                "IsPositive" => "({0} >= 0n)",
                "IsNegative" => "({0} < 0n)",
                "IsEvenInteger" => "({0} % 2n === 0n)",
                "IsOddInteger" => "({0} % 2n !== 0n)",
                "CopySign" when argCount == 2 => "({1} < 0n ? ({0} > 0n ? -{0} : {0}) : ({0} < 0n ? -{0} : {0}))",
                "DivRem" when argCount == 2 => "$eq.num.divRemLong({0}, {1})",
                "IsPow2" => "({0} > 0n && ({0} & ({0} - 1n)) === 0n)",
                "LeadingZeroCount" => "$eq.bits.leadingZeroCount64({0})",
                "Log2" => "$eq.bits.log2Of64({0})",
                "PopCount" => "$eq.bits.popCount64({0})",
                "RotateLeft" when argCount == 2 => "$eq.bits.rotateLeft64({0}, {1})",
                "RotateRight" when argCount == 2 => "$eq.bits.rotateRight64({0}, {1})",
                "TrailingZeroCount" => "$eq.bits.trailingZeroCount64({0})",
                "MaxMagnitude" when argCount == 2 => "$eq.math.maxMagnitude({0}, {1})",
                "MinMagnitude" when argCount == 2 => "$eq.math.minMagnitude({0}, {1})",
                _ => null,
            };
        }

        if (home == SpecialType.System_Char)
        {
            return name switch
            {
                // Single-evaluation regexes: `c >= '0' && c <= '9'` would evaluate the char twice.
                "IsAsciiDigit" => "/^[0-9]$/.test({0})",
                "IsAsciiLetter" => "/^[A-Za-z]$/.test({0})",
                "IsAsciiLetterLower" => "/^[a-z]$/.test({0})",
                "IsAsciiLetterUpper" => "/^[A-Z]$/.test({0})",
                "IsAsciiLetterOrDigit" => "/^[0-9A-Za-z]$/.test({0})",
                "IsAsciiHexDigit" => "/^[0-9A-Fa-f]$/.test({0})",
                "IsAsciiHexDigitLower" => "/^[0-9a-f]$/.test({0})",
                "IsAsciiHexDigitUpper" => "/^[0-9A-F]$/.test({0})",
                "IsHighSurrogate" when argCount == 1 => "/^[\\uD800-\\uDBFF]$/.test({0})",
                "IsLowSurrogate" when argCount == 1 => "/^[\\uDC00-\\uDFFF]$/.test({0})",
                "IsSurrogate" when argCount == 1 => "/^[\\uD800-\\uDFFF]$/.test({0})",
                // A char IS a one-character string on this side already.
                "ToString" when argCount == 1 => "{0}",
                "IsBetween" when argCount == 3 => "({1} <= {0} && {0} <= {2})",
                // Parse keeps its contract, throw included — silently accepting "ab" would be a lie.
                "Parse" when argCount == 1 =>
                    "(($s) => { if ($s == null) throw " + Eq.ExceptionOf + "('System.ArgumentNullException', \"Value cannot be null. (Parameter 's')\"); if ($s.length !== 1) throw " + Eq.ExceptionOf + "('System.FormatException', 'String must be exactly one character long.'); return $s; })({0})",
                "ConvertFromUtf32" when argCount == 1 => "String.fromCodePoint({0})",
                // The surrogate pair IS the code point: concatenate the halves and read it back.
                // Through Number(): `codePointAt` answers `number | undefined`, and a strict tsc
                // refused every twin that handed the result on as the int it is in C#. The
                // (string, index) overload stays fenced: .NET throws on a lone surrogate there,
                // where codePointAt answers it, and the table read its index as the low half.
                "ConvertToUtf32" when argCount == 2 && !indexed => "Number(({0} + {1}).codePointAt(0))",
                // Out-of-range indexes read NaN from charCodeAt, and every comparison says no.
                "IsSurrogatePair" when indexed =>
                    "({0}.charCodeAt({1}) >= 0xD800 && {0}.charCodeAt({1}) <= 0xDBFF"
                    + " && {0}.charCodeAt({1} + 1) >= 0xDC00 && {0}.charCodeAt({1} + 1) <= 0xDFFF)",
                // The (char, char) pair: a high half, then a low one.
                "IsSurrogatePair" when argCount == 2 =>
                    "(/^[\\uD800-\\uDBFF]$/.test({0}) && /^[\\uDC00-\\uDFFF]$/.test({1}))",
                _ => null,
            };
        }

        if (home == SpecialType.System_String)
        {
            return name switch
            {
                // .NET answers the DIFFERENCE of the first two code units that differ, or of the
                // lengths, and orders a null first: `CompareOrdinal("a", "c")` is -2, where a
                // three-way comparison said -1, and a null compared as nothing at all.
                "CompareOrdinal" when argCount == 2 => "$eq.text.compare({0}, {1}, 'ordinal')",
                // Over two ranges (#2223): the runtime's, which clamps a length past the end, orders a null
                // first before any range is read, and throws ArgumentOutOfRangeException naming the argument
                // .NET names, in .NET's order.
                "CompareOrdinal" when argCount == 5 => Eq.StringCompareRangeBy + "({0}, {1}, {2}, {3}, {4}, 'ordinal')",
                // The intern pool is an allocation concern; the string itself is the answer.
                "Intern" when argCount == 1 => "{0}",
                _ => null,
            };
        }

        return null;
    }

    /// <summary>The width of a signed integer a plain number carries, or null for any other type.</summary>
    private static int? SignedBits(SpecialType home) => home switch
    {
        SpecialType.System_SByte => 8,
        SpecialType.System_Int16 => 16,
        SpecialType.System_Int32 => 32,
        _ => null,
    };

    /// <summary>Numeric members whose emission is the same for floats and small ints but for the kind
    /// of number a refusal writes.</summary>
    private static string? SharedNumeric(SpecialType home, string name, int argCount) => name switch
    {
        "Abs" => "Math.abs({0})",
        "Max" when argCount == 2 => "Math.max({0}, {1})",
        "Min" when argCount == 2 => "Math.min({0}, {1})",
        "Sign" => "Math.sign({0})",
        "Clamp" when argCount == 3 => Clamp(home),
        _ => null,
    };

    /// <summary>
    /// <c>Clamp</c> over a number the runtime holds as a JavaScript number, as .NET clamps it (#1824): a
    /// minimum above the maximum is refused with .NET's <c>ArgumentException</c>, its values written in
    /// the current culture as their type writes them (a float's <c>0.1</c>, not its double's digits);
    /// then the minimum where the value is below it, the maximum where it is above, and the value
    /// otherwise, which keeps a NaN bound from turning the answer into NaN and a negative zero its sign,
    /// where <c>Math.min(Math.max(…))</c> did both.
    /// </summary>
    private static string Clamp(SpecialType home) => $"$eq.num.clamp({{0}}, {{1}}, {{2}}, '{FormatKind.Of(home)}')";

    /// <summary>
    /// The static values of a primitive that are not constants: null = fenced. Every CONSTANT
    /// (<c>int.MaxValue</c>, <c>double.NaN</c>, <c>long.MaxValue</c>, <c>decimal.MaxValue</c>…) is written
    /// as its value by InlinedConstantStrategy (priority 25) before this table (12) is asked, so an
    /// entry for one could never answer.
    /// </summary>
    private static string? StaticValueTable(SpecialType home, string name) => home switch
    {
        SpecialType.System_Boolean => name switch
        {
            "TrueString" => "'True'",
            "FalseString" => "'False'",
            _ => null,
        },
        _ => null,
    };
}
