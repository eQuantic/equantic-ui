using System.Collections.Concurrent;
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
/// assignment, an increment, an out or a ref that names it), or a method, a getter, an indexer or an event that writes the
/// value's own state runs on it, the variable, parameter, field or array element that holds it is given a
/// copy of it, each value along the path first, outermost to innermost, so every other name keeps the
/// value it had and a value nobody writes is never copied. A method of the struct writes its own <c>this</c> in place, which
/// the call has already copied, and a parameter by reference may be written in place too (<see cref="HeldValues"/>). The
/// copies taken on READ are of those, when one flows into a variable, an argument, a return or a boxing
/// (<see cref="Kept"/>). A mutating call on a value that is no storage (a property's or a call's result) runs on a copy, as
/// C#'s runs on the temporary.
/// </para>
/// <para>
/// A write through a readonly field outside its constructor, a <c>foreach</c> or <c>using</c>
/// variable, an <c>in</c> parameter, a <c>ref</c> local, or a path whose evaluation has effects
/// (<c>items[i++].X = 1</c>), one with a property in it among them, is done in place, as before. A path behind <c>?.</c> follows
/// the same rules over the value it guards (<see cref="BehindAGuard"/>), and what it cannot ask twice is read once first
/// (<see cref="ReadOnce"/>), so it is copied whatever leads to it.
/// </para>
/// </summary>
internal static class ValueCopies
{
    /// <summary>
    /// <c>this</c> of a mutable struct, by whichever name (<see cref="HeldValues.MayBeThis(Microsoft.CodeAnalysis.IOperation, ConversionContext)"/>), or a value a parameter by
    /// reference names, where it leaves the member for somewhere that keeps it, as a copy: each may be written in place
    /// (<see cref="HeldValues"/>), so what holds it would change with it. Asked before the conversions around it are written (<see cref="ValueFlow"/>), which take the copy: around one of
    /// the app's own, <c>int n = this;</c> copied the number.
    /// </summary>
    public static JsExpr Kept(ExpressionSyntax node, JsExpr translated, ConversionContext context) =>
        node is ThisExpressionSyntax or IdentifierNameSyntax or MemberAccessExpressionSyntax or ElementAccessExpressionSyntax
        && context.SemanticHelper.GetOperation(node) is { } value && IsMutableValue(value.Type)
        && (value is IInstanceReferenceOperation or IParameterReferenceOperation { Parameter.RefKind: not RefKind.None }
            || HeldValues.MayBeThis(value, context))
        && FlowsAway(value)
            ? Copy(value.Type!, translated)
            : translated;

