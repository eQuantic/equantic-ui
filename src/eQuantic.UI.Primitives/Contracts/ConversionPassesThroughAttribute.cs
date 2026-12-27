using System;

namespace eQuantic.UI.Primitives;

/// <summary>
/// Marks a user-defined CONVERSION of a vocabulary type whose hand-written browser twins take the
/// operand AS IT IS, so the transpiler hands the value through into the construction of such a twin (an
/// argument of its constructor, a member its initializer or a <c>with</c> assigns) instead of calling the
/// conversion.
/// Anywhere else, in code the transpiler writes, nothing normalizes the operand, so the conversion is
/// called there too, and the twin carries its static (<c>SizeValue.fromFloat</c>, #2425). Every other
/// conversion a vocabulary type declares CROSSES everywhere: eqc calls the static its twin carries
/// (<c>IconGlyph.fromIcons('search')</c> for <c>IconGlyph g = Icons.Search</c>), because a value
/// that reaches a twin in a shape the twin does not declare is a signature describing its own
/// argument wrongly. The call is the default so that a conversion added without its static fails
/// at the call, loudly, rather than passing a value of the wrong shape in silence.
/// </summary>
[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public sealed class ConversionPassesThroughAttribute(string reason) : Attribute
{
    /// <summary>Why the twin takes the operand as it is — the code that makes it so, named.</summary>
    public string Reason { get; } = reason;
}
