namespace eQuantic.UI.Code;

/// <summary>
/// The indentation guides of a document (#1125): how many stand on each line, and which block a line is in. Read from
/// the text and the language's <see cref="CodeLanguageRules.IndentWidth"/> alone, so every language has them.
/// <para>
/// A line is read the first time it is asked about and kept, so a long file costs what is on screen, and one kept between
/// two builds (<see cref="CodeEditorController.IndentGuides"/>) costs the lines a scroll brings in.
/// </para>
/// </summary>
public sealed class CodeIndentGuides
{
    private readonly CodeLanguageRules _rules;
    private readonly int _step;
    private readonly Dictionary<int, int> _levels = new();
    // The block last asked about: the line it was asked by, the level of its guide or 0 for none, how far that guide was
    // followed on either side, and whether it ends there.
    private int _asked = -1;
    private int _level;
    private int _from;
    private int _to;
    private bool _starts;
    private bool _ends;

    /// <summary>The guides of <paramref name="document"/>, by the <paramref name="rules"/> of its language.</summary>
    public CodeIndentGuides(CodeDocument document, CodeLanguageRules rules)
    {
        Document = document;
        _rules = rules;
        _step = Math.Max(rules.IndentWidth, 1);
    }

    /// <summary>The text they are the guides of.</summary>
    internal CodeDocument Document { get; }

    /// <summary>How many guides stand on <paramref name="line"/>, at columns 0, one step, two steps and so on. None on
    /// one the document does not have.</summary>
    public int LevelOf(int line)
    {
        if (line < 0 || line >= Document.LineCount) return 0;
        if (_levels.TryGetValue(line, out var known)) return known;
        var width = IndentOf(line);
        if (width >= 0)
        {
            var own = Steps(width);
            _levels[line] = own;
            return own;
        }
        // The nearest lines with code on either side say how deep an empty one stands, and every empty one between them.
        var first = line;
        while (first > 0 && IndentOf(first - 1) < 0) first--;
        var last = line;
        while (last < Document.LineCount - 1 && IndentOf(last + 1) < 0) last++;
        var level = Between(first > 0 ? IndentOf(first - 1) : -1, last < Document.LineCount - 1 ? IndentOf(last + 1) : -1);
        for (var empty = first; empty <= last; empty++) _levels[empty] = level;
        return level;
    }

    /// <summary>
    /// The guide of the block <paramref name="line"/> is in, over the lines from <paramref name="first"/> to
    /// <paramref name="last"/>: the one that opens under it when it opens a block, the one it closes when it closes one, and
    /// its own innermost otherwise. Null on a line in none, and when the block has no line there.
    /// <para>
    /// The guide is followed from the line only as far as it is asked about, and from there on the next time, so a view that
    /// scrolls away from the caret in one long block does not read the lines between them at every step.
    /// </para>
    /// </summary>
    public CodeIndentGuide? Around(int line, int first, int last)
    {
        if (line != _asked) Ask(line);
        if (_level == 0) return null;
        while (!_starts && _from > first)
        {
            if (LevelOf(_from - 1) >= _level) _from--;
            else _starts = true;
        }
        while (!_ends && _to < last)
        {
            if (LevelOf(_to + 1) >= _level) _to++;
            else _ends = true;
        }
        var from = Math.Max(_from, first);
        var to = Math.Min(_to, last);
        return from > to ? null : new CodeIndentGuide(_level, from, to);
    }

    /// <summary>Finds the guide of the block <paramref name="line"/> is in, and a line it passes.</summary>
    private void Ask(int line)
    {
        _asked = line;
        _starts = false;
        _ends = false;
        _level = LevelOf(line);
        var passed = line;
        if (LevelOf(line + 1) > _level)
        {
            _level++;
            passed = line + 1;
        }
        else if (LevelOf(line - 1) > _level && Closes(line))
        {
            _level++;
            passed = line - 1;
        }
        _from = passed;
        _to = passed;
    }

    /// <summary>The columns the indentation of <paramref name="line"/> is drawn across, or -1 for a line with no code.</summary>
    private int IndentOf(int line)
    {
        var indent = Document.IndentOf(line);
        return indent.Length == Document.Line(line).Length ? -1 : CodeLineCells.WidthOf(indent, _step);
    }

    /// <summary>The guides an indentation of <paramref name="width"/> columns has: one at the start of each step it
    /// reaches into, the first at column 0.</summary>
    private int Steps(int width) => (width + _step - 1) / _step;

    /// <summary>
    /// The guides of an empty line between code indented <paramref name="above"/> and <paramref name="below"/>. The
    /// guide of a block goes on through it to the line that closes the block, and where a language closes none
    /// (<see cref="CodeLanguageRules.BlocksEndByIndentation"/>), an empty line after a block is out of it. At either end of
    /// the document there are none.
    /// </summary>
    private int Between(int above, int below)
    {
        if (above < 0 || below < 0) return 0;
        if (above == below || (above > below && _rules.BlocksEndByIndentation)) return Steps(below);
        return 1 + Math.Min(above, below) / _step;
    }

    /// <summary>Whether <paramref name="line"/> starts with what closes a block, a brace, and does not merely follow
    /// one.</summary>
    private bool Closes(int line)
    {
        if (line >= Document.LineCount) return false;
        var text = Document.Line(line);
        var at = Document.IndentOf(line).Length;
        return at < text.Length && _rules.OutdentOn.Contains(text[at]);
    }
}
