using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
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
/// (<see cref="Kept"/>).
/// </para>
/// <para>
/// A method that writes its value runs on STORAGE or on a copy, and what it is called on says which
/// (<see cref="RunsOnItself"/>), never a list of the values met so far (#2857), and a getter is a method too: a variable,
/// a field and an element are storage, and everything else, a property's value, a call's, a choice between two, an
/// unboxing, is a value C# copies before the method runs, as the value handed to an operator or written
/// as text is. An iterator and an async method start from a copy of their own, whatever they are called on
/// (<see cref="StartsOnACopy"/>).
/// </para>
/// <para>
/// A body generic over a type parameter is written once for the struct and for the class that stand for it, so it copies on
/// write as any other body does, and asks the value for its copy, which a class answers with itself (<see cref="IsCopied"/>).
/// Who calls it copies nothing for it.
/// </para>
/// <para>
/// The names of the storage are evaluated once, and before the copy, by the write around them
/// (<see cref="StorageWrite"/>), by the reference a call hands (<see cref="VariableReference"/>) and by a deconstruction for
/// each of its targets (<see cref="DeconstructionPattern"/>), which copies each where it writes it. A write is done in place
/// where nothing is open to declare what those names are held in.
/// </para>
/// </summary>
internal static class ValueCopies
{
    /// <summary>
    /// <c>this</c> of a mutable struct, or a value a parameter by reference names, where it leaves the member for somewhere
    /// that keeps it, as a copy: each may be written in place (<see cref="HeldValues"/>), so what holds it would change with
    /// it. So may what an assignment to <c>this</c> answers, by whichever name (<c>var kept = this = next;</c>), and what code
    /// outside the struct reads of a variable the struct's own member writes by name (<see cref="IsWrittenByName"/>). Asked before
    /// the conversions around it are written (<see cref="ValueFlow"/>), which take the copy: around one of the app's own,
    /// <c>int n = this;</c> copied the number. A field and an element may hold no value yet: a <c>T</c>'s nobody assigned, and a
    /// static read while the statics are being given their first values.
    /// </summary>
    public static JsExpr Kept(ExpressionSyntax node, JsExpr translated, ConversionContext context) =>
        // The parentheses around it are the same operation, and hand on the copy it is.
        !ReferenceEquals(node.Bare(), node) || context.SemanticHelper.GetOperation(node) is not { } value || !IsKept(value, context) ? translated
        : IsBoxing(value) && ValuesBehindInterfaces.AreWrittenInABox(value.Type!, CompilationOf(context)) ? Box(value.Type!, translated, context)
        : value is IInstanceReferenceOperation or IParameterReferenceOperation || AssignsThis(value, context) ? Copy(value.Type!, translated, context)
        : CopyOrNull(value.Type!, translated, context);

    /// <summary>Whether <paramref name="value"/> leaves the member as a copy (<see cref="Kept"/>).</summary>
    private static bool IsKept(IOperation value, ConversionContext context) => IsMutableValue(value.Type)
        && (value is IInstanceReferenceOperation or IParameterReferenceOperation { Parameter.RefKind: not RefKind.None }
            || HeldValues.MayBeThis(value, context) || AssignsThis(value, context) || IsWrittenByName(value, context))
        && FlowsAway(value, context);

    /// <summary>The translation of <paramref name="node"/>, after what its <paramref name="write"/> evaluates first and the
    /// copies a write of a value needs, and as a copy where what takes it keeps a value of its own.</summary>
    public static JsExpr Settle(ExpressionSyntax node, JsExpr translated, StorageWrite? write, ConversionContext context)
    {
        var operation = context.SemanticHelper.GetOperation(node);
        if (operation is null) return translated;
        // `this` is no storage a write is made ready for. Anything else is, whoever takes what it answers: `holder.Own.Up() is
        // { Next: 2 }` writes `holder.Own`, and what it answers is tested as a copy.
        if (operation is not IInstanceReferenceOperation)
        {
            IReadOnlyList<JsExpr> evaluated = write?.Before ?? [];
            translated = Sequence(write is { TakesItsCopies: true } ? evaluated : [.. evaluated, .. Before(node, context)], translated);
        }
        if (operation is { Type: { } boxed } and not IInstanceReferenceOperation && !IsKept(operation, context) && IsBoxing(operation) && HasABoxOfItsOwn(boxed, context))
            return Box(boxed, translated, context);
        if (!IsCopied(operation.Type, context)) return translated;

        // A pattern may run a member that writes the value it asks: on the variable itself, which is given its copy first, or
        // on a copy of anything else, `this` among it (#2963). A value just made is nobody else's.
        if (operation.Parent is { } around && IsTestedBy(around, operation) && !IsNew(operation) && IsWrittenByAPattern(operation.Type, around, context))
            return MatchedInPlace(around, context) is not null ? Owned(operation.Type!, translated, context)
                : IsKept(operation, context) ? translated : Copy(operation.Type!, translated, context);
        // A delegate made from a method of a value is made over a copy of it, as C# boxes the receiver when
        // it makes the delegate: `Action<int> f = p.Move; f(4);` moves the delegate's copy and leaves `p` as
        // it was, where the twin bound the delegate to `p` itself (found by Copilot's second review of #697).
        // An implicit `this` is the identifier's to copy (Captured), and a type parameter's value the runtime's, which knows
        // there whether it is a struct (DelegateIdentity).
        return operation is not IInstanceReferenceOperation && !IsKept(operation, context) && IsMutableValue(operation.Type)
            && operation.Parent is IMethodReferenceOperation { Method.IsStatic: false } reference && ReferenceEquals(reference.Instance, operation)
                ? Copy(operation.Type!, translated, context) : translated;
    }

    /// <summary>
    /// Whether C# boxes <paramref name="value"/>, and the box is kept. A boxing makes a box of its own: <c>object a = p; object b = p;</c> are two
    /// boxes in C#, which ReferenceEquals tells apart, where the twin handed both the one object (found by Copilot's review of
    /// #697). A tuple boxed on its way into TEXT is not kept: ValueFlow has already written its text from it, which reads the
    /// tuple and holds nothing of it, and a copy taken around that text spread the string into its characters, <c>(,1,,, ,2,)</c>
    /// (#762). An operator of the type's own to a class or a text is no boxing: what arrives is what the operator answered, which
    /// has nothing to copy (#2665). And a tuple whose items are boxed one by one is an array of its own by now, which says
    /// which of them are in a box: a copy would not (#3169).
    /// </summary>
    private static bool IsBoxing(IOperation value) =>
        value.Parent is IConversionOperation { Type.IsReferenceType: true, OperatorMethod: null } boxing
        && ReferenceEquals(boxing.Operand, value) && !ValueFlow.FlowsIntoText(value) && !IsBoxedAsACopy(boxing)
        && !Boxing.IsRemade(boxing.Operand.Type, boxing.Type);

    /// <summary>Whether the box C# makes of a value of <paramref name="type"/> is an object of its own here: a mutable value's, and
    /// a type parameter's that a struct of the build may stand for whose box may be written, whatever the body itself writes through
    /// it (#3363).</summary>
    internal static bool HasABoxOfItsOwn(ITypeSymbol type, ConversionContext context) =>
        IsCopied(type, context) || ValuesBehindInterfaces.AreWrittenInABox(type, CompilationOf(context));

    /// <summary>The box C# makes of a value of <paramref name="type"/>: a copy, known for a box where an interface may write it, since a
    /// generic body whose type parameter is that interface shares the box and copies a struct.</summary>
    internal static JsExpr Box(ITypeSymbol type, JsExpr value, ConversionContext context) =>
        ValuesBehindInterfaces.AreWrittenInABox(type, CompilationOf(context)) ? OfStructs(Eq.StructsBox, value, context) : Copy(type, value, context);

