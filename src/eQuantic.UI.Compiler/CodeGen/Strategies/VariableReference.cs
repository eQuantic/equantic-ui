using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// A <c>ref</c>, an <c>out</c> or an <c>in</c>, which JavaScript does not have. What a call hands by reference is a REFERENCE
/// to the caller's variable, as C# hands it one: an object whose one property reads and writes that variable. The body reads and
/// writes the parameter through it, wherever its name stands (<see cref="Expressions.IdentifierStrategy"/>):
/// <code>
/// // C#:  var next = document.Replace(range, text, out var caret);
/// let caret;
/// let next = document.replace(range, text, { get v() { return caret; }, set v($v) { caret = $v; } });
/// // C#:  CodeDocument Replace(CodeRange range, string text, out CodePosition caret) { caret = At(range); … }
/// replace(range, text, caret) { caret.v = this.at(range); … }
/// </code>
/// <para>
/// One rule for every body the transpiler writes and every call of one: a method, a constructor, a local function, a
/// lambda, a delegate, and the receiver of an extension over <c>ref</c>. A write is the caller's variable's when it is made,
/// so two parameters handed one variable, a variable the body reaches by another name and a second call among the
/// arguments see what C# shows them. Handed back in the object a method answered, under each parameter's name, they did
/// not, and a constructor, whose <c>new</c> gives the object it made, had no answer to hand them back in (#2652).
/// </para>
/// <para>
/// An <c>in</c> and a <c>ref readonly</c> are the same variable, only read: handed as the value the variable had at the call,
/// a body that changed the variable another way, or called what did, went on with the old one (#2960). What is no variable,
/// a literal or a call's answer, is held by the reference alone, as C# holds it in a temporary.
/// </para>
/// <para>
/// A method the platform declares has no body here: the strategy that lowers it writes its <c>out</c> itself
/// (<see cref="OutArgument"/>).
/// </para>
/// </summary>
internal static class VariableReference
{
    /// <summary>The one property of a reference.</summary>
    private const string Value = "v";

    /// <summary>
    /// Whether <paramref name="symbol"/> is a parameter whose body holds a reference: an <c>out</c> or a <c>ref</c> one, and an
    /// <c>in</c> or a <c>ref readonly</c> one of a method, a local function, a lambda, a delegate or an extension block. One
    /// that is only read stays a value where something other than a call the build writes hands it: a constructor's, which the
    /// runtime builds a value from the page's data with, an operator's, an indexer's and a server action's, whose value goes
    /// to the server.
    /// </summary>
    public static bool Is(ISymbol? symbol) => symbol is IParameterSymbol parameter
        && (parameter.RefKind is RefKind.Ref or RefKind.Out || IsOnlyRead(parameter) && parameter.ContainingSymbol switch
        {
            IMethodSymbol { MethodKind: MethodKind.Ordinary or MethodKind.ExplicitInterfaceImplementation or MethodKind.ReducedExtension
                or MethodKind.LocalFunction or MethodKind.AnonymousFunction or MethodKind.DelegateInvoke } method => !ServerActionMark.IsOn(method),
            INamedTypeSymbol { IsExtension: true } => true,
            _ => false,
        });

    /// <summary>The same, of a parameter as it is written.</summary>
    public static bool Is(ParameterSyntax parameter) =>
        parameter.Modifiers.Any(SyntaxKind.OutKeyword)
        || (parameter.Modifiers.Any(SyntaxKind.InKeyword) || parameter.Modifiers.Any(SyntaxKind.RefKeyword) && parameter.Modifiers.Any(SyntaxKind.ReadOnlyKeyword)
            ? parameter.Parent?.Parent is MethodDeclarationSyntax or LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax
                or DelegateDeclarationSyntax or ExtensionBlockDeclarationSyntax
            : parameter.Modifiers.Any(SyntaxKind.RefKeyword));

    /// <summary>Whether <paramref name="parameter"/> is another name for a variable that its body only reads.</summary>
    private static bool IsOnlyRead(IParameterSymbol parameter) => parameter.RefKind is RefKind.In or RefKind.RefReadOnlyParameter;

