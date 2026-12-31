using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// A constructor call's arguments as C# binds them, read from the bound tree: a <c>new</c>, a
/// <c>: this(…)</c>, a <c>: base(…)</c> and a record's base clause. The bound tree lists the
/// arguments in the order C# EVALUATES them, which is the order they are written (a named argument
/// where it is written), and the defaults of the optional parameters left out after them, each with
/// the parameter it binds and how (an argument, a default, or the elements C# packs into a params
/// parameter's array). So every argument lands in its parameter's place, every argument is evaluated
/// in the order it is written, a collection handed whole to a params parameter is passed as it is, named
/// or not, and the elements a call lists for one are packed into its array.
/// <para>
/// Each path wrote its own placement and each lost a case: <c>: base("square", Color: "red")</c>
/// went to <c>super('square', 'red')</c>, handing Sides the color; a base clause took every bare name
/// for a forwarded parameter, so <c>: Shape(DefaultKind)</c> named a constant as a variable no one
/// declared; <c>new Bag(1, Items: arr)</c> passed the array as the params array's one element; and
/// <c>: this(B: Log("b"), A: Log("a"))</c> evaluated A first.
/// </para>
/// </summary>
internal sealed class BoundArguments
{
    /// <summary>One argument in its parameter's place: the written argument it is (an index into
    /// <see cref="Written"/>), spread where it is a collection handed whole to a params parameter of .NET's own, or
    /// none (<c>-1</c>) for an optional parameter the call leaves out, whose twin takes its own
    /// default for the undefined it is handed.</summary>
    public readonly record struct Slot(int Written, bool Spread);

    private BoundArguments(IReadOnlyList<ExpressionSyntax> sources, IReadOnlyList<JsExpr> written,
        IReadOnlyList<IReadOnlyList<Slot>?> byParameter, IReadOnlySet<int> packs)
    {
        Sources = sources;
        Written = written;
        ByParameter = byParameter;
        _packs = packs;
        // An optional parameter left out after the last argument is not passed at all.
        var slots = byParameter.SelectMany(placed => placed ?? [new Slot(-1, false)]).ToList();
        while (slots.Count > 0 && slots[^1].Written < 0) slots.RemoveAt(slots.Count - 1);
        Slots = slots;
    }

    /// <summary>The C# of each written argument, in the order it is evaluated: what the variables it
    /// declares (<c>out var n</c>) are read from.</summary>
    public IReadOnlyList<ExpressionSyntax> Sources { get; }

    /// <summary>Each written argument converted, in the order C# evaluates it.</summary>
    public IReadOnlyList<JsExpr> Written { get; }

    /// <summary>The arguments in parameter order, a params parameter's elements each a slot of its own.</summary>
    public IReadOnlyList<Slot> Slots { get; }

    /// <summary>The params parameters that are the array they are on the twin (<see cref="TakesAnArray"/>), by
    /// ordinal: the elements a call lists go to it packed into one array, and a collection handed whole goes as
    /// it is. A params parameter of .NET's own is none of them: the function that answers for it takes the elements one by
    /// one, and the collection spread.</summary>
    private readonly IReadOnlySet<int> _packs;

    /// <summary>What each parameter takes, in parameter order: its argument, the elements packed into a
    /// params parameter's array or collection (none for an empty one), or null for an optional parameter left out.</summary>
    public IReadOnlyList<IReadOnlyList<Slot>?> ByParameter { get; }

    /// <summary>Whether passing the arguments in parameter order evaluates them in the order they are
    /// written, as C# does: no named argument stands before one it follows in the signature.</summary>
    public bool InWrittenOrder
    {
        get
        {
            var next = 0;
            foreach (var slot in Slots.Where(slot => slot.Written >= 0))
                if (slot.Written != next++) return false;
            return true;
        }
    }

    /// <summary>
    /// The arguments of <paramref name="call"/> (an <see cref="IObjectCreationOperation"/>, or the
    /// <see cref="IInvocationOperation"/> of a constructor initializer or a base clause), each converted
    /// by <paramref name="convert"/>; null where the bound tree has no such call, and the caller keeps
    /// to the syntax.
    /// </summary>
    public static BoundArguments? Of(IOperation? call, Func<ExpressionSyntax, JsExpr> convert)
    {
        var (method, arguments) = call switch
        {
            IObjectCreationOperation { Constructor: { } constructor } creation => (constructor, creation.Arguments),
            IInvocationOperation invocation => (invocation.TargetMethod, invocation.Arguments),
            _ => (null, default),
        };
        return method is null || arguments.IsDefault ? null : Of(method, arguments, convert);
    }

