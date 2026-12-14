namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// An insert or a delete of rows or columns, as Excel moves the references of a formula (#989, 7c). Every reference
/// past the band moves by its size, anchored or not. A range the inserted band falls inside widens, one inserted
/// at its first line moves, and one inserted just after its last stays. A range a deleted band crosses shrinks to
/// what is left, and a reference wholly inside the band is <c>#REF!</c>. Whole rows are not touched by a column
/// change, nor whole columns by a row change.
/// </summary>
internal sealed class FormulaShifter : FormulaStructureRewriter
{
    private readonly bool _rows;
    private readonly int _at;

    /// <summary>The first line past the deleted band; for an insert, where it goes in.</summary>
    private readonly int _end;
    private readonly int _delta;

    public FormulaShifter(SheetShift shift)
    {
        _rows = shift.Axis == SheetAxis.Rows;
        _at = shift.At;
        _delta = shift.Delta;
        _end = shift.Delta < 0 ? shift.At - shift.Delta : shift.At;
    }

    public override CellRef? Landing(CellRef cell)
    {
        var line = Follow(_rows ? cell.Row : cell.Col);
        if (line < 0) return null;
        return _rows ? new CellRef(line, cell.Col) : new CellRef(cell.Row, line);
    }

    protected override FormulaNode Cell(FormulaCell cell)
    {
        var line = Follow(_rows ? cell.Row : cell.Col);
        if (line < 0) return Gone();
        var row = _rows ? line : cell.Row;
        var col = _rows ? cell.Col : line;
        return OnGrid(row, col) ? Placed(cell, row, col) : Gone();
    }

    protected override FormulaNode Range(FormulaRange range)
    {
        // Whole columns stand where they are under a change of rows, and whole rows under a change of columns.
        if (_rows ? range.Span == FormulaSpan.Columns : range.Span == FormulaSpan.Rows) return range;
        var first = _rows ? range.First.Row : range.First.Col;
        var last = _rows ? range.Last.Row : range.Last.Col;
        if (first >= _at && last < _end) return Gone();
        var from = _rows ? Placed(range.First, FirstLine(first), range.First.Col) : Placed(range.First, range.First.Row, FirstLine(first));
        var to = _rows ? Placed(range.Last, LastLine(last), range.Last.Col) : Placed(range.Last, range.Last.Row, LastLine(last));
        return OnGrid(from.Row, from.Col) && OnGrid(to.Row, to.Col) ? Spanned(range, from, to) : Gone();
    }

    /// <summary>Where a line goes: the same one before the band, none inside a deleted band, moved by the delta after it.</summary>
    private int Follow(int line) => line < _at ? line : line < _end ? -1 : line + _delta;

    /// <summary>Where the first line of a range goes: into a deleted band it takes the first line after it.</summary>
    private int FirstLine(int line) => line < _at ? line : line < _end ? _at : line + _delta;

    /// <summary>Where the last line of a range goes: into a deleted band it takes the last line before it.</summary>
    private int LastLine(int line) => line < _at ? line : line < _end ? _at - 1 : line + _delta;
}
