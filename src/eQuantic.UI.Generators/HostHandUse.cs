using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Generators;

/// <summary>
/// Where a component's server-only code fills in a hand of the host the component holds (<see cref="HostHandRule"/>).
///
/// <para>
/// A hand stays with the side that made it, so what <c>PrefetchAsync</c> writes into the server's (the text of an
/// editor's controller, a form's values, a node of the tree) would be drawn by the server and then be gone in the
/// browser, with a build that said nothing. Each such place is a stop, and a stop is EQ2117.
/// </para>
/// <para>
/// A read of what a hand answers fills in nothing: the page the navigator stands at, the text of an editor, how many
/// nodes a list holds.
/// </para>
/// <para>
/// It follows a hand by the names the code gives it (a local, a pattern's, a loop's) and into the private methods only
/// server-only code calls. It does not follow one that a method of the component's hands back, nor into a method the
/// browser may call too, whose twin does the same there.
/// </para>
/// </summary>
internal static class HostHandUse
{
    /// <summary>The stops of <paramref name="component"/>, whose members <paramref name="hands"/> each hold one, and the
    /// member each concerns.</summary>
    public static IReadOnlyList<(ISymbol Hand, BoundaryStop Stop)> StopsOf(INamedTypeSymbol component, ISet<ISymbol> hands,
        Compilation compilation, CancellationToken token)
    {
        var stops = new List<(ISymbol, BoundaryStop)>();
        if (hands.Count == 0) return stops;
        foreach (var body in new ServerOnlyCode(component, compilation, token).Bodies())
        {
            var names = NamesOf(hands, body);
            foreach (var operation in body)
                if (Held(operation, hands, names) is { } hand && Follow(operation).Fills is { } at)
                    stops.Add((hand, new BoundaryStop(at.Syntax.GetLocation(), component.Name, hand.Name,
                        BoundaryStop.Quote(at.Syntax), Named(hand))));
        }
        return stops;
    }

    /// <summary>The locals of <paramref name="body"/> that name a hand the component holds, and the member each names, with
    /// a name given to a name.</summary>
    private static Dictionary<ISymbol, ISymbol> NamesOf(ISet<ISymbol> hands, IReadOnlyList<IOperation> body)
    {
        var names = new Dictionary<ISymbol, ISymbol>(SymbolEqualityComparer.Default);
        for (var known = -1; known < names.Count;)
        {
            known = names.Count;
            foreach (var operation in body)
                if (Held(operation, hands, names) is { } hand)
                    foreach (var local in Follow(operation).Names)
                        if (local.Type.IsReferenceType && HostHandRule.IsHand(local.Type) && !names.ContainsKey(local)) names.Add(local, hand);
        }
        return names;
    }

    /// <summary>The member of the component <paramref name="operation"/> reads or writes, by its own name or by a local's,
    /// when it holds a hand.</summary>
    private static ISymbol? Held(IOperation operation, ISet<ISymbol> hands, Dictionary<ISymbol, ISymbol> names)
    {
        if (operation is ILocalReferenceOperation local) return names.TryGetValue(local.Local, out var named) ? named : null;
        ISymbol? symbol = operation switch
        {
            IFieldReferenceOperation { Instance: IInstanceReferenceOperation } field => field.Field,
            IPropertyReferenceOperation { Instance: IInstanceReferenceOperation } property => property.Property,
            IParameterReferenceOperation parameter => parameter.Parameter,
            _ => null,
        };
        return symbol is not null && hands.Contains(symbol.OriginalDefinition) ? symbol : null;
    }

    /// <summary>The hand's type as the message names it: a <c>CodeEditorController</c>, or a <c>Row, which holds a
    /// VisualNode,</c>.</summary>
    private static string Named(ISymbol hand)
    {
        var type = hand switch
        {
            IFieldSymbol field => field.Type,
            IPropertySymbol property => property.Type,
            IParameterSymbol parameter => parameter.Type,
            _ => null,
        };
        var held = HostHandRule.HandIn(type);
        return NamesInItself(type, held) ? NameOf(type) : $"{NameOf(type)}, which holds a {NameOf(held)},";
    }

