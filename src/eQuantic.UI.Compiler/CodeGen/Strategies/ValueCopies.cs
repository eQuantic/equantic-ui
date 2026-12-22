using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// Value semantics for a mutable struct and a value tuple (#560). C# copies such a value wherever it
/// flows (an assignment, an argument, a return, a boxing), and JavaScript hands the same object over,
/// so a change made through one name showed through every other: after <c>var u = t;</c>,
/// <c>t.Item1 = 9</c> made <c>u.Item1</c> 9 as well.
/// <para>
/// The twin copies ON WRITE. Before a member of such a value is written (an assignment, a compound
/// assignment, an increment, an out or a ref that names it), or a method that writes the value's own
/// state is called on it, the variable, parameter, field or array element that holds it is given a
/// copy of it, each value along the path first, outermost to innermost, so every other name keeps the
/// value it had and a value nobody writes is never copied. A method of the struct writes its own <c>this</c> in place, which
/// the call has already copied. The one copy taken on READ is that <c>this</c>, when it flows into a
/// variable, an argument, a return or a boxing, since nothing can replace it. A mutating call on a
/// value that is no storage (a property's or a call's result) runs on a copy, as C#'s runs on the
/// temporary.
/// </para>
/// <para>
/// The copy is taken when the write is due, once the value written or the call's arguments are evaluated: any of them can
/// hand the value to another name first, <c>cell.Value = Keep(cell)</c> (#2686).
/// </para>
/// <para>
/// A <c>ref</c> parameter IS the caller's variable, so its method writes the value in place, a member or the whole of it
/// (<see cref="Assigned"/>), and whoever reads the variable meanwhile sees each write, as in C#. The caller gives the
/// variable a copy of its own before it hands it over, and what the method gives away is a copy, as <c>this</c> is (#2686).
/// </para>
/// <para>
/// A write through a readonly field outside its constructor, a <c>foreach</c> or <c>using</c>
/// variable, an <c>in</c> parameter, or a path whose evaluation has effects
/// (<c>items[i++].X = 1</c>) is done in place, as before.
/// </para>
/// </summary>
internal static class ValueCopies
{
    /// <summary>The translation of <paramref name="node"/>, with the copies a write of a value needs.</summary>
    /// <param name="node">The expression.</param>
    /// <param name="translated">What its strategy wrote.</param>
    /// <param name="calledHere">Whether that is the strategy of calls, which takes the copies a call needs itself.</param>
    /// <param name="context">The conversion it is part of.</param>
    public static JsExpr Settle(ExpressionSyntax node, JsExpr translated, bool calledHere, ConversionContext context)
    {
        var operation = context.SemanticHelper.GetOperation(node);
        if (operation is null) return translated;

        if (IsMutableValue(operation.Type) && GivesItsOwn(operation) && FlowsAway(operation))
            return Copy(operation.Type!, translated);

        // A boxing makes a box of its own: `object a = p; object b = p;` are two boxes in C#, which
        // ReferenceEquals tells apart, where the twin handed both the one object (found by Copilot's
        // review of #697). A tuple boxed on its way into TEXT is not kept: ValueFlow has already written
        // its text from it, which reads the tuple and holds nothing of it, and a copy taken around that
        // text spread the string into its characters, `(,1,,, ,2,)` (#762).
        if (IsMutableValue(operation.Type) && operation.Parent is IConversionOperation { Type.IsReferenceType: true } boxing
            && ReferenceEquals(boxing.Operand, operation)
            && !(operation.Type is INamedTypeSymbol { IsTupleType: true } && ValueFlow.FlowsIntoText(operation)))
            return Copy(operation.Type!, translated);

        // A delegate made from a method of a value is made over a copy of it, as C# boxes the receiver when
        // it makes the delegate: `Action<int> f = p.Move; f(4);` moves the delegate's copy and leaves `p` as
        // it was, where the twin bound the delegate to `p` itself (found by Copilot's second review of #697).
        // An implicit `this` is the identifier's to copy (Captured).
        if (IsMutableValue(operation.Type) && operation.Parent is IMethodReferenceOperation { Method.IsStatic: false } reference
            && ReferenceEquals(reference.Instance, operation))
            return Copy(operation.Type!, translated);

        // A deconstruction into members of values (`(a.X, a.Y) = (1, 2)`) copies each one where it writes it, after
        // the values are read and the targets before it are written (DeconstructionPattern, #2653).
        var holders = new List<Holder>();
        if (operation is IInvocationOperation call)
        {
            // A call the strategy of calls writes has its copies already (Called, WrittenBack). One of the platform's, whose
            // lowering writes the out itself (`int.TryParse(text, out pair.Item1)`), is given them ahead of it (#2561).
            if (calledHere) return translated;
            foreach (var argument in call.Arguments)
            {
                holders.AddRange(HoldersOf(argument, context));
                if (argument.Parameter?.RefKind == RefKind.Out && IsOwn(argument.Value) && IsMutableValue(argument.Value.Type))
                    translated = FilledInPlace((ExpressionSyntax)argument.Value.Syntax, translated, context);
            }
            if (call.Instance is { } receiver && Mutates(call.TargetMethod, context)) HoldersBefore(receiver, node, holders, context);
        }
        // A getter of an extension over `ref` that writes the value it is read on, as a method of the value would.
        else if (operation is IPropertyReferenceOperation { Instance: { } extended, Property: { GetMethod: { } getter } property }
            && property.ContainingType.IsExtension && Mutates(getter, context))
        {
            HoldersBefore(extended, node, holders, context);
        }
        else if (Written(operation) is { } owner && IsMutableValue(owner.Type) && !CopiesAtTheWrite(operation, context))
        {
            var path = new List<Holder>();
            if (HoldersBefore(owner, node, path, context)) holders.AddRange(path);
        }
        return Sequence(holders, translated);
    }

    /// <summary>
    /// <paramref name="call"/>, one of the platform's whose lowering assigns its out itself, over a value written in place:
    /// <c>cells.TryGetValue(key, out cell)</c> gives a ref parameter the very object the dictionary holds. The value the
    /// parameter held keeps its place and takes that one's state, so the caller's variable is written as the call answers.
    /// </summary>
    private static JsExpr FilledInPlace(ExpressionSyntax target, JsExpr call, ConversionContext context)
    {
        if (target is ThisExpressionSyntax)
            return JsExpr.Callish(context.Unhandled(target, "out argument that is this. Hand the call a variable and assign it to this"));
        var place = context.Converter.ConvertIr(target);
        return Taking([place, call], JsExpr.Binary(
            JsExpr.Binary(place, "=", JsExpr.Call(JsExpr.Identifier("Object.assign"), JsExpr.Identifier("$v0"), place)),
            ",", JsExpr.Identifier("$v1")));
    }

