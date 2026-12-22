using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// General strategy for method invocations (fallback).
/// Handles:
/// - Console.WriteLine -> console.log
/// - Math methods
/// - Dictionary methods (TryGetValue, ContainsKey)
/// - Service provider methods (GetService, GetRequiredService)
/// - General method calls
/// Note: String and List methods are handled by dedicated strategies in Primitives/
/// </summary>
public class InvocationStrategy : IExpressionIrStrategy
{
    public bool CanConvert(SyntaxNode node, ConversionContext context)
    {
        return node is InvocationExpressionSyntax;
    }

    /// <summary>
    /// The call itself, plus the unwrapping a call with `out`/`ref` arguments needs — see
    /// <see cref="OutParameters"/> for the shape and why it exists.
    /// </summary>
    public JsExpr ConvertIr(SyntaxNode node, ConversionContext context)
    {
        var invocation = (InvocationExpressionSyntax)node;
        var symbol = context.SemanticHelper.GetSymbol(invocation) as IMethodSymbol;
        // A record's own Deconstruct has no method on its twin (#2561). In `?.` binding shape it is a transit, which its
        // conditional access rebuilds.
        if (symbol is not null && DeconstructionPattern.IsTheCompilers(symbol) && !invocation.IsNullConditional())
            return Deconstructed(invocation, symbol, context);
        var byReference = ByReferenceArguments(invocation, context);
        // A method the compiler EMITS returns the object this unwraps, one of this build's and one of the SDK's own,
        // whose twins are emitted with the runtime: left out, `SheetReference.TryParse(text, …, out var range)` was
        // the object itself, which is always true, and `range` was never assigned (#2561). The platform's either has
        // a strategy of its own (higher priority, never reaching here) or is reported as untranslatable.
        // So does an extension over `this ref`, whose receiver is no argument of the call as it is written.
        var operation = context.SemanticHelper.GetOperation(invocation) as IInvocationOperation;
        var receiver = ReferenceReceiver(operation);
        var unwraps = (byReference.Count > 0 || receiver is not null) && symbol is { ContainingType: { } declaring }
            && (symbol.Locations.Any(location => location.IsInSource) || declaring.IsFramework());

        // A `ref` target counted from the end is read by the call and written back after it, through
        // ONE receiver and ONE position, as C# evaluates them: held in a temporary the enclosing
        // function declares, before the call, and read through it in the argument. Read again in its
        // own place, `Twice(ref Get()[^1])` ran `Get` twice (#1190). A temporary, not a function
        // around the call, so an `await` among the arguments stays the enclosing function's own.
        var throughTemporary = new Dictionary<ArgumentSyntax, (string Name, JsExpr Held)>();
        if (unwraps && context.Temporaries.CanBind)
        {
            foreach (var entry in byReference)
            {
                if (entry.IsOut || entry.Held is null) continue;
                var name = context.Temporaries.Fresh();
                context.Temporaries.Bind(name);
                throughTemporary[entry.Argument] = (name, entry.Held);
            }
        }
        var readThrough = throughTemporary.ToDictionary(pair => pair.Key, pair => JsExpr.Opaque(Place.ThroughHeld(pair.Value.Name)));
        var call = ConvertCall(invocation, context, readThrough);
        if (operation is not null) call = ValueCopies.Called(operation, invocation, call, readThrough, context);

        // A generic method builds its record where the type arguments are only known at run time, and the value
        // comes back unmarked to the code that knows them: the call's own type closes it (#687), and the type of
        // each value it hands back closes that one (#2683).
        JsExpr Closed(JsExpr value, ITypeSymbol open, ITypeSymbol bound)
        {
            if (!ObjectCreationStrategy.ContainsTypeParameter(open) || ObjectCreationStrategy.ClosureOf(bound) is not { } typeArguments)
                return value;
            context.UsedHelpers.Add(Eq.Import);
            return JsExpr.Call(JsExpr.Identifier(Eq.Closing), value, JsExpr.Literal($"'{typeArguments}'"));
        }

        if (!unwraps) return symbol is null ? call : Closed(call, symbol.OriginalDefinition.ReturnType, symbol.ReturnType);

        // An `out` target counted from the end is held before the call, as C# evaluates it: what it reads
        // is a template no value can be assigned to, and the receiver would run again after the call.
        var parts = new List<JsExpr>();
        // The value an out writes a member of is given its copy here, once the call has answered.
        var copies = new ValueCopies.WrittenBack();
        IArgumentOperation? Handed(ArgumentSyntax argument) => context.SemanticHelper.GetOperation(argument) as IArgumentOperation;
        string Copied(IArgumentOperation? handed) => handed is null
            ? ""
            : copies.Before(ValueCopies.HoldersOf(handed, context), handed.Parameter?.Type);
        string Given(IArgumentOperation? handed, string field) => handed?.Parameter is { } parameter
            ? JsExprWriter.Write(Closed(JsExpr.Callish($"$o.{field}"), parameter.OriginalDefinition.Type, parameter.Type))
            : $"$o.{field}";
        // A method that knows the parameter for a mutable value writes the caller's in place, so what it hands back is the
        // object the variable holds. One that does not, for a type parameter's, was handed a copy and gives another back.
        string Written(ExpressionSyntax target, IArgumentOperation? handed, string place, string field, bool isOut) =>
            isOut || handed?.Parameter?.OriginalDefinition.Type is ITypeParameterSymbol
                ? $"{Copied(handed)}{ValueCopies.Assigned(target, place, Given(handed, field), context)}, "
                : target is ThisExpressionSyntax ? "" : $"{Copied(handed)}{place} = {Given(handed, field)}, ";
        var assignments = byReference
            .Where(entry => entry.Target.Length > 0)
            .Select(entry =>
            {
                var handed = Handed(entry.Argument);
                if (throughTemporary.TryGetValue(entry.Argument, out var held))
                    return $"{Place.ThroughHeld(held.Name)} = {Given(handed, entry.Field)}, ";
                if (entry.Held is null) return Written(entry.Argument.Expression, handed, entry.Target, entry.Field, entry.IsOut);
                parts.Add(entry.Held);
                return $"{Place.ThroughHeld("{" + (parts.Count - 1) + "}")} = {Given(handed, entry.Field)}, ";
            })
            .ToList();
        // The variable an extension over `this ref` is called on, a number's or a type parameter's: a mutable value's is
        // written in place. C# hands it over first.
        if (receiver is { Parameter: { } self, Value.Syntax: ExpressionSyntax variable } && !ValueCopies.IsMutableValue(self.OriginalDefinition.Type))
        {
            if (!Reads(variable, context) || Place.HeldFor(variable, context) is not null)
                return JsExpr.Callish(context.Unhandled(invocation, "extension over 'this ref' called on a place that runs code. Read "
                    + "it into a variable, call the extension on that, and assign it back"));
            assignments.Insert(0, Written(variable, receiver, context.Converter.ConvertExpression(variable), self.Name.ToJsIdentifier(), isOut: false));
        }
        // A void extension that wrote its value in place has nothing to hand back.
        if (receiver is not null && assignments.Count == 0 && symbol is { ReturnsVoid: true }) return call;
        var answered = JsExprWriter.Write(symbol is null
            ? JsExpr.Callish("$o.$")
            : Closed(JsExpr.Callish("$o.$"), symbol.OriginalDefinition.ReturnType, symbol.ReturnType));
        string Unwrapped(string result) => $"($o => ({string.Concat(assignments)}{answered}))({result})";
        // Each temporary takes its receiver and position first, in the order the arguments are written.
        var holds = throughTemporary.Values.Select(held =>
        {
            parts.Add(held.Held);
            return $"{held.Name} = {{{parts.Count - 1}}}, ";
        }).ToList();
        if (parts.Count == 0) return JsExpr.Callish(Unwrapped(JsExprWriter.Write(call)));
        parts.Add(call);
        var unwrapped = Unwrapped("{" + (parts.Count - 1) + "}");
        return JsExpr.Template(holds.Count == 0 ? unwrapped : $"({string.Concat(holds)}{unwrapped})", parts);
    }