    /// <summary>What the parameter named <paramref name="parameter"/> stands for: the variable it refers to.</summary>
    public static JsExpr Variable(string parameter) => JsExpr.Member(JsExpr.Identifier(parameter), Value);

    /// <summary>The TypeScript of <paramref name="parameter"/>, whose C# type is written <paramref name="type"/>: a reference
    /// to a variable of it where the parameter is one.</summary>
    public static string Type(ParameterSyntax? parameter, string type) =>
        parameter is null || !Is(parameter) ? type : TypeOf(type);

    /// <summary>What an optional parameter left out starts as: a reference to <paramref name="value"/>, its default, where it
    /// is one (<c>in int by = 5</c>).</summary>
    public static string Default(ParameterSyntax parameter, string value) => Is(parameter) ? $"{{ {Value}: {value} }}" : value;

    /// <summary>What <paramref name="parameter"/> takes for <paramref name="value"/>, in a call no C# spells: a collection
    /// initializer's <c>Add</c>, and the extension a deconstruction calls. Nothing else names the value there.</summary>
    public static JsExpr Given(IParameterSymbol? parameter, JsExpr value) =>
        Is(parameter) ? JsExpr.Opaque($"{{ {Value}: {JsExprWriter.WriteIn(value, JsPrecedence.Assignment)} }}") : value;

    /// <summary>The same, of every value <paramref name="method"/> takes there, in its parameters' order.</summary>
    public static IReadOnlyList<JsExpr> Given(IMethodSymbol? method, IEnumerable<JsExpr> values) =>
        [.. values.Select((value, at) => Given(method?.Parameters.ElementAtOrDefault(at), value))];

    /// <summary>The TypeScript of a reference to a variable of <paramref name="type"/>.</summary>
    public static string TypeOf(string type) => $"{{ {Value}: {type} }}";

    /// <summary>Whether a call of <paramref name="method"/> hands its variables as references: one whose body the transpiler
    /// writes, this build's or the SDK's own, whose twins are written with the runtime. A delegate is a body of the app's
    /// whoever declares its type.</summary>
    public static bool TakenBy(IMethodSymbol method) =>
        method.MethodKind is MethodKind.DelegateInvoke or MethodKind.Constructor
        || method.Locations.Any(location => location.IsInSource) || method.ContainingType.HasARuntimeTwin();

    /// <summary>
    /// The reference <paramref name="argument"/> hands, or null where it hands a value. What the variable is reached through
    /// (an element's array and index, a member's object) is evaluated here, once, as C# takes the address: in its place among
    /// the arguments. The values the variable is a member of are given their copy when it is written
    /// (<see cref="ValueCopies"/>). An <c>out</c> of a value the body may fill a member at a time reads as its zero until its
    /// first write.
    /// </summary>
    public static JsExpr? To(ExpressionSyntax argument, ConversionContext context)
    {
        // The bound tree has no parentheses, so what it hands is the expression inside the argument's.
        if (argument.Whole().Parent is not ArgumentSyntax handed
            || context.SemanticHelper.GetArgument(handed)?.Parameter is not { ContainingSymbol: IMethodSymbol taker } parameter
            || !Is(parameter) || !TakenBy(taker))
            return null;
        if (IsOnlyRead(parameter)) return Read(argument, parameter, context);

        var zero = parameter.RefKind == RefKind.Out
            ? ValueCopies.Unassigned(context.SemanticHelper.GetType(argument), context)
            : null;
        return OutArgument.IsDiscard(handed, context)
            ? Fresh(zero, "any", context)
            : Of(argument, parameter, zero, context);
    }

    /// <summary>What a call hands for <paramref name="argument"/>: the reference it is (<see cref="To"/>), or its
    /// value.</summary>
    public static JsExpr Argument(ExpressionSyntax argument, ConversionContext context) =>
        To(argument, context) ?? (argument is DeclarationExpressionSyntax declaration
            ? JsExpr.Identifier(declaration.Designation.ToString().ToJsIdentifier())
            : context.Converter.ConvertIr(argument));

