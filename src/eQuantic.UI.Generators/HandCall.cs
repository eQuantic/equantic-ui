using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Generators;

/// <summary>
/// What a call does with a hand of the host (<see cref="HostHandRule"/>): whether it may change it, and whether its answer
/// is the hand's own.
/// <para>
/// A method's body is not read, so what it does is told by what it says of itself. One of the platform's says by its name,
/// since a list's <c>Remove</c> answers something and a <c>Contains</c> takes something. One of the SDK's, on a controller or a
/// node, is a read when it is given nothing and its answer is used (<c>_text = _editor.CopyText()</c>): <c>Insert(text)</c>
/// answers whether it did. One of the app's data, a record that holds a node, is a read when its answer is used and its
/// name does not say it changes, and so is one of what a hand keeps (<c>_menu.Items</c>).
/// </para>
/// </summary>
internal static class HandCall
{
    private static readonly string[] Changing =
        ["Add", "Insert", "Remove", "Clear", "Push", "Pop", "Enqueue", "Dequeue", "Sort", "Reverse", "Fill", "Resize", "GetOrAdd", "Update"];

    /// <summary>What only a method of the platform's says of a change: <c>TryTake</c> empties a bag, where an app's
    /// <c>Take(3)</c> may answer three of what it holds.</summary>
    private static readonly string[] ChangingThePlatforms = ["Take", "Append", "Replace"];

    /// <summary>What only a method of the app's says of one: <c>SetEquals</c> is how the platform's set is compared.</summary>
    private static readonly string[] ChangingTheApps = ["Set", "Reset", "Delete"];

    /// <summary>The platform's methods that answer nothing and leave the object they are called on as it was.</summary>
    private static readonly string[] Reading = ["CopyTo", "ForEach", "Deconstruct", "Wait"];

    /// <summary>Whether <paramref name="call"/> is made on the hand handed as <paramref name="argument"/>: an extension's
    /// receiver.</summary>
    public static bool IsMadeOn(IInvocationOperation call, IArgumentOperation argument) =>
        call.TargetMethod.IsExtensionMethod && argument.Parameter?.Ordinal == 0;

    /// <summary>Whether a call made on a hand of type <paramref name="of"/> may change it.</summary>
    /// <param name="call">The call.</param>
    /// <param name="receiver">The hand, where the method is an extension and takes it as its first argument.</param>
    /// <param name="of">The hand's type.</param>
    public static bool Changes(IInvocationOperation call, IArgumentOperation? receiver, ITypeSymbol? of)
    {
        if (BoundaryShape.IsPlatform(call.TargetMethod.ContainingType)) return ChangesOfThePlatform(call.TargetMethod);
        if (AnswerIsLeft(call)) return true;
        return IsData(of) ? ChangesByName(call.TargetMethod, ChangingTheApps)
            : call.Arguments.Any(argument => argument != receiver && argument.ArgumentKind != ArgumentKind.DefaultValue);
    }

    /// <summary>Whether a method group of a hand of type <paramref name="of"/>, which whoever takes it may call, may change
    /// it.</summary>
    public static bool Changes(IMethodSymbol group, ITypeSymbol? of) =>
        BoundaryShape.IsPlatform(group.ContainingType) ? ChangesOfThePlatform(group)
        : group.ReturnsVoid || (IsData(of) ? ChangesByName(group, ChangingTheApps) : !group.Parameters.IsEmpty);

    /// <summary>Whether what a hand of type <paramref name="of"/> is handed to may change it. The platform's does where it is a
    /// static method that changes the list it is given (<c>Array.Sort</c>) or a copy's destination: a query, a guard and what
    /// the hand is put in, a list or the array <c>Array.Fill</c> fills, read it. A constructor keeps it where it is a record's,
    /// the platform's or the SDK's.</summary>
    public static bool Changes(IArgumentOperation argument, ITypeSymbol? of) => argument.Parent switch
    {
        _ when argument.Parameter?.RefKind is RefKind.Ref or RefKind.Out => true,
        IInvocationOperation call when BoundaryShape.IsPlatform(call.TargetMethod.ContainingType) => IsDestination(argument.Parameter)
            || (call.TargetMethod is { IsStatic: true, IsExtensionMethod: false } method && !IsAQuery(method)
                && argument.Parameter?.OriginalDefinition.Type is not ITypeParameterSymbol && ChangesByName(method, ChangingThePlatforms)),
        IInvocationOperation call => !IsData(of) || AnswerIsLeft(call) || ChangesByName(call.TargetMethod, ChangingTheApps),
        IObjectCreationOperation made => !IsData(of) && made.Type is INamedTypeSymbol { IsRecord: false } type
            && !BoundaryShape.IsPlatform(type) && !HostHandRule.IsOfTheSdk(type),
        IPropertyReferenceOperation => false,
        _ => true,
    };

    /// <summary>Whether a call made on a hand is given other hands, which it may answer or hand on in its place:
    /// <c>Concat</c>, <c>Zip</c>, a value to fall back on.</summary>
    public static bool IsGivenOthers(IInvocationOperation call, IArgumentOperation? receiver) =>
        call.Arguments.Any(argument => argument != receiver && argument.Parameter?.RefKind != RefKind.Out
            && argument.Value.Type is not { TypeKind: TypeKind.Delegate } && HostHandRule.IsHand(argument.Value.Type));