    /// <summary>Whether what <paramref name="value"/> answers is an object some variable is written in place through: that
    /// variable itself, <c>this</c> or a ref parameter, what an <c>in</c> parameter reads of one, and an assignment to it,
    /// which answers it.</summary>
    private static bool GivesItsOwn(IOperation value) => value switch
    {
        IParameterReferenceOperation { Parameter.RefKind: RefKind.In or RefKind.RefReadOnlyParameter } => true,
        ISimpleAssignmentOperation or ICompoundAssignmentOperation or ICoalesceAssignmentOperation => IsOwn(((IAssignmentOperation)value).Target),
        IIncrementOrDecrementOperation { IsPostfix: false } step => IsOwn(step.Target),
        _ => IsOwn(value),
    };

    /// <summary>
    /// <paramref name="call"/> with the copies it needs: of the value a mutating method is called on, and of each value
    /// handed over by <c>ref</c>. They are taken after its arguments and before the call itself, as C# copies each argument
    /// into its parameter first: <c>cell.Add(Keep(cell))</c> hands the parameter and whatever <c>Keep</c> stores the value
    /// from before the call. Written around the call, an argument is evaluated ahead of them where it can reach the value.
    /// </summary>
    /// <param name="operation">The call, as C# bound it.</param>
    /// <param name="node">Where it is written.</param>
    /// <param name="call">The call as it is written in JavaScript, before what it hands back is read.</param>
    /// <param name="held">The place each argument taken ahead of the call is read through.</param>
    /// <param name="context">The conversion the call is part of.</param>
    internal static JsExpr Called(IInvocationOperation operation, ExpressionSyntax node, JsExpr call,
        IReadOnlyDictionary<ArgumentSyntax, JsExpr> held, ConversionContext context)
    {
        IOperation? receiver = null;
        // The receiver of an extension block's member is the first argument of its home's static.
        var isBlocks = operation.TargetMethod is { IsStatic: false, ContainingType.IsExtension: true };
        if (operation.Instance is { } instance && Mutates(operation.TargetMethod, context))
        {
            // A mutating call on a temporary (a property's or a call's result), or on storage C# never writes
            // through (a foreach or using variable, an `in` parameter, a readonly field outside its
            // constructor), runs on a copy, as C# runs it on the temporary or on a defensive copy.
            if (instance is not (IPropertyReferenceOperation or IInvocationOperation) && !ReadOnlyStorage(instance, node, context))
                receiver = instance;
            else if (!isBlocks && call is JsCall { Target: JsMember temporary } direct)
                call = direct with { Target = temporary with { Target = Copy(instance.Type!, temporary.Target) } };
        }
        return Handed(operation.Arguments, operation.Instance, receiver, node, call, isBlocks ? 1 : 0, held, handsBack: true, context);
    }

    /// <summary><paramref name="construction"/> with the copies the values it hands its constructor by <c>ref</c> need, as
    /// <see cref="Called"/> gives a method's: the constructor writes them in place too.</summary>
    /// <param name="operation">The construction, as C# bound it.</param>
    /// <param name="node">Where it is written.</param>
    /// <param name="construction">The construction as it is written in JavaScript.</param>
    /// <param name="ahead">How many arguments of the runtime's own stand before the constructor's.</param>
    /// <param name="context">The conversion it is part of.</param>
    internal static JsExpr Constructed(IObjectCreationOperation operation, ExpressionSyntax node, JsExpr construction, int ahead,
        ConversionContext context) =>
        Handed(operation.Arguments, instance: null, receiver: null, node, construction, ahead, ImmutableDictionary<ArgumentSyntax, JsExpr>.Empty,
            handsBack: false, context);

    /// <summary>
    /// What the parameter <paramref name="argument"/> binds takes, where nothing stands around the call to take a copy in, a
    /// <c>: base(ref cell)</c>, or where its arguments are evaluated apart from it: the variable given a copy of its own as the
    /// argument is evaluated, <c>(X.f = X.f.$clone())</c>.
    /// </summary>
    internal static JsExpr HandedOver(IArgumentOperation argument, JsExpr value, ConversionContext context)
    {
        if (!IsMutableValue(argument.Value.Type)) return value;
        if (IsHeldByAName(argument)) return Copy(argument.Value.Type!, value);
        if (argument.Parameter?.RefKind != RefKind.Ref || IsOwn(argument.Value)) return value;
        var holders = new List<Holder>();
        if (HoldersBefore(argument.Value, argument.Syntax, holders, context) && holders.Count > 0) return Copied(holders);
        // A place whose evaluation has effects, `: base(ref cells[Next()])`, evaluated once.
        if (!HoldersBefore(argument.Value, argument.Syntax, holders: null, context)) return Copy(argument.Value.Type!, value);
        var parts = new List<JsExpr>();
        holders.Clear();
        var place = OutArgument.Place((ExpressionSyntax)argument.Value.Syntax, context, part => JsExprWriter.Write(Ahead(part, parts)), holders);
        holders.Add(new Holder(argument.Value.Type!, JsExpr.Opaque(place)));
        return Taking(parts, Copied(holders));

        static JsExpr Copied(List<Holder> holders) =>
            Sequence(holders.Take(holders.Count - 1).ToList(), JsExpr.Group(holders[^1].Copied));
    }

    /// <summary>The name <paramref name="part"/> is read by once it is evaluated ahead, among <paramref name="values"/>
    /// (<see cref="Taking"/>), and itself where it is <c>this</c> or a literal.</summary>
    private static JsExpr Ahead(JsExpr part, List<JsExpr> values)
    {
        if (JsExprWriter.IsFixed(part)) return part;
        values.Add(part);
        return JsExpr.Identifier($"$v{values.Count - 1}");
    }

    /// <summary>Whether <paramref name="argument"/> hands a value written in place to a parameter of a type parameter's type.
    /// Its method does not know it for a value, so it neither copies it where it gives it away nor writes it in place: it is
    /// handed a copy, and a <c>ref</c> takes what comes back.</summary>
    internal static bool IsHeldByAName(IArgumentOperation argument) =>
        argument.Parameter is { RefKind: RefKind.Ref or RefKind.In or RefKind.RefReadOnlyParameter } parameter
        && parameter.OriginalDefinition.Type is ITypeParameterSymbol
        && IsMutableValue(argument.Value.Type) && GivesItsOwn(argument.Value);