    /// <summary>What <paramref name="operation"/>, a call of an extension over <c>this ref</c> written on its receiver, hands it
    /// over by reference; null for any other call.</summary>
    private static IArgumentOperation? ReferenceReceiver(IInvocationOperation? operation) =>
        operation is { TargetMethod: { IsExtensionMethod: true } method }
            ? operation.Arguments.FirstOrDefault(argument => argument.Syntax is not ArgumentSyntax
                && argument.Parameter is { Ordinal: 0, RefKind: RefKind.Ref } && method.Parameters.Length > 0)
            : null;

    /// <summary>
    /// An explicit call of a record's own <c>Deconstruct</c>, which the C# compiler writes and the twin does not carry: it
    /// reads the members the method hands out, off the record it is called on, or off <c>this</c> where it is written bare
    /// or on <c>base</c>, which is this same object. C# takes the record first and then each place an out names, in the
    /// order they are written, so all of them are arguments here, and only then does the method read its parts and assign
    /// them, in the record's order whatever order names them: <c>p.Deconstruct(Y: out xs[i++], X: out xs[i++])</c> is
    /// <c>(($o, $p1, $p2, $p3, $p4) => ($p3[$p4] = $o.x, $p1[$p2] = $o.y))(p, xs, i++, xs, i++)</c>. A discarded part is
    /// read too, since its getter runs. The fences ask what they ask of any call, and of each member the call reads, which
    /// the source does not name.
    /// </summary>
    private static JsExpr Deconstructed(InvocationExpressionSyntax invocation, IMethodSymbol deconstruct, ConversionContext context)
    {
        ReportIfUntranslatable(deconstruct, deconstruct.Name, invocation, context);
        List<JsExpr> taken = [];
        List<string> names = [];
        string Taken(JsExpr part)
        {
            if (JsExprWriter.IsFixed(part)) return JsExprWriter.Write(part);
            taken.Add(part);
            names.Add($"$p{names.Count(name => name != "$o") + 1}");
            return names[^1];
        }
        // A struct is called where it is kept, which a place or an earlier part can have written by the time a part is read
        // (#2685): its variable is read then, by its own place. A record class, and a value no variable holds, is taken first.
        string record;
        if (invocation.Expression is MemberAccessExpressionSyntax { Expression: not BaseExpressionSyntax } access)
        {
            if (ValueCopies.IsVariable(access.Expression, context)) record = OutArgument.Place(access.Expression, context, Taken, holders: null);
            else
            {
                taken.Add(context.Converter.ConvertIr(access.Expression));
                names.Add(record = "$o");
            }
        }
        else
        {
            taken.Add(JsExpr.This);
            names.Add(record = "$o");
        }
        var places = new (ArgumentSyntax Argument, string Target, List<ValueCopies.Holder> Holders)[deconstruct.Parameters.Length];
        foreach (var argument in invocation.ArgumentList.Arguments)
        {
            var holders = new List<ValueCopies.Holder>();
            places[PartOf(deconstruct, argument).Ordinal] = (argument, OutArgument.IsDiscard(argument, context)
                ? ""
                : OutArgument.Place(argument, context, Taken, holders), holders);
        }
        // The value a part is written into is given its copy here, by the places taken.
        var copies = new ValueCopies.WrittenBack();
        string Copied(IParameterSymbol part) => copies.Before(
            ValueCopies.WritesACopy(places[part.Ordinal].Argument.Expression, context) ? places[part.Ordinal].Holders : [],
            places[part.Ordinal].Target.Length > 0 ? part.Type : null);
        var assigned = deconstruct.Parameters.Select(part =>
        {
            DeconstructionPattern.PartMember(deconstruct, part)?.ReportIfHostOnly(invocation, context);
            var (argument, target, _) = places[part.Ordinal];
            var read = $"{record}.{part.Name.ToCamelCase()}";
            return $"{Copied(part)}{(target.Length == 0 ? read : ValueCopies.Assigned(argument.Expression, target, read, context))}";
        }).ToList();
        if (taken.Count == 0) return JsExpr.Callish($"({string.Join(", ", assigned)})");
        return JsExpr.Call(JsExpr.Arrow(string.Join(", ", names), JsExpr.Opaque($"({string.Join(", ", assigned)})")), taken);
    }

    /// <summary>The part of a record's own <c>Deconstruct</c> that <paramref name="argument"/> takes: the one it names,
    /// or the one at its place in the list.</summary>
    private static IParameterSymbol PartOf(IMethodSymbol deconstruct, ArgumentSyntax argument) =>
        argument.NameColon?.Name.Identifier.ValueText is { } name
            ? deconstruct.Parameters.First(part => part.Name == name)
            : deconstruct.Parameters[((ArgumentListSyntax)argument.Parent!).Arguments.IndexOf(argument)];