    /// <summary>Whether what <paramref name="call"/> answers is what it was asked about. A query that keeps some of a list's
    /// answers its own nodes, and so does one whose lambda answers what it is given or a member of it
    /// (<c>Select(pair => pair.Value)</c>), where one that makes others from them does not. A method of anyone else's
    /// answers what the hand holds.</summary>
    public static bool AnswersItsOwn(IInvocationOperation call, IArgumentOperation? receiver)
    {
        var method = call.TargetMethod.OriginalDefinition;
        if (!BoundaryShape.IsPlatform(method.ContainingType)) return true;
        var asked = receiver?.Parameter is { } parameter ? method.Parameters[parameter.Ordinal].Type : method.ContainingType;
        return ParametersIn(method.ReturnType).Intersect(ParametersIn(asked), SymbolEqualityComparer.Default).Any()
            || LambdasOf(call).Any(AnswersWhatItIsGiven);
    }

    /// <summary>The lambdas <paramref name="call"/> is given, each written as the argument. One written inside another is of
    /// the call it is given to.</summary>
    public static IEnumerable<IAnonymousFunctionOperation> LambdasOf(IInvocationOperation call) =>
        call.Arguments.Select(argument => LambdaOf(argument.Value)).OfType<IAnonymousFunctionOperation>();

    private static IAnonymousFunctionOperation? LambdaOf(IOperation value) => value switch
    {
        IAnonymousFunctionOperation function => function,
        IDelegateCreationOperation made => LambdaOf(made.Target),
        IConversionOperation conversion => LambdaOf(conversion.Operand),
        IParenthesizedOperation parenthesized => LambdaOf(parenthesized.Operand),
        _ => null,
    };

    private static bool AnswersWhatItIsGiven(IAnonymousFunctionOperation function)
    {
        return function.Body.Operations.OfType<IReturnOperation>().Any(answer => IsGiven(answer.ReturnedValue));

        bool IsGiven(IOperation? value) => value switch
        {
            IParameterReferenceOperation given => function.Symbol.Parameters.Contains(given.Parameter, SymbolEqualityComparer.Default),
            IMemberReferenceOperation member => IsGiven(member.Instance),
            IArrayElementReferenceOperation element => IsGiven(element.ArrayReference),
            IConversionOperation conversion => IsGiven(conversion.Operand),
            IParenthesizedOperation parenthesized => IsGiven(parenthesized.Operand),
            ITupleOperation tuple => tuple.Elements.Any(IsGiven),
            _ => false,
        };
    }

    private static IEnumerable<ISymbol> ParametersIn(ITypeSymbol type) => type switch
    {
        ITypeParameterSymbol parameter => [parameter],
        IArrayTypeSymbol array => ParametersIn(array.ElementType),
        INamedTypeSymbol named => named.TypeArguments.Concat(named.ContainingType?.TypeArguments ?? []).SelectMany(ParametersIn),
        _ => [],
    };

    /// <summary>Whether a value of <paramref name="type"/> is the app's data with a hand in it, where a list of controllers is
    /// controllers.</summary>
    private static bool IsData(ITypeSymbol? type) => type is not null && !HostHandRule.NamesInItself(type, HostHandRule.HandIn(type));

    private static bool ChangesOfThePlatform(IMethodSymbol method) =>
        !IsAQuery(method) && !IsOfAnImmutable(method.ContainingType)
        && ((method.ReturnsVoid && !Reading.Contains(method.Name)) || ChangesByName(method, ChangingThePlatforms));

    /// <summary>Whether a method is a query's, which reads what it is asked about whatever its name says:
    /// <c>Reverse()</c> answers the list the other way round.</summary>
    private static bool IsAQuery(IMethodSymbol method) => method.ContainingNamespace?.ToDisplayString() == "System.Linq";

    /// <summary>Whether a type's methods answer another with the change made, as an <c>ImmutableList</c>'s <c>Add</c>.</summary>
    private static bool IsOfAnImmutable(INamedTypeSymbol type) =>
        type is { Name: not "Builder", ContainingNamespace: { } space } && space.ToDisplayString() == "System.Collections.Immutable";

    /// <summary>Whether a method's name says it changes: a verb is its first word, whole, so <c>AddRange</c> does and
    /// <c>AddressLine</c>, <c>Sorted</c> and <c>Popular</c> do not.</summary>
    private static bool ChangesByName(IMethodSymbol method, string[] others)
    {
        var name = method.Name.StartsWith("Try", System.StringComparison.Ordinal) ? method.Name.Substring(3) : method.Name;
        return Changing.Concat(others).Any(verb => name.StartsWith(verb, System.StringComparison.Ordinal)
            && (name.Length == verb.Length || !char.IsLower(name[verb.Length])));
    }

    /// <summary>Whether the platform copies into what this parameter is given: <c>Array.Copy(…, destinationArray, …)</c>,
    /// a list's <c>CopyTo(array)</c>.</summary>
    private static bool IsDestination(IParameterSymbol? parameter) =>
        parameter is not null && (parameter.Name.StartsWith("destination", System.StringComparison.Ordinal)
            || (parameter.Name == "array" && parameter.ContainingSymbol.Name == "CopyTo"));

    /// <summary>Whether a call answers nothing, a task of nothing included, or its answer is let go.</summary>
    private static bool AnswerIsLeft(IInvocationOperation call)
    {
        if (call.TargetMethod.ReturnsVoid) return true;
        if (call.TargetMethod.ReturnType is INamedTypeSymbol { IsGenericType: false, Name: "Task" or "ValueTask" }) return true;
        IOperation at = call;
        while (at.Parent is IConversionOperation or IParenthesizedOperation or IAwaitOperation or IConditionalAccessOperation) at = at.Parent;
        return at.Parent is IExpressionStatementOperation;
    }
}
