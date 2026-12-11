namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// A range of cells moved to another place, as Excel's cut and paste moves it (#989, 7c): a reference to a cell of the
/// range, and one to a range wholly inside it, follow the cells to where they went, anchored or not; every other
/// reference stays. A reference to a cell the range lands on, outside the range itself, is <c>#REF!</c>, as is any range
/// that reaches such a cell (a range partly overwritten: Excel's rule as it was told to us, to be confirmed against
/// Excel itself). The formulas of the range move with it, their text as it was but for what they read of the range. A
/// formula the moved range lands on is overwritten, so nothing is answered for it.
/// </summary>
internal sealed class FormulaMover : FormulaStructureRewriter
{
    private readonly SheetRange _source;
    private readonly SheetRange _target;
    private readonly int _rows;
    private readonly int _cols;

    public FormulaMover(SheetRange source, CellRef to)
    {
        _source = source;
        _rows = to.Row - source.TopRow;
        _cols = to.Col - source.LeftCol;
        _target = new SheetRange(to, new CellRef(to.Row + source.RowCount - 1, to.Col + source.ColCount - 1));
    }

    public override CellRef? Landing(CellRef cell)
    {
        if (_source.Contains(cell)) return new CellRef(cell.Row + _rows, cell.Col + _cols);
        return _target.Contains(cell) ? null : cell;
    }

    protected override FormulaNode Cell(FormulaCell cell)
    {
        var at = new CellRef(cell.Row, cell.Col);
        if (_source.Contains(at)) return Placed(cell, cell.Row + _rows, cell.Col + _cols);
        return Overwritten(new SheetRange(at)) ? Gone() : cell;
    }

    protected override FormulaNode Range(FormulaRange range)
    {
        if (range.Span != FormulaSpan.Cells) return range;
        var first = new CellRef(range.First.Row, range.First.Col);
        var last = new CellRef(range.Last.Row, range.Last.Col);
        if (_source.Contains(first) && _source.Contains(last))
            return Spanned(range,
                Placed(range.First, first.Row + _rows, first.Col + _cols),
                Placed(range.Last, last.Row + _rows, last.Col + _cols));
        return Overwritten(range.Area) ? Gone() : range;
    }

    /// <summary>Whether <paramref name="area"/> holds a cell the move overwrites: one the moved range lands on that is not
    /// itself a cell of the moved range, whose content moves on with it. A reference that reads such a cell reads what was
    /// there, which is gone, and Excel writes <c>#REF!</c> for it, a range that reaches any of them included.</summary>
    private bool Overwritten(SheetRange area)
    {
        var top = Math.Max(area.TopRow, _target.TopRow);
        var bottom = Math.Min(area.BottomRow, _target.BottomRow);
        var left = Math.Max(area.LeftCol, _target.LeftCol);
        var right = Math.Min(area.RightCol, _target.RightCol);
        if (top > bottom || left > right) return false;
        return !(_source.Contains(new CellRef(top, left)) && _source.Contains(new CellRef(bottom, right)));
    }
}