    /// <summary>The translation of <paramref name="node"/>, with the copies a write of a value needs.</summary>
    public static JsExpr Settle(ExpressionSyntax node, JsExpr translated, ConversionContext context)
    {
        var operation = context.SemanticHelper.GetOperation(node);
        if (operation is null or IInstanceReferenceOperation) return translated;

        // `var kept = this = next;` keeps a value of its own: an assignment to `this` answers `this`, which JavaScript
        // writes in place and nothing can replace.
        if (AssignsThis(operation) && IsMutableValue(operation.Type) && FlowsAway(operation)) return Copy(operation.Type!, translated);

        // A boxing makes a box of its own: `object a = p; object b = p;` are two boxes in C#, which
        // ReferenceEquals tells apart, where the twin handed both the one object (found by Copilot's
        // review of #697). A tuple boxed on its way into TEXT is not kept: ValueFlow has already written
        // its text from it, which reads the tuple and holds nothing of it, and a copy taken around that
        // text spread the string into its characters, `(,1,,, ,2,)` (#762). An operator of the type's own to a
        // class or a text is no boxing: what arrives is what the operator answered, which has nothing to copy (#2665).
        if (IsMutableValue(operation.Type) && operation.Parent is IConversionOperation { Type.IsReferenceType: true, OperatorMethod: null } boxing
            && ReferenceEquals(boxing.Operand, operation)
            && !(operation.Type is INamedTypeSymbol { IsTupleType: true } && ValueFlow.FlowsIntoText(operation)))
            return Copy(operation.Type!, translated);

        // A body generic over the type of what it is handed by value cannot tell a value from an object, so what it runs of the
        // type's interface would write the caller's variable: it is handed a copy, as C# hands every one.
        if (IsMutableValue(operation.Type) && operation is ILocalReferenceOperation or IParameterReferenceOperation or IFieldReferenceOperation or IArrayElementReferenceOperation
            && operation.Parent is IArgumentOperation { Parameter: { RefKind: RefKind.None, OriginalDefinition: { Type: ITypeParameterSymbol { ConstraintTypes.IsEmpty: false } } taken } }
            && taken.Locations.Any(location => location.IsInSource))
            return Copy(operation.Type!, translated);

        // A pattern reads what it matches off a value of its own: `cell is { Next: 2 }` leaves the cell as it was.
        if (IsMutableValue(operation.Type) && ReadByAPattern(operation, context)) return Copy(operation.Type!, translated);

        // A delegate made from a method of a value is made over a copy of it, as C# boxes the receiver when
        // it makes the delegate: `Action<int> f = p.Move; f(4);` moves the delegate's copy and leaves `p` as
        // it was, where the twin bound the delegate to `p` itself (found by Copilot's second review of #697).
        // An implicit `this` is the identifier's to copy (Captured).
        if (IsMutableValue(operation.Type) && operation.Parent is IMethodReferenceOperation { Method.IsStatic: false } reference
            && ReferenceEquals(reference.Instance, operation))
            return Copy(operation.Type!, translated);

        // A deconstruction into members of values (`(a.X, a.Y) = (1, 2)`) copies each one where it writes it, after
        // the values are read and the targets before it are written (DeconstructionPattern, #2653).
        // An out or a ref that names a member of a value (`int.TryParse(text, out next.X)`) writes it, as an
        // assignment does (#2561). Where the call takes a reference, that is what copies it (VariableReference), and a
        // record's own Deconstruct copies where it writes each (AtTheWrites).
        var holders = new List<Holder>();
        if (operation is IInvocationOperation handing && !VariableReference.TakenBy(handing.TargetMethod))
            foreach (var argument in handing.Arguments)
                holders.AddRange(HoldersOf(argument, context));

        // What the body holds by its object and may write through a reference too is a value of its variable's own.
        foreach (var held in HeldValues.Of(operation, context))
            if (HoldersOf(held, node, context) is { } own) holders.AddRange(own);

        if (Written(operation, context) is { } owner && IsMutableValue(owner.Type) && RunsOnACopy(operation, node, context) is null)
        {
            var path = new List<Holder>();
            if (HoldersBefore(owner, node, path, context)) holders.AddRange(path);
        }
        return Sequence(holders, WrittenWhole(operation, translated, FlowsAway(operation), context));
    }

    /// <summary>
    /// <paramref name="write"/>, an assignment that gives a variable another value whole, over what its target is reached
    /// through read once: written to the <c>this</c> of the member around it where the variable holds that very object
    /// (<see cref="HeldValues.MayBeThis(Microsoft.CodeAnalysis.IOperation, ConversionContext)"/>), and answering a copy where the answer <paramref name="isKept"/>.
    /// </summary>
    private static JsExpr WrittenWhole(IOperation operation, JsExpr write, bool isKept, ConversionContext context)
    {
        if (Whole(operation) is not { } whole || !HeldValues.MayBeThis(whole, context)) return write;
        if (write is JsBinary { Operator: "=", Left: var target, Right: var value })
        {
            var (place, parts) = target switch
            {
                JsIndex index => ("{0}[{1}]", new List<JsExpr> { index.Target, index.IndexExpression }),
                JsMember member => ("{0}." + member.Name, [member.Target]),
                _ => (JsExprWriter.Write(target), []),
            };
            write = JsExpr.Template(Whole(place, "{" + parts.Count + "}"), [.. parts, value]);
        }
        return isKept ? Copy(whole.Type!, write) : write;
    }

    /// <summary>The text that gives <paramref name="place"/>, which may be the <c>this</c> of the member around it,
    /// <paramref name="value"/> whole.</summary>
    internal static string Whole(string place, string value) =>
        $"({place} === this ? Object.assign(this, {value}) : ({place} = {value}))";

    /// <summary>The variable an assignment gives another value whole, or null.</summary>
    private static IOperation? Whole(IOperation operation) => operation switch
    {
        ISimpleAssignmentOperation assignment => assignment.Target,
        ICompoundAssignmentOperation compound => compound.Target,
        IIncrementOrDecrementOperation step => step.Target,
        _ => null,
    };