    /// <summary>What an extension over <c>ref</c> or <c>in</c>, a classic one or an extension block's member, is called on: a
    /// reference to the variable <paramref name="receiver"/> names. Null for any other member, which takes the value.</summary>
    public static JsExpr? Receiver(ExpressionSyntax receiver, ISymbol? member, ConversionContext context) =>
        ReceiverOf(member) is not { } parameter || !Is(parameter) ? null
        : IsOnlyRead(parameter) ? Read(receiver, parameter, context)
        : Of(receiver, parameter, zero: null, context);

    /// <summary>The parameter an extension, a classic one or an extension block's member, takes what it is called on by.</summary>
    public static IParameterSymbol? ReceiverOf(ISymbol? member) =>
        (member as IMethodSymbol)?.ReducedFrom?.Parameters.FirstOrDefault() ?? member?.ExtensionBlockReceiver();

    /// <summary>What a parameter that is only read is handed: the variable <paramref name="argument"/> names, or a value of its
    /// own where it names none, a literal, a call's answer, a property and a variable of another type among them. That one is
    /// a copy where the body is generic over its type and cannot copy what it keeps, unless it was made here.</summary>
    private static JsExpr Read(ExpressionSyntax argument, IParameterSymbol parameter, ConversionContext context)
    {
        var written = context.SemanticHelper.GetOperation(argument.Bare());
        var value = written is { ConstantValue.HasValue: false, Parent: not IConversionOperation } ? written : null;
        if (IsAVariable(value)) return Of(argument, parameter, zero: null, context);
        var given = context.Converter.ConvertIr(argument);
        if (parameter.OriginalDefinition.Type is not ITypeParameterSymbol) return Given(parameter, given);
        var own = ValueCopies.IsMutableValue(value?.Type)
            && value is not (IObjectCreationOperation or IDefaultValueOperation or ITupleOperation or IWithOperation)
                ? ValueCopies.Copy(value!.Type!, given) : given;
        // A list converted to the interface the T is says the name of its own type, which that one does not.
        var known = written is { Type: { } before, Parent: IConversionOperation { IsImplicit: true, OperatorMethod: null } }
            && parameter.Type.TypeKind == TypeKind.Interface && Boxing.IsCollection(parameter.Type) ? before : parameter.Type;
        return Given(parameter, Boxing.HeldAsAParameter(known, own, context));
    }

    /// <summary>Whether <paramref name="value"/> is a variable a parameter that is only read refers to.</summary>
    private static bool IsAVariable(IOperation? value) =>
        value is ILocalReferenceOperation or IParameterReferenceOperation or IFieldReferenceOperation or IArrayElementReferenceOperation
            or IInstanceReferenceOperation { Type.IsValueType: true } && !value.ConstantValue.HasValue;

    /// <summary>Whether a call that takes references hands <paramref name="argument"/> as one to a variable of the caller's.</summary>
    public static bool IsToAVariable(IArgumentOperation argument) => argument.Parameter is { } parameter && Is(parameter)
        && (!IsOnlyRead(parameter) || argument.ArgumentKind == ArgumentKind.Explicit && IsAVariable(argument.Value));

    /// <summary>Whether a call is lent the variable <paramref name="argument"/> names, by <c>ref</c> or <c>out</c> to any method and by
    /// <c>in</c> to one that takes references: its name is written as the variable, never as a value made of what it holds.</summary>
    public static bool Lends(IArgumentOperation argument) => argument.Parameter?.RefKind is RefKind.Ref or RefKind.Out || IsToAVariable(argument);

    /// <summary>A reference to a variable of its own, which nothing else reads: a discard, and a part a deconstruction
    /// takes (<see cref="DeconstructionPattern"/>). It starts as <paramref name="zero"/> where the body may fill it a member
    /// at a time.</summary>
    public static JsExpr Fresh(JsExpr? zero, string type, ConversionContext context) =>
        JsExpr.Opaque($"{{ {Value}: {(zero is not null ? JsExprWriter.Write(zero) : context.TypeAnnotations ? $"undefined! as {type}" : "undefined")} }}");

