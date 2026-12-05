namespace eQuantic.UI.Primitives;

/// <summary>
/// An edit a host hands a text entry's <see cref="ITextInputFormatter"/> before it lands: the range of the field's
/// text it replaces, in UTF-16 code units, the text it puts there, and how it was made (#1966). Every host knows the
/// edit, so the formatter is never left to guess it from two whole values.
/// </summary>
/// <param name="Start">Where the range starts.</param>
/// <param name="End">Where it ends: <paramref name="Start"/> for an insertion at the caret.</param>
/// <param name="Text">What replaces the range: empty for a deletion.</param>
/// <param name="Kind">How the edit was made.</param>
public readonly record struct TextEdit(int Start, int End, string Text, TextEditKind Kind);
