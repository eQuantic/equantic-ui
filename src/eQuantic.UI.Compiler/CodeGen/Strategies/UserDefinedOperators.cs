using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// Calls to the static methods a user-defined operator becomes in a twin — for types declared IN
/// SOURCE, whose twin the emitter writes, and for a VOCABULARY type's operators and conversion, whose twin the
/// runtime carries (<c>Space.opMultiply</c>, <c>IconGlyph.fromIcons</c>). A vocabulary conversion whose hand-written twins take
/// the operand as it is says so with <c>[ConversionPassesThrough]</c> (<c>SizeValue</c> from a number),
/// and passes it through only where the value lands in one of them. A compiled type from outside the SDK keeps the native
/// translation where the browser's answer is .NET's (a <c>Guid</c>'s <c>==</c>, an int that becomes an <c>Index</c>), which
/// <see cref="TranslatedOperators"/> lists by signature. These helpers answer null for both, and the caller hands the value
/// through. Any other operator of such a type is refused (#3257).
/// <para>
/// Every call of a user-defined operator or conversion is written here, so here is where the host-only
/// fence is asked of it, at the expression being converted (<see cref="ConversionContext.Converting"/>):
/// one marked <c>[ServerOnly]</c> is left out of every twin, and a conversion, implicit or spelled as a
/// cast, a compound assignment and a tuple equality called a static no twin carried
/// (<c>Amount.fromInt(7)</c>), while the strategies of a binary and a unary operator asked it each on its
/// own (Copilot's review of #944). A refused one is written as nothing more, and never as the native
/// operator a caller falls back to on null: a framework operator the runtime ships no twin for would
/// otherwise concatenate two objects.
/// </para>
/// <para>
/// And here is where the call is LIFTED where C# lifts it, an operator or a conversion applied over
/// nullable values, which the caller reads from the bound tree (#948): the static runs only over values,
/// and an absent one answers as C#'s lifted operator does (<see cref="NullableLift"/>). The static was
/// handed the null itself, and threw reading a member of it.
/// </para>
/// </summary>
public static class UserDefinedOperators
{
    /// <summary>Whether the operator's declaring type is one this compilation emits.</summary>
    public static bool IsInSource(IMethodSymbol method) =>
        method.ContainingType is { } declaring && declaring.Locations.Any(location => location.IsInSource);

    /// <summary>Whether a unary or a binary operator is CALLED in the twin: always for a type this compilation declares,
    /// and for a vocabulary type whose twin the runtime carries, which writes the operator as a static as an emitted one
    /// does (<c>Space.opMultiply</c>). One the type does not mean for the client says so with <c>[ServerOnly]</c>, which the
    /// fence reads first (<c>Point</c>'s), so a vocabulary operator is either called or refused, and never JavaScript's own,
    /// which gives NaN for an object and builds.</summary>
    internal static bool OperatorCrosses(IMethodSymbol method) =>
        IsInSource(method)
        || method.ContainingType is { } declaring && declaring.IsRuntimeProvided() && !IsEquality(method);

    /// <summary>Whether the operator is an equality, <c>==</c> or <c>!=</c>. A vocabulary record's is the compiler's, which
    /// read from a library's metadata is no implicitly declared symbol; its twin carries no static for it, and the equality
    /// is <c>$eq.equals</c>'s, as for a record declared in source.</summary>
    private static bool IsEquality(IMethodSymbol method) => method.Name is "op_Equality" or "op_Inequality";

    /// <summary>
    /// Whether a conversion is CALLED in the twin, its value landing where <paramref name="at"/>'s does: always for a
    /// type this compilation declares and for a vocabulary type, except where the operator says the vocabulary's
    /// hand-written twins take the operand as it is (<see cref="PassesThrough"/>) and the value is handed to the
    /// construction of one of them (<see cref="LandsInAHandWrittenTwin"/>). With no <paramref name="at"/>, it lands
    /// nowhere known, and is called.
    /// <para>
    /// A pass-through used to answer no wherever the value went (#2425). A component eqc transpiles holds what its C#
    /// is handed, and nothing in its twin ever sees a number to normalize: <c>CodeEditor(height: 300)</c> left
    /// <c>this.height</c> holding <c>300</c> where .NET holds <c>SizeValue.Fixed(300)</c>, and a local, a parameter or a
    /// list of sizes in a page did the same.
    /// </para>
    /// </summary>
    public static bool ConversionCrosses(IMethodSymbol method, IOperation? at = null) =>
        IsInSource(method)
        || method.ContainingType is { } declaring && declaring.IsRuntimeProvided()
            && !(PassesThrough(method) && at is not null && LandsInAHandWrittenTwin(at));