    /// <summary>Whether a value of <paramref name="type"/>, one <paramref name="input"/> held, comes out of a box known for one, and is a copy
    /// of it by then.</summary>
    internal static bool IsTakenOutOfItsBox(ITypeSymbol? input, ITypeSymbol? type, ConversionContext context) =>
        input is { IsReferenceType: true } && type is INamedTypeSymbol && ValuesBehindInterfaces.AreWrittenInABox(type, CompilationOf(context));

    /// <summary>The struct in the box <paramref name="value"/> is, a copy of it.</summary>
    internal static JsExpr OutOfItsBox(JsExpr value, ConversionContext context) => OfStructs(Eq.StructsOf, value, context);

    private static JsExpr OfStructs(string helper, JsExpr value, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        return JsExpr.Call(JsExpr.Identifier(helper), value);
    }

    /// <summary>The tuple a <paramref name="boxing"/> takes, as the copy its box holds. The text .NET writes for it is told of that
    /// copy (<see cref="Boxing.Held"/>), and a copy taken around it was told nothing.</summary>
    internal static JsExpr Boxed(IConversionOperation boxing, JsExpr tuple, ConversionContext context) =>
        IsBoxedAsACopy(boxing) && !IsNew(boxing.Operand) && !IsKept(boxing.Operand, context) ? Copy(boxing.Operand.Type!, tuple, context) : tuple;

    /// <summary>Whether the conversion of a tuple writes the copy itself (<see cref="Boxed"/>). A cast is written around the
    /// value it converts, which is copied already.</summary>
    private static bool IsBoxedAsACopy(IConversionOperation conversion) =>
        conversion is { IsImplicit: true, Operand.Type.IsTupleType: true } && !Boxing.IsRemade(conversion.Operand.Type, conversion.Type)
        && !Boxing.ReadThrough(conversion) && !Boxing.IsPrinted(conversion)
        && Boxing.IsKept(conversion.Operand.Type, conversion.Type, conversion);

    /// <summary>
    /// The type parameter <paramref name="value"/> is taken as where it is handed by value to a body of the app's that is generic
    /// over its type: as a <c>T</c>, a <c>T?</c>, one of the values a call lists for a <c>params</c> of them, or the receiver of
    /// an extension block's member.
    /// </summary>
    internal static ITypeParameterSymbol? TakenAs(IOperation value)
    {
        var taker = value.Parent;
        while (taker is IConversionOperation { IsImplicit: true, OperatorMethod: null } or IArrayInitializerOperation or IArrayCreationOperation { IsImplicit: true }
               or ICollectionExpressionOperation { IsImplicit: true })
            taker = taker.Parent;
        var handed = taker is IArgumentOperation { Parameter: { } listed } ? listed
            : taker is not null && RunBy(taker) is { Member.ContainingType.ExtensionParameter: { } receiver } ? receiver : null;
        if (handed is not { RefKind: RefKind.None } parameter || !parameter.Locations.Any(location => location.IsInSource)) return null;
        var taken = parameter.OriginalDefinition.Type;
        if (parameter.IsParams) taken = taken switch
        {
            IArrayTypeSymbol { ElementType: var element } => element,
            INamedTypeSymbol { TypeArguments: [var element] } => element,
            _ => taken,
        };
        return (taken.UnwrapNullable() ?? taken) as ITypeParameterSymbol;
    }

    /// <summary>The copies the write <paramref name="node"/> makes needs, outermost first, each once.</summary>
    internal static IReadOnlyList<JsExpr> Before(ExpressionSyntax node, ConversionContext context)
    {
        var at = context.SemanticHelper.Original(node);
        var holders = new List<Holder>();
        var operation = context.SemanticHelper.GetOperation(node);
        if (operation is null) return [];
        // What the body holds by its object and may write through a reference too is a value of its variable's own.
        foreach (var held in HeldValues.Of(operation, context))
            if (HoldersOf(held, at, context) is { } own) holders.AddRange(own);
        switch (operation)
        {
            // An out or a ref that names a member of a value (`int.TryParse(text, out next.X)`) writes it, as an
            // assignment does (#2561). Where the call takes a reference, that is what copies it (VariableReference), and a
            // record's own Deconstruct copies where it writes each (AtTheWrites).
            case IInvocationOperation call:
                if (!VariableReference.TakenBy(call.TargetMethod))
                    foreach (var argument in call.Arguments) holders.AddRange(HoldersOf(argument, context));
                Into(StorageItWrites(call, at, context));
                break;
            case { } read when RunBy(read) is not null:
                Into(StorageItWrites(read, at, context));
                break;
            // A deconstruction into members of values (`(a.X, a.Y) = (1, 2)`) copies each one where it writes it, after
            // the values are read and the targets before it are written (DeconstructionPattern, #2653).
            case IDeconstructionAssignmentOperation:
                break;
            case IConditionalAccessOperation access:
                Into(ReceiverItWrites(access, at, context));
                break;
            case { } write:
                foreach (var target in Targets(write).Where(target => IsWrittenInto(target, context))) Into(Owner(target));
                break;
        }
        return [.. holders.Select(holder => holder.Copied).DistinctBy(JsExprWriter.Write)];

        void Into(IOperation? owner)
        {
            var path = new List<Holder>();
            if (owner is not null && IsCopied(owner.Type, context) && HoldersBefore(owner, at, path, isEvaluated: false, context)) holders.AddRange(path);
        }
    }

    /// <summary>
    /// The translation of <paramref name="node"/>, a copy of it where C# runs a method that writes its own value on one:
    /// <paramref name="node"/> is a value the method is called on, and no storage (<see cref="RunsOnItself"/>), or one handed to
    /// an operator or written as text, which C# passes by value whatever it is. Taken where the value itself is
    /// converted, before the call is written around it, so it does not depend on which strategy writes the call (#2672),
    /// nor on the shape it writes.
    /// </summary>
    internal static JsExpr OnACopy(ExpressionSyntax node, JsExpr translated, ConversionContext context) =>
        context.SemanticHelper.GetOperation(node) is { Type: { } type } value && IsCopied(type.UnwrapNullable() ?? type, context) && !IsNew(value)
        && IsWrittenAsAValue(value, context.SemanticHelper.Original(node), context)
            ? type.IsNullableValue() ? CopyOrNull(type.UnwrapNullable()!, translated, context) : Copy(type, translated, context)
            : translated;

    /// <summary>
    /// The storage a null-conditional access writes the value of: <c>held?.Step()</c> and <c>held?.N = 5</c> over a type parameter's
    /// value write the variable itself, as <c>held.Step()</c> does. Null for any other receiver: the value inside a nullable is
    /// copied out of it, and so is one that is no storage (<see cref="RunsOnItself"/>).
    /// </summary>
    internal static IOperation? ReceiverItWrites(IConditionalAccessOperation access, SyntaxNode at, ConversionContext context) =>
        access.Operation is { Type: ITypeParameterSymbol } receiver && RunsOnItself(receiver, at, context)
        && access.WhenNotNull.DescendantsAndSelf().Any(each => WritesAReceiver(each, context, on => ReferenceEquals(Received(on), receiver)))
            ? receiver
            : null;

    /// <summary>Whether <paramref name="operation"/> writes the value of what a null-conditional access took, where <paramref name="isIt"/>
    /// says it is the one asked of.</summary>
    private static bool WritesAReceiver(IOperation operation, ConversionContext context, Func<IConditionalAccessInstanceOperation, bool> isIt) =>
        RunBy(operation) is { On: IConditionalAccessInstanceOperation on } && isIt(on) && WritesItsValue(operation, context)
        || Targets(operation).Any(target => Owner(target) is IConditionalAccessInstanceOperation of && isIt(of) && IsWrittenInto(target, context));

