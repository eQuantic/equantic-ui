using System.Globalization;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// Where a field's text breaks into the units a reader moves by (#2180), from the text alone, so a test reads every
/// answer and the text range only applies them. Offsets are UTF-16 code units of the text, as
/// <see cref="Primitives.SemanticNode.Selection"/>'s are.
/// <para>
/// A character is a grapheme, as .NET's <see cref="StringInfo"/> reads it, so a reader never stops inside an emoji or
/// between a letter and its accent. A word is a run of letters and digits, or of punctuation, with the spaces after
/// it, as the Windows edit control's word is. A line and a paragraph end at a line break: the node says nothing of
/// where a long line wraps, so a wrapped line is read as the one line its text is. A page, a format run and the
/// document are the whole text.
/// </para>
/// </summary>
internal static class UiaTextUnits
{
    /// <summary>The first boundary of <paramref name="unit"/> after <paramref name="position"/>, or the text's end.</summary>
    public static int Next(string text, int position, UiaTextUnit unit)
    {
        if (position >= text.Length || Whole(unit)) return text.Length;
        if (position < 0) position = 0;
        if (unit == UiaTextUnit.Character)
        {
            var (start, length) = Grapheme(text, position);
            return start + length;
        }
        for (var p = position + 1; p < text.Length; p++)
            if (IsBoundary(text, p, unit)) return p;
        return text.Length;
    }

    /// <summary>The last boundary of <paramref name="unit"/> before <paramref name="position"/>, or the text's start.</summary>
    public static int Previous(string text, int position, UiaTextUnit unit)
    {
        if (position <= 0 || Whole(unit)) return 0;
        position = Math.Min(position, text.Length);
        if (unit == UiaTextUnit.Character) return Grapheme(text, position - 1).Start;
        for (var p = position - 1; p > 0; p--)
            if (IsBoundary(text, p, unit)) return p;
        return 0;
    }

    /// <summary>Whether a unit starts at <paramref name="position"/>: the text's two ends always do.</summary>
    public static bool IsBoundary(string text, int position, UiaTextUnit unit)
    {
        if (position <= 0 || position >= text.Length) return true;
        if (Whole(unit)) return false;
        return unit switch
        {
            UiaTextUnit.Character => Grapheme(text, position).Start == position,
            UiaTextUnit.Word => !char.IsWhiteSpace(text[position]) && Kind(text[position]) != Kind(text[position - 1]),
            // A line starts after a line feed, and after a carriage return not followed by one.
            _ => text[position - 1] == '\n' || (text[position - 1] == '\r' && text[position] != '\n'),
        };
    }

    /// <summary>
    /// The range grown to whole units: its start moved back to the start of the unit it is in, and its end to the end of
    /// that unit, or kept where it already ends a unit past the start (<c>ExpandToEnclosingUnit</c>). A range at the very
    /// end of a text that has one takes the last unit.
    /// </summary>
    public static (int Start, int End) Expand(string text, int start, int end, UiaTextUnit unit)
    {
        if (Whole(unit)) return (0, text.Length);
        start = Math.Clamp(start, 0, text.Length);
        end = Math.Clamp(end, start, text.Length);
        if (start == text.Length) start = Previous(text, start, unit);
        else if (!IsBoundary(text, start, unit)) start = Previous(text, start, unit);
        end = end > start && IsBoundary(text, end, unit) ? end : Next(text, end > start ? end - 1 : start, unit);
        return (start, end);
    }

    /// <summary>
    /// The range moved by <paramref name="count"/> units (<c>Move</c>): a caret moves as a caret, and a range that holds
    /// text is first made whole units, then moved, then made the one unit it lands on. Stops at either end of the text,
    /// and answers how many units it moved, negative for back.
    /// </summary>
    public static int Move(string text, ref int start, ref int end, UiaTextUnit unit, int count)
    {
        var caret = start == end;
        var position = caret ? Math.Clamp(start, 0, text.Length) : Expand(text, start, end, unit).Start;
        var moved = 0;
        while (moved < count)
        {
            var next = Next(text, position, unit);
            // A range that holds a unit cannot move onto the end of the text: no unit starts there.
            if (next == position || (!caret && next >= text.Length)) break;
            position = next;
            moved++;
        }
        while (moved > count)
        {
            var previous = Previous(text, position, unit);
            if (previous == position) break;
            position = previous;
            moved--;
        }
        start = position;
        end = caret ? position : Next(text, position, unit);
        return moved;
    }

    /// <summary>One endpoint moved by <paramref name="count"/> units (<c>MoveEndpointByUnit</c>), answering how many it
    /// moved. The caller keeps the two ends in order.</summary>
    public static int MoveEndpoint(string text, ref int position, UiaTextUnit unit, int count)
    {
        position = Math.Clamp(position, 0, text.Length);
        var moved = 0;
        while (moved < count)
        {
            var next = Next(text, position, unit);
            if (next == position) break;
            position = next;
            moved++;
        }
        while (moved > count)
        {
            var previous = Previous(text, position, unit);
            if (previous == position) break;
            position = previous;
            moved--;
        }
        return moved;
    }

    /// <summary>The grapheme that holds <paramref name="position"/>: where it starts and how long it is.</summary>
    private static (int Start, int Length) Grapheme(string text, int position)
    {
        // From the line's start: a break ends a grapheme whatever follows it, and the text can be a long document.
        var start = position > 0 ? text.LastIndexOf('\n', position - 1) + 1 : 0;
        while (start < text.Length)
        {
            var length = StringInfo.GetNextTextElementLength(text, start);
            if (start + length > position) return (start, length);
            start += length;
        }
        return (text.Length, 0);
    }

    private static bool Whole(UiaTextUnit unit) => unit is UiaTextUnit.Format or UiaTextUnit.Page or UiaTextUnit.Document;

    /// <summary>0 for a space, 1 for a letter or a digit (and an underscore, as an identifier reads), 2 for punctuation.</summary>
    private static int Kind(char c) => char.IsWhiteSpace(c) ? 0 : char.IsLetterOrDigit(c) || c == '_' ? 1 : 2;
}
