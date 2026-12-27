using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Code.CSharp;

/// <summary>
/// Where the lines of a text start, as an editor counts them: a line ends at a line feed and nowhere else. Roslyn ends one at a
/// U+2028 too, which a string may hold, so its lines are not the editor's.
/// </summary>
internal sealed class TextLines
{
    private readonly List<int> _starts = [0];

    public TextLines(SourceText text)
    {
        foreach (var line in text.Lines)
        {
            if (line.EndIncludingLineBreak > line.End && text[line.EndIncludingLineBreak - 1] == '\n') _starts.Add(line.EndIncludingLineBreak);
        }
    }

    public CodePosition PositionOf(int offset)
    {
        var at = _starts.BinarySearch(offset);
        var line = at >= 0 ? at : ~at - 1;
        return new CodePosition(line, offset - _starts[line]);
    }

    public CodeRange RangeOf(TextSpan span) => new(PositionOf(span.Start), PositionOf(span.End));
}