    /// <summary>What a null-conditional access tested and its tail names, <paramref name="named"/> being that name; the operation itself
    /// where it is none.</summary>
    private static IOperation? Received(IOperation? named)
    {
        if (named is not IConditionalAccessInstanceOperation) return named;
        for (var part = named; part.Parent is { } around; part = around)
            if (around is IConditionalAccessOperation access && ReferenceEquals(access.WhenNotNull, part)) return access.Operation;
        return named;
    }

    /// <summary>A member of <c>this</c> written bare, a method called or a getter read, on a copy where the member around it may
    /// not write the value: no C# of its own names that <c>this</c>, so its copy is taken here.</summary>
    internal static JsExpr OnACopyOfThis(ExpressionSyntax node, JsExpr translated, ConversionContext context)
    {
        if (translated is not (JsMember or JsCall { Target: JsMember })
            || context.SemanticHelper.GetOperation(node) is not { } own
            || RunBy(own) is not { On: IInstanceReferenceOperation { IsImplicit: true, Type: { } type } self }
            || !WritesItsValue(own, context) || RunsInPlace(own, self, context.SemanticHelper.Original(node), context))
            return translated;
        JsMember Copied(JsMember member) => member with { Target = Copy(type, member.Target, context) };
        return translated is JsCall { Target: JsMember callee } call ? call with { Target = Copied(callee) } : Copied((JsMember)translated);
    }

    /// <summary>Whether C# runs a method that writes <paramref name="value"/> on a copy of it.</summary>
    private static bool IsWrittenAsAValue(IOperation value, SyntaxNode at, ConversionContext context) => value.Parent switch
    {
        { } around when RunBy(around) is { On: { } on } && ReferenceEquals(on, value) => WritesItsValue(around, context) && !RunsInPlace(around, value, at, context),
        // A setter and an event's accessor are methods too. C# lets code write a member of a value that is no storage where the value is
        // a type parameter's, which may be a class, and a struct's is written on a copy nothing reads again.
        { } member when value.Type is ITypeParameterSymbol && ReferenceEquals(Owner(member), value) && IsWritten(member) =>
            IsWrittenInto(member, context) && !RunsOnItself(value, at, context),
        // A record struct's `==` calls its Equals on the left one, a nullable one's value included.
        _ when EqualityAsking(value) is { Parameters: [{ Type: var compared }, ..] } => Overrides(compared, "Equals", compared, context),
        _ => ValueFlow.FlowsIntoText(value) && Overrides(value.Type!.UnwrapNullable() ?? value.Type!, nameof(ToString), null, context),
    };

    /// <summary>
    /// Whether the pattern-matching operation that <paramref name="part"/> is, or is a part of, runs a member that writes the
    /// value of <paramref name="type"/> it asks: a getter one of its patterns reads, and the <c>Deconstruct</c> the positions
    /// of one take. Every value of the type the operation reaches is then a copy, the ones no such member asks among them.
    /// </summary>
    internal static bool IsWrittenByAPattern(ITypeSymbol? type, IOperation part, ConversionContext context)
    {
        if (!IsCopied(type, context)) return false;
        var operation = part;
        while (operation is not (null or IIsPatternOperation or ISwitchExpressionOperation or ISwitchOperation)) operation = operation.Parent;
        IEnumerable<IOperation> patterns = operation switch
        {
            IIsPatternOperation match => [match.Pattern],
            ISwitchExpressionOperation choice => choice.Arms.Select(arm => arm.Pattern),
            ISwitchOperation choice => choice.Cases.SelectMany(section => section.Clauses).OfType<IPatternCaseClauseOperation>().Select(clause => clause.Pattern),
            _ => [],
        };
        return patterns.SelectMany(pattern => pattern.DescendantsAndSelf())
            .Select(asked => asked is IRecursivePatternOperation { DeconstructSymbol: IMethodSymbol taken } ? taken : RunBy(asked)?.Member)
            .Any(member => member is not null && (type is ITypeParameterSymbol || SymbolEqualityComparer.Default.Equals(member.ContainingType, type))
                && WritesA(type, member, context));
    }

    /// <summary>Whether <paramref name="value"/> is what the pattern-matching operation <paramref name="around"/> tests.</summary>
    private static bool IsTestedBy(IOperation around, IOperation value) => around switch
    {
        IIsPatternOperation match => ReferenceEquals(match.Value, value),
        ISwitchExpressionOperation choice => ReferenceEquals(choice.Value, value),
        ISwitchOperation choice => ReferenceEquals(choice.Value, value),
        _ => false,
    };

    /// <summary>
    /// The variable the pattern-matching operation <paramref name="around"/> runs its members on: a local, or a parameter by
    /// value, that it tests by name and that no guard could change. C#'s compiler tests it where it is, so
    /// <c>cell is (3, 4)</c>, over a <c>Deconstruct</c> that writes its value, writes <c>cell</c>. Null where it tests a copy: of anything
    /// else, a parameter of the type's own list that the instance holds among it, which C# reads from a field, and in a switch
    /// statement, whose variable a Debug build copies and a Release one does not.
    /// </summary>
    private static IOperation? MatchedInPlace(IOperation around, ConversionContext context)
    {
        var tested = around switch
        {
            IIsPatternOperation match => match.Value,
            ISwitchExpressionOperation choice when choice.Arms.All(arm => arm.Guard is null or { ConstantValue.HasValue: true }) => choice.Value,
            _ => null,
        };
        return tested is ILocalReferenceOperation
            || tested is IParameterReferenceOperation { Parameter: { RefKind: RefKind.None } parameter } && !parameter.IsHeldByItsInstance(tested.SemanticModel) ? tested : null;
    }

    /// <summary>The equality C# writes for a record, where <paramref name="value"/> is its first operand, made a nullable one for
    /// it or as it is.</summary>
    private static IMethodSymbol? EqualityAsking(IOperation value)
    {
        var operand = value.Parent is IConversionOperation { IsImplicit: true, Type: { } type } lifted && type.IsNullableValue() ? lifted : value;
        return operand.Parent is IBinaryOperation { OperatorMethod: { IsImplicitlyDeclared: true } equality } binary && ReferenceEquals(binary.LeftOperand, operand)
            ? equality
            : null;
    }