    /// <summary>The arguments a member is called with, as the bound tree lists them, each converted by
    /// <paramref name="convert"/>: those of a call no <c>new</c> and no invocation writes among them, a collection
    /// expression's (<see cref="Expressions.CollectionOfAType"/>). The parameters before <paramref name="from"/>, an extension's
    /// receiver, are left to the caller. Null where one is of a form this does not know.</summary>
    public static BoundArguments? Of(IMethodSymbol method, IEnumerable<IArgumentOperation> arguments, Func<ExpressionSyntax, JsExpr> convert,
        int from = 0)
    {
        var sources = new List<ExpressionSyntax>();
        var written = new List<JsExpr>();
        var placed = new List<Slot>?[method.Parameters.Length];
        var packs = method.Parameters.Where(TakesAnArray).Select(parameter => parameter.Ordinal).ToHashSet();
        foreach (var argument in arguments)
        {
            if (argument.Parameter is not { } parameter) return null;
            if (parameter.Ordinal < from) continue;
            switch (argument.ArgumentKind)
            {
                case ArgumentKind.DefaultValue:
                    placed[parameter.Ordinal] = null;
                    break;
                case ArgumentKind.ParamArray or ArgumentKind.ParamCollection:
                    // The array or the collection C# packs the elements into: each element written where it stands.
                    if (PackedElements(argument) is not { } elements) return null;
                    var slots = new List<Slot>();
                    foreach (var element in elements)
                    {
                        if (element.Syntax is not ExpressionSyntax source) return null;
                        sources.Add(source);
                        written.Add(convert(source));
                        slots.Add(new Slot(written.Count - 1, false));
                    }
                    placed[parameter.Ordinal] = slots;
                    break;
                case ArgumentKind.Explicit:
                    if (argument.Value.Syntax is not ExpressionSyntax value) return null;
                    sources.Add(value);
                    written.Add(convert(value));
                    // A collection handed whole to a params parameter of .NET's own is spread into the arguments of the
                    // function that answers for it.
                    placed[parameter.Ordinal] = [new Slot(written.Count - 1, parameter.IsParams)];
                    break;
                default:
                    // A kind this does not know is never read as one written argument: the value of a
                    // packed collection is the whole call, and converting it converted the call again,
                    // until the stack ran out (Copilot's second review of #1062).
                    return null;
            }
        }

        return new BoundArguments(sources, written, placed, packs);
    }

    /// <summary>
    /// The elements C# packs into a params parameter for a call that lists them: the array of a
    /// <c>params T[]</c>, or the collection of a <c>params IReadOnlyList&lt;T&gt;</c> and the other
    /// forms C# 13 takes. Null for an argument that is not packed, or packed in a form this does not know.
    /// </summary>
    public static ImmutableArray<IOperation>? PackedElements(IArgumentOperation argument) => argument switch
    {
        { ArgumentKind: ArgumentKind.ParamArray, Value: IArrayCreationOperation array } =>
            array.Initializer?.ElementValues ?? ImmutableArray<IOperation>.Empty,
        { ArgumentKind: ArgumentKind.ParamCollection, Value: ICollectionExpressionOperation collection } => collection.Elements,
        _ => null,
    };

    /// <summary>
    /// Whether <paramref name="argument"/> hands a collection WHOLE to a params parameter of .NET's own, whose function
    /// takes it spread, where an element a call lists is passed as it is.
    /// The bound tree tells the two forms apart, and only it can: an array of ints handed to
    /// <c>params object[]</c> is ONE element, and a list handed to <c>params IReadOnlyList&lt;int&gt;</c>
    /// is the collection itself. Read from the argument's type, the array was spread into two elements
    /// and the list, not being an array, arrived as one (Copilot's second review of #1062).
    /// </summary>
    private static bool IsHandedWhole(ArgumentSyntax argument, ConversionContext context) =>
        (context.SemanticHelper.GetOperation(argument) as IArgumentOperation ?? OfItsCall(argument, context)) is
        {
            ArgumentKind: ArgumentKind.Explicit, Parameter: { IsParams: true } parameter,
        } && !TakesAnArray(parameter);

    /// <summary>The argument as its call binds it, for one the model answers nothing of by itself: <c>files!</c>, whose
    /// operation is the array's.</summary>
    private static IArgumentOperation? OfItsCall(ArgumentSyntax argument, ConversionContext context)
    {
        if (argument.Parent?.Parent is not ExpressionSyntax call) return null;
        var bound = context.SemanticHelper.GetOperation(call) switch
        {
            IInvocationOperation invocation => invocation.Arguments,
            IObjectCreationOperation creation => creation.Arguments,
            _ => [],
        };
        return bound.FirstOrDefault(each => argument.Span.Contains(each.Syntax.Span));
    }

    /// <summary>
    /// Whether a params parameter is the array it is in C#, on the twin of a type of the app's, of a referenced
    /// project's, which reaches the build as metadata, or of the SDK's own, written by a build or by hand: a call that
    /// lists its elements packs them, and an array handed whole is passed as it is, so it meets no argument cap, the
    /// callee holds the caller's array (#1159, #1192), and null handed whole is null there, which a rest parameter can
    /// never be (#2852). A type of .NET's own answers for its calls in the strategy that translates them.
    /// </summary>
    internal static bool TakesAnArray(IParameterSymbol parameter) =>
        parameter is { IsParams: true, ContainingSymbol: IMethodSymbol { ContainingType: { } type } }
        && !BoundaryShape.IsPlatform(type);

    /// <summary>Whether a method's parameter is written as a rest parameter: a params one a compile with no model
    /// reads, where no call packs anything either. Every other is the array it is (<see cref="TakesAnArray"/>).</summary>
    internal static bool IsRest(ParameterSyntax parameter, Compilation? compilation) =>
        parameter.Modifiers.Any(SyntaxKind.ParamsKeyword) && compilation is null;