    /// <summary>Whether <paramref name="type"/>'s name says <paramref name="held"/> already: it is one, a list, an array or
    /// a tuple of them, or a class that derives from one.</summary>
    private static bool NamesInItself(ITypeSymbol? type, ITypeSymbol? held) => type switch
    {
        IArrayTypeSymbol array => NamesInItself(array.ElementType, held),
        INamedTypeSymbol named => SymbolEqualityComparer.Default.Equals(named, held)
            || named.TypeArguments.Any(argument => NamesInItself(argument, held)),
        _ => false,
    };

    private static string NameOf(ITypeSymbol? type) =>
        type?.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat) ?? "";

    /// <summary>
    /// What becomes of the hand <paramref name="operation"/> evaluates to. The place that fills it in: where it is
    /// written, where a method that may change it is called on it or handed it, where one of its members is written, and
    /// where any of it happens to a hand it answers (<c>_editor.Document.Insert(…)</c>). Or the locals that name it from
    /// there on. Neither, for a read.
    /// </summary>
    private static (IOperation? Fills, IEnumerable<ILocalSymbol> Names) Follow(IOperation operation)
    {
        var isLocal = operation is ILocalReferenceOperation;
        for (var at = operation; at.Parent is { } parent; at = parent)
            switch (parent)
            {
                case IConversionOperation or IParenthesizedOperation or ICoalesceOperation or ISwitchExpressionArmOperation:
                    continue;
                case IConditionalOperation choice when choice.Condition != at:
                    continue;
                case IConditionalAccessOperation access:
                    if (access.Operation != at) continue;
                    return access.WhenNotNull.DescendantsAndSelf().OfType<IConditionalAccessInstanceOperation>().Take(1)
                        .Select(Follow).DefaultIfEmpty(Read).First();

                // A name given to it, and the hand written in place of it, which a local is not.
                case IVariableInitializerOperation { Parent: IVariableDeclaratorOperation declared }:
                    return Known([declared.Symbol]);
                case IAssignmentOperation assignment when assignment.Target != at:
                    return Known(assignment.Target is ILocalReferenceOperation target ? [target.Local] : []);
                case ITupleOperation tuple when IsAssigned(tuple):
                case IAssignmentOperation or IIncrementOrDecrementOperation:
                    return isLocal ? Read : Filled(parent is ITupleOperation ? AssignmentOf(parent) : parent);
                case IIsPatternOperation test when test.Value == at:
                    return Known(LocalsOf(test.Pattern));
                case ISwitchOperation choice when choice.Value == at:
                    return Known(choice.Cases.SelectMany(one => one.Clauses).OfType<IPatternCaseClauseOperation>().SelectMany(one => LocalsOf(one.Pattern)));
                case ISwitchExpressionOperation choice:
                    if (choice.Value != at) continue;
                    return Known(choice.Arms.SelectMany(arm => LocalsOf(arm.Pattern)));
                case IForEachLoopOperation loop when loop.Collection == at:
                    return Known(loop.Locals);

                // What is done with it.
                case IArgumentOperation argument:
                    if (argument.Parameter?.RefKind == RefKind.Out && isLocal) return Read;
                    if (Changes(argument)) return Filled(argument);
                    if (argument.Parent is not IInvocationOperation handed || !IsHandItself(handed.Type)) return Read;
                    parent = handed;
                    continue;
                case IInvocationOperation call:
                    if (call.Instance != at) return Read;
                    if (Changes(call)) return Filled(call);
                    if (!IsHandItself(call.Type)) return Read;
                    continue;
                case IMethodReferenceOperation group when group.Instance == at:
                    return Filled(group);
                case IArrayElementReferenceOperation element when element.ArrayReference == at:
                    if (Written(element) is { } put) return Filled(put);
                    if (!HostHandRule.IsHand(element.Type)) return Read;
                    continue;
                case IMemberReferenceOperation member when member.Instance == at:
                    if (Written(member) is { } write) return Filled(write);
                    if (!HostHandRule.IsHand(member.Type)) return Read;
                    continue;
                default:
                    return Read;
            }
        return Read;
    }

    private static readonly (IOperation? Fills, IEnumerable<ILocalSymbol> Names) Read = (null, []);

    private static (IOperation? Fills, IEnumerable<ILocalSymbol> Names) Filled(IOperation at) => (at, []);

    private static (IOperation? Fills, IEnumerable<ILocalSymbol> Names) Known(IEnumerable<ILocalSymbol> names) => (null, names);

    private static IEnumerable<ILocalSymbol> LocalsOf(IPatternOperation pattern) =>
        pattern.DescendantsAndSelf().Select(part => part switch
        {
            IDeclarationPatternOperation declaration => declaration.DeclaredSymbol,
            IRecursivePatternOperation recursive => recursive.DeclaredSymbol,
            IListPatternOperation list => list.DeclaredSymbol,
            _ => null,
        }).OfType<ILocalSymbol>();

    /// <summary>Whether a tuple is what a deconstruction writes, itself or a part of the one that is.</summary>
    private static bool IsAssigned(IOperation tuple) => AssignmentOf(tuple) is IDeconstructionAssignmentOperation;

    private static IOperation AssignmentOf(IOperation tuple)
    {
        var whole = tuple;
        while (whole.Parent is ITupleOperation outer) whole = outer;
        return whole.Parent is IDeconstructionAssignmentOperation assignment && assignment.Target == whole ? assignment : tuple;
    }

    private static IOperation? Written(IOperation place) => place.Parent switch
    {
        IAssignmentOperation assignment when assignment.Target == place => assignment,
        IIncrementOrDecrementOperation step => step,
        IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } argument => argument,
        ITupleOperation tuple when IsAssigned(tuple) => AssignmentOf(tuple),
        _ => null,
    };

    /// <summary>
    /// Whether a method called on a hand may change it. One of the platform's says by its name, since a list's
    /// <c>Remove</c> answers something and a <c>Contains</c> takes something. Any other is asked for its answer when it is
    /// given nothing and the answer is used (<c>_text = _editor.CopyText()</c>), and may change the hand otherwise.
    /// </summary>
    private static bool Changes(IInvocationOperation call) =>
        BoundaryShape.IsPlatform(call.TargetMethod.ContainingType)
            ? (call.TargetMethod.ReturnsVoid && call.TargetMethod.Name != "CopyTo") || ChangesByName(call.TargetMethod)
            : call.Arguments.Any(argument => argument.ArgumentKind != ArgumentKind.DefaultValue) || AnswerIsLeft(call);

    /// <summary>Whether the method a hand is handed to may change it: one of the platform's only where it is a static one
    /// that changes what it is handed (<c>Array.Sort</c>), since a query, a guard and a list the hand is put in read
    /// it.</summary>
    private static bool Changes(IArgumentOperation argument) => argument.Parent switch
    {
        _ when argument.Parameter?.RefKind is RefKind.Ref or RefKind.Out => true,
        IInvocationOperation call when BoundaryShape.IsPlatform(call.TargetMethod.ContainingType) =>
            call.TargetMethod is { IsStatic: true } method
            && method.ContainingNamespace?.ToDisplayString() != "System.Linq" && ChangesByName(method),
        IObjectCreationOperation made => !BoundaryShape.IsPlatform(made.Type),
        IPropertyReferenceOperation => false,
        _ => true,
    };

    private static readonly string[] Changing =
        ["Add", "Insert", "Remove", "Clear", "Push", "Pop", "Enqueue", "Dequeue", "Sort", "Reverse", "Fill", "Resize"];

    private static bool ChangesByName(IMethodSymbol method)
    {
        var name = method.Name.StartsWith("Try", System.StringComparison.Ordinal) ? method.Name.Substring(3) : method.Name;
        return Changing.Any(verb => name.StartsWith(verb, System.StringComparison.Ordinal));
    }

    /// <summary>Whether a call answers nothing, a task of nothing included, or its answer is let go.</summary>
    private static bool AnswerIsLeft(IInvocationOperation call)
    {
        if (call.TargetMethod.ReturnsVoid) return true;
        if (call.TargetMethod.ReturnType is INamedTypeSymbol { IsGenericType: false, Name: "Task" or "ValueTask" }) return true;
        IOperation at = call;
        while (at.Parent is IConversionOperation or IParenthesizedOperation or IAwaitOperation or IConditionalAccessOperation) at = at.Parent;
        return at.Parent is IExpressionStatementOperation;
    }

    /// <summary>Whether an answer is a hand itself, where a list of them is a list of the call's own.</summary>
    private static bool IsHandItself(ITypeSymbol? type) =>
        type is INamedTypeSymbol named && !BoundaryShape.IsPlatform(named) && HostHandRule.IsHand(named);
}
