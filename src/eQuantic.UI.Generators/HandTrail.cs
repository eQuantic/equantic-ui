using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Generators;

/// <summary>
/// What becomes of a hand of the host from the place that reads it: the place that fills it in, where it is written, where
/// a call that may change it is made on it or given it (<see cref="HandCall"/>), where one of its members is written, and
/// where any of it happens to a hand it answers (<c>_editor.Document.Insert(…)</c>). And the names the code gives it from
/// there on.
/// <para>
/// What holds a hand may be apart from the component while the hand is the component's own: the copy of a struct, and the
/// list a query answers. Clearing <c>_nodes.ToList()</c> fills nothing in, and writing to one of its nodes does.
/// </para>
/// <para>
/// An object a hand keeps is followed as the hand is: <c>_menu.Items.Add("loaded")</c> fills the menu in. A text, a number, a
/// struct and a delegate it keeps are read.
/// </para>
/// </summary>
internal sealed class HandTrail
{
    private readonly List<HandName> _names = new();

    private HandTrail(IOperation read, bool isNamed, bool apart) => Fills = Follow(read, isNamed, apart);

    /// <summary>The place that fills the hand in, or null for a read.</summary>
    public IOperation? Fills { get; }

    /// <summary>The names the hand, or a hand it holds, is given.</summary>
    public IReadOnlyList<HandName> Names => _names;

    /// <summary>Follows the hand <paramref name="read"/> evaluates to.</summary>
    /// <param name="read">The operation.</param>
    /// <param name="isNamed">Whether it reads a name the code gave the hand, which may be given to something else with nothing
    /// lost.</param>
    /// <param name="apart">Whether what it evaluates to is apart from the component.</param>
    public static HandTrail From(IOperation read, bool isNamed, bool apart) => new(read, isNamed, apart);

    private IOperation? Follow(IOperation read, bool isNamed, bool apart)
    {
        var held = read.Type; // the hand's own type, where a conversion says an interface's
        for (var at = read; at.Parent is { } parent; at = parent)
            switch (parent)
            {
                case IConversionOperation or IParenthesizedOperation or ICoalesceOperation or ISwitchExpressionArmOperation:
                    continue;
                case IConditionalOperation choice when choice.Condition != at:
                    continue;
                case IConditionalAccessOperation access:
                    if (access.Operation != at) continue;
                    return access.WhenNotNull.DescendantsAndSelf().OfType<IConditionalAccessInstanceOperation>().FirstOrDefault() is { } instance
                        ? Follow(instance, isNamed: false, apart) : null;

                // A name given to it, and the hand written in place of it, which a name is not.
                case IVariableInitializerOperation { Parent: IVariableDeclaratorOperation declared }:
                    return Named(declared.Symbol, apart, declared.Syntax);
                case IAssignmentOperation assignment when assignment.Target != at:
                    if (assignment.Target is ILocalReferenceOperation target) Given(target, apart);
                    if (assignment is IDeconstructionAssignmentOperation)
                        foreach (var part in assignment.Target.DescendantsAndSelf().OfType<ILocalReferenceOperation>()) Given(part, apart: false);
                    return null;
                case ITupleOperation tuple when HandWrite.IsAssigned(tuple):
                case IAssignmentOperation or IIncrementOrDecrementOperation:
                    return isNamed ? null : parent is ITupleOperation ? HandWrite.AssignmentOf(parent) : parent;
                case IIsPatternOperation test when test.Value == at:
                    return Named(test.Pattern, apart);
                case ISwitchOperation choice when choice.Value == at:
                    foreach (var one in choice.Cases.SelectMany(one => one.Clauses).OfType<IPatternCaseClauseOperation>()) Named(one.Pattern, apart);
                    return null;
                case ISwitchExpressionOperation choice:
                    if (choice.Value != at) continue;
                    foreach (var arm in choice.Arms) Named(arm.Pattern, apart);
                    return null;
                case IForEachLoopOperation loop when loop.Collection == at:
                    foreach (var local in loop.Locals) Named(local, apart: false, writtenBy: null);
                    return null;

                // What is done with it.
                case IArgumentOperation { Parent: IInvocationOperation call } argument when HandCall.IsMadeOn(call, argument):
                    if (HandCall.Changes(call, argument, held)) return apart ? null : call;
                    if (!Answers(call, argument)) return null;
                    (parent, held, apart) = (call, call.Type, IsHeldApart(call));
                    continue;
                case IArgumentOperation argument:
                    if (isNamed && argument.Parameter?.RefKind == RefKind.Out) return null;
                    if (!apart && HandCall.Changes(argument, held)) return argument;
                    // `Array.ForEach(_editors, editor => …)` and `Parallel.ForEachAsync`.
                    if (argument.Parent is IInvocationOperation { TargetMethod: { IsStatic: true, IsExtensionMethod: false } method } over
                        && BoundaryShape.IsPlatform(method.ContainingType)) NameParameters(over);
                    return null;
                case IInvocationOperation call:
                    if (call.Instance != at) return null;
                    if (HandCall.Changes(call, null, held)) return apart ? null : call;
                    if (!Answers(call, null)) return null;
                    (held, apart) = (call.Type, IsHeldApart(call));
                    continue;
                case IMethodReferenceOperation group when group.Instance == at:
                    return !apart && HandCall.Changes(group.Method, held) ? group : null;
                case IArrayElementReferenceOperation element when element.ArrayReference == at:
                    if (HandWrite.Of(element) is { } put) return apart ? null : put;
                    if (!IsFollowed(element.Type)) return null;
                    (held, apart) = (element.Type, apart && element.Type?.IsReferenceType != true);
                    continue;
                case IMemberReferenceOperation member when member.Instance == at:
                    if (HandWrite.Of(member) is { } write) return apart ? null : write;
                    if (!IsFollowed(member.Type)) return null;
                    // A property that answers a struct answers a copy of it, where a field is the one it names.
                    (held, apart) = (member.Type, member.Type?.IsReferenceType != true && (apart || member is IPropertyReferenceOperation));
                    continue;
                default:
                    return null;
            }
        return null;
    }

