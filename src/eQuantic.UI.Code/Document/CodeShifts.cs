namespace eQuantic.UI.Code;

/// <summary>
/// Where the places of a document go once every one of several edits of it is written: what <see cref="CodeShift"/> is for
/// one. The edits are in document order and none is over another. Where each one's text starts and ends is worked out once,
/// and a place finds the edit it goes by halving: five thousand carets carried through five thousand edits one by one took
/// seven seconds (#1122).
/// </summary>
internal sealed class CodeShifts
{
    private readonly IReadOnlyList<CodeTextEdit> _edits;
    // Where the text of each edit starts and ends, with all of them written.
    private readonly List<CodePosition> _starts = [];
    private readonly List<CodePosition> _ends = [];

    internal CodeShifts(IReadOnlyList<CodeTextEdit> edits)
    {
        _edits = edits;
        foreach (var edit in edits)
        {
            var start = Past(_starts.Count, edit.Range.Start);
            _starts.Add(start);
            _ends.Add(CodeEdit.EndOf(start, edit.Text));
        }
    }

    /// <summary>As <see cref="CodeEdit.Carry"/>, through every edit.</summary>
    internal CodeRange Carry(CodeRange range)
    {
        var start = StartOf(range.Start);
        var end = EndOf(range.End);
        return new CodeRange(start, end < start ? start : end);
    }

    /// <summary>Where a range's start goes: past text inserted right at it, and to the start of a replacement it stood
    /// inside.</summary>
    internal CodePosition StartOf(CodePosition position)
    {
        var before = Before(position, end: false);
        return Inside(before, position) ? _starts[before] : Past(before, position);
    }

    /// <summary>Where a range's end goes: before text inserted right at it, and to the end of a replacement it stood
    /// inside.</summary>
    internal CodePosition EndOf(CodePosition position)
    {
        var before = Before(position, end: true);
        return Inside(before, position) ? _ends[before] : Past(before, position);
    }

    /// <summary>Whether <paramref name="position"/> is inside the text the edit at <paramref name="at"/> takes away.</summary>
    private bool Inside(int at, CodePosition position) => at < _edits.Count && _edits[at].Range.Start < position;

    /// <summary>How many of the edits are all before <paramref name="position"/>. Text put right where a range ends is
    /// after it.</summary>
    private int Before(CodePosition position, bool end)
    {
        var low = 0;
        var high = _edits.Count;
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            var range = _edits[middle].Range;
            if (range.End < position || (range.End == position && !(end && range.IsEmpty))) low = middle + 1;
            else high = middle;
        }
        return low;
    }

    /// <summary>Where <paramref name="position"/>, which the first <paramref name="edits"/> of them are before, goes: after
    /// the last one's text where that ended on its line, and moved by the lines they add otherwise.</summary>
    private CodePosition Past(int edits, CodePosition position)
    {
        if (edits == 0) return position;
        var from = _edits[edits - 1].Range.End;
        var to = _ends[edits - 1];
        return position.Line == from.Line
            ? new CodePosition(to.Line, to.Column + position.Column - from.Column)
            : new CodePosition(position.Line + to.Line - from.Line, position.Column);
    }
}