    /// <summary>Whether the operator says the vocabulary's hand-written twins take its operand as it is, the
    /// attribute read by NAME, because an attribute crosses assemblies by name.</summary>
    public static bool PassesThrough(IMethodSymbol method) =>
        method.GetAttributes().Any(a => a.AttributeClass?.Name == "ConversionPassesThroughAttribute");

    /// <summary>
    /// Whether the value of <paramref name="conversion"/>, past the implicit conversions around it, is handed to the
    /// CONSTRUCTION of a type whose twin is written by hand: an argument of its constructor, or a member its initializer
    /// assigns, a <c>with</c>'s included, which eqc writes into the config of a new twin (<c>new BoxStyle({ ...old, width:
    /// 120 })</c>). That is where those twins normalize the operand themselves (<c>SizeValue.from</c>), which is what
    /// <c>[ConversionPassesThrough]</c> says, and the set #2418 holds them to. Anywhere else, a method's argument, a
    /// member assigned after the twin was built or a value held by code eqc writes, nothing normalizes it, and the
    /// conversion is called.
    /// <para>
    /// The type is the one the construction builds, never the member's declaring type, and a vocabulary type whose twin
    /// eqc writes (<c>[TwinIsTranspiled]</c>) is no hand-written twin, though its namespace is the vocabulary's.
    /// </para>
    /// </summary>
    internal static bool LandsInAHandWrittenTwin(IOperation conversion)
    {
        var value = conversion;
        while (value.Parent is IConversionOperation { IsImplicit: true } outer && ReferenceEquals(outer.Operand, value))
            value = outer;
        var built = value.Parent switch
        {
            IArgumentOperation { Parent: IObjectCreationOperation creation } => creation.Type,
            ISimpleAssignmentOperation { Parent: IObjectOrCollectionInitializerOperation { Parent: IObjectCreationOperation or IWithOperation } initializer } assignment
                when ReferenceEquals(assignment.Value, value) => initializer.Parent!.Type,
            _ => null,
        };
        return built is INamedTypeSymbol type && type.IsRuntimeProvided() && !type.IsTranspiledRuntime()
            && !type.TwinIsTranspiled();
    }

    /// <summary>The static a conversion becomes on its twin — the name the emitter writes and every
    /// call site calls (<c>fromIcons</c> for <c>implicit operator IconGlyph(Icons)</c>).</summary>
    public static string ConversionName(IMethodSymbol method) => RecordTypeEmitter.ConversionNameFor(method);

    /// <summary>The conversion operator called on its operand, or null where the value passes through, landing where
    /// <paramref name="at"/>'s does (<see cref="ConversionCrosses"/>). <paramref name="lifted"/>, from a nullable value
    /// to a nullable value through an operator declared over the values, converts only a value, and null to null.</summary>
    public static JsExpr? Conversion(IMethodSymbol method, JsExpr operand, bool lifted, ConversionContext context,
        IOperation? at = null)
    {
        if (Refused(method, context)) return Nothing;
        if (TranslatedOperators.ReadOfANode(method, operand, context) is { } read) return read;
        if (!ConversionCrosses(method, at) || method.Parameters.Length != 1) return null;
        // ONE function names a conversion, and the emitter calls the same one — they used to
        // compute it apart, and a qualified declaration made them disagree in silence.
        // The C# at the call may never name the type: `Icon(Icons.Search)` mentions no IconGlyph, and
        // an operand a call returned names none either. The call is what introduces the name.
        var call = Caller(method, RecordTypeEmitter.ConversionNameFor(method), context);
        return lifted ? NullableLift.Unary(operand, value => call([value]), context) : call([operand]);
    }

    /// <summary>The unary operator called on its operand, or null. <paramref name="lifted"/>, over a
    /// nullable value, it runs only over a value, and null answers null.</summary>
    public static JsExpr? Unary(IMethodSymbol method, string token, JsExpr operand, bool lifted, ConversionContext context)
    {
        if (Refused(method, context)) return Nothing;
        if (!OperatorCrosses(method) || RecordTypeEmitter.UnaryOperatorMethodName(token) is not { } name) return null;
        var call = Caller(method, name, context);
        return lifted ? NullableLift.Unary(operand, value => call([value]), context) : call([operand]);
    }

    /// <summary>The binary operator called on its operands, or null. <paramref name="lifted"/>, over
    /// nullable values, it runs only over two values, and an absent one answers as C#'s lift does
    /// (<see cref="NullableLift.Operator"/>): an equality without the operator, a relation false, and any
    /// other operator null.</summary>
    public static JsExpr? Binary(IMethodSymbol method, string token, JsExpr left, JsExpr right, bool lifted,
        ConversionContext context) =>
        BinaryCall(method, token, lifted, context)?.Invoke(left, right);