    private static JsExpr Handed(IEnumerable<IArgumentOperation> bound, IOperation? instance, IOperation? receiver, ExpressionSyntax node,
        JsExpr call, int ahead, IReadOnlyDictionary<ArgumentSyntax, JsExpr> held, bool handsBack, ConversionContext context)
    {
        // An out is no argument of the twin's method.
        var passed = bound
            .Where(argument => argument.Parameter?.RefKind != RefKind.Out && argument.ArgumentKind != ArgumentKind.DefaultValue)
            .OrderBy(argument => argument.Syntax.SpanStart).ToList();
        var taken = held.ToDictionary(pair => context.SemanticHelper.Original(pair.Key), pair => pair.Value);
        var handedOver = passed.Where(argument => argument.Parameter?.RefKind == RefKind.Ref && IsMutableValue(argument.Value.Type)).ToList();

        var holders = new List<Holder>();
        var copied = passed.Where(IsHeldByAName).ToList();
        var given = copied.ToList();
        if (receiver is not null) Hold(receiver, node);
        foreach (var argument in handedOver)
        {
            if (taken.TryGetValue(argument.Syntax, out var through)) holders.Add(new Holder(argument.Value.Type!, through));
            else if (!Hold(argument.Value, argument.Syntax) && argument.Syntax is ArgumentSyntax) given.Add(argument);
        }
        if (call is not (JsCall or JsNew)) return Sequence(holders, call);
        var (target, arguments) = call is JsNew { Target: var type, Arguments: var parts } ? (type, parts) : (((JsCall)call).Target, ((JsCall)call).Arguments);
        JsExpr Written(JsExpr callee, IReadOnlyList<JsExpr> values) =>
            call is JsNew ? JsExpr.New(callee, values) : ((JsCall)call) with { Target = callee, Arguments = values };

        // By place in the list where each argument written is one passed, and by what it is written as where a name or a
        // params parameter moved them.
        var inPlace = arguments.Count == passed.Count + ahead && passed.All(argument =>
            argument.ArgumentKind == ArgumentKind.Explicit && argument.Syntax is not ArgumentSyntax { NameColon: not null });
        IArgumentOperation? Passed(JsExpr value, int at) => at < ahead ? null : inPlace
            ? passed[at - ahead]
            : passed.FirstOrDefault(argument => (handedOver.Contains(argument) || IsReadAtTheCall(argument))
                && argument.Value.Syntax is ExpressionSyntax place
                && JsExprWriter.Write(taken.GetValueOrDefault(argument.Syntax) ?? context.Converter.ConvertIr(place)) == JsExprWriter.Write(value));
        // A place no copy can be given to, `Step(ref cells[Next()])`, hands over a copy, which the call hands back. A
        // constructor hands nothing back, so there the parts of the place are evaluated ahead, and it is given one.
        var isPlaced = !handsBack && given.Count > 0;
        if (given.Count > 0 && !isPlaced)
            arguments = arguments.Select((value, at) =>
                Passed(value, at) is { } argument && given.Contains(argument) ? Copy(argument.Value.Type!, value) : value).ToList();

        var written = handedOver.Select(argument => argument.Value).Append(receiver).OfType<IOperation>()
            .Where(storage => !IsOwn(storage)).Concat(copied.Select(argument => argument.Value)).ToList();
        if (!isPlaced && (holders.Count == 0 && copied.Count == 0 || !passed.Any(argument => argument.Parameter?.RefKind != RefKind.Ref && !IsReadAtTheCall(argument)
                && written.Any(storage => Reaches(argument.Value, storage, context)))))
            return Sequence(holders, Written(target, arguments));

        // Each argument is evaluated ahead of the copies, and so is each part of a place a copy is given to, where it is
        // written: `cells[i].Add(Next(ref i))` is called on the element C# found before the argument moved the index.
        holders = [];
        var values = new List<JsExpr>();
        JsExpr Ahead(JsExpr value)
        {
            if (JsExprWriter.IsFixed(value)) return value;
            values.Add(value is JsSpread spread ? spread.Operand : value);
            var name = JsExpr.Identifier($"$v{values.Count - 1}");
            return value is JsSpread ? JsExpr.Spread(name) : name;
        }
        bool IsHeld(IOperation storage, SyntaxNode at) => !IsOwn(storage) && HoldersBefore(storage, at, isPlaced ? null : [], context);
        JsExpr Placed(IOperation storage)
        {
            var place = JsExpr.Opaque(OutArgument.Place((ExpressionSyntax)storage.Syntax, context, part => JsExprWriter.Write(Ahead(part)), holders));
            holders.Add(new Holder(storage.Type!, place));
            return place;
        }
        // The value a method is called on is the member's target, and an extension block's the first argument.
        JsExpr Called(JsExpr value) => receiver is null ? Ahead(value) : IsHeld(receiver, node) ? Placed(receiver) : value;
        if (target is JsMember callee && instance is not null && ahead == 0) target = callee with { Target = Called(callee.Target) };
        arguments = arguments.Select((value, at) =>
        {
            if (at < ahead) return instance is null ? value : Called(value);
            if (Passed(value, at) is not { } argument) return Ahead(value);
            if (IsReadAtTheCall(argument)) return value;
            if (!handedOver.Contains(argument)) return Ahead(value);
            if (!taken.TryGetValue(argument.Syntax, out var through))
                return IsHeld(argument.Value, argument.Syntax) ? Placed(argument.Value) : value;
            holders.Add(new Holder(argument.Value.Type!, through));
            return through;
        }).ToList();
        return Taking(values, Sequence(holders, Written(target, arguments)));

        bool Hold(IOperation storage, SyntaxNode at)
        {
            var path = new List<Holder>();
            var holds = HoldersBefore(storage, at, path, context);
            if (holds) holders.AddRange(path);
            return holds;
        }
    }

    /// <summary>Whether <paramref name="argument"/> is a variable handed over by <c>in</c>, which the method reads as it is
    /// then and not as it was when the argument was evaluated.</summary>
    private static bool IsReadAtTheCall(IArgumentOperation argument) =>
        argument.Parameter?.RefKind is RefKind.In or RefKind.RefReadOnlyParameter
        && argument.Value is ILocalReferenceOperation or IParameterReferenceOperation or IInstanceReferenceOperation
            or IFieldReferenceOperation or IArrayElementReferenceOperation;

    /// <summary><paramref name="body"/> run once each of <paramref name="values"/> is evaluated, by the names <c>$v0</c>,
    /// <c>$v1</c>… it reads them by, numbered from <paramref name="first"/> where it stands inside another.</summary>
    private static JsExpr Taking(IReadOnlyList<JsExpr> values, JsExpr body, int first = 0)
    {
        if (values.Count == 0) return body;
        var names = string.Join(", ", values.Select((_, at) => $"$v{at + first}"));
        return JsExpr.Call(JsExpr.Group(JsExpr.Arrow(names, body)), values.ToArray());
    }

