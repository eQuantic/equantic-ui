namespace eQuantic.UI.Code;

/// <summary>
/// A bracket that is open, and through <see cref="Around"/> every one it stands in. The lines of a document share them, so a
/// line that opens one keeps that one and not a list of all the others.
/// </summary>
internal sealed class CodeOpenBracket(char mark, CodeOpenBracket? around)
{
    /// <summary>The marks that are open here, each one once. Closing one that is not among them reads none of the others.</summary>
    private readonly string _marks = around is null ? mark.ToString() : around._marks.Contains(mark) ? around._marks : around._marks + mark;

    /// <summary>The bracket this one stands in, or null when it stands in none.</summary>
    internal CodeOpenBracket? Around { get; } = around;

    /// <summary>How many it stands in.</summary>
    internal int Depth { get; } = around is null ? 0 : around.Depth + 1;

    /// <summary>The innermost open bracket that is written with <paramref name="opens"/>, this one included, or null.</summary>
    internal CodeOpenBracket? Last(char opens)
    {
        if (!_marks.Contains(opens)) return null;
        var bracket = this;
        while (bracket.Mark != opens) bracket = bracket.Around!;
        return bracket;
    }

    private char Mark { get; } = mark;
}
