namespace eQuantic.UI.Code;

/// <summary>What every language asks of a line it reads.</summary>
internal static class CodeLineScan
{
    /// <summary>Where the white space that runs from <paramref name="index"/> ends.</summary>
    internal static int PastSpace(string line, int index)
    {
        while (index < line.Length && char.IsWhiteSpace(line[index])) index++;
        return index;
    }

    /// <summary>Where the first <paramref name="quote"/> from <paramref name="from"/> stands, or the end of the line. A backslash
    /// escapes between double quotes, and is text between single ones.</summary>
    internal static int NextQuote(string line, int from, char quote)
    {
        for (var i = from; i < line.Length; i++)
        {
            if (line[i] == quote) return i;
            if (line[i] == '\\' && quote == '"') i++;
        }
        return line.Length;
    }
}
