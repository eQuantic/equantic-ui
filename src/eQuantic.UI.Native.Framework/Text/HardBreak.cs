namespace eQuantic.UI.Native.Framework;

/// <summary>
/// The characters a text breaks at whatever its width, asked in one place by everything that measures one: a line's
/// stretch (<see cref="MeasuredLine.End"/>) stops before the break that ends it, and three platforms' own line metrics
/// count the break in.
/// </summary>
public static class HardBreak
{
    /// <summary>Whether <paramref name="c"/> ends a line: a paragraph's end (LF, CR, NEL, U+2029) or a line separator
    /// (U+2028).</summary>
    public static bool Is(char c) => c is '\n' or '\r' or '\u0085' or '\u2028' or '\u2029';

    /// <summary>Where the line of <paramref name="content"/> from <paramref name="start"/> to <paramref name="end"/> ends
    /// without the break that ends it: one break, and a CRLF is one.</summary>
    public static int Before(string content, int start, int end)
    {
        end = Math.Clamp(end, 0, content.Length);
        if (end <= start || !Is(content[end - 1])) return Math.Max(start, end);
        return end - 2 >= start && content[end - 1] == '\n' && content[end - 2] == '\r' ? end - 2 : end - 1;
    }

    /// <summary>Where the paragraph that holds <paramref name="from"/> ends: at the next break, or at the end of
    /// <paramref name="content"/>.</summary>
    public static int Next(string content, int from)
    {
        while (from < content.Length && !Is(content[from])) from++;
        return from;
    }
}
