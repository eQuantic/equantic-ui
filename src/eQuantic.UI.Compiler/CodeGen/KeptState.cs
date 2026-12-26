using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// A type whose values the wire does not carry whole (<see cref="OwnState"/>).
/// </summary>
/// <param name="Owner">The type.</param>
/// <param name="Why">What the wire leaves out.</param>
/// <param name="Hidden">For <see cref="KeptReason.Hides"/>, what the type keeps: each field, event or captured parameter
/// that nothing it shows answers with.</param>
internal sealed record KeptState(INamedTypeSymbol Owner, KeptReason Why, IReadOnlyList<HiddenMember> Hidden);
