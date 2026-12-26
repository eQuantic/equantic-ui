using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Generators;

/// <summary>How C# writes to a place: a member, an element, a local.</summary>
internal static class HandWrite
{
    /// <summary>What writes to <paramref name="place"/>, or null where it is read: an assignment and a deconstruction, a step, a
    /// subscription to an event, and the method it is handed to by reference.</summary>
    public static IOperation? Of(IOperation place) => place.Parent switch
    {
        IAssignmentOperation assignment when assignment.Target == place => assignment,
        IEventAssignmentOperation subscription when subscription.EventReference == place => subscription,
        IIncrementOrDecrementOperation step => step,
        IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } argument => argument,
        ITupleOperation tuple when IsAssigned(tuple) => AssignmentOf(tuple),
        _ => null,
    };

    /// <summary>Whether a tuple is what a deconstruction writes, itself or a part of the one that is.</summary>
    public static bool IsAssigned(IOperation tuple) => AssignmentOf(tuple) is IDeconstructionAssignmentOperation;

    /// <summary>The deconstruction that writes <paramref name="tuple"/>, or the tuple where none does.</summary>
    public static IOperation AssignmentOf(IOperation tuple)
    {
        var whole = tuple;
        while (whole.Parent is ITupleOperation outer) whole = outer;
        return whole.Parent is IDeconstructionAssignmentOperation assignment && assignment.Target == whole ? assignment : tuple;
    }

    /// <summary>Whether <paramref name="value"/> is nothing: a null, or a reference's default.</summary>
    public static bool IsNothing(IOperation value) => value switch
    {
        { ConstantValue: { HasValue: true, Value: null } } => true,
        IConversionOperation conversion => IsNothing(conversion.Operand),
        IDefaultValueOperation => value.Type?.IsReferenceType == true,
        _ => false,
    };
}
