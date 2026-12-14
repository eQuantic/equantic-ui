using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The edit a field's text went through between two reads of the semantics tree, as a reader is told it (#2180).
/// Android's own edit field reports a change of its text as where it starts, how much went and how much came, and
/// TalkBack speaks the characters typed or deleted from those three. A shell knows only the field's value before and
/// after, so this finds them.
/// <para>
/// It is no <see cref="TextEdit"/>, which a host hands a formatter knowing how the edit was made: a reader is
/// told only where the text changed.
/// </para>
/// </summary>
public static class FieldEdits
{
    /// <summary>
    /// Where <paramref name="after"/> differs from <paramref name="before"/>, in UTF-16 code units of both: what the two
    /// share at the start and at the end is left out, and what lies between is what went and what came. A surrogate
    /// pair is never split, so a reader is never told half an emoji. Null when the two are the same text.
    /// </summary>
    public static (int From, int Removed, int Added)? Between(string before, string after)
    {
        if (string.Equals(before, after, StringComparison.Ordinal)) return null;
        var shortest = Math.Min(before.Length, after.Length);
        var start = 0;
        while (start < shortest && before[start] == after[start]) start++;
        // Both share a pair's first half and differ in its second: the change starts at the pair.
        if (start > 0 && char.IsHighSurrogate(before[start - 1])) start--;
        var end = 0;
        while (end < shortest - start && before[^(end + 1)] == after[^(end + 1)]) end++;
        // Both share a pair's second half and differ in its first: the change ends after the pair.
        if (end > 0 && char.IsLowSurrogate(before[^end])) end--;
        return (start, before.Length - start - end, after.Length - start - end);
    }

    /// <summary>
    /// The edit a field's value went through, when it was one: <see cref="Between"/>, except for a text that is a window
    /// on a larger document (a code surface hands a reader the lines around its caret, <see cref="TextReading"/>). That
    /// window slides when the caret moves to another line, and the text changes with no edit made, so there a change is
    /// an edit only when it ends where the caret now stands, which is how typing, deleting and pasting look and a slide
    /// never does (#2180).
    /// </summary>
    /// <param name="before">The value before.</param>
    /// <param name="after">The value now.</param>
    /// <param name="caret">Where the caret stands now in <paramref name="after"/>, or null when the field has none.</param>
    /// <param name="windowed">Whether the value is a window on a larger text.</param>
    public static (int From, int Removed, int Added)? Edited(string before, string after, int? caret, bool windowed)
    {
        if (Between(before, after) is not (var from, var removed, var added)) return null;
        if (windowed && caret != from + added) return null;
        return (from, removed, added);
    }
}
