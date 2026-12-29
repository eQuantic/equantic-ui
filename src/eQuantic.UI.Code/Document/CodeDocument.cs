using System.Text;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code;

/// <summary>
/// The TEXT of a code editor, kept as LINES.
/// <para>
/// Lines rather than one string, because everything an editor does is line-shaped: the gutter
/// numbers them, the tokenizer colours them one at a time, the caret moves between them, and a
/// keystroke must not re-copy a megabyte. Every edit returns a NEW document — the old one is what
/// undo keeps, and a component that re-renders from a value never has to ask whether its copy is
/// stale.
/// </para>
/// <para>
/// Line endings are normalized to <c>\n</c> on the way in. What was pasted with CRLF stays valid
/// text; what the editor holds has one shape, because two shapes means every column arithmetic is
/// wrong on one of them.
/// </para>
/// </summary>
[ToldByWhatItHolds]
public sealed class CodeDocument
{
    private readonly List<string> _lines;

    private CodeDocument(List<string> lines) => _lines = lines;

    public static readonly CodeDocument Empty = new([string.Empty]);

    /// <summary>
    /// A document of <paramref name="lines"/> as they are, for text that is already lines: the lines
    /// a patch quotes. None at all is one empty line, as an empty text is. A line is not split, so
    /// one that holds a break is the caller's mistake to avoid.
    /// </summary>
    public static CodeDocument FromLines(IReadOnlyList<string> lines) =>
        new(lines.Count == 0 ? [string.Empty] : lines.ToList());

    /// <summary>Parses text into lines, accepting CRLF, CR and LF alike.</summary>
    public static CodeDocument FromText(string text)
    {
        var lines = new List<string>();
        var from = 0;
        for (var at = BreakIn(text, from); at < text.Length; at = BreakIn(text, from))
        {
            lines.Add(text[from..at]);
            from = PastBreak(text, at);
        }
        lines.Add(text[from..]);
        return new CodeDocument(lines);
    }

    /// <summary>Where the first line break of <paramref name="text"/> at or after <paramref name="from"/> is, or the
    /// text's length when it has none.</summary>
    internal static int BreakIn(string text, int from)
    {
        while (from < text.Length && text[from] != '\n' && text[from] != '\r') from++;
        return from;
    }

    /// <summary>Where the line after the break at <paramref name="at"/> starts. CRLF is one break, not two, and a lone CR is
    /// one too (old Mac files still exist).</summary>
    internal static int PastBreak(string text, int at) =>
        text[at] == '\r' && at + 1 < text.Length && text[at + 1] == '\n' ? at + 2 : at + 1;

    public IReadOnlyList<string> Lines => _lines;
    public int LineCount => _lines.Count;

    /// <summary>The line at <paramref name="index"/>, or empty when the index is out of range —
    /// a caret that outlived an edit asks for lines that no longer exist, and answering with an
    /// exception would make every caller guard what this can simply answer.</summary>
    public string Line(int index) =>
        index >= 0 && index < _lines.Count ? _lines[index] : string.Empty;

    /// <summary>The whole document, lines joined by <c>\n</c>.</summary>
    public string Text => string.Join("\n", _lines);

    /// <summary>The number of characters in the document, counting one per line break.</summary>
    public int Length
    {
        get
        {
            var total = 0;
            for (var i = 0; i < _lines.Count; i++) total += _lines[i].Length + 1;
            return total - 1;
        }
    }

    /// <summary>The last place a caret can be.</summary>
    public CodePosition End => new(_lines.Count - 1, _lines[^1].Length);

    /// <summary>
    /// Pins a position INSIDE this document: a line past the end lands on the last line, a column
    /// past the end of its line lands at the end of it. Every navigation goes through here, which
    /// is why none of them has to think about the edges.
    /// </summary>
    public CodePosition Clamp(CodePosition position)
    {
        var line = Math.Clamp(position.Line, 0, _lines.Count - 1);
        var column = Math.Clamp(position.Column, 0, _lines[line].Length);
        return new CodePosition(line, column);
    }

    /// <summary>The character offset of a position — what a single-string API (the host's text
    /// pipeline, a clipboard, a find) speaks in.</summary>
    public int OffsetOf(CodePosition position)
    {
        var clamped = Clamp(position);
        var offset = 0;
        for (var i = 0; i < clamped.Line; i++) offset += _lines[i].Length + 1;
        return offset + clamped.Column;
    }

    /// <summary>The position of a character offset — the inverse of <see cref="OffsetOf"/>.</summary>
    public CodePosition PositionOf(int offset)
    {
        if (offset <= 0) return CodePosition.Start;
        var remaining = offset;
        for (var line = 0; line < _lines.Count; line++)
        {
            var length = _lines[line].Length;
            if (remaining <= length) return new CodePosition(line, remaining);
            remaining -= length + 1;             // the line, plus its break
        }
        return End;
    }

    /// <summary>The text covered by a range — what a copy puts on the clipboard.</summary>
    public string TextIn(CodeRange range)
    {
        var start = Clamp(range.Start);
        var end = Clamp(range.End);
        if (start == end) return string.Empty;
        if (start.Line == end.Line) return _lines[start.Line][start.Column..end.Column];

        var text = new StringBuilder();
        text.Append(_lines[start.Line][start.Column..]);
        for (var line = start.Line + 1; line < end.Line; line++)
        {
            text.Append('\n');
            text.Append(_lines[line]);
        }
        text.Append('\n');
        text.Append(_lines[end.Line][..end.Column]);
        return text.ToString();
    }