    /// <summary>
    /// The write of what <paramref name="value"/> answers to a member of a value, where evaluating it can hand the value it
    /// is written into to another name (<see cref="CopiesAtTheWrite"/>): evaluated first, then the
    /// copies, then the write. Null for any other assignment, whose copies come ahead of it.
    /// </summary>
    /// <param name="assignment">The assignment, a compound or a <c>??=</c> answered whole, with its read.</param>
    /// <param name="value">What is written, given what the target reads.</param>
    /// <param name="context">The conversion it is part of.</param>
    internal static JsExpr? WrittenLast(AssignmentExpressionSyntax assignment, Func<JsExpr, JsExpr> value, ConversionContext context)
    {
        if (context.SemanticHelper.GetOperation(assignment) is not { } operation || !CopiesAtTheWrite(operation, context)) return null;
        // The parts of the place first, as C# finds it before the value runs: `cells[i].Value = Next(ref i)`.
        var values = new List<JsExpr>();
        var holders = new List<Holder>();
        var left = assignment.Left;
        while (left is ParenthesizedExpressionSyntax parenthesized) left = parenthesized.Expression;
        // An entry of an indexer of the value's own is written by a call on the variable that holds the value, and each key
        // is evaluated once.
        if (KeptEntry(left, values, holders, context) is var (entry, kept))
        {
            var set = Sequence(holders, kept.Write(JsExpr.Identifier($"$v{values.Count}")));
            if (operation is ISimpleAssignmentOperation || values.All(JsExprWriter.IsInlinable)) return Put(entry.Read(), set);
            // Read by the keys it is written by, the value is evaluated inside the arrow that holds them.
            if (assignment.Right.DescendantNodesAndSelf().Any(node => node is AwaitExpressionSyntax))
                return JsExpr.Callish(context.Unhandled(assignment, "awaited value in a compound over a struct's own indexer. Await it into a variable first"));
            var last = Taking([value(kept.Read())], set, values.Count);
            return Taking(values, operation is ICoalesceAssignmentOperation ? JsExpr.Group(JsExpr.Binary(kept.Read(), "??", last)) : last);
        }
        var place = JsExpr.Opaque(OutArgument.Place(left, context, part => JsExprWriter.Write(Ahead(part, values)), holders));
        return Put(context.Converter.ConvertIr(left), Sequence(holders, JsExpr.Binary(place, "=", JsExpr.Identifier($"$v{values.Count}"))));

        // Nothing that names the place has an effect, so it is read ahead of the arrow and named again by its parts.
        JsExpr Put(JsExpr current, JsExpr write)
        {
            var written = Taking([.. values, value(current)], write);
            return operation is ICoalesceAssignmentOperation ? JsExpr.Binary(current, "??", written) : written;
        }
    }

    /// <summary>
    /// A step of an entry of an indexer of a value's own whose key can hand the value to another name: the key first, then the
    /// copies, then <paramref name="stepped"/> over the entry. Null for any other step.
    /// </summary>
    internal static JsExpr? SteppedLast(ExpressionSyntax step, ExpressionSyntax target, Func<Place, JsExpr> stepped, ConversionContext context)
    {
        if (context.SemanticHelper.GetOperation(step) is not { } operation || !CopiesAtTheWrite(operation, context)) return null;
        target = Bare(target);
        var values = new List<JsExpr>();
        var holders = new List<Holder>();
        return KeptEntry(target, values, holders, context) is var (_, kept) ? Taking(values, Sequence(holders, stepped(kept))) : null;
    }

    /// <summary>The entry <paramref name="target"/> names of an indexer a value carries, as it is written, and over the variable
    /// that holds the value, which is given a copy (<paramref name="holders"/>), once its parts are evaluated
    /// (<paramref name="values"/>); null where it names none.</summary>
    private static (Place Entry, Place Kept)? KeptEntry(ExpressionSyntax target, List<JsExpr> values, List<Holder> holders, ConversionContext context)
    {
        if (target is not ElementAccessExpressionSyntax { Expression: var variable } || Place.Of(target, context) is not { } entry) return null;
        var receiver = JsExpr.Opaque(OutArgument.Place(variable, context, part => JsExprWriter.Write(Ahead(part, values)), holders));
        holders.Add(new Holder(context.SemanticHelper.GetType(variable)!, receiver));
        return (entry, entry.KeptIn(receiver, part => Ahead(part, values)));
    }

    /// <summary>Whether an assignment to a member of a value takes the value's copy at the write: where evaluating what is
    /// written, or a key of an indexer it is written through, can give the value it is written into another name
    /// (<see cref="Reaches"/>). So does a step whose key can.</summary>
    private static bool CopiesAtTheWrite(IOperation operation, ConversionContext context)
    {
        var (target, value) = operation switch
        {
            ISimpleAssignmentOperation or ICompoundAssignmentOperation or ICoalesceAssignmentOperation =>
                (((IAssignmentOperation)operation).Target, ((IAssignmentOperation)operation).Value),
            IIncrementOrDecrementOperation step => (step.Target, null),
            _ => ((IOperation?)null, (IOperation?)null),
        };
        if (target is null || Owner(target) is not { } owner || !IsMutableValue(owner.Type) || IsOwn(owner)
            || operation.Syntax is not ExpressionSyntax at || !HoldersBefore(owner, at, holders: null, context, evaluated: false))
            return false;
        var keys = target switch
        {
            IPropertyReferenceOperation entry => entry.Arguments.Select(argument => argument.Value),
            IImplicitIndexerReferenceOperation counted => [counted.Argument],
            _ => Enumerable.Empty<IOperation>(),
        };
        return (value is null ? keys : keys.Append(value)).Any(part => Reaches(part, owner, context));
    }

    /// <summary>Whether <paramref name="storage"/> is <c>this</c> or a ref parameter, a value of its own that is written in
    /// place: a copy given to it would be this method's alone.</summary>
    private static bool IsOwn(IOperation storage) => storage is IInstanceReferenceOperation || IsByReference(storage);

    /// <summary>As <see cref="IsOwn(IOperation)"/>, of what holds the value as it is written, in parentheses or not.</summary>
    internal static bool IsOwn(ExpressionSyntax holder, ConversionContext context) =>
        Bare(holder) is var named && (named is ThisExpressionSyntax || context.SemanticHelper.GetOperation(named) is { } storage && IsOwn(storage));

    /// <summary><paramref name="target"/> out of its parentheses, which the bound tree has no operation for.</summary>
    private static ExpressionSyntax Bare(ExpressionSyntax target)
    {
        while (target is ParenthesizedExpressionSyntax parenthesized) target = parenthesized.Expression;
        return target;
    }

    private static bool IsByReference(IOperation storage) => storage is IParameterReferenceOperation { Parameter.RefKind: RefKind.Ref };

    /// <summary>Whether <paramref name="target"/> is a ref parameter that holds a mutable value, which an assignment writes in
    /// place (<see cref="Assigned"/>).</summary>
    internal static bool IsByReference(ExpressionSyntax target, ConversionContext context) =>
        context.SemanticHelper.GetOperation(Bare(target)) is { } storage && IsByReference(storage) && IsMutableValue(storage.Type);

    /// <summary>Whether an assignment writes <paramref name="target"/> in place: <c>this</c>, which only a method of a struct
    /// assigns, or a ref parameter that holds a mutable value.</summary>
    internal static bool IsWrittenInPlace(ExpressionSyntax target, ConversionContext context) =>
        Bare(target) is ThisExpressionSyntax || IsByReference(target, context);

