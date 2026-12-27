using System.Text;
using System.Text.RegularExpressions;

namespace eQuantic.UI.Code;

/// <summary>
/// A <see cref="CodeSearch"/> made ready to run (#1120): its regular expression parsed once, whatever number of
/// times the document changes under it.
/// <para>
/// Plain text on one line is looked for as text, with no expression built. Everything else is one: a pattern, and
/// a plain text that holds a line break, escaped. <see cref="Walk"/> is the only thing that runs either, so the
/// matches a bar marks, the one a replacement reads its groups from and the ones replaced together are the same.
/// </para>
/// </summary>
internal sealed class CodeSearchPattern
{
    /// <summary>The longest one line, or the whole text, may take to be searched. A pattern that backtracks without
    /// end would freeze the editor of the person typing it. The browser has no way to interrupt a match, and its
    /// twin takes the limit and does not hold to it.</summary>
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(1);

    /// <summary>Holds everywhere but between two characters of one word (<see cref="CodeDocument.IsWordChar"/>).</summary>
    private const string Edge = @"(?!(?<=[\p{L}\p{Nd}_])[\p{L}\p{Nd}_])";

    private readonly CodeSearch _search;
    private readonly Regex? _regex;
    private readonly bool _acrossLines;

    public CodeSearchPattern(CodeSearch search)
    {
        _search = search;
        if (search.Text.Length == 0) return;
        _acrossLines = search.IsRegex ? CrossesLines(search.Text) : search.Text.Contains('\n');
        if (!search.IsRegex && !_acrossLines) return;

        var options = RegexOptions.CultureInvariant;
        if (!search.MatchCase) options |= RegexOptions.IgnoreCase;
        if (_acrossLines) options |= RegexOptions.Multiline;
        var pattern = search.IsRegex ? search.Text : Regex.Escape(search.Text);
        try
        {
            // As it was typed first, so what is wrong with it is said of it, at the place it is wrong.
            _regex = new Regex(pattern, options, Limit);
            if (search.WholeWord) _regex = Whole(pattern, options) ?? _regex;
        }
        catch (ArgumentException refused)
        {
            Error = refused.Message;
        }
        catch (NotSupportedException refused)
        {
            Error = refused.Message;
        }
    }