    /// <summary>
    /// Replaces <paramref name="range"/> with <paramref name="text"/> — the ONE edit primitive.
    /// Insert is an empty range, delete is empty text, and typing over a selection is both; a
    /// single primitive means undo has one shape to reverse and the tokenizer one thing to hear.
    /// </summary>
    public CodeDocument Replace(CodeRange range, string text, out CodePosition caret)
    {
        var start = Clamp(range.Start);
        var end = Clamp(range.End);

        // The inserted lines, which are this call's own, with what stays of the two lines the range ends in.
        var inserted = FromText(text)._lines;
        var last = inserted[inserted.Count - 1];
        caret = inserted.Count == 1
            ? new CodePosition(start.Line, start.Column + last.Length)
            : new CodePosition(start.Line + inserted.Count - 1, last.Length);
        inserted[inserted.Count - 1] = last + _lines[end.Line][end.Column..];
        inserted[0] = _lines[start.Line][..start.Column] + inserted[0];

        // The lines are copied whole, in one step, and only the ones the range reaches are written: added one at a
        // time they were a key's cost in a long file, and a hundred carets' a hundred times over (#3115).
        var lines = _lines.GetRange(0, _lines.Count);
        lines[start.Line] = inserted[0];
        if (end.Line > start.Line) lines.RemoveRange(start.Line + 1, end.Line - start.Line);
        if (inserted.Count > 1) lines.InsertRange(start.Line + 1, inserted.GetRange(1, inserted.Count - 1));
        return new CodeDocument(lines);
    }

    /// <summary>
    /// Where HOME goes: the first non-blank character, and only the true start when the caret is
    /// already there. Every editor does this, and once you have used it the plain version feels
    /// broken — indented code is where a caret wants to be, not column zero.
    /// </summary>
    public CodePosition LineStart(CodePosition position)
    {
        var here = Clamp(position);
        var line = _lines[here.Line];
        var indent = 0;
        while (indent < line.Length && (line[indent] == ' ' || line[indent] == '\t')) indent++;
        return here with { Column = here.Column == indent ? 0 : indent };
    }

    public CodePosition LineEnd(CodePosition position)
    {
        var here = Clamp(position);
        return here with { Column = _lines[here.Line].Length };
    }

    /// <summary>Where the word that ends at <paramref name="position"/> starts: the position itself when the character before it is of
    /// no word. It is what is being typed, whatever the caret is followed by.</summary>
    internal CodePosition WordStart(CodePosition position)
    {
        var line = Line(position.Line);
        var column = position.Column;
        while (column > 0 && IsWordChar(line[column - 1])) column--;
        return new CodePosition(position.Line, column);
    }

    /// <summary>
    /// The WORD around a position — what a double click selects and what ⌥← / ⌥→ step over.
    /// A word is a run of letters, digits and underscores; anything else is its own "word", so a
    /// caret stepping through `foo.Bar(x)` stops where a reader would.
    /// </summary>
    public CodeRange WordAt(CodePosition position)
    {
        var here = Clamp(position);
        var line = _lines[here.Line];
        if (line.Length == 0) return new CodeRange(here);

        var index = Math.Min(here.Column, line.Length - 1);
        if (!IsWordChar(line[index]))
        {
            // On a symbol: select the run of symbols, so a caret in `=>` takes both.
            if (here.Column > 0 && IsWordChar(line[here.Column - 1])) index = here.Column - 1;
            else
            {
                var symbolStart = index;
                while (symbolStart > 0 && !IsWordChar(line[symbolStart - 1])
                       && !char.IsWhiteSpace(line[symbolStart - 1])) symbolStart--;
                var symbolEnd = index;
                while (symbolEnd < line.Length && !IsWordChar(line[symbolEnd])
                       && !char.IsWhiteSpace(line[symbolEnd])) symbolEnd++;
                return new CodeRange(here with { Column = symbolStart }, here with { Column = symbolEnd });
            }
        }

        var start = index;
        while (start > 0 && IsWordChar(line[start - 1])) start--;
        var end = index;
        while (end < line.Length && IsWordChar(line[end])) end++;
        return new CodeRange(here with { Column = start }, here with { Column = end });
    }

    /// <summary>The word a caret at <paramref name="position"/> is on, the one after it before the one it ends, or null
    /// when it touches none: the name a language service is asked about.</summary>
    internal CodeRange? NameAt(CodePosition position)
    {
        var word = WordAt(position);
        return !word.IsEmpty && IsWordChar(_lines[word.Start.Line][word.Start.Column]) ? word : null;
    }

    /// <summary>The leading whitespace of a line — what a new line inherits (auto-indent).</summary>
    public string IndentOf(int line)
    {
        var text = Line(line);
        var indent = 0;
        while (indent < text.Length && (text[indent] == ' ' || text[indent] == '\t')) indent++;
        return text[..indent];
    }

    public static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

    /// <summary>Whether <paramref name="range"/> cuts a word at either of its edges: a word character on both sides
    /// of it. What a whole-word search leaves out.</summary>
    internal bool CutsWord(CodeRange range) => InsideWord(range.Start) || InsideWord(range.End);

    /// <summary>Whether <paramref name="position"/> stands between two characters of one word.</summary>
    private bool InsideWord(CodePosition position)
    {
        var line = _lines[position.Line];
        return position.Column > 0 && position.Column < line.Length && IsWordChar(line[position.Column - 1])
            && IsWordChar(line[position.Column]);
    }
}