    /// <summary>Whether the answer of a call made on the hand is, or holds, the component's hands, with the names the call gives
    /// them on the way: its lambdas' parameters and its <c>out</c> arguments.</summary>
    private bool Answers(IInvocationOperation call, IArgumentOperation? receiver)
    {
        foreach (var argument in call.Arguments)
            if (argument.Parameter?.RefKind == RefKind.Out && argument.Value.DescendantsAndSelf().OfType<ILocalReferenceOperation>().FirstOrDefault() is { } local)
                Given(local, apart: false);
        if (HandCall.IsGivenOthers(call, receiver)) return false;
        NameParameters(call);
        // An object a hand keeps is followed out of the platform's list of them, where a method of anyone else's may make one.
        return (HostHandRule.IsHand(call.Type) || (BoundaryShape.IsPlatform(call.TargetMethod.ContainingType) && IsFollowed(call.Type)))
            && HandCall.AnswersItsOwn(call, receiver);
    }

    private void NameParameters(IInvocationOperation call)
    {
        foreach (var parameter in HandCall.LambdasOf(call).SelectMany(function => function.Symbol.Parameters))
            Named(parameter, apart: false, writtenBy: null);
    }

    /// <summary>Whether a member or an element of a hand is followed: a hand, and an object it keeps.</summary>
    private static bool IsFollowed(ITypeSymbol? type) => HostHandRule.IsHand(type)
        || type is { IsReferenceType: true, SpecialType: not SpecialType.System_String, TypeKind: not (TypeKind.Delegate or TypeKind.TypeParameter) };

    /// <summary>Whether what holds the hands a call answers is the call's own to change: a list of them, a struct.</summary>
    private static bool IsHeldApart(IInvocationOperation call) =>
        call.Type is not INamedTypeSymbol { IsReferenceType: true } named || BoundaryShape.IsPlatform(named);

    /// <summary>A name written by its own reference: with the <c>var</c> beside it, or by a line that writes a local declared
    /// before.</summary>
    private void Given(ILocalReferenceOperation target, bool apart) =>
        Named(target.Local, apart, HandWrite.Of(target)?.Syntax);

    /// <summary>The names a pattern gives: the whole's own, and what it takes from inside it.</summary>
    private IOperation? Named(IPatternOperation pattern, bool apart)
    {
        foreach (var part in pattern.DescendantsAndSelf())
            if (part switch
                {
                    IDeclarationPatternOperation declaration => declaration.DeclaredSymbol,
                    IRecursivePatternOperation recursive => recursive.DeclaredSymbol,
                    IListPatternOperation list => list.DeclaredSymbol,
                    _ => null,
                } is ILocalSymbol local) Named(local, apart && part == pattern, writtenBy: null);
        return null;
    }

    private IOperation? Named(ISymbol name, bool apart, SyntaxNode? writtenBy)
    {
        var type = name is ILocalSymbol local ? local.Type : ((IParameterSymbol)name).Type;
        if (IsFollowed(type)) _names.Add(new HandName(name, apart || !type.IsReferenceType, writtenBy));
        return null;
    }
}