    /// <summary>
    /// <paramref name="pattern"/> between two edges of a word, so where its first match would cut one the expression
    /// goes on to the longer match it has there, or to the one that begins inside it. Null when it cannot be held
    /// between them, as one that ends in a comment, which would take what closes it: a match of it that cuts a word is
    /// left out once it is found (<see cref="Report"/>), and what lay under that match with it.
    /// </summary>
    private static Regex? Whole(string pattern, RegexOptions options)
    {
        try
        {
            return new Regex(Edge + "(?:" + pattern + ")" + Edge, options, Limit);
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>Why nothing can be searched (<see cref="CodeSearch.Error"/>), or why the last run stopped: it passed
    /// the limit.</summary>
    public string? Error { get; private set; }

    /// <summary>Every match in <paramref name="document"/>, in document order, none over another.</summary>
    public List<CodeRange> In(CodeDocument document)
    {
        var matches = new List<CodeRange>();
        Walk(document, (range, _) => matches.Add(range));
        // A run cut short found some of them, and some would be marked and replaced as if they were all.
        if (Error is not null) matches.Clear();
        return matches;
    }

    /// <summary>
    /// Every match in <paramref name="document"/> with what <paramref name="replacement"/> writes over it: the
    /// replacement as it is for plain text, and for a regular expression .NET's substitutions read from the match
    /// (<c>$1</c>, <c>${name}</c>, <c>$&amp;</c>, <c>$$</c>), once <c>\n</c>, <c>\t</c> and <c>\\</c> are the line
    /// break, the tab and the backslash a one-line field has no other way to hold.
    /// </summary>
    public List<CodeTextEdit> Rewrites(CodeDocument document, string replacement)
    {
        var rewrites = new List<CodeTextEdit>();
        var written = _search.IsRegex ? Unescaped(replacement) : replacement;
        Walk(document, (range, match) =>
            rewrites.Add(new CodeTextEdit(range, _search.IsRegex && match is not null ? match.Result(written) : written)));
        if (Error is not null) rewrites.Clear();
        return rewrites;
    }

    /// <summary>Hands <paramref name="found"/> every match in document order, with the expression's own match when an
    /// expression found it.</summary>
    private void Walk(CodeDocument document, Action<CodeRange, Match?> found)
    {
        if (_search.Text.Length == 0) return;
        if (_regex is null)
        {
            if (Error is null) WalkText(document, found);
            return;
        }
        Error = null;
        try
        {
            if (_acrossLines) WalkWhole(document, _regex, found);
            else WalkLines(document, _regex, found);
        }
        catch (TimeoutException late)
        {
            Error = late.Message;
        }
    }

    private void WalkText(CodeDocument document, Action<CodeRange, Match?> found)
    {
        // The case is folded into the STRINGS rather than carried as a comparison flag: the flag is a .NET
        // concept with no twin in `indexOf`, so a case-insensitive search would have quietly become a
        // case-sensitive one on the web half. Folding means the same thing on both.
        var pin = _search.MatchCase ? _search.Text : _search.Text.ToLowerInvariant();
        for (var line = 0; line < document.LineCount; line++)
        {
            var raw = document.Line(line);
            var text = _search.MatchCase ? raw : raw.ToLowerInvariant();
            var at = text.IndexOf(pin, StringComparison.Ordinal);
            while (at >= 0)
            {
                // One left out may lie over one that counts, so the search goes on from the character after its first.
                var next = Report(document, line, at, line, at + pin.Length, null, found) ? at + pin.Length : at + 1;
                at = next <= text.Length ? text.IndexOf(pin, next, StringComparison.Ordinal) : -1;
            }
        }
    }

    private void WalkLines(CodeDocument document, Regex regex, Action<CodeRange, Match?> found)
    {
        for (var line = 0; line < document.LineCount; line++)
            foreach (Match match in regex.Matches(document.Line(line)))
                Report(document, line, match.Index, line, match.Index + match.Length, match, found);
    }

    /// <summary>Runs the expression over the whole text, and turns each match's offsets into positions by walking the
    /// lines once: the matches come in order, so the walk never goes back.</summary>
    private void WalkWhole(CodeDocument document, Regex regex, Action<CodeRange, Match?> found)
    {
        var line = 0;
        var lineStart = 0;
        foreach (Match match in regex.Matches(document.Text))
        {
            while (match.Index > lineStart + document.Line(line).Length)
            {
                lineStart += document.Line(line).Length + 1;
                line++;
            }
            var startLine = line;
            var startColumn = match.Index - lineStart;
            var end = match.Index + match.Length;
            while (end > lineStart + document.Line(line).Length)
            {
                lineStart += document.Line(line).Length + 1;
                line++;
            }
            Report(document, startLine, startColumn, line, end - lineStart, match, found);
        }
    }

    /// <summary>Hands <paramref name="found"/> the match unless it cuts a word that must be whole. False when it is left
    /// out.</summary>
    private bool Report(CodeDocument document, int startLine, int startColumn, int endLine, int endColumn,
        Match? match, Action<CodeRange, Match?> found)
    {
        var range = new CodeRange(new CodePosition(startLine, startColumn), new CodePosition(endLine, endColumn));
        if (_search.WholeWord && document.CutsWord(range)) return false;
        found(range, match);
        return true;
    }

    /// <summary>Whether a pattern may match a line break, by VS Code's rule: it holds one, or <c>\n</c>, <c>\r</c>
    /// or <c>\W</c>. Any other class that takes a break (<c>\s</c>, <c>[^x]</c>) stays on its line, which is what a
    /// person typing it means.</summary>
    private static bool CrossesLines(string pattern)
    {
        for (var i = 0; i < pattern.Length; i++)
        {
            if (pattern[i] == '\n') return true;
            if (pattern[i] != '\\') continue;
            i++;
            if (i < pattern.Length && pattern[i] is '\n' or 'n' or 'r' or 'W') return true;
        }
        return false;
    }

    /// <summary>A replacement with <c>\n</c>, <c>\t</c> and <c>\\</c> read. A backslash before anything else is
    /// itself.</summary>
    private static string Unescaped(string replacement)
    {
        if (!replacement.Contains('\\')) return replacement;
        var written = new StringBuilder();
        for (var i = 0; i < replacement.Length; i++)
        {
            var escaped = replacement[i] == '\\' && i + 1 < replacement.Length
                ? replacement[i + 1] switch { 'n' => "\n", 't' => "\t", '\\' => "\\", _ => null }
                : null;
            if (escaped is null)
            {
                written.Append(replacement[i]);
                continue;
            }
            written.Append(escaped);
            i++;
        }
        return written.ToString();
    }
}
