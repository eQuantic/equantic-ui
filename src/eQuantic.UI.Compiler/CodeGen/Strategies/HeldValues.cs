using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// The values a body holds by their object while it may write the same variable through a <c>ref</c> of the call: the struct
/// its method runs on, which is its <c>this</c>, and each <c>in</c> argument that crosses as a value, a constructor's
/// (<see cref="VariableReference.Is(ISymbol)"/>). In C# each of them IS the variable, so
/// <c>cell.Both(ref cell)</c> reads through <c>this</c> what it writes through the <c>ref</c>. In JavaScript a write gives
/// the variable a new object, which leaves every other name of the value as it was (<see cref="ValueCopies"/>), and would
/// leave these two behind with them (#2652).
/// <para>
/// So a reference to a variable that may be the one the body holds keeps its object: while the variable still holds it,
/// what is written there is written into the object. The call has given the variable a copy of its own first, so no other
/// name sees it. Which variable is which is asked when it runs, since <c>cells[i].Take(ref cells[j])</c> is one variable
/// only where the two indexes are.
/// </para>
/// </summary>
internal static class HeldValues
{
    /// <summary>
    /// The values <paramref name="call"/>'s body holds that one of its references may write, each to be given a copy of its
    /// own before the call. None for a call whose references cannot reach what it holds.
    /// </summary>
    public static IEnumerable<IOperation> Of(IOperation call, ConversionContext context) =>
        call is IInvocationOperation { TargetMethod: var called } && DeconstructionPattern.IsTheCompilers(called) ? []
        : ArgumentsOf(call).Where(argument => argument.Parameter?.RefKind is RefKind.Ref or RefKind.Out)
            .SelectMany(argument => ReachedBy(argument.Value, call, context))
            .Distinct();

    /// <summary>The values the body of <paramref name="variable"/>'s call holds that a write through a reference to
    /// <paramref name="variable"/> may reach: its own, or one it is a member of.</summary>
    public static IReadOnlyList<IOperation> ReachedBy(IOperation variable, ConversionContext context)
    {
        var call = variable.Parent;
        while (call is not (null or IInvocationOperation or IObjectCreationOperation)) call = call.Parent;
        return call is null ? [] : ReachedBy(variable, call, context).ToList();
    }

    /// <summary>Whether a reference the call hands may write <paramref name="argument"/>, a value it hands beside it.</summary>
    public static bool IsReachedByItsCall(IOperation argument, ConversionContext context) =>
        argument.Parent?.Parent is { } call && Of(call, context).Contains(argument);

    /// <summary>Whether a call that hands <paramref name="variable"/> by reference holds a value INSIDE it, as
    /// <c>box.Cell.Both(ref box)</c> does: a write of <c>box.Cell</c> through the reference gives the box another cell, and
    /// the body goes on with the one it holds.</summary>
    public static bool HoldsAPartOf(IOperation variable, ConversionContext context)
    {
        var call = variable.Parent;
        while (call is not (null or IInvocationOperation or IObjectCreationOperation)) call = call.Parent;
        return call is not null && Held(call, context).Any(held =>
        {
            for (var around = ValueCopies.Owner(held); around is not null && ValueCopies.IsMutableValue(around.Type); around = ValueCopies.Owner(around))
                if (IsSurely(around, variable)) return true;
            return false;
        });
    }