    /// <summary>Each `out`/`ref` argument: what it assigns to, and the field of the result object it
    /// takes that from (the callee's parameter name). `out _` discards, so it has no target.</summary>
    private static List<(ArgumentSyntax Argument, string Target, string Field, bool IsOut, JsExpr? Held)> ByReferenceArguments(
        InvocationExpressionSyntax invocation, ConversionContext context)
    {
        var result = new List<(ArgumentSyntax, string, string, bool, JsExpr?)>();
        // The arguments held before the call, which are taken there in the order they are written.
        var heldBefore = new HashSet<int>();
        var symbol = context.SemanticHelper.GetSymbol(invocation) as IMethodSymbol;
        var arguments = invocation.ArgumentList.Arguments;
        for (var index = 0; index < arguments.Count; index++)
        {
            var argument = arguments[index];
            var isOut = argument.RefOrOutKeyword.IsKind(SyntaxKind.OutKeyword);
            if (!isOut && !argument.RefOrOutKeyword.IsKind(SyntaxKind.RefKeyword)) continue;

            var target = argument.Expression switch
            {
                DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax single }
                    => single.Identifier.ValueText.ToJsIdentifier(),
                // A discard, written either way: `out int _` carries a type, plain `out _` does not.
                DeclarationExpressionSyntax => "",
                _ when OutArgument.IsDiscard(argument, context) => "",
                var expression => context.Converter.ConvertExpression(expression),
            };
            var field = argument.NameColon is { } named
                ? named.Name.Identifier.ValueText.ToJsIdentifier()
                : symbol is not null && index < symbol.Parameters.Length
                    ? symbol.Parameters[index].Name.ToJsIdentifier()
                    : $"$out{index}";
            var held = Place.HeldFor(argument.Expression, context);
            if (held is not null && !HeldInItsPlace(invocation, index, heldBefore, context))
            {
                context.Unhandled(argument, "out or ref argument counted from the end, after an argument or a receiver that "
                    + "runs code: its element is taken before the call. Assign the element after the call");
            }
            // An array's element counted from the start whose receiver or position runs code is held the same
            // way where holding it keeps C#'s order: read again for the write-back, `ref Get()[0]` ran `Get`
            // twice and `ref a[i++]` stepped twice and wrote the next element (#1190).
            held ??= HeldInItsPlace(invocation, index, heldBefore, context) ? HeldElement(argument.Expression, context) : null;
            if (held is not null) heldBefore.Add(index);
            result.Add((argument, target, field, isOut, held));
        }
        return result;
    }

    /// <summary>
    /// Whether holding the element of the argument at <paramref name="index"/> before the call takes it
    /// where C# takes it, after the call's receiver and the arguments written before it. It does when
    /// those run no code, or are held before the call themselves (<paramref name="heldBefore"/>), and when
    /// the element's own receiver and offset run none either or nothing they run can reach them: a name
    /// read ahead of a call could be changed by it. A property runs code.
    /// </summary>
    private static bool HeldInItsPlace(InvocationExpressionSyntax invocation, int index, IReadOnlySet<int> heldBefore,
        ConversionContext context)
    {
        bool Reads(ExpressionSyntax expression) => InvocationStrategy.Reads(expression, context);
        static bool Fixed(ExpressionSyntax expression) => expression is ThisExpressionSyntax or BaseExpressionSyntax or LiteralExpressionSyntax;

        // An argument held before the call is taken there, before this one, as C# takes it: it reorders nothing.
        var before = invocation.ArgumentList.Arguments.Take(index)
            .Where((_, position) => !heldBefore.Contains(position))
            .Select(argument => argument.Expression).ToList();
        if (invocation.Expression is MemberAccessExpressionSyntax call) before.Insert(0, call.Expression);
        return before.All(Reads) && (Reads(invocation.ArgumentList.Arguments[index].Expression) || before.All(Fixed));
    }

    /// <summary>Whether reading <paramref name="expression"/> runs no code: a local, a field, <c>this</c>, a
    /// literal, and an element or a position made of those. A property runs code.</summary>
    private static bool Reads(ExpressionSyntax expression, ConversionContext context) => expression switch
    {
        ThisExpressionSyntax or BaseExpressionSyntax or LiteralExpressionSyntax => true,
        IdentifierNameSyntax name => context.SemanticHelper.GetSymbol(name) is not IPropertySymbol,
        MemberAccessExpressionSyntax member => context.SemanticHelper.GetSymbol(member) is not IPropertySymbol && Reads(member.Expression, context),
        PrefixUnaryExpressionSyntax hat when hat.IsKind(SyntaxKind.IndexExpression) => Reads(hat.Operand, context),
        ElementAccessExpressionSyntax { ArgumentList.Arguments: [var key] } access => Reads(access.Expression, context) && Reads(key.Expression, context),
        ParenthesizedExpressionSyntax parenthesized => Reads(parenthesized.Expression, context),
        _ => false,
    };

    /// <summary>
    /// The receiver and the position of an array's element counted from the start, as one value taken before
    /// the call (<c>[receiver, position]</c>, which <see cref="Place.ThroughHeld"/> reads and writes through),
    /// where either runs code; null where both are plain reads, which read again name the same element.
    /// </summary>
    private static JsExpr? HeldElement(ExpressionSyntax target, ConversionContext context)
    {
        while (target is ParenthesizedExpressionSyntax parenthesized) target = parenthesized.Expression;
        if (target is not ElementAccessExpressionSyntax { ArgumentList.Arguments: [var key] } access
            || key.Expression is PrefixUnaryExpressionSyntax hat && hat.IsKind(SyntaxKind.IndexExpression)
            || context.SemanticHelper.GetType(access.Expression) is not IArrayTypeSymbol { Rank: 1 }
            || context.SemanticHelper.GetType(key.Expression)?.SpecialType != SpecialType.System_Int32
            || Reads(access.Expression, context) && Reads(key.Expression, context))
            return null;
        return JsExpr.Array([context.Converter.ConvertIr(access.Expression), context.Converter.ConvertIr(key.Expression)]);
    }

    /// <param name="invocation">The call.</param>
    /// <param name="context">The conversion's context.</param>
    /// <param name="replaced">An argument whose value is already held, by what reads it instead of its
    /// own conversion: a `ref` place read through its temporary.</param>
    private JsExpr ConvertCall(InvocationExpressionSyntax invocation, ConversionContext context,
        IReadOnlyDictionary<ArgumentSyntax, JsExpr> replaced)
    {
        var methodExpression = invocation.Expression;
        var methodName = methodExpression.ToString();

        if (methodExpression is MemberAccessExpressionSyntax memberAccess)
        {
            methodName = memberAccess.Name.Identifier.ValueText;
        }
        // `a?.M(x)` — the member is a BINDING, and `.M` (dot included) as the name is what used to
        // leak a leading dot into the fallback's output. The conditional-access strategy owns the
        // guard and the receiver; the fallback only names the call.
        else if (methodExpression is MemberBindingExpressionSyntax methodBinding)
        {
            methodName = methodBinding.Name.Identifier.ValueText;
        }

        // 2. Semantic Resolution (needed BEFORE argument conversion — named arguments reorder
        // against the resolved signature).
        var symbol = context.SemanticHelper.GetSymbol(invocation) as IMethodSymbol;

        // 1. Resolve Arguments — as IR, so the writer fences each for argument position and the
        // author's redundant parentheses around one go the way they go everywhere else.
        // Each written argument by its index in the list written, an `out` one as nothing: `out` is not
        // passed IN, it comes back in the result object. `ref` is read before it is written, so it stays
        // an argument as well as a field of the result.
        var written = new List<JsExpr>();
        foreach (var arg in invocation.ArgumentList.Arguments)
        {
            // A `params` parameter that is a REST parameter on the other side makes the two C# call forms
            // diverge: `Count("a", "b")` already lines up, and a collection handed whole,
            // `Count(names)`, would arrive as ONE element, so it spreads (BoundArguments.Convert). One that
            // is the array it is takes the first form packed, below (BoundArguments.Packed).
            written.Add(arg.RefOrOutKeyword.IsKind(SyntaxKind.OutKeyword) ? JsExpr.Identifier("undefined")
                : replaced.TryGetValue(arg, out var held) ? held
                : arg.Expression is DeclarationExpressionSyntax declaration
                    ? JsExpr.Identifier(declaration.Designation.ToString().ToJsIdentifier())
                    : BoundArguments.Convert(arg, context));
        }
        var argsList = written.Where((_, index) => !invocation.ArgumentList.Arguments[index].RefOrOutKeyword.IsKind(SyntaxKind.OutKeyword)).ToList();

        // NAMED arguments bind by NAME in C# but JS only has positions: reorder into the
        // signature's slots, filling skipped parameters from their defaults — otherwise
        // `Primary(label, compact: true)` lands `true` in the `leading` slot (an 8px ghost
        // icon and the wrong size, found on the header CTA).
        // A positional argument's place is its LIST position (`Column(gap: Space.S3, [children])`),
        // and the elements a call lists for a params parameter all go to that one (BoundArguments.InPlaces).
        // An `out` parameter takes no place: the twin's signature has none for it. Each argument is
        // evaluated in the order it is written, as C# evaluates it (#1071).
        if (symbol != null && invocation.ArgumentList.Arguments.Any(a => a.NameColon != null))
        {
            var places = BoundArguments.InPlaces(invocation.ArgumentList.Arguments, symbol);
            var lastSet = Array.FindLastIndex(places, place => place != null);
            var slots = new List<(int Written, JsExpr? Own)>();
            for (var i = 0; i <= lastSet; i++)
            {
                if (symbol.Parameters[i].RefKind == RefKind.Out) continue;
                if (places[i] is { } supplied) slots.AddRange(supplied.Select(index => (index, (JsExpr?)null)));
                else slots.Add((-1, JsExpr.Opaque(ObjectCreationStrategy.DefaultLiteralFor(symbol.Parameters[i], context))));
            }
            argsList = BoundArguments.PassedAsWritten(invocation.ArgumentList.Arguments, written, slots, replaced.Keys.ToHashSet(), context);
        }
        var argIrs = BoundArguments.Packed(invocation, argsList, symbol, context);
        // The same arguments as text, for the template branches that splice them.
        var args = string.Join(", ", argIrs.Select(a => JsExprWriter.WriteIn(a, JsPrecedence.Assignment)));

        // 4. General Method Call (Fallback)
        if (methodExpression is MemberAccessExpressionSyntax genAccess)
        {
            // A method of a static class that crosses as functions is the call of its function (#2196), which the
            // class it was written on is not part of: nothing of the class is named, so nothing of it is imported.
            if (symbol is { ReducedFrom: null } && symbol.HasFunction(context))
            {
                ReportIfUntranslatable(symbol, methodName, invocation, context);
                return JsExpr.Call(symbol.Reach(context), argIrs);
            }
            var callerIr = context.Converter.ConvertIr(genAccess.Expression);
            var caller = JsExprWriter.WriteIn(callerIr, JsPrecedence.Call);

            // `handler.Invoke(x)` CALLS the delegate, which is `handler(x)` on the other side. Only a
            // delegate's Invoke: a method of that name on a class is a method like any other, and the
            // code engine's `Completion.Invoke()` went out as a call of the object it lives on, which
            // has no call signature (#296). The name decides only where the model cannot be asked.
            if (methodName == "Invoke"
                && (symbol is { MethodKind: MethodKind.DelegateInvoke } || (symbol is null && context.CanGuess(invocation))))
            {
                var proven = ProvenNotNull(context.SemanticHelper.GetSymbol(genAccess.Expression), genAccess.Expression, context);
                return JsExpr.Call(proven.Length == 0 ? callerIr : JsExpr.Callish(caller + proven), argIrs);
            }

            // A VALUE THE BROWSER HOLDS AS DATA (`[TwinIsData]`, `Color`) carries no methods: an
            // instance method goes to the companion of its type's name with the value first,
            // `Color.withOpacity(value, 0.8)`, the shape an extension member goes home in below.
            if (symbol is { IsStatic: false, MethodKind: MethodKind.Ordinary, ContainingType: { } dataType }
                && dataType.TwinIsData())
            {
                dataType.RegisterIntroduced(context);
                var valueFirst = string.IsNullOrEmpty(args) ? caller : $"{caller}, {args}";
                return JsExpr.Callish($"{dataType.Name}.{methodName.ToCamelCase()}({valueFirst})");
            }

            if (Extension(symbol, methodName, callerIr, argIrs, invocation, context) is { } extension)
                return extension;

            ReportIfUntranslatable(symbol, methodName, invocation, context);
            // The member called is named as the member it binds: a delegate FIELD in its slot, which
            // moves a case apart from a method (#396), so `other.check(n)` beside `Check(int)` called the
            // method, and a method by the name it holds on its twin, which one that hides a member holds
            // of its own, so a call bound to the hidden one keeps reaching it (#563).
            var called = context.SemanticHelper.GetSymbol(genAccess.Name) is IFieldSymbol calledField
                ? calledField.TwinSlot()
                : TwinMethodName.Of(symbol, methodName);
            return JsExpr.Call(JsExpr.Member(callerIr, called), argIrs);
        }

        // Invoking a DELEGATE VALUE by bare name (`configure(node)`, `OnSelect(i)`): the invocation
        // symbol is the delegate's Invoke, so resolve what the NAME binds to. A parameter/local is
        // a plain callable in scope — spelled as its binding is (ToJsIdentifier: no casing rule,
        // only the escape off and a reserved word renamed, so `@default()` calls `default$`);
        // a delegate-typed MEMBER is `this.<camel>(…)` like every other member access.
        if (symbol is { MethodKind: MethodKind.DelegateInvoke }
            && methodExpression is IdentifierNameSyntax delegateIdentifier)
        {
            var delegateTarget = context.SemanticHelper.GetSymbol(delegateIdentifier);
            // …but a PRIMARY-CONSTRUCTOR parameter is neither: Roslyn models it as a parameter and
            // it behaves like an instance field, so emitting it bare compiles and then throws a
            // ReferenceError the moment the callback runs — long after the page looked fine.
            // The binding's name is the one its declaration took, the JS-identifier rename
            // included: the source text called `Func<int> package` as `package()`, which a module
            // refuses as a reserved word, beside the `package$` it had declared.
            if (delegateTarget.IsInScopeBinding())
                return JsExpr.Call(JsExpr.Identifier(delegateIdentifier.Identifier.ValueText.ToJsIdentifier()), argIrs);
            // A delegate FIELD is called in its slot, which moves a case apart from a method (#396):
            // `check(n)` inside `Check(int n)` called the method itself, and never returned.
            return JsExpr.Call(
                JsExpr.Callish($"this.{delegateIdentifier.MemberSlot(context)}{ProvenNotNull(delegateTarget, delegateIdentifier, context)}"), argIrs);
        }

        // A delegate VALUE reached any other way (`handlers[0](x)`, `Make()(x)`, `(f)(x)`) is called
        // as the value its expression gives. It fell to the member rule below and was read off
        // `this`: `fs[0]()` over a local list was `this.fs[0]()` (#477).
        if (symbol is { MethodKind: MethodKind.DelegateInvoke }
            && methodExpression is not (IdentifierNameSyntax or MemberAccessExpressionSyntax or MemberBindingExpressionSyntax))
            return JsExpr.Call(context.Converter.ConvertIr(methodExpression), argIrs);

        // Direct invocation (Function() -> function())
        bool needsThis = false;

        // A STATIC method reached unqualified is a sibling on the enclosing type (or a `using static`
        // import) — it compiles to a class static, so it must be called THROUGH the class:
        // `DashboardView.thousands(...)`, never bare `thousands(...)` (undefined at runtime) nor
        // `this.thousands(...)`. Local functions are excluded (they are plain in-scope functions).
        if (symbol != null && symbol.IsStatic
            && symbol.MethodKind != MethodKind.LocalFunction
            && symbol.ContainingType != null)
        {
            // The declaring class never appears in the SOURCE (the call is unqualified), so the
            // syntax-walking import collector cannot see it — register the name we introduce, in
            // the bucket its NAMESPACE decides. The declarative factory surface lives in the
            // shared library, so `UI.column(…)` must import UI from the runtime.
            var declaring = symbol.ContainingType;
            // `using static …FaceName;` then a bare `Usable(...)` names the same symbol a qualified
            // call does, and this branch returns before the fence below ever runs. Refused, the call
            // is written as nothing more: `Exists(p)` under `using static System.IO.File` was told
            // again as untranslatable (EQ2004) by the platform branch below (#816).
            if (symbol.ReportIfHostOnly(invocation, context)) return JsExpr.Literal("undefined");
            // A .NET type's method reached bare goes where its qualified spelling goes (#556), and one
            // that spelling does not translate either has no translation: the class-static rule below
            // is for the types the transpiler EMITS (#485).
            if (symbol.AsQualified(invocation, context) is { } qualified) return qualified;
            if (symbol.ReportIfPlatformReachedBare(invocation, context))
                return JsExpr.Literal("undefined");
            // A nested type whose owner never crosses has no twin to call (EQ2010).
            if (declaring.ReportIfKeptOut(invocation, context)) return JsExpr.Literal("undefined");
            // A method of a static class that crosses as functions is its function (#2196).
            if (symbol.Function(context) is { } function) return JsExpr.Call(function, argIrs);
            // One name for the import and the call (#584): a nested type's twin, or the name a top-level
            // type and a hand-written runtime twin keep. From the runtime where the SYMBOL says so, its
            // owners included: read from the namespace alone, a nested type of a [RuntimeProvided] owner
            // in an app's namespace was imported as a module of the app's, which nothing writes (found
            // by Copilot's third review of #708).
            if (declaring.IsRuntimeProvided())
                context.UsedRuntimeTypes.Add(declaring.TwinReference());
            else
                context.UsedAppTypes.Add(declaring.TwinReference());
            // By the name the bound method holds on its twin (#563), on its closed type's statics where the
            // class keeps them per closure (#1855).
            var home = ClosedStatics.Home(declaring, invocation, context) ?? StaticHome(declaring, context);
            return JsExpr.Call(JsExpr.Member(home, TwinMethodName.Of(symbol, methodName)), argIrs);
        }

        // STANDALONE factory calls (no semantic model — the playground's mode): nothing can RESOLVE
        // `Column(...)` to the declarative surface, but the SOURCE names it — a
        // `using static …eQuantic.UI.Components.UI;` directive, a Capitalized call, and an
        // enclosing type that declares no such member can only be the factory class. Emit it
        // through the class exactly as the semantic path does, and register the introduced name
        // for the import scanner (the standalone fallback routes it to the runtime).
        if (symbol == null && methodExpression is IdentifierNameSyntax
            && methodName.Length > 0 && char.IsUpper(methodName[0])
            && !RuntimeProvidedTypeScanner.ComponentModelMemberNames.Contains(methodName)
            && HasFactoryUsingStatic(invocation)
            && !EnclosingTypeDeclares(invocation, methodName))
        {
            // The SDK's factory class crosses as one function per factory (#2196): the function this call reaches.
            var factory = TwinName.OfNested("UI", methodName.ToCamelCase());
            context.UsedRuntimeTypes.Add(factory);
            return JsExpr.Call(JsExpr.Identifier(factory), argIrs);
        }

        // Use semantic resolution if available. Local functions are NOT members of `this` even
        // though they have a containing type — they compile to a plain `function` in the same scope.
        if (symbol != null && !symbol.IsStatic && symbol.MethodKind != MethodKind.LocalFunction)
        {
            if (symbol.ContainingType != null)
            {
                needsThis = true;
            }
        }
        
        // With no model to ask, a bare call can still be a local function a block around it
        // declares, which C# finds before any member: called by its declaration's name
        // (LocalFunctionName), not guessed a member nor camel-cased by hand.
        if (symbol == null && methodExpression is SimpleNameSyntax bareName
            && LocalFunctionName.InScope(invocation, bareName.Identifier.ValueText) is { } local)
            return JsExpr.Call(JsExpr.Identifier(LocalFunctionName.Of(local, context)), argIrs);

        // Heuristic fallback
        if (!needsThis && !string.IsNullOrEmpty(context.CurrentClassName))
        {
            if (char.IsUpper(methodName[0]) && symbol == null)
            {
                 needsThis = true;
            }
        }

        if (needsThis)
        {
            // A call still in `?.` BINDING shape is a transit, never a translation: the
            // conditional-access strategy rebuilds guarded chains on a `$r` placeholder before any
            // strategy translates them, so a binding-shaped call only passes through here on the
            // way to its own lowering. Reporting on such a transit once poisoned real builds —
            // `_tick?.Dispose()` raised EQ2004 while the shipped translation was fine.
            if (!invocation.IsNullConditional())
                ReportIfUntranslatable(symbol, methodName, invocation, context);
            return JsExpr.Call(JsExpr.ThisMember(TwinMethodName.Of(symbol, methodName)), argIrs);
        }

        ReportIfUntranslatable(symbol, methodName, invocation, context);
        // A local function is called by the name its declaration took (LocalFunctionName). Cased
        // here alone, a `Delete` was called as `delete()` beside the renamed name it declared.
        if (symbol is { MethodKind: MethodKind.LocalFunction })
            return JsExpr.Call(JsExpr.Identifier(LocalFunctionName.Of(symbol)), argIrs);
        return JsExpr.Call(JsExpr.Identifier(methodName.ToCamelCase()), argIrs);
    }

    /// <summary>
    /// A call to an EXTENSION method in reduced form, or to a C# 14 extension block's member, as every
    /// call to one lowers: its home's static, with the receiver first (<see cref="ExtensionHome"/>).
    /// Null for a method that is neither. ONE lowering, which an object initializer's element shares
    /// when the bound tree binds its <c>Add</c> to an extension (<c>Tags = { 1, 2 }</c> over
    /// <c>Add(this List&lt;string&gt;, int)</c>), with its fences and the import of the home it introduces.
    /// </summary>
    /// <param name="symbol">The method the call binds.</param>
    /// <param name="methodName">Its name as the call writes it.</param>
    /// <param name="receiver">What the call is made on, converted.</param>
    /// <param name="arguments">The call's arguments, converted, in the order the method takes them.</param>
    /// <param name="at">Where a refusal is reported.</param>
    /// <param name="context">The conversion.</param>
    internal static JsExpr? Extension(IMethodSymbol? symbol, string methodName, JsExpr receiver,
        IReadOnlyList<JsExpr> arguments, SyntaxNode at, ConversionContext context)
    {
        if (ExtensionHome(symbol, at, context) is not { } extension)
        {
            // A framework home the runtime does not export keeps the reduced form it always had.
            return symbol is { IsExtensionMethod: true, ReducedFrom: not null, ContainingType: not null }
                ? JsExpr.Call(JsExpr.Member(receiver, methodName.ToCamelCase()), arguments)
                : null;
        }
        // The home of a reduced extension that crosses as functions has no class to call it on: the function takes
        // the receiver first (#2196).
        if (symbol?.ReducedFrom is { } reduced && reduced.HasFunction(context))
            return JsExpr.Call(reduced.Reach(context), extension.TakesReceiver ? [receiver, .. arguments] : arguments);
        return JsExpr.Call(JsExpr.Member(JsExpr.Identifier(extension.Home.TwinReference()), methodName.ToCamelCase()),
            extension.TakesReceiver ? [receiver, .. arguments] : arguments);
    }

    /// <summary>
    /// Where a member of an extension lives in JavaScript, which has no extensions: the static home a
    /// call to it goes to, and whether that static takes the receiver first. Null for a method that is
    /// neither a reduced extension method nor an extension block's member, for a host-only home, which
    /// is refused (EQ2010), and for any other framework home the runtime does not export, whose member
    /// stays on the receiver. A call and a method group
    /// (<c>Func&lt;string&gt; f = s.Twice</c>) go where this says, so the fences and the import of the
    /// home it introduces are here.
    /// </summary>
    /// <param name="symbol">The method a call or a method group binds.</param>
    /// <param name="at">Where a refusal is reported.</param>
    /// <param name="context">The conversion.</param>
    internal static (INamedTypeSymbol Home, bool TakesReceiver)? ExtensionHome(IMethodSymbol? symbol,
        SyntaxNode at, ConversionContext context)
    {
        // EXTENSION METHOD in reduced form (`node.Also(x => …)`): JS has no extensions, so the
        // call goes back to its static home with the receiver as the first argument —
        // `NodeExtensions.also(node, x => …)`. The declaring static class is emitted as its own
        // module by the app-type pipeline, and the qualified name here is what makes the
        // import scanner pick it up. BCL extensions (LINQ et al.) never reach this branch —
        // their dedicated strategies run at higher priority.
        if (symbol is { IsExtensionMethod: true, ReducedFrom: not null, ContainingType: not null })
        {
            // An extension over the RUNTIME VOCABULARY goes home too — but only when the runtime
            // SAYS it provides the home, which is what [RuntimeProvided] declares and what its
            // own doc requires ("the TS export must carry the SAME name"). `Centered` used to
            // survive as a reduced form on the reasoning that the runtime carries the behaviour
            // as an instance method; it did, because the runtime mirrored it there FOR this
            // lowering, and that mirror is what made `centered` a member of every component for
            // a primary-constructor parameter to shadow (#245).
            //
            // The namespace alone is not enough to decide it. `eQuantic.UI.Primitives` routes
            // to the runtime IMPLICITLY, and the namespace holds types the runtime deliberately
            // does not export: `LayoutTransparency` among them, the question a realizer asks of
            // a wrapper and a page never does. Sending its member home would import a name the
            // bundle has no export for, which fails the whole module at load rather than at the
            // call. A home the vocabulary keeps on the host says so with [ServerOnly] and is
            // refused below. A home the runtime exports says so with an attribute and goes home.
            // Any other home keeps the reduced form it always had.
            var declaredHere = symbol.ContainingType.Locations.Any(location => location.IsInSource);

            // A HOST-ONLY home is named by the reduced call as surely as by a qualified one:
            // `wrapper.IsLayoutTransparent()` IS `LayoutTransparency.IsLayoutTransparent(wrapper)`,
            // and the receiver is its first argument, not a type the member was reached through.
            // So the fence asks about the home's own static, with no receiver to look through:
            // asked with the receiver, a `Curve`, a `TypeStyle` or a `Text`, it saw a type that
            // crosses and waved the call on. This was the way of naming a host-only symbol the
            // fence did not count, and `curve.Ease(t)`, while its home was host-only, stayed on
            // the receiver as `curve.ease(t)`, built with no diagnostic and threw in the
            // browser (#518). A method group goes where a call goes, so it is refused here
            // too. It is asked FIRST, and on its own, so the verdict below still stands for every
            // home it lets through: `client.GetFromJsonAsync(url)` is HTTP networking (EQ2103),
            // where it was told as an extension with no translation (#816).
            if (symbol.ReducedFrom.ReportIfHostOnly(at, context)) return null;

            // An extension declared OUTSIDE this compilation has no module to go home to:
            // emitting `MemoryExtensions.startsWith(...)` names a class the bundle never
            // contains, and the failure surfaces as a bare "is not defined" in the browser.
            // This stays the first VERDICT: it is the one `BclSurfaceAuditTests` records for the
            // BCL's own extensions, and reordering it around the clause below silently turned
            // `Enumerable.Index` and `Enumerable.Shuffle` from fenced into emitted. Measured.
            if (!declaredHere && !symbol.ContainingType.IsFramework())
            {
                // A method GROUP (`Func<bool> any = list.Any`) reports at its member access, and what
                // its developer writes instead is the lambda that calls it: a strategy translates the
                // call where one exists, and nothing can translate a bare function value.
                context.Report(at, ConversionSeverity.Error, "EQ2004",
                    $"'{symbol.ContainingType.ToDisplayString()}.{symbol.Name}' is an extension "
                    + "method with no JavaScript translation — the class that declares it is not "
                    + "part of this compilation, so nothing emits it. "
                    + (at is MemberAccessExpressionSyntax
                        ? "A method group over it has nothing to bind in the browser: write the lambda "
                          + "that calls it, which is translated as the call is."
                        : "Use an instance member, or add a strategy for it."));
            }
            // A FRAMEWORK home the runtime does not EXPORT keeps the reduced form it always
            // had, and only an ATTRIBUTE can answer that. Two say the runtime exports it:
            // [RuntimeProvided], a twin the runtime holds under the home's own name, and
            // [TwinIsTranspiled], a twin transpiled from the home's C# with the runtime, which for
            // a static class that crosses as functions is one function per method
            // (`CurveEvaluator$ease`, which a simulation and a page reach alike, #1559). Asked
            // without the second, `curve.Ease(t)` stayed `curve.ease(t)` once its home crossed: a
            // twin that failed tsc, and a page that would throw at the call. The namespace cannot
            // answer it: `LayoutTransparency` sits in `eQuantic.UI.Primitives` and the runtime
            // exports no twin for it, so asking `IsRuntimeProvided()` here, which is the broader
            // namespace-or-attribute rule the IMPORT routing uses, sent such a home's member home
            // and imported a name the bundle has not. Measured on `CurveEvaluator` before it was
            // marked host-only (#518): the case written for it failed on
            // `import { Curve, CurveEvaluator }`.
            //
            // The two questions are genuinely different, which is why the predicates are. This
            // one is "does the runtime export a home under this name", answered by the
            // attributes' own contracts. `RegisterIntroduced` answers "given that we emitted a
            // qualified call, where does its import come from", and there the namespace counts
            // too — a home the attribute marks must reach `UsedRuntimeTypes` whatever namespace
            // it lives in, which is the half that was missing.
            else if (!declaredHere && !symbol.ContainingType.TwinIsTranspiled()
                     && !symbol.ContainingType.GetAttributes()
                         .Any(a => a.AttributeClass?.Name == "RuntimeProvidedAttribute"))
            {
                return null;
            }
            // A home of source the build writes no module for is refused where the call names it:
            // `"x".Sealed()` over the app's own [ServerOnly] `Seal` was written as `Seal.sealed('x')`,
            // a class nothing wrote (#823).
            if (symbol.ContainingType.ReportIfKeptOut(at, context)) return null;
            // The declaring class never appears in the SOURCE (the call is reduced), so the
            // syntax-walking import collector can't see it — register the name we introduced,
            // in the bucket its namespace decides (runtime-provided or app-level).
            symbol.ContainingType.RegisterIntroduced(context);
            return (symbol.ContainingType, true);
        }

        // C# 14 extension-BLOCK method (`extension(T receiver) { … }`): the emitter lowers it
        // to a static on the declaring class with the receiver first, and the call follows it
        // there. A STATIC extension member (receiver-type-only block) takes no receiver.
        if (symbol.ExtensionBlockHome() is { } extensionHome)
        {
            // The member first, as a reduced extension's own static is asked above: no twin holds a
            // [ServerOnly] one, and the call went home to `Exts.shout('x')`, a static nothing wrote
            // (Copilot's review of #944).
            if (symbol!.ReportIfHostOnly(at, context)) return null;
            if (extensionHome.ReportIfKeptOut(at, context)) return null;
            extensionHome.RegisterIntroduced(context);
            return (extensionHome, !symbol!.IsStatic);
        }
        return null;
    }

    /// <summary>
    /// The fallback has reached a call the compiler has NO translation for. Emitting
    /// <c>Enumerable.range(…)</c> and hoping is how a page dies in the browser with
    /// "Enumerable is not defined" — long after the file and line that caused it stopped existing.
    /// This puts that failure back at build time.
    /// <para>
    /// A call is translatable when the compiler can SEE its declaration: anything the app declares
    /// becomes a module, so it stays silent. So does the framework, whose twins the runtime ships,
    /// and a delegate invocation, which is just a call. What is left is a method that arrives as
    /// metadata from somewhere the browser will never have — and that is the error.
    /// </para>
    /// </summary>
    private static void ReportIfUntranslatable(IMethodSymbol? symbol, string methodName, SyntaxNode node,
        ConversionContext context)
    {
        if (symbol is null)
        {
            // An AUTHORITATIVE model knows this node and could not bind it. That is never a
            // translation target — it is a missing reference or code that does not compile — and
            // the camelCase guess the caller is about to emit is exactly how a missing ref once
            // shipped `List.Add` as a JavaScript `.add` that died in the browser. Guessing stays
            // legal where it is honest (see ConversionContext.CanGuess): snippet mode, rewritten
            // nodes, and hosts that never promised a complete model.
            if (!context.CanGuess(node))
            {
                context.Report(node, ConversionSeverity.Error, "EQ2006",
                    $"'{methodName}' does not bind in the compiler's semantic model, so any translation "
                    + "would be a guess. Either this code does not compile, or the compiler is missing "
                    + "references/generated sources — the SDK passes them via --refs/--generated; a "
                    + "custom host must do the same.");
            }
            return;
        }
        // Calling a delegate IS a call — `OnChanged(value)` needs no translation.
        if (symbol.MethodKind is MethodKind.DelegateInvoke or MethodKind.LocalFunction) return;

        var declaring = symbol.ContainingType;
        if (declaring is null) return;
        // The fence comes FIRST and asks about the SYMBOL: a framework type that crosses can carry
        // a member that does not, and asking only the type waves that member through.
        //
        // AND IT ASKS WHAT THE CALL WENT THROUGH. #226 made the fence receiver-aware and wired it at
        // the member-ACCESS site only, so `pressable.Child` — a property on a host-only base,
        // inherited into a client-visible node — stopped being refused and `column.Add(child)` did
        // not. Nothing caught it because no host-only base carried an inherited METHOD until #228
        // fenced `FlexNode`, and then every `Add` in the shared component library turned red at once.
        // A hole that only opens for the next host-only type is a hole nobody sees.
        if (PlatformMemberRead.IsFromRefusedRead(node, context)) return;
        if (symbol.ReportIfHostOnly(node, context, ReceiverType(node, context)))
        {
            PlatformMemberRead.RecordRefused(node, context);
            return;
        }
        // Declared in this compilation → it becomes a module of its own.
        if (declaring.Locations.Any(location => location.IsInSource)) return;
        // The SDK's own twins, asked of the one predicate the other fences ask (TwinlessTypeExtensions).
        if (declaring.IsFramework()) return;

        PlatformMemberRead.RecordRefused(node, context);
        context.Report(node, ConversionSeverity.Error, "EQ2004", declaring.IsPackages()
            // A package's type: the build has no source for it and the runtime no twin of it (#822).
            ? $"'{declaring.ToDisplayString()}.{symbol.Name}' has no JavaScript translation: {declaring.PackageReason()}. "
                + TwinlessTypeExtensions.PackageRemedy
            : $"'{declaring.ToDisplayString()}.{symbol.Name}' has no JavaScript translation. "
            + "The transpiler only knows the constructs it maps explicitly; add a strategy for it, "
            + "move the call behind a [ServerAction], or — if the class this call sits in only ever "
            + "runs on the server — mark THAT class [ServerOnly] so no module is emitted for it.");
    }

    /// <summary>
    /// What an instance call was reached THROUGH — <c>column</c> in <c>column.Add(child)</c> — so
    /// the fence can tell a host-only SHAPE from a member inherited into a node that crosses. Null
    /// for an unqualified call, where there is no receiver and the declaring type IS what the source
    /// names.
    /// </summary>
    private static ITypeSymbol? ReceiverType(SyntaxNode node, ConversionContext context) =>
        node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access }
            ? context.SemanticHelper.GetType(access.Expression)
            : null;

    /// <summary>Does the file import the declarative factory surface with `using static`? Matched on
    /// the directive's own text — in standalone mode the directive is the only evidence there is.</summary>
    private static bool HasFactoryUsingStatic(SyntaxNode node) =>
        node.SyntaxTree.GetRoot().DescendantNodes().OfType<UsingDirectiveSyntax>()
            .Any(directive => directive.StaticKeyword.IsKind(SyntaxKind.StaticKeyword)
                && directive.Name?.ValueText().EndsWith("eQuantic.UI.Components.UI") == true);

    /// <summary>Does the enclosing type declare a method — or any enclosing block a local function —
    /// with this name? Then the bare call is THEIRS, and the local/`this` paths keep owning it.</summary>
    private static bool EnclosingTypeDeclares(SyntaxNode node, string methodName)
    {
        foreach (var ancestor in node.Ancestors())
        {
            if (ancestor is BlockSyntax block
                && block.Statements.OfType<LocalFunctionStatementSyntax>()
                    .Any(local => local.Identifier.ValueText == methodName))
                return true;
            if (ancestor is TypeDeclarationSyntax type)
                return type.Members.OfType<MethodDeclarationSyntax>()
                    .Any(method => method.Identifier.ValueText == methodName);
        }
        return false;
    }

    /// <summary>
    /// Types the RUNTIME provides a hand-written twin for — the shared vocabulary. Same rule the
    /// object-creation and <c>with</c> paths use.
    /// </summary>
    /// <summary>
    /// A TypeScript non-null assertion for a nullable delegate MEMBER that C# proved not null where it
    /// is called, and nothing otherwise. C#'s flow analysis reads a lambda with the state where the
    /// lambda is written, and TypeScript does not carry a property's narrowing into a closure, so
    /// <c>OnSelect is null ? null : () => OnSelect(i)</c> was a possibly-null call to one and a proved
    /// one to the other. A parameter or a local TypeScript narrows itself, and plain JavaScript
    /// carries no assertion.
    /// </summary>
    private static string ProvenNotNull(ISymbol? target, ExpressionSyntax read, ConversionContext context) =>
        context.TypeAnnotations
        && target is IPropertySymbol { NullableAnnotation: NullableAnnotation.Annotated }
            or IFieldSymbol { NullableAnnotation: NullableAnnotation.Annotated }
        && context.SemanticHelper.ProvedNotNull(read)
            ? "!"
            : "";

    public int Priority => 1; // Lowest priority (fallback)

    /// <summary>The class a static call is written on, recorded as a write of it (#830).</summary>
    private static JsExpr StaticHome(INamedTypeSymbol declaring, ConversionContext context)
    {
        context.WrittenTwins.Wrote(declaring);
        return JsExpr.Identifier(declaring.TwinReference());
    }
}
