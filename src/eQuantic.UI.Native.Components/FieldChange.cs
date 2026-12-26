using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What a field's text and caret did between two frames, for a platform whose reader is told each change and speaks from
/// the one it was told last (#2180, #2262): Android's. The shell tells the three in this order, those that are there.
/// </summary>
/// <param name="Text">The text the field is read through now, the part of it the platform is handed.</param>
/// <param name="Edit">The edit the text went through, or null when the part holds what it held.</param>
/// <param name="Carried">
/// Where the selection stood before, counted in <paramref name="Text"/>, when it is counted elsewhere now with nothing to
/// say of it: the part turned to other text, or the text was edited out of the part. Null otherwise. The reader remembers
/// that place counted in the part it had, so it is told it again, counted in this one: then what the caret moved over is
/// read from two places in one text.
/// </param>
/// <param name="Selection">Where the selection stands now, counted in <paramref name="Text"/>, or null when it did not
/// move.</param>
/// <param name="Heard">
/// The text the move is read out of when that is not <paramref name="Text"/>: the caret went over lines no row draws, as a
/// fold's, and what lies between <paramref name="Carried"/> and <paramref name="Selection"/> in this one is what is drawn
/// between the two places. It is as long as <paramref name="Text"/>, and the same from the caret on.
/// </param>
public readonly record struct FieldChange(string Text, FieldEdit? Edit, TextSelection? Carried, TextSelection? Selection,
    string? Heard = null);
