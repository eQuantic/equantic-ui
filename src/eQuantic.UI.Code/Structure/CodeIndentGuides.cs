namespace eQuantic.UI.Code;

/// <summary>
/// The indentation guides of a run of lines (#1125): how many stand on each one, and which block a line is in. Read from
/// the text and the language's <see cref="CodeLanguageRules.IndentWidth"/> alone, so every language has them, and only for
/// the lines asked about, so a long file costs what is on screen.
/// </summary>
public sealed class CodeIndentGuides
{
    private readonly CodeDocument _document;
    private readonly CodeLanguageRules _rules;
    private readonly int _first;
    private readonly List<int> _levels = [];

    /// <summary>Reads the lines of <paramref name="document"/> from <paramref name="first"/> to
    /// <paramref name="last"/>.</summary>
    public CodeIndentGuides(CodeDocument document, CodeLanguageRules rules, int first, int last)
    {
        _document = document;
        _rules = rules;
        _first = Math.Max(first, 0);
        var step = Math.Max(rules.IndentWidth, 1);
        // The nearest lines with code on either side, which say how deep an empty one stands.
        var above = -1;
        for (var line = _first - 1; line >= 0 && above < 0; line--) above = IndentOf(document, line, step);
        var next = _first;
        var below = -1;
        for (var line = _first; line <= Math.Min(last, document.LineCount - 1); line++)
        {
            if (next <= line)
            {
                below = -1;
                for (next = line; next < document.LineCount && below < 0; next++) below = IndentOf(document, next, step);
            }
            // The line below is this one when it has code, and it is the one above from here on.
            var written = next == line + 1 && below >= 0;
            _levels.Add(written ? Steps(below, step) : Between(above, below, step, rules.BlocksEndByIndentation));
            if (written) above = below;
        }
    }

    /// <summary>The columns the indentation of <paramref name="line"/> is drawn across, or -1 for a line with no code.</summary>
    private static int IndentOf(CodeDocument document, int line, int tabSize)
    {
        var indent = document.IndentOf(line);
        return indent.Length == document.Line(line).Length ? -1 : CodeLineCells.WidthOf(indent, tabSize);
    }

    /// <summary>The guides an indentation of <paramref name="width"/> columns has: one at the start of each step it
    /// reaches into, the first at column 0.</summary>
    private static int Steps(int width, int step) => (width + step - 1) / step;

    /// <summary>
    /// The guides of an empty line between code indented <paramref name="above"/> and <paramref name="below"/>. The
    /// guide of a block goes on through it to the line that closes the block, and where a language closes none
    /// (<paramref name="byIndentation"/>), an empty line after a block is out of it. At either end of the document there are none.
    /// </summary>
    private static int Between(int above, int below, int step, bool byIndentation)
    {
        if (above < 0 || below < 0) return 0;
        if (above == below || (above > below && byIndentation)) return Steps(below, step);
        return 1 + Math.Min(above, below) / step;
    }

    /// <summary>How many guides stand on <paramref name="line"/>, at columns 0, one step, two steps and so on. None on
    /// one outside the lines read.</summary>
    public int LevelOf(int line) => line >= _first && line - _first < _levels.Count ? _levels[line - _first] : 0;

    /// <summary>
    /// The guide of the block <paramref name="line"/> is in, over the lines read: the one that opens under it when it
    /// opens a block, the one it closes when it closes one, and its own innermost otherwise. Null on a line in none.
    /// </summary>
    public CodeIndentGuide? Around(int line)
    {
        var level = LevelOf(line);
        if (LevelOf(line + 1) > level) return Reaching(level + 1, line + 1);
        if (LevelOf(line - 1) > level && Closes(line)) return Reaching(level + 1, line - 1);
        return level == 0 ? null : Reaching(level, line);
    }

    /// <summary>Whether <paramref name="line"/> starts with what closes a block, a brace, and does not merely follow
    /// one.</summary>
    private bool Closes(int line)
    {
        var text = _document.Line(line);
        var at = _document.IndentOf(line).Length;
        return at < text.Length && _rules.OutdentOn.Contains(text[at]);
    }

    /// <summary>The guide of <paramref name="level"/> that passes <paramref name="line"/>, as far as it goes.</summary>
    private CodeIndentGuide Reaching(int level, int line)
    {
        var first = line;
        while (LevelOf(first - 1) >= level) first--;
        var last = line;
        while (LevelOf(last + 1) >= level) last++;
        return new CodeIndentGuide(level, first, last);
    }
}