    /// <summary>
    /// The binary operator as the call its caller writes over the operands it holds, decided ONCE: null
    /// where no twin carries it, nothing more where the fence refuses it, told once, and otherwise the
    /// call, lifted where <paramref name="lifted"/> says. A compound decides before it reads its place, and
    /// writes the call over what it read: asking <see cref="Binary"/> twice asked the fence and introduced
    /// the twin twice (#948's review).
    /// </summary>
    internal static Func<JsExpr, JsExpr, JsExpr>? BinaryCall(IMethodSymbol method, string token, bool lifted,
        ConversionContext context)
    {
        if (Refused(method, context)) return (_, _) => Nothing;
        if (!OperatorCrosses(method)) return null;
        // One this has no static for is refused where it is applied, and never written as JavaScript's own operator, which
        // answers 0 or NaN for two objects and says nothing (#2898): C# 14's instance `void operator +=(…)`, which writes the
        // value in place, is one, and an operator a later C# brings is the next.
        if (!method.IsStatic || RecordTypeEmitter.OperatorMethodName(token) is not { } name)
        {
            if (context.Converting is { } applied) context.Unhandled(applied, "user-defined operator");
            return (_, _) => Nothing;
        }
        var call = Caller(method, name, context);
        return lifted
            ? (left, right) => NullableLift.Operator(token, left, right, (a, b) => call([a, b]), context)
            : (left, right) => call([left, right]);
    }

    /// <summary>
    /// <c>a &amp;&amp; b</c> and <c>a || b</c> over a type that says when it is false or true (#2898), as C# defines them:
    /// <c>a</c> itself where <c>operator false</c> (<c>operator true</c> for <c>||</c>) answers yes of it, and
    /// <c>operator &amp;</c> (<c>|</c>) of the two otherwise. <c>a</c> is evaluated once, and <c>b</c> only where C# evaluates it.
    /// JavaScript's own <c>&amp;&amp;</c> asks whether an object is there, which it always is. <paramref name="lifted"/>, over
    /// nullable values, <c>operator &amp;</c> runs only over two values, and the tests, which C# asks to take the nullable, over
    /// whatever is there.
    /// </summary>
    internal static JsExpr Conditional(IMethodSymbol method, string token, JsExpr left, JsExpr right, bool lifted,
        ConversionContext context)
    {
        // The tests are declared by the type that declares the operator, or by a base of it, an interface's included.
        IMethodSymbol? test = null;
        IMethodSymbol? Of(INamedTypeSymbol type) =>
            type.GetMembers(token == "&&" ? "op_False" : "op_True").OfType<IMethodSymbol>().FirstOrDefault();
        for (var declaring = method.ContainingType; test is null && declaring is not null; declaring = declaring.BaseType)
            test = Of(declaring);
        test ??= method.ContainingType.AllInterfaces.Select(Of).FirstOrDefault(declared => declared is not null);
        var hole = JsExpr.Identifier("{0}");
        if (test is null || Unary(test, token == "&&" ? "false" : "true", hole, lifted: false, context) is not { } asked
            || BinaryCall(method, token[..1], lifted, context)?.Invoke(hole, JsExpr.Identifier("{1}")) is not { } both)
            return context.Converting is { } applied ? JsExpr.Callish(context.Unhandled(applied, "user-defined operator")) : Nothing;
        return JsExpr.Template($"({JsExprWriter.Write(asked)} ? {{0}} : {JsExprWriter.Write(both)})", [left, right]);
    }

    /// <summary>The call of the static <paramref name="name"/> on the operator's twin, introduced where it
    /// is called, its operands placed by the one writer of a call's arguments. An operator of a generic interface is
    /// called on its closed type's statics, as its methods are (<see cref="ClosedStatics"/>, #2655): its body reads the
    /// others through <c>this</c>.</summary>
    private static Func<IReadOnlyList<JsExpr>, JsExpr> Caller(IMethodSymbol method, string name, ConversionContext context)
    {
        if (context.Converting is { } applied && ClosedStatics.RefusedThrough(method, applied, context)) return _ => Nothing;
        var home = context.Converting is { } at ? ClosedStatics.Home(method.ContainingType, method, at, context) : null;
        var member = JsExpr.Member(home ?? JsExpr.Identifier(method.ContainingType.IntroduceTwin(context)), name);
        return operands => JsExpr.Call(member, operands);
    }

    /// <summary>Whether the operator is refused where it is applied, telling it there: one that stays on the server, or one of a
    /// compiled type's nothing translates.</summary>
    private static bool Refused(IMethodSymbol method, ConversionContext context) =>
        context.Converting is { } at && (method.ReportIfHostOnly(at, context) || TranslatedOperators.ReportIfUntranslated(method, at, context));

    /// <summary>What a refused operator is written as: nothing more, the build having failed.</summary>
    private static JsExpr Nothing => JsExpr.Callish("undefined");

}
