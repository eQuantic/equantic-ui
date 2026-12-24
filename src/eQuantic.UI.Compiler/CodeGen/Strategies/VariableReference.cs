using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// A <c>ref</c> or an <c>out</c>, which JavaScript does not have. What a call hands by reference is a REFERENCE to the
/// caller's variable, as C# hands it one: an object whose one property reads and writes that variable. The body reads and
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
/// A method the platform declares has no body here: the strategy that lowers it writes its <c>out</c> itself
/// (<see cref="OutArgument"/>).
/// </para>
/// </summary>
internal static class VariableReference
{
    /// <summary>The one property of a reference.</summary>
    private const string Value = "v";

    /// <summary>Whether <paramref name="symbol"/> is a parameter whose body holds a reference: an <c>out</c> or a <c>ref</c>
    /// one. A <c>ref readonly</c> one is only read, so it is a value like an <c>in</c> one, whichever keyword a call hands it
    /// with.</summary>
    public static bool Is(ISymbol? symbol) => symbol is IParameterSymbol { RefKind: RefKind.Ref or RefKind.Out };

    /// <summary>The same, of a parameter as it is written.</summary>
    public static bool Is(ParameterSyntax parameter) =>
        parameter.Modifiers.Any(SyntaxKind.OutKeyword)
        || parameter.Modifiers.Any(SyntaxKind.RefKeyword) && !parameter.Modifiers.Any(SyntaxKind.ReadOnlyKeyword);

    /// <summary>What the parameter named <paramref name="parameter"/> stands for: the variable it refers to.</summary>
    public static JsExpr Variable(string parameter) => JsExpr.Member(JsExpr.Identifier(parameter), Value);

    /// <summary>The TypeScript of <paramref name="parameter"/>, whose C# type is written <paramref name="type"/>: a reference
    /// to a variable of it where the parameter is one.</summary>
    public static string Type(ParameterSyntax? parameter, string type) =>
        parameter is null || !Is(parameter) ? type : TypeOf(type);

    /// <summary>The TypeScript of a reference to a variable of <paramref name="type"/>.</summary>
    public static string TypeOf(string type) => $"{{ {Value}: {type} }}";

    /// <summary>Whether a call of <paramref name="method"/> hands its variables as references: one whose body the transpiler
    /// writes, this build's or the SDK's own, whose twins are written with the runtime. A delegate is a body of the app's
    /// whoever declares its type.</summary>
    public static bool TakenBy(IMethodSymbol method) =>
        method.MethodKind is MethodKind.DelegateInvoke or MethodKind.Constructor
        || method.Locations.Any(location => location.IsInSource) || method.ContainingType.IsFramework();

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
        SyntaxNode written = argument;
        while (written.Parent is ParenthesizedExpressionSyntax around) written = around;
        if (written.Parent is not ArgumentSyntax handed
            || !handed.RefKindKeyword.IsKind(SyntaxKind.RefKeyword) && !handed.RefKindKeyword.IsKind(SyntaxKind.OutKeyword)
            || context.SemanticHelper.GetArgument(handed)?.Parameter is not { ContainingSymbol: IMethodSymbol taker } parameter
            || !Is(parameter) || !TakenBy(taker))
            return null;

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

    /// <summary>What an extension over <c>ref</c>, a classic one or an extension block's member, is called on: a reference to
    /// the variable <paramref name="receiver"/> names. Null for any other member, which takes the value.</summary>
    public static JsExpr? Receiver(ExpressionSyntax receiver, ISymbol? member, ConversionContext context) =>
        ((member as IMethodSymbol)?.ReducedFrom?.Parameters.FirstOrDefault() ?? member?.ExtensionBlockReceiver())
            is { RefKind: RefKind.Ref } parameter
            ? Of(receiver, parameter, zero: null, context)
            : null;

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