    /// <summary>What a type parameter's method, an operator or a compound of the app's is handed of <paramref name="value"/>,
    /// which <paramref name="target"/> holds: a copy of one that is written in place, and the value itself otherwise.</summary>
    internal static JsExpr Given(ExpressionSyntax target, JsExpr value, ConversionContext context) =>
        IsByReference(target, context) ? Copy(context.SemanticHelper.GetType(target)!, value) : value;

    /// <summary>
    /// <paramref name="place"/> given <paramref name="value"/>: assigned, and for a ref parameter of a mutable value given its
    /// state, as <c>this = value</c> is. The object is the caller's variable's own, so whoever reads that variable sees the
    /// write at once, the receiver of an extension (<c>this ref Cell cell</c>), which no call hands back, is written too, and
    /// the parameter never holds a value another name does. <c>this</c>, which a call hands back too, <c>Reset(out this)</c>,
    /// is no name JavaScript assigns.
    /// </summary>
    internal static string Assigned(ExpressionSyntax target, string place, string value, ConversionContext context) =>
        IsWrittenInPlace(target, context) ? $"Object.assign({place}, {value})" : $"{place} = {value}";

    /// <summary>
    /// Whether evaluating <paramref name="value"/> can hand the value <paramref name="storage"/> holds to another name, which
    /// a copy taken before it would then share: it reads that value whole, <c>(b = a).Value</c>, or runs code that can. No
    /// code but the expression's own reaches a local or a parameter no lambda reads.
    /// </summary>
    private static bool Reaches(IOperation value, IOperation storage, ConversionContext context)
    {
        var variable = Variable(storage);
        var reachable = variable is null || IsCaptured(variable, context);
        return Evaluated(value).Any(part =>
            reachable && RunsCode(part) || IsReadWhole(part) && (variable is null
                ? Variable(part) is null
                : SymbolEqualityComparer.Default.Equals(Variable(part), variable)));
    }

    /// <summary>What evaluating <paramref name="value"/> evaluates: all of it but the body of a lambda, which runs when it is
    /// called.</summary>
    private static IEnumerable<IOperation> Evaluated(IOperation value) =>
        value is IAnonymousFunctionOperation ? [value] : value.ChildOperations.SelectMany(Evaluated).Prepend(value);

    /// <summary>The local or the parameter <paramref name="storage"/> is, or is a piece of; null for a field, an element or
    /// anything else other code can reach by a path of its own.</summary>
    private static ISymbol? Variable(IOperation storage)
    {
        while (Owner(storage) is { Type.IsValueType: true } owner) storage = owner;
        return storage switch
        {
            ILocalReferenceOperation { Local: { RefKind: RefKind.None } local } => local,
            // A primary constructor's parameter is read by every member of its type, as a field is.
            // A ref one is the caller's variable, which other code can read meanwhile.
            IParameterReferenceOperation { Parameter: { RefKind: RefKind.None or RefKind.Out, ContainingSymbol: not IMethodSymbol { MethodKind: MethodKind.Constructor } } parameter } => parameter,
            _ => null,
        };
    }

    /// <summary>Whether a variable that holds a mutable value is read as the whole value, which then has another name, and
    /// not for a member of it alone.</summary>
    private static bool IsReadWhole(IOperation part) =>
        IsMutableValue(part.Type)
        && part is ILocalReferenceOperation or IParameterReferenceOperation or IFieldReferenceOperation or IArrayElementReferenceOperation
        && !(part.Parent is IFieldReferenceOperation or IPropertyReferenceOperation or IImplicitIndexerReferenceOperation
            && ReferenceEquals(Owner(part.Parent), part));

    /// <summary>Whether evaluating <paramref name="part"/> can run a method, a getter, an operator or a conversion somebody
    /// wrote: anything but reading a variable, the arithmetic of the language, and a call of the platform's over numbers
    /// and text, which knows no code of the app.</summary>
    private static bool RunsCode(IOperation part) => part switch
    {
        ILocalReferenceOperation or IParameterReferenceOperation or IInstanceReferenceOperation or IFieldReferenceOperation
            or IArrayElementReferenceOperation or ILiteralOperation or IDefaultValueOperation or IParenthesizedOperation
            or IConditionalOperation or ICoalesceOperation or ITupleOperation or INameOfOperation or ISizeOfOperation
            or ITypeOfOperation or IIsTypeOperation or IDiscardOperation or IArgumentOperation
            or IAnonymousFunctionOperation or IDelegateCreationOperation or IMethodReferenceOperation => false,
        IBinaryOperation binary => binary.OperatorMethod is { } method && !IsThePlatforms(method),
        IUnaryOperation unary => unary.OperatorMethod is { } method && !IsThePlatforms(method),
        IConversionOperation conversion => conversion.OperatorMethod is { } method && !IsThePlatforms(method),
        IPropertyReferenceOperation property => !(property.Property.Locations.Any(at => at.IsInSource)
            ? PropertyStore.IsKeptUnderItsName(property.Property)
            : IsPlain(property.Instance) && property.Arguments.All(argument => IsPlain(argument.Value))),
        IInvocationOperation call => !(IsThePlatforms(call.TargetMethod) && IsPlain(call.Instance)
            && call.Arguments.All(argument => IsPlain(argument.Value))),
        _ => !part.ConstantValue.HasValue,
    };

    /// <summary>Whether <paramref name="value"/> is a number, a text or a bool, which carries no code of the app, or is not
    /// there at all.</summary>
    private static bool IsPlain(IOperation? value) => value is null || value.Type is { SpecialType: not (SpecialType.None or SpecialType.System_Object) };

    private static bool IsThePlatforms(IMethodSymbol method) => method.IsImplicitlyDeclared || !method.Locations.Any(at => at.IsInSource);

    /// <summary>Whether a lambda or a local function that <paramref name="variable"/> is declared outside of names it, so that
    /// a call can reach it.</summary>
    private static bool IsCaptured(ISymbol variable, ConversionContext context)
    {
        var declared = variable.ReadDeclarations().FirstOrDefault()?.GetSyntax();
        if (declared is null) return true;
        var around = declared.Ancestors().OfType<MemberDeclarationSyntax>()
            .FirstOrDefault(member => member is not GlobalStatementSyntax) ?? declared.SyntaxTree.GetRoot();
        return around.DescendantNodes()
            .Where(function => function is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax or QueryExpressionSyntax
                && !function.Span.Contains(declared.Span))
            .Any(function => function.DescendantNodes().OfType<IdentifierNameSyntax>().Any(name =>
                name.Identifier.ValueText == variable.Name
                && SymbolEqualityComparer.Default.Equals(context.SemanticHelper.GetSymbol(name), variable)));
    }

    /// <summary>What holds a value one of whose members is written: the value's type, and the place that is given a copy
    /// of it.</summary>
    internal readonly record struct Holder(ITypeSymbol Type, JsExpr Place)
    {
        /// <summary>The place given a copy of the value it holds.</summary>
        public JsExpr Copied => JsExpr.Binary(Place, "=", Copy(Type, Place));
    }