    /// <summary>
    /// The call of a method that writes its own value, <paramref name="call"/>, on a copy of what it is called on where C#
    /// runs it on one: a temporary (a property's or a call's result), and storage C# never writes through (a foreach or
    /// using variable, an <c>in</c> parameter, a readonly field outside its constructor). Taken where the call is made, before
    /// what a reference writes back is written around it: settled after, a call that hands anything by reference was no call
    /// any more, and ran on the property's own value (#2672). The converter asks it again of every strategy's answer, before
    /// that answer is made text or boxed, since a value's own <c>Equals(object)</c> is written by a strategy of its own; a
    /// call that has its copy already is left as it is.
    /// </summary>
    internal static JsExpr OnACopy(ExpressionSyntax node, JsExpr call, ConversionContext context)
    {
        // A method and an indexer's getter are called, and a property's is read.
        if ((call is JsCall made ? made.Target : call) is not JsMember { Target: not JsCall { Target: JsMember { Name: Clone } } } member
            || context.SemanticHelper.GetOperation(node) is not { } operation || RunsOnACopy(operation, node, context) is not { } value)
            return call;
        var copied = member with { Target = Copy(value, member.Target) };
        return call is JsCall called ? called with { Target = copied } : copied;
    }

    /// <summary>What an indexer is read of, as a copy where C# runs its getter on one, or null where it reads the value itself.</summary>
    internal static JsExpr? CopiedReceiver(ElementAccessExpressionSyntax access, ConversionContext context) =>
        context.SemanticHelper.GetOperation(access) is { } operation && RunsOnACopy(operation, access, context) is { } value
            ? Copy(value, context.Converter.ConvertIr(access.Expression))
            : null;

    /// <summary>
    /// Whether a foreach or a using variable is given a copy of its value in <paramref name="scope"/>: C# lets nothing assign
    /// it, and runs its own member that writes on the variable itself, so <c>one.Up()</c> twice counts to two and leaves the
    /// element <c>one</c> came from as it was.
    /// </summary>
    internal static bool IsWrittenIn(SyntaxNode scope, ISymbol? variable, ConversionContext context) =>
        variable is ILocalSymbol local && IsMutableValue(local.Type)
        && scope.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Where(name => name.Identifier.ValueText == local.Name)
            .Select(name => context.SemanticHelper.GetOperation(name)).OfType<ILocalReferenceOperation>()
            .Where(named => SymbolEqualityComparer.Default.Equals(named.Local, local))
            .Any(named => named.Parent switch
            {
                // A call that hands anything by reference may write it too (HeldValues).
                IInvocationOperation call when ReferenceEquals(call.Instance, named) => ReferenceEquals(Written(call, context), named)
                    || call.Arguments.Any(argument => argument.Parameter?.RefKind is RefKind.Ref or RefKind.Out),
                { } around => ReferenceEquals(Written(around, context), named),
                null => false,
            });

    /// <summary>The type of the value a call runs on a copy of, or null where it runs on the value itself.</summary>
    private static ITypeSymbol? RunsOnACopy(IOperation operation, SyntaxNode node, ConversionContext context) =>
        operation is IInvocationOperation or IPropertyReferenceOperation
        && Written(operation, context) is { } owner && IsMutableValue(owner.Type)
        && (owner is IPropertyReferenceOperation or IInvocationOperation || ReadOnlyStorage(owner, node, context))
            ? owner.Type : null;

    /// <summary>
    /// A write behind <c>?.</c>, after the copies the values along its path need: <c>b?.Pair.N = 2</c> leaves another name of the
    /// pair as it was, as the same write with no guard does (#2665). <paramref name="place"/> writes a part of the path over the
    /// guarded value, over what was read once already.
    /// </summary>
    internal static JsExpr BehindAGuard(AssignmentExpressionSyntax assignment, JsExpr write, Func<ExpressionSyntax, (JsExpr Read, Place? Writer)?> place, ConversionContext context)
    {
        if (context.SemanticHelper.GetOperation(assignment) is not { } operation
            || Written(operation, context) is not { } owner || !IsMutableValue(owner.Type)) return write;
        var holders = new List<Holder>();
        return HoldersBefore(owner, assignment, holders, context, place) ? Sequence(holders, write) : write;
    }

    /// <summary>A write behind <c>?.</c> of a value whole (<see cref="WrittenWhole"/>).</summary>
    internal static JsExpr WholeBehindAGuard(AssignmentExpressionSyntax assignment, JsExpr write, ConversionContext context) =>
        context.SemanticHelper.GetOperation(assignment) is { } operation
            ? WrittenWhole(operation, write, operation.Parent is IConditionalAccessOperation { Parent: not IExpressionStatementOperation }, context)
            : write;