    /// <summary>Whether the method of that name <paramref name="type"/> declares, which takes a <paramref name="parameter"/> or
    /// nothing, writes its value.</summary>
    private static bool Overrides(ITypeSymbol type, string name, ITypeSymbol? parameter, ConversionContext context) =>
        type.GetMembers(name).OfType<IMethodSymbol>().Any(method => method.Parameters.Length == (parameter is null ? 0 : 1)
            && (parameter is null || SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, parameter)) && Mutates(method, context));

    /// <summary>
    /// The member an operation runs on a value, and the value it runs on: a call's method, and the getter of a property or an
    /// indexer that is read, which is a method that can write its value as any other. Null for a property that is written, whose
    /// copy the write around it takes, and for any other operation.
    /// </summary>
    private static (IOperation? On, IMethodSymbol Member)? RunBy(IOperation operation) => operation switch
    {
        IInvocationOperation call => (call.Instance, call.TargetMethod),
        IPropertyReferenceOperation { Property.GetMethod: { } getter } read when !IsWritten(read) => (read.Instance, getter),
        IImplicitIndexerReferenceOperation { IndexerSymbol: IPropertySymbol { GetMethod: { } getter } } read when !IsWritten(read) => (read.Instance, getter),
        _ => null,
    };

    /// <summary>Whether reading a property that is written too, as a compound does, writes the value it is of.</summary>
    internal static bool ReadingWrites(IOperation target, ConversionContext context) => target switch
    {
        IPropertyReferenceOperation { Property.GetMethod: { } getter } read => WritesA(read.Instance?.Type, getter, context),
        IImplicitIndexerReferenceOperation { IndexerSymbol: IPropertySymbol { GetMethod: { } getter } } read => WritesA(read.Instance.Type, getter, context),
        _ => false,
    };

    /// <summary>Whether <paramref name="target"/> is what an assignment, a step, a subscription or a deconstruction writes.</summary>
    private static bool IsWritten(IOperation target)
    {
        while (target.Parent is ITupleOperation tuple) target = tuple;
        return target.Parent switch
        {
            IAssignmentOperation assignment => ReferenceEquals(assignment.Target, target),
            IIncrementOrDecrementOperation => true,
            IEventAssignmentOperation subscription => ReferenceEquals(subscription.EventReference, target),
            _ => false,
        };
    }

    /// <summary>Whether a call, or a property's read, runs a member that writes the state of the value it runs on.</summary>
    private static bool WritesItsValue(IOperation operation, ConversionContext context) =>
        RunBy(operation) is { } run && WritesA(run.On?.Type, run.Member, context);

    /// <summary>Whether <paramref name="member"/>, run on a value of <paramref name="type"/>, writes it. On one of a type
    /// parameter it is the constraint's, and writes the value where a struct of the build answers it with a method that
    /// does (<see cref="ValuesBehindInterfaces"/>).</summary>
    internal static bool WritesA(ITypeSymbol? type, IMethodSymbol member, ConversionContext context) => type is ITypeParameterSymbol parameter
        ? !parameter.IsReferenceType && ValuesBehindInterfaces.Writes(member, CompilationOf(context))
        : Mutates(member, context);

    /// <summary>Whether writing <paramref name="target"/>, a member, writes the value it is a member of: a setter of a type
    /// parameter's constraint is a method as any other (<see cref="WritesA"/>), and any other member is the value's own.</summary>
    internal static bool IsWrittenInto(IOperation target, ConversionContext context) =>
        Owner(target)?.Type is not ITypeParameterSymbol of || AccessorsOf(target).Any(accessor => WritesA(of, accessor, context));

    /// <summary>What writing <paramref name="target"/>, a property or an event, may run.</summary>
    private static IEnumerable<IMethodSymbol> AccessorsOf(IOperation target) => (target switch
    {
        IPropertyReferenceOperation { Property: var property } => [property.GetMethod, property.SetMethod],
        IImplicitIndexerReferenceOperation { IndexerSymbol: IPropertySymbol property } => [property.GetMethod, property.SetMethod],
        IEventReferenceOperation { Event: var raised } => [raised.AddMethod, raised.RemoveMethod],
        _ => (IEnumerable<IMethodSymbol?>)[],
    }).OfType<IMethodSymbol>();

    /// <summary>The storage a call, or a property's read, writes: what it runs on, where the member writes its value and C# runs
    /// it on that value itself; null otherwise.</summary>
    internal static IOperation? StorageItWrites(IOperation operation, SyntaxNode at, ConversionContext context) =>
        RunBy(operation) is { On: { } on } && WritesItsValue(operation, context) && RunsInPlace(operation, on, at, context) ? on : null;

    /// <summary>Whether C# runs the member of <paramref name="operation"/> on <paramref name="on"/> itself. A <c>readonly</c>
    /// member may be called on <c>this</c> by another: it writes the value by the variable's own name, never by
    /// <c>this</c> (<see cref="HeldValues.NamesThis"/>).</summary>
    private static bool RunsInPlace(IOperation operation, IOperation on, SyntaxNode at, ConversionContext context) =>
        on is IInstanceReferenceOperation && RunBy(operation) is { Member.IsReadOnly: true } || RunsOnItself(on, at, context);

    /// <summary>
    /// Whether C# runs a method that writes its value on <paramref name="receiver"/> itself, which is storage: a variable,
    /// a field of storage or of an object, an element of an array, and what a <c>ref</c> refers to. A <c>foreach</c>'s or a
    /// <c>using</c>'s variable is one as well: C# refuses an assignment to it, and runs its own methods on it. It runs on a
    /// copy of a value that is none, and of storage nothing may write (an <c>in</c> parameter, a readonly field outside its
    /// constructor, a field of a <c>foreach</c>'s or a <c>using</c>'s variable, <c>this</c> in a <c>readonly</c> member).
    /// </summary>
    internal static bool RunsOnItself(IOperation receiver, SyntaxNode at, ConversionContext context) => receiver switch
    {
        IInstanceReferenceOperation => !IsInAReadOnlyMember(at, context),
        ILocalReferenceOperation { Local.RefKind: var kind } => kind is RefKind.None or RefKind.Ref,
        IParameterReferenceOperation { Parameter.RefKind: var kind } => kind is not (RefKind.In or RefKind.RefReadOnlyParameter),
        IFieldReferenceOperation { Instance: ILocalReferenceOperation { Local: { RefKind: RefKind.None } local, Type.IsValueType: true } } when local.IsForEach || local.IsUsing => false,
        IFieldReferenceOperation field => Writable(field, at, context) && (field.Instance is not { Type.IsValueType: true } of || RunsOnItself(of, at, context)),
        IArrayElementReferenceOperation => true,
        IPropertyReferenceOperation { Property.RefKind: RefKind.Ref } or IInvocationOperation { TargetMethod.RefKind: RefKind.Ref } => true,
        IConditionalOperation { IsRef: true } => true,
        // A type parameter's value after a `?.` is where the test found it, and what a nullable holds is copied out of it.
        IConditionalAccessInstanceOperation { Type: ITypeParameterSymbol } => Received(receiver) is { Type: ITypeParameterSymbol } tested
            && tested is not IConditionalAccessInstanceOperation && RunsOnItself(tested, at, context),
        _ => false,
    };

    /// <summary>
    /// How JavaScript declares the variables of a loop or of a <c>using</c>: <c>let</c> where <paramref name="scope"/> writes the value of
    /// one of them, since the variable is given its copy there, and <c>const</c> anywhere else. A member that writes its value does, and
    /// so does a setter of a type parameter's, which C# lets code call on one since it may be a class. C# refuses every other write.
    /// </summary>
    internal static string DeclaredAs(IEnumerable<ISymbol?> variables, SyntaxNode? scope, ConversionContext context)
    {
        var values = variables.OfType<ILocalSymbol>().Where(variable => IsCopied(variable.Type, context)).ToHashSet<ISymbol>(SymbolEqualityComparer.Default);
        return values.Count > 0 && scope is not null && context.SemanticHelper.GetOperation(scope) is { } body
            && body.DescendantsAndSelf().Any(operation => WrittenInto(operation).Any(written => written is ILocalReferenceOperation { Local: var local } && values.Contains(local)))
            ? "let"
            : "const";

        IEnumerable<IOperation?> WrittenInto(IOperation operation) =>
        [
            StorageItWrites(operation, operation.Syntax, context),
            operation is IConditionalAccessOperation access ? ReceiverItWrites(access, access.Syntax, context) : null,
            MatchedInPlace(operation, context) is { } tested && IsWrittenByAPattern(tested.Type, operation, context) ? tested : null,
            .. Targets(operation).Where(target => IsWrittenInto(target, context)).Select(Owner),
        ];
    }

    /// <summary>Whether a value was just made, so nothing else holds it.</summary>
    private static bool IsNew(IOperation value) =>
        value is IObjectCreationOperation or IDefaultValueOperation or ITupleOperation or IWithOperation;

    /// <summary>Whether <c>this</c> is one a <c>readonly</c> member of a struct cannot write.</summary>
    private static bool IsInAReadOnlyMember(SyntaxNode at, ConversionContext context) =>
        at.Ancestors().FirstOrDefault(around => around is AccessorDeclarationSyntax or BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax) switch
        {
            AccessorDeclarationSyntax accessor => accessor.Modifiers.Any(SyntaxKind.ReadOnlyKeyword)
                || accessor.Parent?.Parent is BasePropertyDeclarationSyntax { Modifiers: var modifiers } && modifiers.Any(SyntaxKind.ReadOnlyKeyword),
            MemberDeclarationSyntax { Modifiers: var modifiers } => modifiers.Any(SyntaxKind.ReadOnlyKeyword),
            _ => false,
        };

    /// <summary>What holds a value one of whose members is written: the value's type, the place that is given a copy
    /// of it, what writes that place where JavaScript assigns no such one, and whether the place may be the one the member
    /// around it runs on, whose <c>this</c> goes on naming the object it holds (<see cref="HeldValues"/>): it is asked when
    /// it runs, and left as it is where it is.</summary>
    internal readonly record struct Holder(ITypeSymbol Type, JsExpr Place, ConversionContext Context, Place? Writer = null, bool MayBeThis = false)
    {
        /// <summary>The place given a copy of the value it holds.</summary>
        public JsExpr Copied
        {
            get
            {
                var (type, context) = (Type, Context);
                var copied = Writer is { } writer
                    ? writer.Modify([], (current, _) => Copy(type, current, context), answerOld: false)
                    : JsExpr.Binary(Place, "=", Copy(type, Place, context));
                return MayBeThis ? JsExpr.Binary(JsExpr.Binary(Place, "===", JsExpr.This), "||", JsExpr.Group(copied)) : copied;
            }
        }
    }

    /// <summary>
    /// The values an out or a ref writes a member of, outermost first: <c>next</c> for <c>out next.X</c>, none for a
    /// place that is no member of a value, or that is written in place.
    /// </summary>
    internal static IReadOnlyList<Holder> HoldersOf(IArgumentOperation argument, ConversionContext context)
    {
        if (argument.Parameter?.RefKind is not (RefKind.Out or RefKind.Ref) || Owner(argument.Value) is not { } owner
            || !IsCopied(owner.Type, context) || !IsWrittenInto(argument.Value, context))
            return [];
        var holders = new List<Holder>();
        return HoldersBefore(owner, argument.Syntax, holders, isEvaluated: false, context) ? holders : [];
    }

    /// <summary>What is given a copy to make <paramref name="storage"/> a value of its own, outermost first, none for
    /// <c>this</c>, which the call that runs the member copied. Null where it cannot be given one.</summary>
    internal static IReadOnlyList<Holder>? HoldersOf(IOperation storage, SyntaxNode at, ConversionContext context)
    {
        var holders = new List<Holder>();
        return HoldersBefore(storage, at, holders, isEvaluated: false, context) ? holders : null;
    }

    /// <summary>Whether <paramref name="storage"/> can be given a value of its own (<see cref="HoldersOf(IOperation, SyntaxNode, ConversionContext)"/>).</summary>
    internal static bool CanBeItsOwn(IOperation storage, SyntaxNode at, ConversionContext context) =>
        HoldersBefore(storage, at, holders: null, isEvaluated: false, context);

    /// <summary>
    /// Whether <paramref name="target"/>, one of a deconstruction's or an out of a record's own <c>Deconstruct</c>, is a
    /// member of a value whose holders are given a copy before it is written. Each part of its place is evaluated by then,
    /// once, so an element counted from the end and a field of what a call answers are given theirs too. False for a value
    /// written in place (<see cref="HoldersBefore"/>).
    /// </summary>
    internal static bool WritesACopy(ExpressionSyntax target, ConversionContext context) =>
        context.SemanticHelper.GetOperation(target.Bare()) is { } operation && Owner(operation) is { } owner
        && IsCopied(owner.Type, context) && IsWrittenInto(operation, context) && HoldersBefore(owner, target, holders: null, isEvaluated: true, context);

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

    /// <summary>What runs before the write, then the write, as one expression. Fenced in its own parentheses: a strategy
    /// that splices it as text into an argument list would otherwise read its comma as the next
    /// argument's (`sb.append(p = p.$clone(), p.x++)`).</summary>
    private static JsExpr Sequence(IReadOnlyList<JsExpr> before, JsExpr write) =>
        before.Count == 0 ? write : JsExpr.Callish($"({JsExprWriter.Write(StorageWrite.Sequence(before.Append(write)))})");

    /// <summary>What an operation writes by naming it: the target of an assignment, of a step and of a subscription, each one a
    /// deconstruction names, a nested tuple's included, and what an argument refers to; none for any other.</summary>
    internal static IEnumerable<IOperation> Targets(IOperation operation) => operation switch
    {
        IDeconstructionAssignmentOperation deconstruction => Elements(deconstruction.Target),
        IAssignmentOperation assignment => [assignment.Target],
        IIncrementOrDecrementOperation step => [step.Target],
        IEventAssignmentOperation subscription => [subscription.EventReference],
        IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } argument => [argument.Value],
        _ => [],
    };

    private static IEnumerable<IOperation> Elements(IOperation target) => target is ITupleOperation tuple
        ? tuple.Elements.SelectMany(Elements)
        : [target];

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
    /// Whether what holds a value of <paramref name="type"/> is given a copy of it before a write: a mutable one, and a type
    /// parameter's where a member of its constraint may write the struct that stands for it (#3363). The generic body is
    /// written once for a struct and for a class, so the copy it takes asks the value (<see cref="Copy"/>). A body nothing of
    /// the build is written through is written as it was.
    /// </summary>
    internal static bool IsCopied(ITypeSymbol? type, ConversionContext context) => IsMutableValue(type)
        || type is ITypeParameterSymbol { IsReferenceType: false } parameter && ValuesBehindInterfaces.AreWrittenThrough(parameter, CompilationOf(context));

    /// <summary>
    /// What a variable of <paramref name="type"/> declared with no value holds until C# assigns it: its zero, where C#
    /// may fill the value one member at a time (<c>Cell c; c.Value = 3;</c>), since each of those writes copies the value
    /// it finds and there was none to copy (#2652). Null for any other type, whose first assignment is the whole value.
    /// </summary>
    internal static JsExpr? Unassigned(ITypeSymbol? type, ConversionContext context) =>
        IsMutableValue(type) ? JsExpr.Opaque(DefaultValue.Of(type, context)) : null;

    /// <summary>The receiver a delegate made from one of its methods is bound to: a copy of a mutable value,
    /// as C# boxes the receiver when it makes the delegate, and the receiver itself otherwise.</summary>
    internal static JsExpr Captured(ITypeSymbol? type, JsExpr receiver, ConversionContext context) =>
        IsMutableValue(type) ? Copy(type!, receiver, context) : receiver;

    /// <summary>The write that gives <paramref name="place"/> a copy of the value of <paramref name="type"/> it holds, before a
    /// member of the value is written there.</summary>
    internal static JsExpr Owned(ITypeSymbol type, JsExpr place, ConversionContext context) => new Holder(type, place, context).Copied;

    /// <summary>A copy of a value of <paramref name="type"/>: a tuple's array spread into a new one, a
    /// struct's twin through its <c>$clone</c>, and a type parameter's value as the runtime finds it there (<c>utils/structs.ts</c>): a class, a
    /// number, a readonly struct and a box are themselves. Each is shallow: a value inside is copied when it is written in turn.</summary>
    internal static JsExpr Copy(ITypeSymbol type, JsExpr value, ConversionContext context) =>
        type is ITypeParameterSymbol ? OfStructs(Eq.StructsOwn, value, context)
        : type.IsTupleType ? JsExpr.Array([JsExpr.Spread(value)])
        : JsExpr.Call(JsExpr.Member(value, Clone));

    /// <summary>A copy of the value of <paramref name="type"/> held there, and null where there is none.</summary>
    internal static JsExpr CopyOrNull(ITypeSymbol type, JsExpr value, ConversionContext context) =>
        type.IsTupleType || type is ITypeParameterSymbol ? Copy(type, value, context)
        : JsExpr.Binary(JsExpr.Callish($"{JsExprWriter.WriteIn(value, JsPrecedence.Call)}?.{Clone}()"), "??", JsExpr.Literal("null"));

    /// <summary>The method of a struct's twin that answers a copy of it.</summary>
    private const string Clone = "$clone";

    /// <summary>Whether <paramref name="operation"/> assigns <c>this</c>, by whichever name, and answers what it assigned: an
    /// assignment, a compound one, and a step written in front.</summary>
    private static bool AssignsThis(IOperation operation, ConversionContext context) => operation switch
    {
        ISimpleAssignmentOperation { Target: var target } => target is IInstanceReferenceOperation || HeldValues.MayBeThis(target, context),
        ICompoundAssignmentOperation { Target: var target } => target is IInstanceReferenceOperation || HeldValues.MayBeThis(target, context),
        IIncrementOrDecrementOperation { Target: var target, IsPostfix: false } => target is IInstanceReferenceOperation || HeldValues.MayBeThis(target, context),
        _ => false,
    };

    /// <summary>What a target is a member of: the value, or the object, a write of it is made into. Null for a static one and
    /// for a target that is no member.</summary>
    internal static IOperation? Owner(IOperation target) => target switch
    {
        IFieldReferenceOperation field => field.Instance,
        IPropertyReferenceOperation property => property.Instance,
        IImplicitIndexerReferenceOperation entry => entry.Instance,
        IEventReferenceOperation subscribed => subscribed.Instance,
        _ => null,
    };

    /// <summary>
    /// What is given a copy to make <paramref name="storage"/> a value of its own before it is written, the
    /// values that hold it first. False where the write is done in place: storage that cannot be
    /// replaced, and a path whose evaluation has effects and was not held.
    /// </summary>
    /// <param name="storage">What holds the value.</param>
    /// <param name="at">The write.</param>
    /// <param name="holders">What is given a copy, which this adds to; null where the caller names the places itself, or only
    /// asks.</param>
    /// <param name="isEvaluated">Whether the caller has evaluated each part of the path once, so an evaluation with effects is
    /// no reason to write in place.</param>
    /// <param name="context">The conversion in force.</param>
    private static bool HoldersBefore(IOperation storage, SyntaxNode at, List<Holder>? holders, bool isEvaluated, ConversionContext context)
    {
        bool Reads(IOperation part) => isEvaluated || Pure(part, context);
        switch (storage)
        {
            case IInstanceReferenceOperation:
                return true;
            case ILocalReferenceOperation { Local.RefKind: RefKind.None }:
            // An out or a ref parameter is the caller's variable, reached through its reference (VariableReference).
            case IParameterReferenceOperation { Parameter.RefKind: RefKind.None or RefKind.Ref or RefKind.Out }:
                break;
            case IFieldReferenceOperation field when Writable(field, at, context):
                if (field.Instance is { } instance)
                {
                    if (IsMutableValue(instance.Type))
                    {
                        if (!HoldersBefore(instance, at, holders, isEvaluated, context)) return false;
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
        // An element is written through the array that holds it, which refuses one it has not (#2651, #2886).
        holders.Add(new Holder(storage.Type!, context.Converter.ConvertIr(syntax), context,
            storage is IArrayElementReferenceOperation ? Strategies.Place.Storage(syntax, context) : null, HeldValues.MayBeThis(storage, context)));
        return true;
    }

    /// <summary>Whether a target, in parentheses or not, is <c>this</c>, which only a member of a struct writes, and in
    /// place: JavaScript gives <c>this</c> no other value.</summary>
    internal static bool IsThis(ExpressionSyntax target) => target.Bare() is ThisExpressionSyntax;

    /// <summary><paramref name="place"/> given <paramref name="value"/>: assigned, and <c>this</c> given its state.</summary>
    internal static string Assigned(ExpressionSyntax target, string place, string value, ConversionContext context) =>
        IsThis(target) ? $"Object.assign({place}, {value})"
        : HeldValues.MayBeThis(target, context) ? WholeOf(place, value, $"({place} = {value})")
        : $"{place} = {value}";

    /// <summary>The text that gives <paramref name="place"/>, which may be the <c>this</c> of the member around it,
    /// <paramref name="value"/> whole: the state of the object both name, where they do, and <paramref name="write"/>
    /// anywhere else.</summary>
    internal static string WholeOf(string place, string value, string write) => $"({place} === this ? Object.assign(this, {value}) : {write})";

    /// <summary>
    /// Whether C# lets the code at <paramref name="at"/> write a field, so a method that writes its value runs on the field
    /// itself and the field can be given a copy: one that is not readonly, or a readonly one of the type around, a static one
    /// in its static constructor or in a static field's initializer, and an instance's own in a constructor or an
    /// <c>init</c> accessor. Nowhere else in them: a function written there runs later.
    /// </summary>
    private static bool Writable(IFieldReferenceOperation reference, SyntaxNode at, ConversionContext context)
    {
        var field = reference.Field;
        if (!field.IsReadOnly) return true;
        if (!field.IsStatic && reference.Instance is not IInstanceReferenceOperation) return false;
        return context.SemanticModel is { } model && ReferenceEquals(model.SyntaxTree, at.SyntaxTree)
            && model.GetEnclosingSymbol(at.SpanStart) is { } around && around.IsStatic == field.IsStatic
            && SymbolEqualityComparer.Default.Equals(around.ContainingType?.OriginalDefinition, field.ContainingType.OriginalDefinition)
            && around is IFieldSymbol or IMethodSymbol { MethodKind: MethodKind.Constructor or MethodKind.StaticConstructor } or IMethodSymbol { IsInitOnly: true };
    }

    /// <summary>Whether <paramref name="expression"/> only names storage and constants, so that naming it again reads the same
    /// (<see cref="Pure"/>).</summary>
    internal static bool IsStill(ExpressionSyntax expression, ConversionContext context) =>
        context.SemanticHelper.GetOperation(expression.Bare()) is { } operation && Pure(operation, context);

    /// <summary>Whether evaluating <paramref name="operation"/> twice reads the same storage and does
    /// nothing else: a local, a parameter, <c>this</c>, a constant, a field or an element of them, and what
    /// the write around it evaluated already, which its temporary answers.</summary>
    internal static bool Pure(IOperation operation, ConversionContext context) => context.Held.Of(operation.Syntax) is not null || operation switch
    {
        ILocalReferenceOperation or IParameterReferenceOperation or IInstanceReferenceOperation or ILiteralOperation => true,
        // The receiver of a `?.`, which its guard took.
        IConditionalAccessInstanceOperation => context.Held.InATail,
        IFieldReferenceOperation field => field.Instance is null || Pure(field.Instance, context),
        IArrayElementReferenceOperation element => Pure(element.ArrayReference, context) && element.Indices.All(index => Pure(index, context)),
        IConversionOperation { IsImplicit: true } conversion => Pure(conversion.Operand, context),
        _ => operation.ConstantValue.HasValue,
    };

    /// <summary>
    /// Whether <c>this</c>, or what a parameter by reference names, leaves the member for somewhere that keeps it: a variable,
    /// an argument, a return, a tuple, an array, a collection or a boxing, each of which C# copies it into, through whatever
    /// chooses it. An argument by <c>ref</c> or <c>in</c> is a reference to it (<see cref="VariableReference"/>), and a
    /// constructor's by <c>in</c> the variable's own value, which the constructor copies where it keeps it, unless it is
    /// generic over its type and cannot. One a reference of the same call may write stays the variable's own even there, since
    /// the constructor reads through it what it writes (<see cref="HeldValues"/>). A text reads it at once and keeps nothing.
    /// </summary>
    private static bool FlowsAway(IOperation value, ConversionContext context)
    {
        return value.Parent switch
        {
            IConversionOperation conversion => ReferenceEquals(conversion.Operand, value) && !ValueFlow.FlowsIntoText(value),
            // A field's and a property's own, and a variable's.
            ISymbolInitializerOperation => true,
            ISimpleAssignmentOperation assignment => ReferenceEquals(assignment.Value, value),
            IArgumentOperation { Parameter: { RefKind: RefKind.In or RefKind.RefReadOnlyParameter, ContainingSymbol: IMethodSymbol taker } parameter } =>
                !VariableReference.TakenBy(taker) || !VariableReference.Is(parameter) && parameter.OriginalDefinition.Type is ITypeParameterSymbol
                    && !HeldValues.IsReachedByItsCall(value, context),
            IArgumentOperation { Parameter.RefKind: RefKind.None or RefKind.In or RefKind.RefReadOnlyParameter } => true,
            IReturnOperation or IArrayInitializerOperation or ICollectionExpressionOperation => true,
            // `using (this)` holds the value it was handed until it disposes it.
            IUsingOperation held => ReferenceEquals(held.Resources, value),
            // A delegate made from one of its methods is made over a box of it.
            IMethodReferenceOperation { Method.IsStatic: false } => true,
            ITupleOperation tuple => !IsAssigned(tuple),
            // What a choice answers goes where the choice does.
            IConditionalOperation choice => !ReferenceEquals(choice.Condition, value) && FlowsAway(choice, context),
            ICoalesceOperation choice => ReferenceEquals(choice.WhenNull, value) && FlowsAway(choice, context),
            ICoalesceAssignmentOperation assignment => ReferenceEquals(assignment.Value, value),
            IConditionalAccessOperation access => ReferenceEquals(access.WhenNotNull, value) && FlowsAway(access, context),
            ISwitchExpressionArmOperation { Parent: { } chosen } arm => ReferenceEquals(arm.Value, value) && FlowsAway(chosen, context),
            // An operator of the type's own may answer the very operand it is handed.
            IBinaryOperation { OperatorMethod: { } called } => MayHoldAValue(called.ReturnType),
            IUnaryOperation { OperatorMethod: { } called } => MayHoldAValue(called.ReturnType),
            ICompoundAssignmentOperation { OperatorMethod: { } called } assignment => ReferenceEquals(assignment.Value, value) && MayHoldAValue(called.ReturnType),
            // A pattern names what it matches: `this is var held`.
            IIsPatternOperation match => Names(match.Pattern),
            ISwitchExpressionOperation choice => choice.Arms.Any(arm => Names(arm.Pattern)),
            ISwitchOperation choice => choice.Cases.SelectMany(section => section.Clauses)
                .OfType<IPatternCaseClauseOperation>().Any(clause => Names(clause.Pattern)),
            // A member of an extension block takes its receiver as an argument, by value where it says no more.
            { } around when RunBy(around) is { On: { } on, Member.ContainingType.ExtensionParameter.RefKind: RefKind.None } => ReferenceEquals(on, value),
            _ => false,
        };

        // A number, a flag, a text and an enum's member hold no value of another type.
        static bool MayHoldAValue(ITypeSymbol answered) =>
            answered is not ({ TypeKind: TypeKind.Enum } or { SpecialType: >= SpecialType.System_Boolean and <= SpecialType.System_String });

        // `(a, b) = (b, a)`: the tuple on the left names what is written, and hands nothing over.
        static bool IsAssigned(ITupleOperation tuple) => tuple.Parent is ITupleOperation around
            ? IsAssigned(around)
            : tuple.Parent is IDeconstructionAssignmentOperation assignment && ReferenceEquals(assignment.Target, tuple);
    }

    /// <summary>Whether <paramref name="pattern"/>, or one inside it, gives a mutable value a name.</summary>
    private static bool Names(IOperation pattern) => pattern.DescendantsAndSelf().Any(part => part switch
    {
        IDeclarationPatternOperation declared => declared.DeclaredSymbol is ILocalSymbol { Type: var type } && IsMutableValue(type),
        IRecursivePatternOperation matched => matched.DeclaredSymbol is ILocalSymbol { Type: var type } && IsMutableValue(type),
        _ => false,
    });

    /// <summary>Whether <paramref name="pattern"/> names what it is handed, a field of the object a pattern around it asks or an
    /// element of the array, and that is a variable the value's own member writes by name (<see cref="IsWrittenByName"/>):
    /// <c>holder is { Cell: var kept }</c>.</summary>
    internal static bool IsKeptByAPattern(IPatternOperation pattern, ConversionContext context) =>
        IsMutableValue(pattern.InputType) && Names(pattern) && pattern.Parent switch
        {
            IPropertySubpatternOperation { Member: IFieldReferenceOperation { Field: var field } } => WrittenByName(pattern.InputType, context).Names(field),
            IListPatternOperation { InputType: IArrayTypeSymbol } => WrittenByName(pattern.InputType, context).NamesAnElement,
            _ => false,
        };

    /// <summary>What was asked of each symbol of a compilation.</summary>
    private static class Answers<T>
    {
        public static readonly SourceAnswers<ISymbol, T> Known = new(SymbolEqualityComparer.Default);
    }

    /// <summary>
    /// Whether a method writes the state of the value it is called on: an instance method of a mutable
    /// value whose body assigns a member of <c>this</c> (or of a value <c>this</c> holds), assigns <c>this</c>, or calls one
    /// that does. One that writes a variable <c>this</c> may be (<see cref="HeldValues.NamesThis"/>) does too, a
    /// <c>readonly</c> one among them. A method the compilation does not
    /// declare writes nothing the twin can see, and one that starts from a copy (<see cref="StartsOnACopy"/>) writes that.
    /// </summary>
    internal static bool Mutates(IMethodSymbol method, ConversionContext context) => Mutates(method, CompilationOf(context));

    /// <summary>See <see cref="Mutates(IMethodSymbol, ConversionContext)"/>.</summary>
    internal static bool Mutates(IMethodSymbol method, Compilation? compilation) => !RunsLater(method) && WritesThis(method, compilation);

    /// <summary>The build a question about its structs is asked of: the app's, whose structs stand for the type parameters of a
    /// library's bodies too.</summary>
    private static Compilation? CompilationOf(ConversionContext context) => context.ProjectCompilation ?? context.SemanticModel?.Compilation;

    /// <summary>
    /// Whether a method runs on a copy of the value it is called on, whatever that is: an iterator's body and an async one's
    /// run in an object of their own, which C# copies <c>this</c> into, so what they write to it stays there (#2857). The
    /// body takes the copy itself (<see cref="MethodLowering"/>), so it is one however the method is reached.
    /// </summary>
    internal static bool StartsOnACopy(IMethodSymbol method, Compilation? compilation) =>
        RunsLater(method) && WritesThis(method, compilation);

    /// <summary>The copy of <c>this</c> a body that runs later starts from.</summary>
    internal static JsExpr CopyOfThis() => JsExpr.Call(JsExpr.Member(JsExpr.This, Clone));

    private static bool RunsLater(IMethodSymbol method) => method.IsIterator || method.IsAsync;

    private static bool WritesThis(IMethodSymbol method, Compilation? compilation)
    {
        if (method.IsStatic || !IsMutableValue(method.ContainingType)) return false;
        return Known(method, compilation, nothing: false, static (asked, compilation) => Writes((IMethodSymbol)asked, compilation, []));
    }

    /// <summary>
    /// Whether <paramref name="value"/> is read of a variable that a member of its own type writes by the variable's name, as
    /// <c>void Take(Cell next) { Shared.Cell = next; }</c> does, called on <c>Shared.Cell</c>. The write goes into the object that
    /// is <c>this</c> (<see cref="HeldValues.MayBeThis(IOperation, ConversionContext)"/>), and the member goes on writing it, so
    /// code outside that reads the variable meanwhile and keeps what it read keeps a copy. So it does of what a body generic
    /// over the type answers, which may be the variable's and which the body could not copy (<c>T Current() =&gt; At;</c>). A
    /// variable no member of the type names is written through a call alone, which copies it first.
    /// </summary>
    private static bool IsWrittenByName(IOperation value, ConversionContext context) => value switch
    {
        IFieldReferenceOperation { Field: var field } => WrittenByName(value.Type, context).Names(field),
        IArrayElementReferenceOperation => WrittenByName(value.Type, context).NamesAnElement,
        IInvocationOperation { TargetMethod.OriginalDefinition.ReturnType: ITypeParameterSymbol }
            or IPropertyReferenceOperation { Property.OriginalDefinition.Type: ITypeParameterSymbol } => WrittenByName(value.Type, context).NamesAny,
        _ => false,
    };

    /// <summary>The variables of a type that its own members write by name: the fields, as they are declared, and whether an
    /// element of an array is one.</summary>
    private sealed record Variables(IReadOnlySet<ISymbol> Fields, bool NamesAnElement)
    {
        public static readonly Variables None = new(new HashSet<ISymbol>(SymbolEqualityComparer.Default), NamesAnElement: false);

        public bool NamesAny => NamesAnElement || Fields.Count > 0;

        public bool Names(IFieldSymbol field) => Fields.Contains(field.OriginalDefinition);
    }

    private static Variables WrittenByName(ITypeSymbol? type, ConversionContext context) =>
        !IsMutableValue(type) || type!.IsTupleType ? Variables.None
        : Known(type.OriginalDefinition, CompilationOf(context), Variables.None, static (asked, compilation) =>
            VariablesWrittenBy(((INamedTypeSymbol)asked).GetMembers().OfType<IMethodSymbol>().Where(member => !RunsLater(member)), compilation));

    private static Variables VariablesWrittenBy(IEnumerable<IMethodSymbol> members, Compilation compilation)
    {
        var fields = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var element = false;
        foreach (var member in members)
        {
            foreach (var named in BodiesOf(member, compilation).SelectMany(body => body.Descendants()).Where(HeldValues.NamesThis))
                if ((named as IFieldReferenceOperation)?.Field.OriginalDefinition is not { } field)
                    element = element || Writes(storage => storage is IArrayElementReferenceOperation);
                else if (!fields.Contains(field) && Writes(storage => storage is IFieldReferenceOperation { Field.OriginalDefinition: var at }
                             && SymbolEqualityComparer.Default.Equals(at, field)))
                    fields.Add(field);

            bool Writes(Func<IOperation, bool> isIt) => ValueCopies.Writes(member, storage => HeldValues.NamesThis(storage) && isIt(storage), compilation, []);
        }
        return new Variables(fields, element);
    }

    /// <summary>What <paramref name="answer"/> says of <paramref name="asked"/>, read once for each compilation.</summary>
    private static T Known<T>(ISymbol asked, Compilation? compilation, T nothing, Func<ISymbol, Compilation, T> answer) =>
        compilation is null ? nothing : Answers<T>.Known.Of(asked, compilation, answer);

    private static bool Writes(IMethodSymbol method, Compilation compilation, HashSet<IMethodSymbol> seen) =>
        seen.Add(method) && Writes(method, storage => !method.IsReadOnly && (storage is IInstanceReferenceOperation || IsAParameterOfTheType(storage))
            || HeldValues.NamesThis(storage), compilation, seen);

    /// <summary>Whether the body of <paramref name="method"/> writes the storage <paramref name="isStorage"/> names.</summary>
    private static bool Writes(IMethodSymbol method, Func<IOperation, bool> isStorage, Compilation compilation, HashSet<IMethodSymbol> seen) =>
        BodiesOf(method, compilation).Any(body => Writes(body, isStorage, compilation, seen));

    /// <summary>What <paramref name="method"/> runs, one for each half of a partial one.</summary>
    private static IEnumerable<IOperation> BodiesOf(IMethodSymbol method, Compilation compilation) => method.ReadDeclarations()
        .Select(reference => reference.GetSyntax())
        .Select(syntax => compilation.ModelOf(syntax.SyntaxTree)?.GetOperation(syntax))
        .OfType<IOperation>();

    /// <summary>
    /// Whether <paramref name="body"/> writes the parameter named, whole or a member of the value it holds.
    /// </summary>
    internal static bool Writes(IOperation body, IParameterSymbol parameter, Compilation compilation) =>
        Writes(body, storage => storage is IParameterReferenceOperation named
            && SymbolEqualityComparer.Default.Equals(named.Parameter, parameter), compilation, []);

    /// <summary>Whether <paramref name="body"/> writes the storage <paramref name="isStorage"/> names, or a member of the
    /// value it holds: by naming it, handed by reference to a method that may write it too (<c>Swap(ref A, ref B)</c>), or by
    /// what runs on it.</summary>
    private static bool Writes(IOperation body, Func<IOperation, bool> isStorage, Compilation compilation, HashSet<IMethodSymbol> seen)
    {
        return body.Descendants().Any(operation =>
            Targets(operation).Any(target => isStorage(target) || Within(Owner(target)) || OfAParameter(Received(Owner(target))) && AccessorsOf(target).Any(IsAnswered))
            || RunBy(operation) is { On: { } on, Member: { IsStatic: false } called } && Received(on) is { } receiver
                && ((Within(receiver) || called.IsReadOnly && receiver is IInstanceReferenceOperation)
                    && !RunsLater(called) && IsMutableValue(called.ContainingType) && Writes(called, compilation, seen)
                    || OfAParameter(receiver) && IsAnswered(called)));

        // The storage, or a value it holds in a field.
        bool Within(IOperation? value) => value is not null && IsMutableValue(value.Type) && IsHeld(value);

        // One of a type parameter there, which a struct of the build may stand for: `void Go() { Inner.Step(); }`.
        bool OfAParameter(IOperation? value) => value is { Type: ITypeParameterSymbol { IsReferenceType: false } } && IsHeld(value);

        bool IsHeld(IOperation value) => isStorage(value) || value is IFieldReferenceOperation { Instance: { } owner } && Within(owner);

        bool IsAnswered(IMethodSymbol asked) => ValuesBehindInterfaces.Answering(asked, compilation)
            .Any(answer => IsAWriter(answer) || !RunsLater(answer) && Writes(answer, compilation, seen));
    }

    /// <summary>Whether <paramref name="answer"/>, a struct's own, is a setter or an event's accessor that is not
    /// <c>readonly</c>: it writes its value, where C# writes its body itself among them. An <c>init</c> one runs on a value being
    /// made, which nothing else holds.</summary>
    internal static bool IsAWriter(IMethodSymbol answer) =>
        answer is { IsReadOnly: false, IsInitOnly: false, MethodKind: MethodKind.PropertySet or MethodKind.EventAdd or MethodKind.EventRemove };

    /// <summary>Whether a value is a parameter of the type's own list, which C# keeps in the value where a member names it.</summary>
    private static bool IsAParameterOfTheType(IOperation value) =>
        value is IParameterReferenceOperation { Parameter: var parameter } && parameter.IsPrimaryConstructorParameter();
}