    /// <summary>
    /// The values an out or a ref writes a member of, outermost first: <c>next</c> for <c>out next.X</c>, none for a
    /// place that is no member of a value, or that is written in place.
    /// </summary>
    internal static IReadOnlyList<Holder> HoldersOf(IArgumentOperation argument, ConversionContext context)
    {
        if (argument.Parameter?.RefKind is not (RefKind.Out or RefKind.Ref) || Owner(argument.Value) is not { } owner
            || !IsMutableValue(owner.Type))
            return [];
        var holders = new List<Holder>();
        return HoldersBefore(owner, argument.Syntax, holders, context) ? holders : [];
    }

    /// <summary>
    /// Whether <paramref name="target"/>, one of a deconstruction's or an out of a record's own <c>Deconstruct</c>, is a
    /// member of a value whose holders are given a copy before it is written. Each part of its place is evaluated by then,
    /// once, so an element counted from the end and a field of what a call answers are given theirs too. False for a value
    /// written in place (<see cref="HoldersBefore"/>).
    /// </summary>
    internal static bool WritesACopy(ExpressionSyntax target, ConversionContext context) =>
        context.SemanticHelper.GetOperation(target) is { } operation && Owner(operation) is { } owner
        && IsMutableValue(owner.Type) && HoldersBefore(owner, target, holders: null, context);

    /// <summary>Whether a value of <paramref name="written"/> can be the very one a place of <paramref name="held"/>
    /// holds, so that writing it may replace what the place was given: a struct of the same type, or a tuple.</summary>
    internal static bool Replaces(ITypeSymbol? written, ITypeSymbol held) =>
        written is not null && (written.IsTupleType && held.IsTupleType || SymbolEqualityComparer.Default.Equals(written, held));

    /// <summary>
    /// The copies the writes of what one call hands back take, each written after the call has answered and just before the
    /// write that needs it. A value is copied once for all of its members, and again after a write that can have replaced it
    /// with one another name still holds: after <c>put.Deconstruct(out cell, out cell.Value)</c> assigns <c>cell</c>, it is
    /// the very object <c>put.At</c> is, where C# assigned a copy.
    /// </summary>
    internal sealed class WrittenBack
    {
        private readonly Dictionary<string, ITypeSymbol> _copied = new(StringComparer.Ordinal);

        /// <summary>The copies the write of an argument takes, each followed by the comma the write stands after.</summary>
        /// <param name="holders">The values it writes a member of, outermost first, by the places the write names.</param>
        /// <param name="written">The type of what is written, which may be the value a later write names a member of.</param>
        public string Before(IReadOnlyList<Holder> holders, ITypeSymbol? written)
        {
            var copies = string.Concat(holders
                .Where(holder => _copied.TryAdd(JsExprWriter.Write(holder.Place), holder.Type))
                .Select(holder => $"{JsExprWriter.Write(holder.Copied)}, "));
            foreach (var place in _copied.Where(copied => Replaces(written, copied.Value)).Select(copied => copied.Key).ToList())
                _copied.Remove(place);
            return copies;
        }
    }

    /// <summary>The copies, then the write, as one expression. Fenced in its own parentheses: a strategy
    /// that splices it as text into an argument list would otherwise read its comma as the next
    /// argument's (`sb.append(p = p.$clone(), p.x++)`).</summary>
    private static JsExpr Sequence(List<Holder> holders, JsExpr write)
    {
        var distinct = holders.Select(holder => holder.Copied).DistinctBy(JsExprWriter.Write).ToList();
        if (distinct.Count == 0) return write;
        var sequence = distinct.Append(write).Aggregate((before, next) => JsExpr.Binary(before, ",", next));
        return JsExpr.Callish($"({JsExprWriter.Write(sequence)})");
    }

    /// <summary>Storage C# never writes through, and calls a mutating method of on a defensive copy: a
    /// foreach or using variable, an `in` parameter, and a readonly field outside its constructor.</summary>
    private static bool ReadOnlyStorage(IOperation storage, SyntaxNode at, ConversionContext context) => storage switch
    {
        ILocalReferenceOperation local => local.Local.IsForEach || local.Local.IsUsing,
        IParameterReferenceOperation parameter => parameter.Parameter.RefKind is RefKind.In or RefKind.RefReadOnlyParameter,
        IFieldReferenceOperation field => field.Field.IsReadOnly && (field.Field.IsStatic || !Writable(field, at, context)),
        _ => false,
    };

    /// <summary>
    /// Whether the twin holds values of <paramref name="type"/> as objects a write changes in place: a
    /// value tuple, and a struct of this compilation that is not readonly. A readonly struct, an enum, a
    /// primitive, a value the browser holds as data and a struct from a referenced assembly never are.
    /// </summary>
    internal static bool IsMutableValue(ITypeSymbol? type) => type switch
    {
        INamedTypeSymbol { IsTupleType: true } => true,
        INamedTypeSymbol { TypeKind: TypeKind.Struct, IsReadOnly: false, SpecialType: SpecialType.None } named
            => named.Locations.Any(location => location.IsInSource) && !named.TwinIsData(),
        _ => false,
    };

    /// <summary>
    /// What a variable of <paramref name="type"/> declared with no value holds until C# assigns it: its zero, where C#
    /// may fill the value one member at a time (<c>Cell c; c.Value = 3;</c>), since each of those writes copies the value
    /// it finds and there was none to copy (#2652). Null for any other type, whose first assignment is the whole value.
    /// </summary>
    internal static JsExpr? Unassigned(ITypeSymbol? type, ConversionContext context) =>
        IsMutableValue(type) ? JsExpr.Opaque(DefaultValue.Of(type, context)) : null;

    /// <summary>The receiver a delegate made from one of its methods is bound to: a copy of a mutable value,
    /// as C# boxes the receiver when it makes the delegate, and the receiver itself otherwise.</summary>
    internal static JsExpr Captured(ITypeSymbol? type, JsExpr receiver) =>
        IsMutableValue(type) ? Copy(type!, receiver) : receiver;

    /// <summary>A copy of a value of <paramref name="type"/>: a tuple's array spread into a new one, a
    /// struct's twin through its <c>$clone</c>. Both are shallow: a value inside is copied when it is
    /// written in turn.</summary>
    private static JsExpr Copy(ITypeSymbol type, JsExpr value) =>
        type.IsTupleType
            ? JsExpr.Array([JsExpr.Spread(value)])
            : JsExpr.Call(JsExpr.Member(value, "$clone"));

    /// <summary>The value whose own state <paramref name="operation"/>, any but a call, writes, or null.</summary>
    private static IOperation? Written(IOperation operation) => operation switch
    {
        ISimpleAssignmentOperation assignment => Owner(assignment.Target),
        ICompoundAssignmentOperation compound => Owner(compound.Target),
        ICoalesceAssignmentOperation coalesce => Owner(coalesce.Target),
        IIncrementOrDecrementOperation step => Owner(step.Target),
        _ => null,
    };