    /// <summary>
    /// What a write of a value behind <c>?.</c> reads once, before the copies and the write name it again: the object whose field
    /// holds the value, <c>b?.Next.Pair.N = 5</c>, or the index of the element that is it, <c>a?[i + 1].X = 5</c>, wherever
    /// reading either twice could answer another or do its work again.
    /// </summary>
    internal static ExpressionSyntax? ReadOnce(AssignmentExpressionSyntax assignment, ConversionContext context)
    {
        if (context.SemanticHelper.GetOperation(assignment) is not { } operation
            || Written(operation, context) is not { } storage || !IsMutableValue(storage.Type)) return null;
        while (storage is IFieldReferenceOperation { Instance: { } value } && IsMutableValue(value.Type)) storage = value;
        return storage switch
        {
            IFieldReferenceOperation { Instance: { } holder } when !PureBehindAGuard(holder) => holder.Syntax as ExpressionSyntax,
            IArrayElementReferenceOperation { Indices: [var index] } when !Pure(index) => index.Syntax as ExpressionSyntax,
            _ => null,
        };
    }

    /// <summary>What holds a value one of whose members is written: the value's type, the place that is given a copy
    /// of it, what writes that place where JavaScript assigns no such one, and whether the place may be the one the member
    /// around it runs on, which goes on naming the object it holds (<see cref="HeldValues.MayBeThis(Microsoft.CodeAnalysis.IOperation, ConversionContext)"/>): it is asked when it
    /// runs, and left as it is where it is.</summary>
    internal readonly record struct Holder(ITypeSymbol Type, JsExpr Place, Place? Writer = null, bool MayBeThis = false)
    {
        /// <summary>The place given a copy of the value it holds.</summary>
        public JsExpr Copied => (Writer, MayBeThis) switch
        {
            ({ } writer, _) => writer.Write(Copy(Type, Place)),
            (_, true) => JsExpr.Binary(JsExpr.Binary(Place, "===", JsExpr.This), "||", JsExpr.Group(JsExpr.Binary(Place, "=", Copy(Type, Place)))),
            _ => JsExpr.Binary(Place, "=", Copy(Type, Place)),
        };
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

    /// <summary>What is given a copy to make <paramref name="storage"/> a value of its own, outermost first, none for
    /// <c>this</c>, which the call that runs the member copied. Null where it cannot be given one.</summary>
    internal static IReadOnlyList<Holder>? HoldersOf(IOperation storage, SyntaxNode at, ConversionContext context)
    {
        var holders = new List<Holder>();
        return HoldersBefore(storage, at, holders, context) ? holders : null;
    }

    /// <summary>
    /// Whether <paramref name="target"/>, one of a deconstruction's or an out of a record's own <c>Deconstruct</c>, is a
    /// member of a value whose holders are given a copy before it is written. Each part of its place is evaluated by then,
    /// once, so an element counted from the end and a field of what a call answers are given theirs too. False for a value
    /// written in place (<see cref="HoldersBefore"/>).
    /// </summary>
    internal static bool WritesACopy(ExpressionSyntax target, ConversionContext context) =>
        context.SemanticHelper.GetOperation(target.Bare()) is { } operation && Owner(operation) is { } owner
        && IsMutableValue(owner.Type) && HoldersBefore(owner, target, holders: null, context);

    /// <summary>Whether a value of <paramref name="written"/> can be the very one a place of <paramref name="held"/>
    /// holds, so that writing it may replace what the place was given: a struct of the same type, or a tuple.</summary>
    internal static bool Replaces(ITypeSymbol? written, ITypeSymbol held) =>
        written is not null && (written.IsTupleType && held.IsTupleType || SymbolEqualityComparer.Default.Equals(written, held));

    /// <summary>
    /// The copies the outs and the refs of ONE call take, each where it is written, once the call answered: the value it
    /// is a member of is what the place holds then, which the call itself can have shared, and which an earlier out can
    /// have replaced. After <c>put.Deconstruct(out cell, out cell.Value)</c> assigns <c>cell</c>, it is the very object
    /// <c>put.At</c> is, where C# assigned a copy. A value this call copied already is its own until something replaces it.
    /// </summary>
    internal sealed class AtTheWrites
    {
        private readonly Dictionary<string, ITypeSymbol> _own = [];

        /// <summary>The copies before a value of <paramref name="written"/> is assigned to a member of what
        /// <paramref name="holders"/> hold, outermost first, each followed by the comma the write stands after.</summary>
        public string Before(ITypeSymbol written, IReadOnlyList<Holder> holders)
        {
            var copies = new List<string>();
            foreach (var holder in holders)
            {
                // A copy is shallow, so what a value copied here holds is shared still.
                var copied = JsExprWriter.Write(holder.Copied);
                if (copies.Count > 0 || !_own.ContainsKey(copied)) copies.Add($"{copied}, ");
                _own[copied] = holder.Type;
            }
            foreach (var (replaced, _) in _own.Where(own => Replaces(written, own.Value)).ToList())
                _own.Remove(replaced);
            return string.Concat(copies);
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

    /// <summary>Storage C# never writes through, and runs a member that writes on a defensive copy of: an `in` parameter, a
    /// readonly field outside its constructor, <c>this</c> in a readonly member, what a <c>?.</c> over a nullable found, a
    /// foreach or using variable where the value is a field of it, and a value that is a field of any of them
    /// (<c>box.In.Up()</c> over an <c>in</c>). The variable itself is one the member writes.</summary>
    private static bool ReadOnlyStorage(IOperation storage, SyntaxNode at, ConversionContext context) => storage switch
    {
        ILocalReferenceOperation local => (local.Local.IsForEach || local.Local.IsUsing) && local.Parent is IFieldReferenceOperation,
        IConditionalAccessInstanceOperation { Type.IsValueType: true } => true,
        IParameterReferenceOperation parameter => parameter.Parameter.RefKind is RefKind.In or RefKind.RefReadOnlyParameter,
        IFieldReferenceOperation field => field.Field.IsReadOnly && (field.Field.IsStatic || !Writable(field, at, context))
            || field.Instance is { Type.IsValueType: true } holder && ReadOnlyStorage(holder, at, context),
        IInstanceReferenceOperation { Type.IsValueType: true } self =>
            self.SemanticModel?.GetEnclosingSymbol(self.Syntax.SpanStart) is IMethodSymbol { IsReadOnly: true },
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
    internal static JsExpr Copy(ITypeSymbol type, JsExpr value) =>
        type.IsTupleType
            ? JsExpr.Array([JsExpr.Spread(value)])
            : JsExpr.Call(JsExpr.Member(value, Clone));

    /// <summary>The method of a struct's twin that answers a copy of it.</summary>
    private const string Clone = "$clone";

    /// <summary>Whether <paramref name="operation"/> assigns <c>this</c> and answers what it assigned: an assignment, a
    /// compound one, and a step written in front.</summary>
    private static bool AssignsThis(IOperation operation) => operation switch
    {
        ISimpleAssignmentOperation { Target: IInstanceReferenceOperation } or ICompoundAssignmentOperation { Target: IInstanceReferenceOperation }
            or IIncrementOrDecrementOperation { Target: IInstanceReferenceOperation, IsPostfix: false } => true,
        _ => false,
    };

    /// <summary>The value whose own state <paramref name="operation"/> writes, or null.</summary>
    private static IOperation? Written(IOperation operation, ConversionContext context) => operation switch
    {
        ISimpleAssignmentOperation assignment => OwnerOf(assignment.Target, context),
        ICompoundAssignmentOperation compound => OwnerOf(compound.Target, context),
        ICoalesceAssignmentOperation coalesce => OwnerOf(coalesce.Target, context),
        IIncrementOrDecrementOperation step => OwnerOf(step.Target, context),
        IEventAssignmentOperation { EventReference: IEventReferenceOperation { Instance: { Type.IsValueType: true } holder } } => holder,
        IInvocationOperation { Instance: { } receiver, TargetMethod: var method } when Mutates(method, context) => receiver,
        IPropertyReferenceOperation { Instance: { } receiver, Property.GetMethod: { } getter } read
            when !IsATarget(read) && Mutates(getter, context) => receiver,
        _ => null,
    };

    /// <summary>The value a target writes a member of, or whose indexer writes it.</summary>
    private static IOperation? OwnerOf(IOperation target, ConversionContext context) =>
        target is IPropertyReferenceOperation { Instance: { } holder, Property: { IsIndexer: true } indexer }
            ? new[] { indexer.GetMethod, indexer.SetMethod }.Any(accessor => accessor is not null && Mutates(accessor, context)) ? holder : null
            : Owner(target);

    /// <summary>Whether <paramref name="matched"/> is matched by a pattern that reads a member which writes it.</summary>
    private static bool ReadByAPattern(IOperation matched, ConversionContext context)
    {
        IEnumerable<IOperation> patterns = matched.Parent switch
        {
            IIsPatternOperation match => [match.Pattern],
            ISwitchExpressionOperation choice when ReferenceEquals(choice.Value, matched) => choice.Arms.Select(arm => arm.Pattern),
            ISwitchOperation choice when ReferenceEquals(choice.Value, matched) =>
                choice.Cases.SelectMany(section => section.Clauses).OfType<IPatternCaseClauseOperation>().Select(clause => clause.Pattern),
            _ => [],
        };
        return patterns.SelectMany(pattern => pattern.DescendantsAndSelf()).OfType<IPropertyReferenceOperation>()
            .Any(read => read.Property.GetMethod is { } getter && Mutates(getter, context));
    }

    /// <summary>Whether a property is named to be written, by the operation around it, which is what copies its value.</summary>
    private static bool IsATarget(IPropertyReferenceOperation property) => property.Parent switch
    {
        ISimpleAssignmentOperation assignment => ReferenceEquals(assignment.Target, property),
        ICompoundAssignmentOperation compound => ReferenceEquals(compound.Target, property),
        ICoalesceAssignmentOperation coalesce => ReferenceEquals(coalesce.Target, property),
        IIncrementOrDecrementOperation => true,
        ITupleOperation tuple => IsAssigned(tuple),
        _ => false,
    };

    /// <summary>Whether a tuple is the left of a deconstruction, <c>(a, b) = (b, a)</c>, which names what is written.</summary>
    private static bool IsAssigned(ITupleOperation tuple) => tuple.Parent is ITupleOperation around
        ? IsAssigned(around)
        : tuple.Parent is IDeconstructionAssignmentOperation assignment && ReferenceEquals(assignment.Target, tuple);

    /// <summary>The value a target writes a member of.</summary>
    internal static IOperation? Owner(IOperation target) => target switch
    {
        IFieldReferenceOperation { Instance: { } owner } => owner,
        IPropertyReferenceOperation { Instance: { } owner, Property.IsIndexer: false } => owner,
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
    /// <param name="guarded">Reads a part of a path behind <c>?.</c>, whose receiver is read once already, and says what writes
    /// it where JavaScript assigns no such one; null for a path with no guard.</param>
    private static bool HoldersBefore(IOperation storage, SyntaxNode at, List<Holder>? holders, ConversionContext context,
        Func<ExpressionSyntax, (JsExpr Read, Place? Writer)?>? guarded = null)
    {
        // Behind a guard what could not be read twice was read once already (ReadOnce), and the value a `?.` found is in a
        // temporary, or is named again.
        bool Reads(IOperation part) => holders is null || guarded is not null || Pure(part) || Found(part);
        bool Found(IOperation part) => part is IConditionalAccessInstanceOperation { Type.IsValueType: false }
            || part is IFieldReferenceOperation { Instance: { } around } && Found(around)
            || part is IArrayElementReferenceOperation element && Found(element.ArrayReference) && element.Indices.All(Pure);
        switch (storage)
        {
            case IInstanceReferenceOperation:
                return true;
            // A foreach or a using variable whose own member writes it is declared so that it can be (IsWrittenIn).
            case ILocalReferenceOperation { Local.RefKind: RefKind.None } local when storage.Parent is not IFieldReferenceOperation || !local.Local.IsForEach && !local.Local.IsUsing:
            // An out or a ref parameter is the caller's variable, reached through its reference (VariableReference).
            case IParameterReferenceOperation { Parameter.RefKind: RefKind.None or RefKind.Out or RefKind.Ref }:
                break;
            case IFieldReferenceOperation field when field.Field.IsStatic ? !field.Field.IsReadOnly : Writable(field, at, context):
                if (field.Instance is { } instance)
                {
                    if (IsMutableValue(instance.Type))
                    {
                        if (!HoldersBefore(instance, at, holders, context, guarded)) return false;
                    }
                    else if (!Reads(instance)) return false;
                }
                break;
            // What a guard reads once is one index alone (ReadOnce): a rectangular array's have to answer the same twice.
            case IArrayElementReferenceOperation element when Reads(element.ArrayReference)
                && element.Indices.All(element.Indices.Length > 1 && guarded is not null ? Pure : Reads):
                break;
            default:
                return false;
        }
        if (storage.Syntax is not ExpressionSyntax syntax) return false;
        if (holders is null) return true;
        // The tail of a `?.` is written over what the guard found, by a copy of its syntax that names it.
        if (guarded is null) syntax = at.DescendantNodesAndSelf().OfType<ExpressionSyntax>().FirstOrDefault(part => context.SemanticHelper.Original(part) == syntax) ?? syntax;
        if ((guarded is null ? (Read: context.Converter.ConvertIr(syntax), Writer: null) : guarded(syntax)) is not var (held, writer)) return false;
        // An element of a rectangular array is written through the class that holds it (#2651).
        if (guarded is null && storage is IArrayElementReferenceOperation { Indices.Length: > 1 }) writer = Strategies.Place.Of(syntax, context);
        holders.Add(new Holder(storage.Type!, held, writer, HeldValues.MayBeThis(storage, context)));
        return true;
    }

    /// <summary>Whether a target, in parentheses or not, is <c>this</c>, which only a member of a struct writes, and in
    /// place: JavaScript gives <c>this</c> no other value.</summary>
    internal static bool IsThis(ExpressionSyntax target) => target.Bare() is ThisExpressionSyntax;

    /// <summary><paramref name="place"/> given <paramref name="value"/>: assigned, and <c>this</c> given its state.</summary>
    internal static string Assigned(ExpressionSyntax target, string place, string value, ConversionContext context) =>
        IsThis(target) ? $"Object.assign({place}, {value})"
        : HeldValues.MayBeThis(target, context) ? Whole(place, value)
        : $"{place} = {value}";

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

    /// <summary>Whether <paramref name="expression"/> only names storage and constants, so that naming it again reads the same
    /// (<see cref="Pure"/>).</summary>
    internal static bool IsStill(ExpressionSyntax expression, ConversionContext context) =>
        context.SemanticHelper.GetOperation(expression.Bare()) is { } operation && Pure(operation);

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

    /// <summary>Whether a part of a path behind <c>?.</c> is the guarded value itself, or a field or an element reached from it.</summary>
    private static bool PureBehindAGuard(IOperation operation) => operation switch
    {
        IConditionalAccessInstanceOperation => true,
        IFieldReferenceOperation { Instance: { } instance } => PureBehindAGuard(instance),
        IArrayElementReferenceOperation element => PureBehindAGuard(element.ArrayReference) && element.Indices.All(Pure),
        _ => false,
    };

    /// <summary>
    /// Whether <c>this</c>, or what a parameter by reference names, leaves the member for somewhere that keeps it: a variable,
    /// an argument, a return, a tuple, an array, a collection or a boxing, each of which C# copies it into, through whatever
    /// chooses it. An argument by <c>ref</c> or <c>in</c> is a reference to it (<see cref="VariableReference"/>), and a
    /// constructor's by <c>in</c> the variable's own value, which the constructor copies where it keeps it, unless it is
    /// generic over its type and cannot. A text reads it at once and keeps nothing.
    /// </summary>
    private static bool FlowsAway(IOperation value)
    {
        return value.Parent switch
        {
            IConversionOperation conversion => ReferenceEquals(conversion.Operand, value) && !ValueFlow.FlowsIntoText(value),
            IVariableInitializerOperation => true,
            ISimpleAssignmentOperation assignment => ReferenceEquals(assignment.Value, value),
            IArgumentOperation { Parameter: { RefKind: RefKind.In or RefKind.RefReadOnlyParameter, ContainingSymbol: IMethodSymbol taker } parameter } =>
                !VariableReference.TakenBy(taker) || !VariableReference.Is(parameter) && parameter.OriginalDefinition.Type is ITypeParameterSymbol,
            IArgumentOperation { Parameter.RefKind: RefKind.None or RefKind.In or RefKind.RefReadOnlyParameter } => true,
            IReturnOperation or IArrayInitializerOperation or ICollectionExpressionOperation => true,
            // A delegate made from one of its methods is made over a box of it.
            IMethodReferenceOperation { Method.IsStatic: false } => true,
            ITupleOperation tuple => !IsAssigned(tuple),
            // What a choice answers goes where the choice does.
            IConditionalOperation choice => !ReferenceEquals(choice.Condition, value) && FlowsAway(choice),
            ICoalesceOperation choice => ReferenceEquals(choice.WhenNull, value) && FlowsAway(choice),
            ICoalesceAssignmentOperation assignment => ReferenceEquals(assignment.Value, value),
            ISwitchExpressionArmOperation { Parent: { } chosen } arm => ReferenceEquals(arm.Value, value) && FlowsAway(chosen),
            // A pattern names what it matches: `this is var held`.
            IIsPatternOperation match => Names(match.Pattern),
            ISwitchExpressionOperation choice => choice.Arms.Any(arm => Names(arm.Pattern)),
            ISwitchOperation choice => choice.Cases.SelectMany(section => section.Clauses)
                .OfType<IPatternCaseClauseOperation>().Any(clause => Names(clause.Pattern)),
            _ => false,
        };

        static bool Names(IOperation pattern) => pattern.DescendantsAndSelf().Any(part => part switch
        {
            IDeclarationPatternOperation declared => declared.DeclaredSymbol is ILocalSymbol { Type: var type } && IsMutableValue(type),
            IRecursivePatternOperation matched => matched.DeclaredSymbol is ILocalSymbol { Type: var type } && IsMutableValue(type),
            _ => false,
        });
    }

    /// <summary>
    /// Whether each method writes its value, per compilation, with the files whose syntax the answer
    /// read: a compile that takes an answer another computed notes those files as its own reads (#1281),
    /// or a save that changed one of them would leave its module stale.
    /// </summary>
    private static readonly ConditionalWeakTable<Compilation, ConcurrentDictionary<IMethodSymbol, (bool Writes, string[] Read)>> Mutating = new();

    /// <summary>
    /// Whether a method, or an accessor, writes the state of the value it is called on: an instance one of a mutable
    /// value whose body assigns a member of <c>this</c> (or of a value <c>this</c> holds), assigns <c>this</c>, or runs one
    /// that does. One that writes a variable <c>this</c> may be (<see cref="HeldValues.NamesThis"/>) does too, a readonly one
    /// among them. A method the compilation does not declare writes nothing the twin can see.
    /// </summary>
    internal static bool Mutates(IMethodSymbol method, ConversionContext context)
    {
        if (method.IsStatic || !IsMutableValue(method.ContainingType)) return false;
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

    private static bool Writes(IMethodSymbol method, Compilation compilation, HashSet<IMethodSymbol> seen)
    {
        if (!seen.Add(method)) return false;
        foreach (var reference in method.ReadDeclarations())
        {
            var syntax = reference.GetSyntax();
            if (compilation.ModelOf(syntax.SyntaxTree)?.GetOperation(syntax) is { } body
                && Writes(body, storage => storage is IInstanceReferenceOperation ? !method.IsReadOnly : HeldValues.NamesThis(storage), compilation, seen))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Whether <paramref name="body"/> writes the parameter named, whole or a member of the value it holds.
    /// </summary>
    internal static bool Writes(IOperation body, IParameterSymbol parameter, Compilation compilation) =>
        Writes(body, storage => storage is IParameterReferenceOperation named
            && SymbolEqualityComparer.Default.Equals(named.Parameter, parameter), compilation, []);

    /// <summary>Whether <paramref name="body"/> writes the storage <paramref name="isStorage"/> names, or a member of the
    /// value it holds.</summary>
    private static bool Writes(IOperation body, Func<IOperation, bool> isStorage, Compilation compilation, HashSet<IMethodSymbol> seen)
    {
        // The storage, or a value it holds in a field.
        bool Within(IOperation? value) => value is not null
            && (isStorage(value) || value is IFieldReferenceOperation { Instance: { } owner } field && IsMutableValue(field.Type) && Within(owner));
        bool Written(IOperation? target) => target switch
        {
            null => false,
            // `(this, n) = (other, 1)` and `(X, Y) = (Y, X)` write each target they name.
            ITupleOperation tuple => tuple.Elements.Any(Written),
            _ => isStorage(target) || Within(Owner(target)),
        };
        return body.Descendants().Any(operation => operation switch
        {
            ISimpleAssignmentOperation assignment => Written(assignment.Target),
            IDeconstructionAssignmentOperation deconstruction => Written(deconstruction.Target),
            ICompoundAssignmentOperation compound => Written(compound.Target),
            ICoalesceAssignmentOperation coalesce => Written(coalesce.Target),
            IIncrementOrDecrementOperation step => Written(step.Target),
            // Handed by reference to a method that may write it (`Swap(ref A, ref B)`).
            IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } byReference => Written(byReference.Value),
            IInvocationOperation { Instance: { } receiver, TargetMethod: { IsStatic: false } called } => Within(receiver) && Runs(called),
            // A getter, and an accessor of an indexer, whose write names no member of the value.
            IPropertyReferenceOperation { Instance: { } receiver, Property: var property } => Within(receiver)
                && (Runs(property.GetMethod) || property.IsIndexer && Runs(property.SetMethod)),
            IEventAssignmentOperation { EventReference: IEventReferenceOperation { Instance: { } holder } } => Within(holder) && IsMutableValue(holder.Type),
            _ => false,
        });

        bool Runs(IMethodSymbol? member) => member is not null && IsMutableValue(member.ContainingType) && Writes(member, compilation, seen);
    }
}
