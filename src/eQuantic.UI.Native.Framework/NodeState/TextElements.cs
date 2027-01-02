using System.Globalization;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// The characters a person sees in a text, each of one code unit or of several: an emoji is two at least, and a letter with a
/// mark over it may be. A caret never stands inside one, and a selection never holds a part of one.
/// </summary>
internal static class TextElements
{
    /// <summary>The first code point that may join the character before it. All under it start one of their own, but for the
    /// line feed after a carriage return.</summary>
    private const char FirstMark = '\u0300';

    /// <summary>The character that holds the code unit at <paramref name="index"/> of <paramref name="text"/>.</summary>
    public static (int Start, int End) At(string text, int index)
    {
        var start = index;
        while (start > 0 && (text[start] >= FirstMark || text[start] == '\n' && text[start - 1] == '\r')) start--;
        while (true)
        {
            var end = start + StringInfo.GetNextTextElementLength(text, start);
            if (end > index) return (start, end);
            start = end;
        }
    }
}