    /// <summary>Whether <paramref name="receiver"/> is a value in a variable, a field or an array's element, which a method
    /// called on it reads where it is kept, and not one a call or a getter answered.</summary>
    internal static bool IsVariable(ExpressionSyntax receiver, ConversionContext context)
    {
        return context.SemanticHelper.GetOperation(receiver) is { Type.IsValueType: true } operation && Keeps(operation);

        static bool Keeps(IOperation storage) => storage switch
        {
            ILocalReferenceOperation or IParameterReferenceOperation or IArrayElementReferenceOperation => true,
            IFieldReferenceOperation { Instance: var owner } => owner is null or { Type.IsReferenceType: true } or IInstanceReferenceOperation || Keeps(owner),
            _ => false,
        };
    }

    /// <summary>The value a target writes a member of, or an entry of, through an indexer of its own.</summary>
    private static IOperation? Owner(IOperation target) => target switch
    {
        IFieldReferenceOperation { Instance: { } owner } => owner,
        IPropertyReferenceOperation { Instance: { } owner } => owner,
        IImplicitIndexerReferenceOperation { Instance: { } owner } => owner,
        _ => null,
    };

    /// <summary>
    /// What is given a copy to make <paramref name="storage"/> a value of its own before it is written, the
    /// values that hold it first. False where the write is done in place: storage that cannot be
    /// replaced, and a path whose evaluation has effects.
    /// </summary>
    /// <param name="storage">What holds the value.</param>
    /// <param name="at">Where it is written.</param>
    /// <param name="holders">Given each value to copy, by its place; null where the caller has evaluated each part of the
    /// path once and names the places itself, so an evaluation with effects is no reason to write in place.</param>
    /// <param name="context">The conversion the write is part of.</param>
    /// <param name="evaluated">Whether that caller evaluated the path, which one that only asks has not.</param>
    private static bool HoldersBefore(IOperation storage, SyntaxNode at, List<Holder>? holders, ConversionContext context,
        bool evaluated = true)
    {
        bool Reads(IOperation part) => holders is null && evaluated || Pure(part);
        switch (storage)
        {
            // Each is a value of its own already: the call copied `this`, and the caller what it handed over by ref.
            case IInstanceReferenceOperation or IParameterReferenceOperation { Parameter.RefKind: RefKind.Ref }:
                return true;
            case ILocalReferenceOperation { Local: { RefKind: RefKind.None, IsForEach: false, IsUsing: false } }:
            // An out parameter is a variable of the body's own, handed back when it returns.
            case IParameterReferenceOperation { Parameter.RefKind: RefKind.None or RefKind.Out }:
                break;
            case IFieldReferenceOperation field when field.Field.IsStatic ? !field.Field.IsReadOnly : Writable(field, at, context):
                if (field.Instance is { } instance)
                {
                    if (IsMutableValue(instance.Type))
                    {
                        if (!HoldersBefore(instance, at, holders, context, evaluated)) return false;
                    }
                    else if (!Reads(instance)) return false;
                }
                break;
            case IArrayElementReferenceOperation element when Reads(element.ArrayReference) && element.Indices.All(Reads):
                break;
            default:
                return false;
        }
        if (storage.Syntax is not ExpressionSyntax syntax) return false;
        holders?.Add(new Holder(storage.Type!, context.Converter.ConvertIr(syntax)));
        return true;
    }

    /// <summary>Whether a field can be given a copy here: one that is not readonly, or a readonly one
    /// inside a constructor of its own type.</summary>
    private static bool Writable(IFieldReferenceOperation field, SyntaxNode at, ConversionContext context)
    {
        if (!field.Field.IsReadOnly) return true;
        var constructor = at.Ancestors().OfType<ConstructorDeclarationSyntax>().FirstOrDefault();
        return constructor?.Parent is TypeDeclarationSyntax owner
            && context.SemanticModel is { } model && model.SyntaxTree == owner.SyntaxTree
            && model.GetDeclaredSymbol(owner) is INamedTypeSymbol declared
            && SymbolEqualityComparer.Default.Equals(declared, field.Field.ContainingType);
    }

    /// <summary>Whether evaluating <paramref name="operation"/> twice reads the same storage and does
    /// nothing else: a local, a parameter, <c>this</c>, a constant, and a field or an element of them.</summary>
    private static bool Pure(IOperation operation) => operation switch
    {
        ILocalReferenceOperation or IParameterReferenceOperation or IInstanceReferenceOperation or ILiteralOperation => true,
        IFieldReferenceOperation field => field.Instance is null || Pure(field.Instance),
        IArrayElementReferenceOperation element => Pure(element.ArrayReference) && element.Indices.All(Pure),
        IConversionOperation { IsImplicit: true } conversion => Pure(conversion.Operand),
        _ => operation.ConstantValue.HasValue,
    };

    /// <summary>Whether <c>this</c>, or what a ref parameter holds, leaves its method for somewhere that keeps it: a variable, a
    /// pattern's among them, an argument, an operand of an operator somebody wrote, a return, a tuple, an array or a boxing, each
    /// of which C# copies it into, itself or as the branch of a choice.</summary>
    private static bool FlowsAway(IOperation value)
    {
        var parent = value.Parent;
        if (parent is IConversionOperation conversion && ReferenceEquals(conversion.Operand, value))
            return true;
        return parent switch
        {
            // A local's, a field's, a property's, or a parameter's default.
            ISymbolInitializerOperation => true,
            ICompoundAssignmentOperation compound => ReferenceEquals(compound.Value, value) && IsWritten(compound.OperatorMethod),
            IAssignmentOperation assignment => ReferenceEquals(assignment.Value, value) && assignment is not IDeconstructionAssignmentOperation,
            IArgumentOperation { Parameter.RefKind: RefKind.None } => true,
            IBinaryOperation binary => IsWritten(binary.OperatorMethod),
            IUnaryOperation unary => IsWritten(unary.OperatorMethod),
            IReturnOperation or IArrayInitializerOperation or ICollectionExpressionOperation => true,
            ITupleOperation tuple => !IsAssigned(tuple),
            IConditionalOperation choice => !ReferenceEquals(choice.Condition, value),
            ICoalesceOperation choice => ReferenceEquals(choice.WhenNull, value),
            ISwitchExpressionArmOperation arm => ReferenceEquals(arm.Value, value),
            IIsPatternOperation match => Names(match.Pattern),
            ISwitchExpressionOperation choice => choice.Arms.Any(arm => Names(arm.Pattern)),
            ISwitchOperation choice => choice.Cases.SelectMany(section => section.Clauses).OfType<IPatternCaseClauseOperation>()
                .Any(clause => Names(clause.Pattern)),
            // The value an extension block's member is called on, which is its parameter.
            IInvocationOperation { TargetMethod.ContainingType: { IsExtension: true } block } => IsTakenByValue(block),
            IPropertyReferenceOperation { Property.ContainingType: { IsExtension: true } block } => IsTakenByValue(block),
            _ => false,
        };

        static bool IsWritten(IMethodSymbol? method) => method is not null && !IsThePlatforms(method);

        static bool IsTakenByValue(INamedTypeSymbol block) => block.ExtensionParameter?.RefKind == RefKind.None;

        // Whether a pattern gives the whole value a name, and not only the parts it reads.
        static bool Names(IPatternOperation pattern) => pattern switch
        {
            IDeclarationPatternOperation declaration => declaration.DeclaredSymbol is not null,
            IRecursivePatternOperation recursive => recursive.DeclaredSymbol is not null,
            IListPatternOperation list => list.DeclaredSymbol is not null,
            IBinaryPatternOperation both => Names(both.LeftPattern) || Names(both.RightPattern),
            INegatedPatternOperation not => Names(not.Pattern),
            _ => false,
        };

        // `(x, y) = (y, x)`: the tuple on the left names what is written, and hands nothing over.
        static bool IsAssigned(ITupleOperation tuple) => tuple.Parent is ITupleOperation around
            ? IsAssigned(around)
            : tuple.Parent is IDeconstructionAssignmentOperation assignment && ReferenceEquals(assignment.Target, tuple);
    }