    /// <summary>
    /// What C# hands for the optional parameters a call leaves out, by ordinal, where that is not what the method that
    /// runs would take by itself; null for every other parameter (#3059). C# fills an omitted argument WHERE THE CALL IS
    /// WRITTEN, with the default the member the call is bound to declares, and a twin's method fills the
    /// <c>undefined</c> it is handed with its own. The two are one where the method that runs is the one the call names.
    /// They are two where the call runs what it finds (<see cref="RunsWhatItFinds"/>): an <c>IStep s = new Step()</c>
    /// whose <c>Go(int by = 2)</c> answers <c>IStep.Go(int by = 1)</c> ran with 2 where .NET hands 1, and one that
    /// declares no default ran with <c>undefined</c>. So they are for a partial method, whose twin is written from the
    /// half that implements it and whose default is the other half's, and for a caller-info parameter, which C# fills
    /// with the caller's name, line or text. Every other call hands nothing, as it did, and so does one of a method of
    /// .NET's, whose translation takes the arguments the call writes.
    /// </summary>
    internal static JsExpr?[] HandedForOmitted(InvocationExpressionSyntax call, IMethodSymbol? method, ConversionContext context)
    {
        if (method is null || context.SemanticHelper.GetOperation(call) is not IInvocationOperation bound)
            return new JsExpr?[method?.Parameters.Length ?? 0];
        return HandedForOmitted(bound, method, call.Expression is MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax }, context);
    }

    /// <summary>The same, of a call the bound tree holds, which may be one no C# spells: <paramref name="method"/> is an
    /// extension's reduced form, and <paramref name="throughBase"/> says the call runs the base's own.</summary>
    private static JsExpr?[] HandedForOmitted(IInvocationOperation bound, IMethodSymbol method, bool throughBase, ConversionContext context,
        (string Name, string Written)? told = null)
    {
        var handed = new JsExpr?[method.Parameters.Length];
        if (handed.Length == 0 || BoundaryShape.IsPlatform(method.ContainingType)) return handed;
        // A reduced extension's receiver is an argument of the method the bound tree calls, and none of the call's.
        var receiver = bound.TargetMethod.Parameters.Length - handed.Length;
        var every = IsInTwoHalves(method) || !throughBase && RunsWhatItFinds(method);
        foreach (var argument in bound.Arguments)
            if (argument is { ArgumentKind: ArgumentKind.DefaultValue, Parameter: { } parameter } && parameter.Ordinal >= receiver
                && (every || !IsItsParametersOwn(argument)))
                handed[parameter.Ordinal - receiver] = IsAnOpenZero(argument)
                    ? JsExpr.Identifier("undefined")
                    : VariableReference.Given(parameter, told is { } text && IsTheTextOf(argument, text.Name)
                        ? JsExpr.Literal(ConstantLiteral.Write(text.Written, parameter.Type, context)!)
                        : LeftOut(argument, context));
        return handed;
    }

    /// <summary>
    /// What a call the code does not write hands <paramref name="method"/>, which takes nothing the code gives: a loop's, of the
    /// <c>GetEnumerator</c> or the <c>GetAsyncEnumerator</c> it binds (#3373). The bound tree shows no argument of it, so each is
    /// read from its parameter: what it declares, its type's zero, and an empty list for a <c>params</c> one. One the twin's method declares
    /// for itself is left to it, as in a call the code writes.
    /// </summary>
    /// <param name="method">The method, an extension's without its receiver.</param>
    /// <param name="context">The conversion.</param>
    internal static IReadOnlyList<JsExpr> NoneGiven(IMethodSymbol method, ConversionContext context)
    {
        var every = IsInTwoHalves(method) || RunsWhatItFinds(method);
        return Completed([], [.. method.Parameters.Select(parameter =>
            parameter.IsParams ? TakesAnArray(parameter) ? JsExpr.Array([]) : null
            : parameter.HasExplicitDefaultValue && !every ? null
            : parameter is { HasExplicitDefaultValue: true, ExplicitDefaultValue: { } constant } && ConstantLiteral.Write(constant, parameter.Type, context) is { } literal
                ? VariableReference.Given(parameter, JsExpr.Literal(literal))
            : IsOpenZero(parameter.Type) ? null
            : VariableReference.Given(parameter, JsExpr.Opaque(DefaultValue.Of(parameter.Type, context))))]);
    }

    /// <summary>
    /// What the <c>Add</c> C# calls for an element takes, after the collection it is called on: the element, or each of the
    /// values a <c>{ a, b }</c> gives, converted by <paramref name="convert"/>, and what C# hands for the parameters they leave
    /// out, a caller-info one's among them (#3098). The elements it packs into a <c>params</c> array are in one, as in any
    /// call. Null where the bound tree writes an argument in a form <see cref="Of(IOperation?, Func{ExpressionSyntax, JsExpr})"/> does not know.
    /// </summary>
    /// <param name="added">The call as the bound tree holds it, an extension's in its static form.</param>
    /// <param name="add">The method it calls, an extension's in its reduced form.</param>
    /// <param name="convert">What a value the element writes is on this side.</param>
    /// <param name="context">The conversion.</param>
    /// <param name="told">The name the call gives what it adds where the code writes another, and what the code writes.</param>
    internal static IReadOnlyList<JsExpr>? Added(IInvocationOperation added, IMethodSymbol add, Func<ExpressionSyntax, JsExpr> convert,
        ConversionContext context, (string Name, string Written)? told = null)
    {
        var from = added.TargetMethod.Parameters.Length - add.Parameters.Length;
        if (Of(added.TargetMethod, added.Arguments, convert, from) is not { } bound) return null;
        var handed = HandedForOmitted(added, add, throughBase: false, context, told);
        var taken = add.Parameters.Select((parameter, at) => bound.ByParameter[from + at] switch
        {
            null => handed[at],
            [{ Spread: true } whole] => VariableReference.Given(parameter, bound.Written[whole.Written]),
            var slots when TakesAnArray(parameter) => JsExpr.Array(slots.Select(slot => bound.Written[slot.Written]).ToList()),
            var slots => VariableReference.Given(parameter, bound.Written[slots[0].Written]),
        }).ToArray();
        return Completed([], taken);
    }

    /// <summary>A call's arguments in parameter order, with what C# hands for the ones it leaves out after the last it
    /// gives (<paramref name="handed"/>, <see cref="HandedForOmitted(InvocationExpressionSyntax, IMethodSymbol, ConversionContext)"/>). One before the last of those that hands nothing
    /// is <c>undefined</c>, which its method's own default takes, and so is a value the browser has no zero of, which is
    /// left out at the end.</summary>
    internal static List<JsExpr> Completed(List<JsExpr> arguments, JsExpr?[] handed)
    {
        static bool IsNothing(JsExpr? value) => value is null || JsExprWriter.Write(value) == "undefined";
        var last = Array.FindLastIndex(handed, value => !IsNothing(value));
        return last < arguments.Count
            ? arguments
            : [.. arguments, .. handed[arguments.Count..(last + 1)].Select(value => value ?? JsExpr.Identifier("undefined"))];
    }

    /// <summary>
    /// Whether a call of <paramref name="method"/> runs whatever method it finds, rather than the one it
    /// names: a member of an interface, a virtual, an abstract or an overriding one that a derived type may override,
    /// and a delegate. The SDK's own interfaces are asked too, since an app may answer one with a service of its own.
    /// </summary>
    private static bool RunsWhatItFinds(IMethodSymbol method) =>
        method.MethodKind == MethodKind.DelegateInvoke
        || method is { IsStatic: false, ContainingType: { } type }
            && (type.TypeKind == TypeKind.Interface
                || (method.IsVirtual || method.IsAbstract || method is { IsOverride: true, IsSealed: false }) && !type.IsSealed);

    /// <summary>Whether <paramref name="method"/> is a partial one, whose half that runs may declare no default. Asked of the
    /// definition: a generic one, one of a generic class, or an extension called on its receiver, is constructed, and names no
    /// other half.</summary>
    private static bool IsInTwoHalves(IMethodSymbol method) =>
        (method.ReducedFrom ?? method).OriginalDefinition.PartialImplementationPart is not null;

    /// <summary>Whether what C# hands for an omitted argument is the default its parameter declares, which a caller-info
    /// parameter's is not where the caller is known.</summary>
    private static bool IsItsParametersOwn(IArgumentOperation omitted) =>
        Constant(omitted) is not { } handed
        || !omitted.Parameter!.HasExplicitDefaultValue
        || Equals(handed.Value, omitted.Parameter.ExplicitDefaultValue);

    /// <summary>
    /// The constant C# hands for an omitted argument and the type it is a constant of, or null where it hands none: the
    /// value itself, or what stands under its conversion to a nullable or to <c>object</c>, which is a constant of neither
    /// (<c>int? by = 3</c>, <c>[CallerLineNumber] int? line = null</c>). A parameter C# fills with the path of the
    /// caller's file is handed the default it declares (<see cref="IsTheSourcesPath"/>).
    /// </summary>
    private static (object? Value, ITypeSymbol Type)? Constant(IArgumentOperation omitted)
    {
        var parameter = omitted.Parameter!;
        if (IsTheSourcesPath(parameter) && parameter.HasExplicitDefaultValue) return (parameter.ExplicitDefaultValue, parameter.Type);
        var value = omitted.Value;
        while (!value.ConstantValue.HasValue && value is IConversionOperation { IsImplicit: true } converted) value = converted.Operand;
        if (!value.ConstantValue.HasValue) return null;
        // The number a line is, in the nullable's own width: a long is a BigInt here, and a decimal the runtime's.
        var type = parameter.Type.UnwrapNullable() is { SpecialType: not SpecialType.System_Object } held ? held : value.Type ?? parameter.Type;
        var constant = value.ConstantValue.Value;
        return (type.SpecialType switch
        {
            SpecialType.System_Int64 when constant is int line => (long)line,
            SpecialType.System_Decimal when constant is int line => (decimal)line,
            _ => constant,
        }, type);
    }

    /// <summary>
    /// Whether <paramref name="parameter"/> is one C# fills with the path of the caller's file, which stays its own
    /// default in the browser: the path is the build machine's, the developer's folders and name in it, and what a page
    /// serves is public. It would also make a bundle differ from one machine to the next.
    /// </summary>
    private static bool IsTheSourcesPath(IParameterSymbol parameter) =>
        parameter.GetAttributes().Any(attribute => attribute.AttributeClass is
            { Name: nameof(System.Runtime.CompilerServices.CallerFilePathAttribute) } named && BoundaryShape.IsPlatform(named));

    /// <summary>Whether what C# hands for an omitted argument is the text of another, <paramref name="name"/> here.</summary>
    private static bool IsTheTextOf(IArgumentOperation omitted, string name) =>
        Constant(omitted) is { Value: string handed } && handed == name
        && omitted.Parameter!.GetAttributes().Any(attribute => attribute.AttributeClass is
            { Name: nameof(System.Runtime.CompilerServices.CallerArgumentExpressionAttribute) } named && BoundaryShape.IsPlatform(named));

    /// <summary>
    /// What C# hands for an argument a call leaves out: the constant the bound tree passes for it (its parameter's
    /// default, or what a caller-info attribute supplies, <see cref="Constant"/>), or the type's zero for a
    /// <c>default</c> that is no constant, a struct's.
    /// </summary>
    internal static JsExpr LeftOut(IArgumentOperation omitted, ConversionContext context) =>
        Constant(omitted) is { } handed && ConstantLiteral.Write(handed.Value, handed.Type, context) is { } literal
            ? JsExpr.Literal(literal)
            : JsExpr.Opaque(DefaultValue.Of(omitted.Parameter!.Type, context));

    /// <summary>
    /// Whether an omitted argument is a zero that only a closed type says: a type parameter's that may be a value's, or a
    /// struct's or a tuple's with one inside. <c>IBox&lt;T&gt; b; b.Put()</c> over <c>Put(T v = default)</c> in a generic
    /// body handed null, and a <c>Pair&lt;T&gt;</c> with null in it, over the <c>0n</c> the running method wrote for the
    /// type it closed. The browser carries no type arguments, so the call leaves it to that method. What that cannot tell
    /// is a method that closes the type as a reference's and declares a default other than null, which C# never hands.
    /// </summary>
    private static bool IsAnOpenZero(IArgumentOperation omitted) =>
        omitted.Value is IDefaultValueOperation { ConstantValue.HasValue: false, Type: { } type } && IsOpenZero(type);

    private static bool IsOpenZero(ITypeSymbol type)
    {
        if (type is ITypeParameterSymbol parameter) return !parameter.IsReferenceType;
        // A reference's zero is null whatever it holds, and so is a nullable's.
        if (type is not INamedTypeSymbol { IsValueType: true } || type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            return false;
        for (var at = (INamedTypeSymbol)type; at is not null; at = at.ContainingType)
            if (at.TypeArguments.Any(IsOpenZero)) return true;
        return false;
    }

    /// <summary>
    /// A call's arguments in parameter order, with the elements a call lists for a params parameter that
    /// <see cref="TakesAnArray"/> packed into the array C# packs them into.
    /// </summary>
    internal static List<JsExpr> Packed(ExpressionSyntax call, List<JsExpr> arguments, IMethodSymbol? method,
        ConversionContext context)
    {
        var bound = context.SemanticHelper.GetOperation(call) switch
        {
            IInvocationOperation invocation => invocation.Arguments,
            IObjectCreationOperation creation => creation.Arguments,
            _ => default,
        };
        if (method?.Parameters is not [.., { IsParams: true } last] || !TakesAnArray(last) || bound.IsDefault
            || !bound.Any(argument => argument.ArgumentKind is ArgumentKind.ParamArray or ArgumentKind.ParamCollection))
            return arguments;
        // An optional parameter a call left out before it takes its default.
        var missing = Enumerable.Repeat<JsExpr>(JsExpr.Identifier("undefined"), Math.Max(0, last.Ordinal - arguments.Count));
        return [.. arguments.Take(last.Ordinal), .. missing, JsExpr.Array(arguments.Skip(last.Ordinal).ToList())];
    }

    /// <summary>
    /// The ordinal of the params parameter of <paramref name="method"/> whose elements a call lists and the twin
    /// takes packed into one array (<see cref="TakesAnArray"/>), for a call laid out by its places
    /// (<see cref="InPlaces"/>); -1 where none is, an array handed whole included, which goes as it is.
    /// </summary>
    internal static int PackedPlace(ExpressionSyntax call, IMethodSymbol method, ConversionContext context)
    {
        var bound = context.SemanticHelper.GetOperation(call) switch
        {
            IInvocationOperation invocation => invocation.Arguments,
            IObjectCreationOperation creation => creation.Arguments,
            _ => default,
        };
        return method.Parameters is [.., { IsParams: true } last] && TakesAnArray(last) && !bound.IsDefault
            && bound.Any(argument => argument.ArgumentKind is ArgumentKind.ParamArray or ArgumentKind.ParamCollection)
                ? last.Ordinal
                : -1;
    }

    /// <summary>
    /// A call's written arguments, read from its syntax, in its parameters' places, each by its index in
    /// the list written: a named one in the place it names, a positional one in its position, and from the
    /// params parameter's position on, every positional one an element of that parameter, in the order
    /// written. Null where a parameter takes nothing. A place kept one argument, so the elements a call
    /// lists past the parameter count were dropped: <c>new FontFamily(Name: "Brand", regular, italic)</c>
    /// lost its italic file in the browser (Copilot's third review of #1062). By the index, and never a list
    /// of what was converted: a call that converted no <c>out</c> argument paired the argument after one with
    /// the value of the next (#1071).
    /// </summary>
    public static IReadOnlyList<int>?[] InPlaces(SeparatedSyntaxList<ArgumentSyntax> arguments, IMethodSymbol method)
    {
        var places = new List<int>?[method.Parameters.Length];
        var rest = method.Parameters is [.., { IsParams: true } last] ? last.Ordinal : -1;
        for (var i = 0; i < arguments.Count; i++)
        {
            // A positional argument's place is its LIST position: C# allows one after a named argument
            // only when that one sits in its own position, so the list index IS the parameter's (an
            // independent counter clobbered place 0 in that mixed form).
            var named = arguments[i].NameColon?.Name.Identifier.ValueText;
            var ordinal = named is null
                ? rest >= 0 && i >= rest ? rest : i
                : method.Parameters.FirstOrDefault(parameter => parameter.Name == named)?.Ordinal ?? -1;
            if (ordinal >= 0 && ordinal < places.Length) (places[ordinal] ??= []).Add(i);
        }
        return places;
    }

    /// <summary>
    /// The arguments a call read from its syntax passes, in its parameters' order, each written argument
    /// evaluated where C# evaluates it: in the order it is written (#1071). Passed in parameter order, a
    /// named argument written after another it precedes in the signature ran first, so
    /// <c>new TypeStyle(Weight: Next(), Size: Next())</c> ran its calls in the signature's order in the
    /// browser. Where that order is not the written one and an argument does anything, each such argument
    /// is evaluated into a temporary, in the order written, ahead of the first one passed, and passed by it.
    /// Where nothing is open to declare one (a field's initializer, a constructor's base call), the
    /// parameter order stands (#1201).
    /// </summary>
    /// <param name="arguments">The call's written arguments, what each one is read from.</param>
    /// <param name="written">Each written argument converted, by its index in the list written.</param>
    /// <param name="slots">What the call passes, in parameter order: the index of the written argument a slot
    /// holds, or -1 with the slot's own value (a default).</param>
    /// <param name="context">Where the temporaries are declared.</param>
    public static List<JsExpr> PassedAsWritten(SeparatedSyntaxList<ArgumentSyntax> arguments, IReadOnlyList<JsExpr> written,
        IReadOnlyList<(int Written, JsExpr? Own)> slots, ConversionContext context)
    {
        JsExpr Placed(int at, Func<int, JsExpr> read) => slots[at].Written is var index and >= 0 ? read(index) : slots[at].Own!;
        static JsExpr Value(JsExpr part) => part is JsSpread spread ? spread.Operand : part;
        // Read from the C#, never from what it became: a constant may arrive as a member read or a negation
        // (`top: Space.S2`, `end: -1`), and a lambda runs nothing until it is called. Neither runs nor
        // changes, so where it is evaluated is no matter. Nor does a read of a `static readonly` field whose type
        // shows no initialization (#2470, `FieldSymbolExtensions.RunsNothingWhenRead`). All of it is asked of the
        // argument the bound tree passes, where the conversion C# inserts at the parameter shows, a user-defined
        // one being code that runs: `Pay(b: 5, a: Log())` passes `Money.fromInt(5)`. A local or a parameter runs
        // nothing either, but an argument written after it may change it: `Pair(b: i, a: ++i)` passed the
        // incremented i twice.
        bool Fixed(int index) => arguments[index].Expression is AnonymousFunctionExpressionSyntax
            || RunsNothing(arguments[index], context);
        // What is handed by reference is read by the callee, after every argument ran, so one whose place runs nothing (a
        // variable, a field of this, one the call declares) is passed where it stands, never held: held where it is
        // written, `Pair(b: in i, a: ++i)` passed the i from before the increment.
        bool AtTheCall(int index) =>
            arguments[index].RefKindKeyword.Kind() is SyntaxKind.RefKeyword or SyntaxKind.OutKeyword or SyntaxKind.InKeyword
            && arguments[index].Expression is IdentifierNameSyntax or DeclarationExpressionSyntax
                or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax };
        bool Runs(int index) => !Fixed(index) && !AtTheCall(index) && Value(written[index]) is not JsIdentifier;
        var order = slots.Where(slot => slot.Written >= 0 && !Fixed(slot.Written)).Select(slot => slot.Written).ToList();
        var lastRun = order.Where(Runs).DefaultIfEmpty(-1).Max();
        if (order.SequenceEqual(order.Order()) || lastRun < 0 || !context.Temporaries.CanBind)
            return slots.Select((_, at) => Placed(at, index => written[index])).ToList();

        // What is passed is read where it stands, after every temporary was assigned, so a temporary holds
        // what runs and a name written before what runs. An argument no slot passes (one the twin's
        // constructor has no place for) is not run here, as it never was.
        var holds = order.Where(index => !AtTheCall(index) && (Runs(index) || index < lastRun)).ToHashSet();
        var temporaries = new string?[written.Count];
        var assignments = new List<JsExpr>();
        for (var index = 0; index < written.Count; index++)
        {
            if (!holds.Contains(index)) continue;
            var name = context.Temporaries.Fresh();
            context.Temporaries.Bind(name);
            temporaries[index] = name;
            assignments.Add(JsExpr.Binary(JsExpr.Identifier(name), "=", Value(written[index])));
        }
        JsExpr Read(int index) => temporaries[index] is { } name
            ? written[index] is JsSpread ? JsExpr.Spread(JsExpr.Identifier(name)) : JsExpr.Identifier(name)
            : written[index];
        var passed = slots.Select((_, at) => Placed(at, Read)).ToList();
        // A spread cannot stand in a sequence: what it is spread from is read there, and spread where it stands.
        var sequence = JsExpr.Group(assignments.Append(Value(passed[0])).Aggregate((before, next) => JsExpr.Binary(before, ",", next)));
        passed[0] = passed[0] is JsSpread ? JsExpr.Spread(sequence) : sequence;
        return passed;
    }

    /// <summary>
    /// Whether the value an argument passes is one that runs nothing and that nothing written after it changes: a
    /// compile-time constant, or a read of a field whose read runs nothing
    /// (<see cref="FieldSymbolExtensions.RunsNothingWhenRead"/>), through the conversions the bound tree wraps it in
    /// that cannot run code. Those are the implicit identity, numeric, reference, boxing and nullable ones: a
    /// user-defined conversion is a method call, a tuple's runs its elements' conversions (one to a nullable tuple, from
    /// a tuple or from another nullable one, says it is a nullable conversion, and nothing of its elements), and an
    /// explicit one can throw where it stands (a checked narrowing, an unboxing, a downcast), so each keeps the argument
    /// in its place. Without a bound tree, a constant the syntax says is one.
    /// </summary>
    private static bool RunsNothing(ArgumentSyntax argument, ConversionContext context)
    {
        // An element a call lists for a params parameter is one of the array's, each written where it stands.
        var value = context.SemanticHelper.GetOperation(argument) is IArgumentOperation bound
            ? PackedElements(bound) is { } elements
                ? elements.FirstOrDefault(element => element.Syntax == argument.Expression)
                : bound.Value
            : null;
        if (value is null) return context.SemanticHelper.TryGetConstantValue(argument.Expression, out _);
        if (value.ConstantValue.HasValue) return true;
        while (value is IConversionOperation wrapped && wrapped.GetConversion() is
               { IsImplicit: true, IsUserDefined: false } conversion
               && (conversion.IsIdentity || conversion.IsNumeric || conversion.IsReference || conversion.IsBoxing
                   || conversion.IsNullable && wrapped.Operand.Type.UnwrapNullable() is { IsTupleType: false }))
            value = wrapped.Operand;
        return value.ConstantValue.HasValue
            || value is IFieldReferenceOperation { Field: var field } && context.SemanticModel is { } model
                && field.RunsNothingWhenRead(model.Compilation);
    }

    /// <summary>
    /// What a call read from its syntax passes for the places <see cref="InPlaces"/> laid out, those of
    /// <paramref name="ordinals"/> in that order: each place its written arguments, or what
    /// <paramref name="missing"/> answers for a parameter that takes nothing; the elements a call lists for the
    /// params parameter at <paramref name="packed"/> (<see cref="PackedPlace"/>) packed into one array (#1192);
    /// and every written argument evaluated in the order it is written (<see cref="PassedAsWritten"/>, #1071).
    /// </summary>
    internal static List<JsExpr> PassedInPlaces(SeparatedSyntaxList<ArgumentSyntax> arguments, IReadOnlyList<JsExpr> written,
        IReadOnlyList<int>?[] places, IEnumerable<int> ordinals, Func<int, JsExpr> missing, int packed, ConversionContext context)
    {
        var slots = new List<(int Written, JsExpr? Own)>();
        var (start, count) = (-1, 0);
        foreach (var ordinal in ordinals)
        {
            if (places[ordinal] is not { } supplied)
            {
                // A call that lists no element packs none: C# hands an empty array.
                slots.Add((-1, ordinal == packed ? JsExpr.Array([]) : missing(ordinal)));
                continue;
            }
            if (ordinal == packed) (start, count) = (slots.Count, supplied.Count);
            slots.AddRange(supplied.Select(index => (index, (JsExpr?)null)));
        }
        var passed = PassedAsWritten(arguments, written, slots, context);
        return start < 0 ? passed
            : [.. passed.Take(start), JsExpr.Array(passed.Skip(start).Take(count).ToList()), .. passed.Skip(start + count)];
    }

    /// <summary>A call's written argument converted as its parameter takes it, where the call is read
    /// from its syntax: spread where it hands a collection whole to a params parameter of .NET's own
    /// (<see cref="IsHandedWhole"/>), a reference where it hands a variable
    /// (<see cref="VariableReference"/>), and as it is otherwise.</summary>
    public static JsExpr Convert(ArgumentSyntax argument, ConversionContext context)
    {
        var value = VariableReference.Argument(argument.Expression, context);
        return IsHandedWhole(argument, context) ? JsExpr.Spread(value) : value;
    }

    /// <summary>The arguments in parameter order, each the written argument it is, or what
    /// <paramref name="read"/> answers for it (a temporary it was evaluated into), spread where it
    /// is handed whole to a params parameter of .NET's own, the elements a call lists for any other packed into its
    /// array, and <c>undefined</c> for an optional parameter left out.</summary>
    public IReadOnlyList<JsExpr> InParameterOrder(Func<int, JsExpr>? read = null) =>
        Laid(written => Read(written, read), elements => JsExpr.Array(elements.ToList()), value => JsExpr.Spread(value),
            JsExpr.Identifier("undefined"));

    /// <summary>
    /// The constructor of its base's that <paramref name="type"/> calls where it writes no <c>: base(…)</c>, as C# picks it:
    /// one whose every parameter may be left out, and one with no params parameter before one with. Null where there is none.
    /// </summary>
    internal static IMethodSymbol? ImplicitBase(INamedTypeSymbol? type) =>
        type?.BaseType?.InstanceConstructors
            .Where(constructor => MayCall(type, constructor) && constructor.Parameters.All(parameter => parameter.IsOptional || parameter.IsParams))
            .OrderBy(constructor => constructor.Parameters.Any(parameter => parameter.IsParams))
            .ThenBy(constructor => constructor.Parameters.Length)
            .FirstOrDefault();

    /// <summary>Whether the code of <paramref name="type"/> may call <paramref name="constructor"/>, as the compilation that
    /// holds it answers: a private one where it is nested in the base, and an internal one of its own assembly or of one that opens itself
    /// to it.</summary>
    private static bool MayCall(INamedTypeSymbol type, IMethodSymbol constructor) =>
        (type.ContainingAssembly as ISourceAssemblySymbol)?.Compilation.IsSymbolAccessibleWithin(constructor, type) == true;

    /// <summary>
    /// What an implicit call hands <see cref="ImplicitBase"/>: the empty array C# packs for its params parameter, after an
    /// <c>undefined</c> for each optional one, whose twin takes its own default, and nothing where it has no such parameter.
    /// What a component's base that takes a service is handed is <see cref="ServicePlaces"/>' (#2852).
    /// </summary>
    internal static IReadOnlyList<JsExpr> ToImplicitBase(INamedTypeSymbol? type)
    {
        if (ImplicitBase(type) is not { Parameters: [.., { IsParams: true } last] } called || !TakesAnArray(last)) return [];
        return [.. called.Parameters.Where(parameter => !parameter.IsParams).Select(_ => (JsExpr)JsExpr.Identifier("undefined")), JsExpr.Array([])];
    }

    /// <summary>
    /// The arguments in parameter order, as <paramref name="value"/> writes a written one: each in its place, a
    /// params parameter's elements through <paramref name="packed"/> and a collection handed whole to it as it is, one of
    /// .NET's own its elements one by one and the collection through <paramref name="spread"/>, and
    /// <paramref name="missing"/> for an optional parameter left out before one that is not.
    /// </summary>
    private List<T> Laid<T>(Func<int, T> value, Func<IEnumerable<T>, T> packed, Func<T, T> spread, T missing)
    {
        var laid = new List<(T Value, bool Missing)>();
        for (var ordinal = 0; ordinal < ByParameter.Count; ordinal++)
        {
            switch (ByParameter[ordinal])
            {
                case null:
                    laid.Add((missing, true));
                    break;
                case [{ Spread: true } whole] when _packs.Contains(ordinal):
                    laid.Add((value(whole.Written), false));
                    break;
                case var elements when _packs.Contains(ordinal):
                    laid.Add((packed(elements.Select(element => value(element.Written))), false));
                    break;
                case var slots:
                    laid.AddRange(slots.Select(slot => (slot.Spread ? spread(value(slot.Written)) : value(slot.Written), false)));
                    break;
            }
        }
        // An optional parameter left out after the last argument is not passed at all.
        while (laid.Count > 0 && laid[^1].Missing) laid.RemoveAt(laid.Count - 1);
        return laid.Select(entry => entry.Value).ToList();
    }

    private JsExpr Read(int index, Func<int, JsExpr>? read = null) => read?.Invoke(index) ?? Written[index];

    /// <summary>
    /// <c>new <paramref name="type"/>(…)</c> with these arguments: passed in parameter order where that
    /// is the order they are written, and otherwise evaluated in the order they are written by the
    /// template's single evaluation (each bound once, as the arguments of the function that passes them
    /// in parameter order, so an <c>await</c> among them stays in the caller's function). A template
    /// holds ten parts; past them the same function is written out, its parameters `$a0`, `$a1`… in
    /// the order the arguments are written. It kept the parameter order instead, so eleven named
    /// arguments out of their order ran in the signature's (found by Copilot's review of #608).
    /// <paramref name="types"/>, for a construction of a generic exception class of the app's, builds it
    /// through <see cref="Eq.ExceptionConstruct"/> with the types it is, the arguments evaluated as they
    /// are for a <c>new</c>.
    /// </summary>
    public JsExpr New(string type, JsExpr? types = null) => Pass(
        arguments => types is null
            ? JsExpr.New(JsExpr.Identifier(type), arguments)
            : JsExpr.Call(JsExpr.Identifier(Eq.ExceptionConstruct), [JsExpr.Identifier(type), types, .. arguments]),
        types is null ? $"new {type}(" : $"{Eq.ExceptionConstruct}({type}, {JsExprWriter.Write(types)}, ");

    /// <summary><c>new <paramref name="component"/>(…)</c> with these arguments where the twin of a component that takes a
    /// service has them (<see cref="ServicePlaces"/>), each evaluated in the order it is written.</summary>
    public JsExpr New(string component, ServicePlaces services, Func<IParameterSymbol, JsExpr> defaultOf)
    {
        var laid = services.Laid(ByParameter);
        return laid.SelectMany(place => place ?? []).Select(slot => slot.Written).SequenceEqual(Enumerable.Range(0, Written.Count))
            ? Built(written => Written[written])
            : InTheirOrder(Built);

        JsExpr Built(Func<int, JsExpr> read) => JsExpr.New(JsExpr.Identifier(component), services.Passed(laid, read, defaultOf));
    }

    /// <summary>What <paramref name="built"/> writes, in a function that takes the arguments as <c>$a0</c>, <c>$a1</c>… in the order
    /// they are written, so each is evaluated there.</summary>
    private JsExpr InTheirOrder(Func<Func<int, JsExpr>, JsExpr> built) =>
        JsExpr.Call(JsExpr.Arrow(string.Join(", ", Written.Select((_, index) => $"$a{index}")), built(index => JsExpr.Identifier($"$a{index}"))), Written);

    /// <summary><paramref name="function"/>(…) with these arguments, a runtime helper that takes them in
    /// its parameters' order, evaluated as <see cref="New(string, JsExpr)"/> evaluates them.</summary>
    public JsExpr Call(string function) =>
        Pass(arguments => JsExpr.Call(JsExpr.Identifier(function), arguments), $"{function}(");

    /// <summary>The call <paramref name="built"/> writes from the arguments in parameter order, or, where
    /// that order is not the written one, the template that evaluates them as written and passes them on
    /// (<paramref name="head"/> is what stands before them in it).</summary>
    private JsExpr Pass(Func<IReadOnlyList<JsExpr>, JsExpr> built, string head)
    {
        // Literals and names alone can be read in any order: nothing among them runs.
        if (InWrittenOrder || Written.All(part => part is JsLiteral or JsIdentifier))
            return built(InParameterOrder());
        if (Written.Count > 10) return InTheirOrder(read => built(InParameterOrder(read)));
        var holes = Laid(written => $"{{{written}}}", elements => $"[{string.Join(", ", elements)}]", hole => "..." + hole, "undefined");
        return JsExpr.Template($"({head}{string.Join(", ", holes)}))", Written);
    }
}
