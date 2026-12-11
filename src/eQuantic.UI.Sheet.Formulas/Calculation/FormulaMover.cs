namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// A range of cells moved to another place, as Excel's cut and paste moves it (#989, 7c): a reference to a cell of the
/// range, and one to a range wholly inside it, follow the cells to where they went, anchored or not; every other
/// reference stays. The formulas of the range move with it, their text as it was but for what they read of the range.
/// A formula the moved range lands on is overwritten, so nothing is answered for it.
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

    protected override FormulaNode Cell(FormulaCell cell) =>
        _source.Contains(new CellRef(cell.Row, cell.Col)) ? Placed(cell, cell.Row + _rows, cell.Col + _cols) : cell;

    protected override FormulaNode Range(FormulaRange range)
    {
        if (range.Span != FormulaSpan.Cells) return range;
        var first = new CellRef(range.First.Row, range.First.Col);
        var last = new CellRef(range.Last.Row, range.Last.Col);
        if (!_source.Contains(first) || !_source.Contains(last)) return range;
        return Spanned(range,
            Placed(range.First, first.Row + _rows, first.Col + _cols),
            Placed(range.Last, last.Row + _rows, last.Col + _cols));
    }
}
