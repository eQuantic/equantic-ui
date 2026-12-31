using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>What code that closes a type parameter hands to the generic code beside the type.</summary>
/// <param name="IsUntold">Whether it hands a sequence whole where the code takes a <c>params</c> of values, which are told their text one by
/// one as a call lists them.</param>
/// <param name="Functions">The functions it hands (<see cref="HandedFunctions.At"/>).</param>
internal readonly record struct HandedOver(bool IsUntold, string Functions)
{
    /// <summary>A use that hands nothing the generic code asks about.</summary>
    internal static readonly HandedOver Nothing = new(false, "");

    /// <summary>What <paramref name="use"/>, a call or a construction, hands.</summary>
    internal static HandedOver At(IOperation? use) => new(
        (use switch { IInvocationOperation call => call.Arguments, IObjectCreationOperation made => made.Arguments, _ => [] })
            .Any(argument => argument is { ArgumentKind: ArgumentKind.Explicit, Parameter: { IsParams: true } parameter } && parameter.OriginalDefinition.Type.MentionsTypeParameter()),
        HandedFunctions.At(use, ""));
}