    /// <summary>
    /// The method group or the lambda <paramref name="function"/> is, made a delegate whose parameters are references where
    /// its own are values, or the other way round, which C# lets a <c>ref readonly</c> parameter be: an arrow that takes
    /// what the delegate is handed and hands the function what it takes.
    /// </summary>
    public static JsExpr Adapted(ExpressionSyntax function, JsExpr translated, ConversionContext context)
    {
        var operation = context.SemanticHelper.GetOperation(function);
        if (operation?.Parent is not IDelegateCreationOperation { Type: INamedTypeSymbol { DelegateInvokeMethod: { } invoke } }
            || operation switch
            {
                IMethodReferenceOperation group => group.Method,
                IAnonymousFunctionOperation lambda => lambda.Symbol,
                _ => null,
            } is not { } method
            || !invoke.Parameters.Zip(method.Parameters).Any(pair => Is(pair.First) != Is(pair.Second)))
            return translated;
        var names = invoke.Parameters.Select((_, at) => $"$a{at}").ToList();
        var handed = invoke.Parameters.Zip(method.Parameters, (given, taken) => (Given: Is(given), Taken: Is(taken)))
            .Select((pair, at) => (pair.Given, pair.Taken) switch
            {
                (true, false) => Variable(names[at]),
                (false, true) => JsExpr.Opaque($"{{ {Value}: {names[at]} }}"),
                _ => JsExpr.Identifier(names[at]),
            });
        var any = context.TypeAnnotations ? ": any" : "";
        return JsExpr.Call(JsExpr.Arrow($"$f{any}", JsExpr.Arrow(string.Join(", ", names.Select(name => name + any)),
            JsExpr.Call(JsExpr.Identifier("$f"), [.. handed]))), translated);
    }

    /// <summary>A reference to <paramref name="variable"/> for a method the platform declares, whose lowering reads and writes
    /// it (<c>Array.Resize</c>).</summary>
    public static JsExpr Handed(ExpressionSyntax variable, IParameterSymbol parameter, ConversionContext context) =>
        Of(variable, parameter, zero: null, context);