    /// <summary>
    /// Whether each method writes its value, per compilation, with the files whose syntax the answer
    /// read: a compile that takes an answer another computed notes those files as its own reads (#1281),
    /// or a save that changed one of them would leave its module stale.
    /// </summary>
    private static readonly ConditionalWeakTable<Compilation, ConcurrentDictionary<IMethodSymbol, (bool Writes, string[] Read)>> Mutating = new();

    /// <summary>
    /// Whether a method writes the state of the value it is called on: an instance method of a mutable
    /// value that is not readonly and whose body assigns a member of <c>this</c> (or of a value
    /// <c>this</c> holds), assigns <c>this</c>, or calls one that does. A method the compilation does not
    /// declare writes nothing the twin can see.
    /// </summary>
    private static bool Mutates(IMethodSymbol method, ConversionContext context)
    {
        if (!CanWriteItsValue(method)) return false;
        if (context.SemanticModel?.Compilation is not { } compilation) return false;
        var known = Mutating.GetValue(compilation, _ => new ConcurrentDictionary<IMethodSymbol, (bool, string[])>(SymbolEqualityComparer.Default));
        if (!known.TryGetValue(method, out var answer))
        {
            using var reads = SourceReads.Begin();
            var writes = Writes(method, compilation, []);
            known[method] = answer = (writes, reads.Files.ToArray());
        }
        SourceReads.Note(answer.Read);
        return answer.Writes;
    }

    /// <summary>Whether a method can write the value it is called on: one of a mutable value that is not readonly, and one of an
    /// extension block over <c>ref</c>, whose value is the block's parameter.</summary>
    private static bool CanWriteItsValue(IMethodSymbol method) => !method.IsStatic && (method.ContainingType.IsExtension
        ? method.ContainingType.ExtensionParameter is { RefKind: RefKind.Ref } parameter && IsMutableValue(parameter.Type)
        : !method.IsReadOnly && IsMutableValue(method.ContainingType));

    /// <summary>Whether <paramref name="parameter"/>, a constructor's or an extension block's, is assigned where it is declared,
    /// itself and not a member of what it holds. A body the model does not answer for is taken to.</summary>
    internal static bool IsAssigned(IParameterSymbol parameter, ConversionContext context) =>
        parameter.ContainingSymbol is INamedTypeSymbol block
            ? block.GetMembers().OfType<IMethodSymbol>().Any(member => IsAssigned(parameter, member, context))
            : IsAssigned(parameter, (IMethodSymbol)parameter.ContainingSymbol, context);

    /// <summary>As <see cref="IsAssigned(IParameterSymbol, ConversionContext)"/>, by one member.</summary>
    internal static bool IsAssigned(IParameterSymbol parameter, IMethodSymbol member, ConversionContext context) =>
        member.ReadDeclarations().Select(reference => reference.GetSyntax()).Any(syntax =>
        {
            if (context.SemanticModel?.Compilation.ModelOf(syntax.SyntaxTree) is not { } model) return true;
            // A primary constructor's body is its type's initializers and the arguments of its base clause.
            var bodies = syntax is TypeDeclarationSyntax type
                ? type.DescendantNodes().Where(node => node is EqualsValueClauseSyntax or ArgumentSyntax { Parent.Parent: PrimaryConstructorBaseTypeSyntax })
                    .Select(node => model.GetOperation(node)).OfType<IOperation>().ToList()
                : model.GetOperation(syntax) is { } body ? [body] : null;
            return bodies is null || bodies.SelectMany(part => part.DescendantsAndSelf()).SelectMany(Targets).Any(target =>
                target is IParameterReferenceOperation read && SymbolEqualityComparer.Default.Equals(read.Parameter.OriginalDefinition, parameter));
        });

    /// <summary>What <paramref name="operation"/> writes: the target of an assignment or a step, each of a deconstruction's, and
    /// what is handed by reference to a method that may write it (<c>Swap(ref A, ref B)</c>).</summary>
    private static IEnumerable<IOperation> Targets(IOperation operation)
    {
        return operation switch
        {
            IDeconstructionAssignmentOperation deconstruction => Parts(deconstruction.Target),
            IAssignmentOperation assignment => [assignment.Target],
            IIncrementOrDecrementOperation step => [step.Target],
            IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } byReference => [byReference.Value],
            _ => [],
        };

        static IEnumerable<IOperation> Parts(IOperation target) =>
            target is ITupleOperation tuple ? tuple.Elements.SelectMany(Parts) : [target];
    }

    private static bool Writes(IMethodSymbol method, Compilation compilation, HashSet<IMethodSymbol> seen)
    {
        if (!seen.Add(method)) return false;
        foreach (var reference in method.ReadDeclarations())
        {
            var syntax = reference.GetSyntax();
            if (compilation.ModelOf(syntax.SyntaxTree)?.GetOperation(syntax) is not { } body) continue;
            foreach (var operation in body.Descendants())
            {
                if (Targets(operation).Any(target => IsIts(target) || OfIts(Owner(target)))) return true;
                if (operation is IInvocationOperation { Instance: { } receiver, TargetMethod: var called }
                    && OfIts(receiver) && CanWriteItsValue(called) && Writes(called, compilation, seen))
                    return true;
            }
        }
        return false;

        // The value the method is called on: `this`, and an extension block's parameter.
        static bool IsIts(IOperation? value) => value is IInstanceReferenceOperation
            or IParameterReferenceOperation { Parameter: { RefKind: RefKind.Ref, ContainingSymbol: INamedTypeSymbol { IsExtension: true } } };

        // That value, or a value it holds in a field.
        static bool OfIts(IOperation? value) => IsIts(value)
            || value is IFieldReferenceOperation { Instance: { } owner } field && IsMutableValue(field.Type) && OfIts(owner);
    }
}
