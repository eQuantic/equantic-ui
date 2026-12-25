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
/// assignment, an increment, an out or a ref that names it), or a method that writes the value's own
/// state is called on it, the variable, parameter, field or array element that holds it is given a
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
    /// <c>this</c> of a mutable struct, or a value a parameter by reference names, where it leaves the member for somewhere
    /// that keeps it, as a copy: each may be written in place (<see cref="HeldValues"/>), so what holds it would change with
    /// it. Asked before the conversions around it are written (<see cref="ValueFlow"/>), which take the copy: around one of
    /// the app's own, <c>int n = this;</c> copied the number.
    /// </summary>
    public static JsExpr Kept(ExpressionSyntax node, JsExpr translated, ConversionContext context) =>
        node is ThisExpressionSyntax or IdentifierNameSyntax && context.SemanticHelper.GetOperation(node) is { } value
        && value is IInstanceReferenceOperation or IParameterReferenceOperation { Parameter.RefKind: not RefKind.None }
        && IsMutableValue(value.Type) && FlowsAway(value)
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

        // A delegate made from a method of a value is made over a copy of it, as C# boxes the receiver when
        // it makes the delegate: `Action<int> f = p.Move; f(4);` moves the delegate's copy and leaves `p` as
        // it was, where the twin bound the delegate to `p` itself (found by Copilot's second review of #697).
        // An implicit `this` is the identifier's to copy (Captured).
        if (IsMutableValue(operation.Type) && operation.Parent is IMethodReferenceOperation { Method.IsStatic: false } reference
            && ReferenceEquals(reference.Instance, operation))
            return Copy(operation.Type!, translated);

        // A deconstruction into members of values (`(a.X, a.Y) = (1, 2)`) copies each one where it writes it, after
        // the values are read and the targets before it are written (DeconstructionPattern, #2653).
        // An out that names a member of a value (`p.Deconstruct(out next.X, out next.Y)`) writes it
        // when the call answers, as an assignment does (#2561). What an earlier out of the call replaces first
        // is copied where it is written (CopiedAtTheWrite). Where the call takes a reference, that is what copies it
        // (VariableReference).
        var holders = new List<Holder>();
        if (operation is IInvocationOperation handing
            && (DeconstructionPattern.IsTheCompilers(handing.TargetMethod) || !VariableReference.TakenBy(handing.TargetMethod)))
            foreach (var argument in handing.Arguments.Where(argument => handing.Syntax is InvocationExpressionSyntax call
                         && call.ArgumentList.Span.Contains(argument.Syntax.Span)))
            {
                var written = HoldersOf(argument, context);
                holders.AddRange(written.Take(CopiedBeforeTheCall(argument, written)));
            }

        // What the body holds by its object and may write through a reference too is a value of its variable's own.
        foreach (var held in HeldValues.Of(operation, context))
            if (HoldersOf(held, node, context) is { } own) holders.AddRange(own);

        if (Written(operation, context) is { } owner && IsMutableValue(owner.Type))
        {
            // A mutating call on a temporary (a property's or a call's result), or on storage C# never writes
            // through (a foreach or using variable, an `in` parameter, a readonly field outside its
            // constructor), runs on a copy, as C# runs it on the temporary or on a defensive copy.
            if (operation is IInvocationOperation
                && (owner is IPropertyReferenceOperation or IInvocationOperation || ReadOnlyStorage(owner, node, context))
                && translated is JsCall { Target: JsMember callee } call)
            {
                translated = call with { Target = callee with { Target = Copy(owner.Type!, callee.Target) } };
            }
            else
            {
                var path = new List<Holder>();
                if (HoldersBefore(owner, node, path, context)) holders.AddRange(path);
            }
        }
        return Sequence(holders, translated);
    }

    /// <summary>
    /// A write behind <c>?.</c>, after the copies the values along its path need: <c>b?.Pair.N = 2</c> leaves another name of the
    /// pair as it was, as the same write with no guard does (#2665). <paramref name="place"/> writes a part of the path over the
    /// guarded value, over what was read once already.
    /// </summary>
    internal static JsExpr BehindAGuard(AssignmentExpressionSyntax assignment, JsExpr write, Func<ExpressionSyntax, JsExpr?> place, ConversionContext context)
    {
        if (context.SemanticHelper.GetOperation(assignment) is not { } operation
            || Written(operation, context) is not { } owner || !IsMutableValue(owner.Type)) return write;
        var holders = new List<Holder>();
        return HoldersBefore(owner, assignment, holders, context, place) ? Sequence(holders, write) : write;
    }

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
        context.SemanticHelper.GetOperation(Bare(target)) is { } operation && Owner(operation) is { } owner
        && IsMutableValue(owner.Type) && HoldersBefore(owner, target, holders: null, context);

    /// <summary>A target without the parentheses around it, which are no operation of their own.</summary>
    private static ExpressionSyntax Bare(ExpressionSyntax target)
    {
        while (target is ParenthesizedExpressionSyntax parenthesized) target = parenthesized.Expression;
        return target;
    }

    /// <summary>Whether a value of <paramref name="written"/> can be the very one a place of <paramref name="held"/>
    /// holds, so that writing it may replace what the place was given: a struct of the same type, or a tuple.</summary>
    internal static bool Replaces(ITypeSymbol? written, ITypeSymbol held) =>
        written is not null && (written.IsTupleType && held.IsTupleType || SymbolEqualityComparer.Default.Equals(written, held));

    /// <summary>
    /// The copies the write of <paramref name="argument"/> takes once the outs before it have theirs: one of them can have
    /// replaced the value it writes a member of with one another name still holds. After
    /// <c>put.Deconstruct(out cell, out cell.Value)</c> assigns <c>cell</c>, it is the very object <c>put.At</c> is, where C#
    /// assigned a copy. Each is followed by the comma the write stands after.
    /// </summary>
    /// <param name="argument">The out or the ref.</param>
    /// <param name="holders">The values it writes a member of, by the places the write names.</param>
    /// <param name="context">The conversion the call is part of.</param>
    internal static string CopiedAtTheWrite(IArgumentOperation argument, IReadOnlyList<Holder> holders, ConversionContext context)
    {
        // Ahead of the call a place whose evaluation has effects is given no copy (HoldersOf), so all of its are taken here.
        var before = HoldersOf(argument, context).Count > 0 ? CopiedBeforeTheCall(argument, holders) : 0;
        return string.Concat(holders.Skip(before).Select(holder => $"{JsExprWriter.Write(holder.Copied)}, "));
    }

    /// <summary>
    /// How many of the values an out or a ref writes a member of are given their copy before the call: those outside the
    /// first one an earlier out can replace, whose type is its own, and none of a variable the call itself declares
    /// (<c>out Cell cell, out cell.Value</c>), which holds nothing yet.
    /// </summary>
    private static int CopiedBeforeTheCall(IArgumentOperation argument, IReadOnlyList<Holder> holders)
    {
        if (holders.Count == 0 || argument.Parent is not IInvocationOperation call) return holders.Count;
        var storage = argument.Value;
        while (Owner(storage) is { } owner) storage = owner;
        if (storage is ILocalReferenceOperation { Local: var local }
            && local.ReadDeclarations().Any(reference => call.Syntax.Span.Contains(reference.Span)))
            return 0;

        // A record's own Deconstruct assigns its parts in the record's order, any other call as they are written.
        var inTheRecordsOrder = DeconstructionPattern.IsTheCompilers(call.TargetMethod);
        var assigned = call.Arguments
            .Where(other => other.Parameter?.RefKind is RefKind.Out or RefKind.Ref && other.Value is not IDiscardOperation
                && (inTheRecordsOrder
                    ? other.Parameter.Ordinal < argument.Parameter!.Ordinal
                    : other.Syntax.SpanStart < argument.Syntax.SpanStart))
            .Select(other => other.Parameter!.Type)
            .ToList();
        return holders.TakeWhile(holder => !assigned.Any(type => Replaces(type, holder.Type))).Count();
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
    internal static JsExpr Copy(ITypeSymbol type, JsExpr value) =>
        type.IsTupleType
            ? JsExpr.Array([JsExpr.Spread(value)])
            : JsExpr.Call(JsExpr.Member(value, "$clone"));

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
        ISimpleAssignmentOperation assignment => Owner(assignment.Target),
        ICompoundAssignmentOperation compound => Owner(compound.Target),
        ICoalesceAssignmentOperation coalesce => Owner(coalesce.Target),
        IIncrementOrDecrementOperation step => Owner(step.Target),
        IInvocationOperation { Instance: { } receiver, TargetMethod: var method } when Mutates(method, context) => receiver,
        _ => null,
    };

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
    /// <param name="guarded">Writes a part of a path behind <c>?.</c>, whose receiver is read once already; null for a path
    /// with no guard.</param>
    private static bool HoldersBefore(IOperation storage, SyntaxNode at, List<Holder>? holders, ConversionContext context,
        Func<ExpressionSyntax, JsExpr?>? guarded = null)
    {
        // Behind a guard what could not be read twice was read once already (ReadOnce).
        bool Reads(IOperation part) => holders is null || guarded is not null || Pure(part);
        switch (storage)
        {
            case IInstanceReferenceOperation:
                return true;
            case ILocalReferenceOperation { Local: { RefKind: RefKind.None, IsForEach: false, IsUsing: false } }:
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
            case IArrayElementReferenceOperation element when Reads(element.ArrayReference) && element.Indices.All(Reads):
                break;
            default:
                return false;
        }
        if (storage.Syntax is not ExpressionSyntax syntax) return false;
        if (holders is null) return true;
        if ((guarded is null ? context.Converter.ConvertIr(syntax) : guarded(syntax)) is not { } held) return false;
        holders.Add(new Holder(storage.Type!, held));
        return true;
    }

    /// <summary>Whether a target, in parentheses or not, is <c>this</c>, which only a member of a struct writes, and in
    /// place: JavaScript gives <c>this</c> no other value.</summary>
    internal static bool IsThis(ExpressionSyntax target) => Bare(target) is ThisExpressionSyntax;

    /// <summary><paramref name="place"/> given <paramref name="value"/>: assigned, and <c>this</c> given its state.</summary>
    internal static string Assigned(ExpressionSyntax target, string place, string value) =>
        IsThis(target) ? $"Object.assign({place}, {value})" : $"{place} = {value}";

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
    /// chooses it. An argument by <c>in</c> is the variable itself, which the method called copies where it keeps it, unless
    /// the method is generic over its type and cannot. One by <c>ref</c> is a reference to it
    /// (<see cref="VariableReference"/>). A text reads it at once and keeps nothing.
    /// </summary>
    private static bool FlowsAway(IOperation value)
    {
        return value.Parent switch
        {
            IConversionOperation conversion => ReferenceEquals(conversion.Operand, value) && !ValueFlow.FlowsIntoText(value),
            IVariableInitializerOperation => true,
            ISimpleAssignmentOperation assignment => ReferenceEquals(assignment.Value, value),
            IArgumentOperation { Parameter: { RefKind: RefKind.In or RefKind.RefReadOnlyParameter, ContainingSymbol: IMethodSymbol taker } parameter } =>
                parameter.OriginalDefinition.Type is ITypeParameterSymbol || !VariableReference.TakenBy(taker),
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

        // `(a, b) = (b, a)`: the tuple on the left names what is written, and hands nothing over.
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
        if (method.IsStatic || method.IsReadOnly || !IsMutableValue(method.ContainingType)) return false;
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
                && Writes(body, storage => storage is IInstanceReferenceOperation, compilation, seen))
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
            IInvocationOperation { Instance: { } receiver, TargetMethod: { IsStatic: false, IsReadOnly: false } called } =>
                Within(receiver) && IsMutableValue(called.ContainingType) && Writes(called, compilation, seen),
            _ => false,
        });
    }
}