    private static JsExpr Of(ExpressionSyntax variable, IParameterSymbol parameter, JsExpr? zero, ConversionContext context)
    {
        var target = variable.Bare();
        // `ref (first ? ref a : ref b)` hands the variable it chooses.
        if (target is ConditionalExpressionSyntax { WhenTrue: RefExpressionSyntax whenTrue, WhenFalse: RefExpressionSyntax whenFalse } choice)
            return JsExpr.Conditional(context.Converter.ConvertIr(choice.Condition), Of(whenTrue.Expression, parameter, zero, context),
                Of(whenFalse.Expression, parameter, zero, context));
        var onlyRead = IsOnlyRead(parameter);
        var whole = context.SemanticHelper.GetType(target);
        var held = onlyRead ? [] : Held(target, parameter, context);
        // A body generic over the variable's type cannot copy what it keeps of it, so what it reads is a copy already.
        var readsACopy = (onlyRead || held.Count > 0) && parameter.OriginalDefinition.Type is ITypeParameterSymbol && ValueCopies.IsMutableValue(whole);
        // The member that hands it may run on the very variable, which its `this` then goes on naming.
        var self = !onlyRead && target is not ThisExpressionSyntax && context.SemanticHelper.GetOperation(target) is { } handed ? HeldValues.Around(handed) : null;
        // A parameter that is a reference is handed on as it is, but to a T that is told what it reads.
        var tells = onlyRead && parameter.OriginalDefinition.Type is ITypeParameterSymbol
            && !ReferenceEquals(Boxing.HeldAsAParameter(whole, JsExpr.This, context), JsExpr.This);
        // An object and a dynamic are one type to C#, which lends either as the other: a box is taken off on its way to the dynamic.
        string IntoADynamic(ITypeSymbol? from, ITypeSymbol? to, string value) =>
            Boxing.IntoADynamic(from, to, JsExpr.Opaque(value), context) is { } untold ? JsExprWriter.Write(untold) : value;
        var isOneType = IntoADynamic(whole, parameter.Type, Value) == Value && IntoADynamic(parameter.Type, whole, Value) == Value;
        if (held.Count == 0 && self is null && !readsACopy && !tells && isOneType && Is(context.SemanticHelper.GetSymbol(target)) && context.Converter.ConvertIr(target) is JsMember { Target: var reference })
            return onlyRead ? reference : Widened(target, parameter, reference, context);

        var names = new List<string>();
        var taken = new List<JsExpr>();
        string Taken(JsExpr part)
        {
            if (part is JsLiteral) return JsExprWriter.Write(part);
            names.Add($"$r{names.Count}");
            taken.Add(part);
            return names[^1];
        }
        var holders = new List<ValueCopies.Holder>();
        // The accessors have a `this` of their own.
        var place = OutArgument.Place(target, context, Taken, holders, self: () => Taken(JsExpr.This));
        // The object the body holds, taken before it runs, where the variable is asked whether it holds it still.
        var objects = new Dictionary<IOperation, string>();
        string Object(IOperation value) => objects.TryGetValue(value, out var name) ? name
            : objects[value] = Taken(context.Converter.ConvertIr((ExpressionSyntax)value.Syntax));
        string? own = null;
        string Holds(string variable, ITypeSymbol type) => string.Join(" || ",
            held.Where(value => ValueCopies.Replaces(type, value.Type!)).Select(Object)
                .Concat(self is not null && ValueCopies.Replaces(type, self) ? [own ??= Taken(JsExpr.This)] : [])
                .Distinct().Select(name => $"{variable} === {name}"));
        var read = readsACopy ? JsExprWriter.Write(ValueCopies.Copy(whole!, JsExpr.Identifier(place))) : IntoADynamic(whole, parameter.Type, place);
        if (onlyRead)
        {
            if (parameter.OriginalDefinition.Type is ITypeParameterSymbol)
                read = JsExprWriter.Write(Boxing.HeldAsAParameter(whole, JsExpr.Opaque(read), context));
            // TypeScript does not carry into an accessor that the variable was found not to be null before the call.
            var found = context.TypeAnnotations && parameter.Type is { IsReferenceType: true, NullableAnnotation: not NullableAnnotation.Annotated }
                && MayHoldANull(target, context) ? "!" : "";
            return Taking(names, $"{{ get {Value}() {{ return {read}{found}; }} }}", taken);
        }
        var copies = ValueCopies.WritesACopy(target, context)
            ? string.Concat(holders.Select(holder => JsExprWriter.Write(holder.Place) is var name && Holds(name, holder.Type) is { Length: > 0 } holds
                ? $"if (!({holds})) {JsExprWriter.Write(holder.Copied)}; "
                : $"{JsExprWriter.Write(holder.Copied)}; "))
            : "";
        // `this` has no other value in JavaScript: what is written there is its state.
        var write = target is ThisExpressionSyntax ? $"Object.assign({place}, $v);"
            : whole is not null && Holds(place, whole) is { Length: > 0 } one ? $"if ({one}) Object.assign({place}, $v); else {{ {copies}{place} = $v; }}"
            : $"{copies}{place} = {IntoADynamic(parameter.Type, whole, "$v")};";
        if (zero is not null && target is not ThisExpressionSyntax)
        {
            (read, write) = ($"$z ?? {read}", $"$z = null; {write}");
            names.Add(context.TypeAnnotations ? "$z: any" : "$z");
            taken.Add(zero);
        }
        return Widened(target, parameter, Taking(names, $"{{ get {Value}() {{ return {read}; }}, set {Value}($v) {{ {write} }} }}", taken), context);
    }

