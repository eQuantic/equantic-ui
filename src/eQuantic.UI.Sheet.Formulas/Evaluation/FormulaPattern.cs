namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// Excel's wildcards over a text (#989): <c>*</c> is any run of characters, none included, <c>?</c> is any one character,
/// and a <c>~</c> makes the character after it that character, whichever it is, and is nothing at the pattern's end.
/// Letters are compared without regard to case. The criteria of <c>SUMIF</c> and its family, the lookups that take
/// wildcards and <c>SEARCH</c> read a pattern here. It walks the text with no recursion and no regular
/// expression, so no pattern costs more than its length times the text's.
/// </summary>
internal sealed class FormulaPattern
{
    /// <summary>The runs of the pattern between its stars: a character a place, upper-cased, and null where any one
    /// stands.</summary>
    private readonly List<List<char?>> _runs = new();

    public FormulaPattern(string pattern)
    {
        var run = new List<char?>();
        for (var i = 0; i < pattern.Length; i++)
        {
            var c = pattern[i];
            if (c == '*')
            {
                _runs.Add(run);
                run = new List<char?>();
                continue;
            }
            if (c == '?')
            {
                run.Add(null);
                continue;
            }
            if (c == '~')
            {
                i++;
                if (i == pattern.Length) break;
                c = pattern[i];
            }
            run.Add(char.ToUpperInvariant(c));
        }
        _runs.Add(run);
    }

    /// <summary>Whether <paramref name="text"/> holds a <c>*</c> or a <c>?</c>, one that a <c>~</c> makes a character
    /// too.</summary>
    public static bool IsWritten(string text) => text.Contains('*') || text.Contains('?');

    /// <summary>Whether the whole of <paramref name="text"/> is what the pattern says.</summary>
    public bool Matches(string text)
    {
        var first = _runs[0];
        if (_runs.Count == 1) return text.Length == first.Count && Stands(text, 0, first);
        var last = _runs[_runs.Count - 1];
        var end = text.Length - last.Count;
        if (first.Count > end || !Stands(text, 0, first) || !Stands(text, end, last)) return false;
        return Follow(text, first.Count, end, 1, _runs.Count - 1);
    }

    /// <summary>Where the pattern first stands in <paramref name="text"/> at or after <paramref name="start"/>, the text
    /// going on past it as it likes, as <c>SEARCH</c> asks: the place of its first character, counted from 0, or -1.</summary>
    public int IndexIn(string text, int start)
    {
        var first = _runs[0];
        for (var at = start; at + first.Count <= text.Length; at++)
        {
            if (!Stands(text, at, first)) continue;
            // A later place leaves less of the text to the rest, so where this one fails every later one does.
            return Follow(text, at + first.Count, text.Length, 1, _runs.Count) ? at : -1;
        }
        return -1;
    }

    /// <summary>Whether the runs from <paramref name="from"/> up to <paramref name="to"/>, that one left out, stand one
    /// after another between <paramref name="at"/> and <paramref name="end"/>, each at the first place it can.</summary>
    private bool Follow(string text, int at, int end, int from, int to)
    {
        for (var i = from; i < to; i++)
        {
            var run = _runs[i];
            while (at + run.Count <= end && !Stands(text, at, run)) at++;
            if (at + run.Count > end) return false;
            at += run.Count;
        }
        return true;
    }

    /// <summary>Whether <paramref name="run"/> stands at <paramref name="at"/>, where the text holds as many characters.</summary>
    private static bool Stands(string text, int at, List<char?> run)
    {
        for (var i = 0; i < run.Count; i++)
        {
            var expected = run[i];
            if (expected != null && char.ToUpperInvariant(text[at + i]) != expected) return false;
        }
        return true;
    }
}