    /// <summary>
    /// The struct whose own member hands <paramref name="variable"/> by reference, where the variable may be the one that
    /// member runs on: <c>Add(ref Shared.Cell)</c> in a method called on <c>Shared.Cell</c>. Null where it is not: a member
    /// that has no <c>this</c>, and a variable of its own.
    /// </summary>
    public static ITypeSymbol? Around(IOperation variable) =>
        MemberAround(variable) is { ContainingType: var self } && ValueCopies.IsMutableValue(self)
            ? Path(variable).FirstOrDefault(at => IsOneOf(at, self)
                || at is IParameterReferenceOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } && ValueCopies.Replaces(at.Type, self))?.Type
            : null;

    /// <summary>
    /// Whether <paramref name="variable"/>, which a struct's own member names, may be the one that member runs on:
    /// <c>Shared.Cell</c> in a method called on it (#2962). What the member writes there is written to its <c>this</c>, and
    /// what it reads there and keeps is a copy. A member that writes nothing leaves the two as they are, and a lambda may run
    /// once the member is done, so it does not ask.
    /// </summary>
    public static bool MayBeThis(IOperation variable, ConversionContext context) =>
        NamesThis(variable) && ValueCopies.Mutates(MemberAround(variable)!, context);

    /// <summary><see cref="MayBeThis(IOperation, ConversionContext)"/>, of the variable <paramref name="target"/> names.</summary>
    public static bool MayBeThis(ExpressionSyntax target, ConversionContext context) =>
        context.SemanticHelper.GetOperation(target.Bare()) is { } variable && MayBeThis(variable, context);

    /// <summary>Whether <paramref name="variable"/> is one the member around it may run on, whatever that member
    /// writes. A constructor's <c>this</c> is a value of its own.</summary>
    public static bool NamesThis(IOperation variable) =>
        variable is not IFieldReferenceOperation { Field.IsReadOnly: true } && ValueCopies.IsMutableValue(variable.Type)
        && MemberAround(variable) is { MethodKind: not (MethodKind.AnonymousFunction or MethodKind.LocalFunction or MethodKind.Constructor), ContainingType: var self }
        && IsOneOf(variable, self);

    /// <summary>Whether <paramref name="variable"/> holds a <paramref name="self"/> where a member of it can be called on it
    /// and name it too: a static, a field of an object, an element of an array, or a value one of them holds.</summary>
    private static bool IsOneOf(IOperation variable, INamedTypeSymbol self)
    {
        if (!ValueCopies.IsMutableValue(variable.Type) || !Same(variable.Type!.OriginalDefinition, self.OriginalDefinition)) return false;
        while (variable is IFieldReferenceOperation { Instance: { Type.IsValueType: true } holder }) variable = holder;
        return variable is IFieldReferenceOperation or IArrayElementReferenceOperation;
    }

    /// <summary>The member with a <c>this</c> that <paramref name="variable"/> stands in, or null. A local function of the
    /// member's is part of it, unless the member hands the function on, and then it is one of its own as a lambda is.</summary>
    private static IMethodSymbol? MemberAround(IOperation variable)
    {
        var around = variable.SemanticModel?.GetEnclosingSymbol(variable.Syntax.SpanStart) as IMethodSymbol;
        while (around is { MethodKind: MethodKind.LocalFunction } function && RunsWithinTheMember(function, variable))
            around = function.ContainingSymbol as IMethodSymbol;
        return around is { IsStatic: false } ? around : null;
    }

    /// <summary>Whether a local function runs only while the member <paramref name="within"/> it does: nothing makes a delegate
    /// of it, no <c>await</c> puts off the rest of it, and each call of it stands in the member itself or in a local function
    /// that runs so too. One a lambda calls may run once the member is done.</summary>
    private static bool RunsWithinTheMember(IMethodSymbol function, IOperation within)
    {
        var member = within;
        while (member.Parent is { } around) member = around;
        var mentions = member.Descendants().ToList();
        return RunsWithin(function, []);

        bool RunsWithin(IMethodSymbol asked, HashSet<IMethodSymbol> seen) => !seen.Add(asked)
            || !asked.IsAsync && mentions.All(mention => mention switch
            {
                IMethodReferenceOperation handed => !Same(handed.Method.OriginalDefinition, asked),
                IInvocationOperation call when Same(call.TargetMethod.OriginalDefinition, asked) => FunctionAround(call) switch
                {
                    null => true,
                    ILocalFunctionOperation { Symbol: var caller } => RunsWithin(caller, seen),
                    _ => false,
                },
                _ => true,
            });
    }

    /// <summary>The lambda or the local function <paramref name="operation"/> stands in, or null in the member itself.</summary>
    private static IOperation? FunctionAround(IOperation operation)
    {
        var around = operation.Parent;
        while (around is not (null or IAnonymousFunctionOperation or ILocalFunctionOperation)) around = around.Parent;
        return around;
    }

    private static IEnumerable<IOperation> ReachedBy(IOperation variable, IOperation call, ConversionContext context) =>
        Held(call, context).Where(held => Path(variable).Any(at =>
            !ReferenceEquals(at, held) && ValueCopies.IsMutableValue(at.Type) && ValueCopies.Replaces(at.Type, held.Type!) && MayBe(at, held)));

    /// <summary>A variable, and each value it is a member of.</summary>
    private static IEnumerable<IOperation> Path(IOperation variable)
    {
        for (IOperation? at = variable; at is not null; at = ValueCopies.Owner(at)) yield return at;
    }

    /// <summary>The struct a method runs on and the <c>in</c> arguments that cross as values, where what the body is handed is the variable's own
    /// object: a value no variable holds, and one C# runs the method on a copy of, are nobody else's.</summary>
    private static IEnumerable<IOperation> Held(IOperation call, ConversionContext context)
    {
        var values = ArgumentsOf(call)
            .Where(argument => argument.Parameter?.RefKind is RefKind.In or RefKind.RefReadOnlyParameter && !VariableReference.Is(argument.Parameter))
            .Select(argument => argument.Value);
        if (call is IInvocationOperation { Instance: { } receiver, TargetMethod: var method } && ValueCopies.IsMutableValue(method.ContainingType))
            values = values.Prepend(receiver);
        return values.Where(value => ValueCopies.IsMutableValue(value.Type)
            && (value is IParameterReferenceOperation { Parameter.RefKind: RefKind.In or RefKind.RefReadOnlyParameter }
                || ValueCopies.CanBeItsOwn(value, call.Syntax, context)));
    }

    private static IEnumerable<IArgumentOperation> ArgumentsOf(IOperation call) => call switch
    {
        IInvocationOperation invocation => invocation.Arguments,
        IObjectCreationOperation creation => creation.Arguments,
        _ => [],
    };

    /// <summary>Whether two places are one variable however the program runs.</summary>
    private static bool IsSurely(IOperation one, IOperation other) => (one, other) switch
    {
        (ILocalReferenceOperation a, ILocalReferenceOperation b) => Same(a.Local, b.Local),
        (IParameterReferenceOperation a, IParameterReferenceOperation b) => Same(a.Parameter, b.Parameter),
        (IInstanceReferenceOperation, IInstanceReferenceOperation) => true,
        (IFieldReferenceOperation a, IFieldReferenceOperation b) => Same(a.Field, b.Field)
            && (a.Instance is null || b.Instance is not null && IsSurely(a.Instance, b.Instance)),
        (IArrayElementReferenceOperation a, IArrayElementReferenceOperation b) => IsSurely(a.ArrayReference, b.ArrayReference)
            && a.Indices.Zip(b.Indices).All(pair => pair.First.ConstantValue is { HasValue: true } first
                ? Equals(first.Value, pair.Second.ConstantValue.Value)
                : IsSurely(pair.First, pair.Second)),
        _ => false,
    };

    /// <summary>
    /// Whether two places may be one variable: a local and a parameter by value are nobody else's, but for the parameter by
    /// reference of a function written inside theirs, which may be handed one. A field is one of the same name, of an object
    /// that may be the same, and an element one of an array that may be.
    /// </summary>
    private static bool MayBe(IOperation one, IOperation other) => (one, other) switch
    {
        (ILocalReferenceOperation a, ILocalReferenceOperation b) => Same(a.Local, b.Local),
        (IInstanceReferenceOperation, IInstanceReferenceOperation) => true,
        (IParameterReferenceOperation a, IParameterReferenceOperation b) when !ByReference(a) && !ByReference(b) => Same(a.Parameter, b.Parameter),
        (IFieldReferenceOperation a, IFieldReferenceOperation b) => Same(a.Field, b.Field)
            && (a.Instance is null || b.Instance is null || a.Instance.Type is { IsValueType: false } || MayBe(a.Instance, b.Instance)),
        (IArrayElementReferenceOperation, IArrayElementReferenceOperation) => true,
        (IFieldReferenceOperation, IArrayElementReferenceOperation) or (IArrayElementReferenceOperation, IFieldReferenceOperation) => false,
        _ => IsShared(one, other) && IsShared(other, one),
    };

    /// <summary>Whether <paramref name="place"/> may be a variable that <paramref name="other"/>, a place of another kind,
    /// names too.</summary>
    private static bool IsShared(IOperation place, IOperation other) => place switch
    {
        // C# hands no reference to the variable of a loop or of a using.
        ILocalReferenceOperation local => local.Local is { IsForEach: false, IsUsing: false } && IsOfAnInnerFunction(other, local.Local.ContainingSymbol),
        IParameterReferenceOperation parameter when !ByReference(parameter) => IsOfAnInnerFunction(other, parameter.Parameter.ContainingSymbol),
        _ => true,
    };

    private static bool IsOfAnInnerFunction(IOperation place, ISymbol owner) =>
        place is IParameterReferenceOperation { Parameter.ContainingSymbol: var function } reference && ByReference(reference) && !Same(function, owner);

    private static bool ByReference(IParameterReferenceOperation parameter) => parameter.Parameter.RefKind != RefKind.None;

    private static bool Same(ISymbol one, ISymbol other) => SymbolEqualityComparer.Default.Equals(one, other);
}