    /// <summary>The reference <paramref name="text"/> writes, over what the variable is reached through, evaluated here.</summary>
    private static JsExpr Taking(List<string> names, string text, List<JsExpr> taken) =>
        taken.Count == 0 ? JsExpr.Opaque(text) : JsExpr.Call(JsExpr.Arrow(string.Join(", ", names), JsExpr.Opaque($"({text})")), taken);

    /// <summary>Whether the variable <paramref name="target"/> names is declared to admit a null, or nothing says it does
    /// not.</summary>
    private static bool MayHoldANull(ExpressionSyntax target, ConversionContext context) => Declared(target, context) != NullableAnnotation.NotAnnotated;

    /// <summary>Whether the variable <paramref name="target"/> names is declared to admit a null, as its TypeScript then
    /// says.</summary>
    private static bool AdmitsANull(ExpressionSyntax target, ConversionContext context) => Declared(target, context) == NullableAnnotation.Annotated;

    private static NullableAnnotation Declared(ExpressionSyntax target, ConversionContext context) => context.SemanticHelper.GetSymbol(target) switch
    {
        ILocalSymbol local => local.NullableAnnotation,
        IParameterSymbol declared => declared.NullableAnnotation,
        IFieldSymbol field => field.NullableAnnotation,
        _ => NullableAnnotation.None,
    };

    /// <summary>
    /// The values the call's body holds by their object that this reference may write (<see cref="HeldValues"/>), <c>this</c>
    /// first of all where it is what is handed. Two of them have no lowering and stop the build: a value inside the variable
    /// handed, which a write through the reference would replace, and one a body generic over its type may change through an
    /// interface, which would change the copy it reads.
    /// </summary>
    private static IReadOnlyList<IOperation> Held(ExpressionSyntax target, IParameterSymbol parameter, ConversionContext context)
    {
        if (context.SemanticHelper.GetOperation(target) is not { } variable) return [];
        var reached = HeldValues.ReachedBy(variable, context);
        var held = target is ThisExpressionSyntax ? [variable, .. reached] : reached;
        if (HeldValues.HoldsAPartOf(variable, context)
            || held.Count > 0 && ValueCopies.IsMutableValue(variable.Type)
                && parameter.OriginalDefinition.Type is ITypeParameterSymbol { ConstraintTypes.Length: > 0 })
            context.Report(target, ConversionSeverity.Error, "EQ2008",
                $"'{target}' handed by reference here is not lowered: the member called also holds the value by another name, and "
                + "JavaScript cannot keep the two one variable. Hand a local, and assign the local back after the call.");
        return held;
    }

