using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>What a property's setter gives besides the field the property answers with: <c>_dirty</c> of
/// <c>set { _name = value; _dirty = true; }</c> (<see cref="HeldChanges.LeavesBehind"/>).</summary>
/// <param name="Field">The field the property answers with.</param>
/// <param name="Setter">The setter.</param>
/// <param name="Member">What else it gives a value.</param>
internal readonly record struct GivenBeside(ISymbol Field, IMethodSymbol Setter, ISymbol Member);
