using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>A field of the frame that asks to be filled, as a platform's autofill is told of it
/// (<see cref="AutofillSession"/>).</summary>
/// <param name="Id">What the field is known by for as long as it stands where it is: its position's id.</param>
/// <param name="Autofill">What it asks for. Never <see cref="Primitives.Autofill.None"/>: a field that asks for nothing
/// is not told of.</param>
/// <param name="Text">What it holds.</param>
/// <param name="Name">What a screen reader calls it: its title or its label, or its placeholder when it has neither. A service
/// that does not know what the field asks for reads it. Said by <see cref="AutofillSession.Fields"/>, and null in a
/// <see cref="AutofillChange"/>, which names a field by its id.</param>
/// <param name="Bounds">Where it is drawn, in the host's own units.</param>
/// <param name="Obscure">It hides what is typed: a service keeps its value as a secret.</param>
/// <param name="Editing">It holds the caret.</param>
public readonly record struct AutofillField(
    int Id, Autofill Autofill, string Text, string? Name, Rect Bounds, bool Obscure, bool Editing);