    /// <summary>
    /// <paramref name="reference"/>, and in TypeScript what the call leaves the variable as. TypeScript narrows a variable to
    /// what it was last assigned and does not see a write made through an accessor, so <c>Token? found = null;
    /// Read(ref found);</c> left it a <c>null</c> to the checker and every read of it was refused. Assigned here as what the
    /// parameter's type says of it, it is that after the call, with the null the parameter leaves and the variable admits:
    /// <c>Array.Resize</c> takes one and never leaves one. A variable the call itself declares was never assigned, one
    /// whose type is no union has nothing to narrow, and one its member only hands on is read nowhere the checker would
    /// refuse.
    /// </summary>
    private static JsExpr Widened(ExpressionSyntax target, IParameterSymbol parameter, JsExpr reference, ConversionContext context)
    {
        if (!context.TypeAnnotations || target is DeclarationExpressionSyntax || !Narrows(parameter.Type)
            || context.SemanticHelper.GetSymbol(target) is not (ILocalSymbol or IParameterSymbol or IFieldSymbol { IsStatic: false })
            || target is not (IdentifierNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax })
            || !IsRead(target, context))
            return reference;
        var name = context.Converter.ConvertExpression(target);
        var left = parameter.Type is { IsReferenceType: true, NullableAnnotation: NullableAnnotation.Annotated } type
            && (!AdmitsANull(target, context) || parameter.GetAttributes().Any(attribute => attribute.AttributeClass?.Name == "NotNullAttribute"))
                ? type.WithNullableAnnotation(NullableAnnotation.NotAnnotated) : parameter.Type;
        return JsExpr.Group(JsExpr.Binary(JsExpr.Opaque($"{name} = {name}! as {TypeOf(left, context)}"), ",", reference));
    }

    /// <summary>Whether the member <paramref name="variable"/> stands in reads it: names it anywhere but as what an assignment
    /// writes or a call is handed by reference.</summary>
    private static bool IsRead(ExpressionSyntax variable, ConversionContext context)
    {
        var symbol = context.SemanticHelper.GetSymbol(variable);
        var name = symbol!.Name;
        return variable.FirstAncestorOrSelf<MemberDeclarationSyntax>() is not { } member
            || member.DescendantNodes().OfType<IdentifierNameSyntax>().Any(other => other.Identifier.ValueText == name
                && Reads(other.Parent is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } access ? access : other)
                && SymbolEqualityComparer.Default.Equals(context.SemanticHelper.GetSymbol(other), symbol));

        static bool Reads(ExpressionSyntax named) => named.Parent switch
        {
            ArgumentSyntax { RefKindKeyword.RawKind: not 0 } handed => handed.RefKindKeyword.IsKind(SyntaxKind.InKeyword),
            AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } assigned => assigned.Left != named,
            _ => true,
        };
    }

    /// <summary>
    /// Whether <paramref name="assignment"/> gives a parameter by reference a null its type does not admit, as C# lets a
    /// body do: an <c>out</c> under <c>[MaybeNullWhen(false)]</c> is given its default where there is nothing to find, and
    /// with nullable annotations off any value may be one. The reference is of the type C# names, so TypeScript is told.
    /// </summary>
    public static bool LeavesANull(AssignmentExpressionSyntax assignment, ConversionContext context)
    {
        return context.TypeAnnotations
            && context.SemanticHelper.GetSymbol(assignment.Left) is IParameterSymbol { Type: { IsValueType: false, NullableAnnotation: not NullableAnnotation.Annotated } } parameter
            && Is(parameter) && MayBeNull(assignment.Right);

        bool MayBeNull(ExpressionSyntax value) => value switch
        {
            ParenthesizedExpressionSyntax parenthesized => MayBeNull(parenthesized.Expression),
            ConditionalExpressionSyntax choice => MayBeNull(choice.WhenTrue) || MayBeNull(choice.WhenFalse),
            SwitchExpressionSyntax choice => choice.Arms.Any(arm => MayBeNull(arm.Expression)),
            BinaryExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceExpression } choice => MayBeNull(choice.Right),
            LiteralExpressionSyntax literal => literal.RawKind is (int)SyntaxKind.NullLiteralExpression or (int)SyntaxKind.DefaultLiteralExpression,
            DefaultExpressionSyntax => true,
            PostfixUnaryExpressionSyntax or BaseObjectCreationExpressionSyntax or ThisExpressionSyntax or InterpolatedStringExpressionSyntax => false,
            _ => context.SemanticHelper.GetType(value) is { IsValueType: false } type
                && (type.NullableAnnotation == NullableAnnotation.Annotated
                    || type.NullableAnnotation == NullableAnnotation.None && type is not ITypeParameterSymbol),
        };
    }

    /// <summary>Whether a variable of <paramref name="type"/> is a union to TypeScript, which an assignment narrows.</summary>
    private static bool Narrows(ITypeSymbol type) =>
        type.IsReferenceType || type.IsNullableValue() || type.SpecialType == SpecialType.System_Boolean || type.TypeKind == TypeKind.Enum;

    /// <summary>The TypeScript of a variable of <paramref name="type"/>, where its type has one to say, with the null it
    /// admits, and <c>any</c> where it has none.</summary>
    internal static string TypeOf(ITypeSymbol type, ConversionContext context)
    {
        var declared = type.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
        var named = TsNamedType.For(declared, context) ?? Statements.LocalDeclarationStrategy.ListType(declared, context);
        return named is null or "any" ? "any"
            : type.NullableAnnotation == NullableAnnotation.Annotated ? TypeScriptEmitter.OrNull(named)
            : named;
    }
}