    private static JsExpr Of(ExpressionSyntax variable, IParameterSymbol parameter, JsExpr? zero, ConversionContext context)
    {
        var target = variable;
        while (target is ParenthesizedExpressionSyntax parenthesized) target = parenthesized.Expression;
        // `ref (first ? ref a : ref b)` hands the variable it chooses.
        if (target is ConditionalExpressionSyntax { WhenTrue: RefExpressionSyntax whenTrue, WhenFalse: RefExpressionSyntax whenFalse } choice)
            return JsExpr.Conditional(context.Converter.ConvertIr(choice.Condition), Of(whenTrue.Expression, parameter, zero, context),
                Of(whenFalse.Expression, parameter, zero, context));
        var held = Held(target, parameter, context);
        // The member that hands it may run on the very variable, which its `this` then goes on naming.
        var self = target is not ThisExpressionSyntax && context.SemanticHelper.GetOperation(target) is { } handed ? HeldValues.Around(handed) : null;
        // A parameter that is a reference is handed on as it is.
        if (held.Count == 0 && self is null && Is(context.SemanticHelper.GetSymbol(target)) && context.Converter.ConvertIr(target) is JsMember { Target: var reference })
            return Widened(target, parameter, reference, context);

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
        // The receiver and the position of an element counted from the end are one value, a pair TypeScript would type by both.
        if (context.TypeAnnotations && names.Count > 0 && place.StartsWith(Place.ThroughHeld(names[0]), StringComparison.Ordinal))
            names[0] += ": any";
        // The object the body holds, taken before it runs, where the variable is asked whether it holds it still.
        var objects = new Dictionary<IOperation, string>();
        string Object(IOperation value) => objects.TryGetValue(value, out var name) ? name
            : objects[value] = Taken(context.Converter.ConvertIr((ExpressionSyntax)value.Syntax));
        string? own = null;
        string Holds(string variable, ITypeSymbol type) => string.Join(" || ",
            held.Where(value => ValueCopies.Replaces(type, value.Type!)).Select(Object)
                .Concat(self is not null && ValueCopies.Replaces(type, self) ? [own ??= Taken(JsExpr.This)] : [])
                .Distinct().Select(name => $"{variable} === {name}"));
        var copies = ValueCopies.WritesACopy(target, context)
            ? string.Concat(holders.Select(holder => JsExprWriter.Write(holder.Place) is var name && Holds(name, holder.Type) is { Length: > 0 } holds
                ? $"if (!({holds})) {JsExprWriter.Write(holder.Copied)}; "
                : $"{JsExprWriter.Write(holder.Copied)}; "))
            : "";
        var whole = context.SemanticHelper.GetType(target);
        // `this` has no other value in JavaScript: what is written there is its state.
        var write = target is ThisExpressionSyntax ? $"Object.assign({place}, $v);"
            : whole is not null && Holds(place, whole) is { Length: > 0 } one ? $"if ({one}) Object.assign({place}, $v); else {{ {copies}{place} = $v; }}"
            : $"{copies}{place} = $v;";
        // A body generic over the variable's type cannot copy what it keeps of it, so what it reads is a copy already.
        var read = held.Count > 0 && parameter.OriginalDefinition.Type is ITypeParameterSymbol && ValueCopies.IsMutableValue(whole)
            ? JsExprWriter.Write(ValueCopies.Copy(whole!, JsExpr.Identifier(place)))
            : place;
        if (zero is not null && target is not ThisExpressionSyntax)
        {
            (read, write) = ($"$z ?? {read}", $"$z = null; {write}");
            names.Add(context.TypeAnnotations ? "$z: any" : "$z");
            taken.Add(zero);
        }
        var text = $"{{ get {Value}() {{ return {read}; }}, set {Value}($v) {{ {write} }} }}";
        return Widened(target, parameter, taken.Count == 0
            ? JsExpr.Opaque(text)
            : JsExpr.Call(JsExpr.Arrow(string.Join(", ", names), JsExpr.Opaque($"({text})")), taken), context);
    }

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
    /// parameter's type says of it, it is that after the call. A variable the call itself declares was never assigned, one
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
        return JsExpr.Group(JsExpr.Binary(JsExpr.Opaque($"{name} = {name}! as {TypeOf(parameter.Type, context)}"), ",", reference));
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
