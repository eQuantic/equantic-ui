using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>The field a property answers with (<see cref="OwnState.FieldBehind"/>).</summary>
/// <param name="Field">The field, the primary constructor's parameter, or the property itself where it keeps its own value.</param>
/// <param name="IsWhole">Whether the answer says all the field holds: not where one value stands in for a null,
/// which <c>Name =&gt; _name ?? "none"</c> answers for either.</param>
internal readonly record struct FieldAnswer(ISymbol Field, bool IsWhole);
