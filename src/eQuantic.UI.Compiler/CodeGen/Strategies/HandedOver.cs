using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>What code that closes a type parameter hands to the generic code beside the type.</summary>
/// <param name="IsUntold">Whether it hands values nothing tells the text of: a sequence whole, where the code takes a <c>params</c> of values,
/// which are told theirs one by one as a call lists them, and a method by its name, which whoever holds it calls with values of its own.</param>
/// <param name="Functions">The functions it hands (<see cref="HandedFunctions.At"/>).</param>
internal readonly record struct HandedOver(bool IsUntold, string Functions)
{
    /// <summary>A use that hands nothing the generic code asks about.</summary>
    internal static readonly HandedOver Nothing = new(false, "");

    /// <summary>What <paramref name="use"/>, a call, a construction or a method's name, hands.</summary>
    internal static HandedOver At(IOperation? use) => new(
        use switch
        {
            IInvocationOperation call => call.Arguments.Any(IsHandedWhole),
            IObjectCreationOperation made => made.Arguments.Any(IsHandedWhole),
            IMethodReferenceOperation group => group.Method.OriginalDefinition.Parameters.Any(parameter => parameter.Type.TypeKind != TypeKind.Delegate && parameter.Type.MentionsTypeParameter()),
            _ => false,
        },
        HandedFunctions.At(use, ""));

    private static bool IsHandedWhole(IArgumentOperation argument) =>
        argument is { ArgumentKind: ArgumentKind.Explicit, Parameter: { IsParams: true } parameter } && parameter.OriginalDefinition.Type.MentionsTypeParameter();
}
