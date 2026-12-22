namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// A range of cells moved to another place, as Excel's cut and paste moves it (#989, 7c): a reference to a cell of the
/// range, and one to a range wholly inside it, follow the cells to where they went, anchored or not; every other
/// reference stays, but for what the move overwrites. A reference to one cell the range lands on, outside the range
/// itself, is <c>#REF!</c>; a range is <c>#REF!</c> only when every one of its cells is overwritten, and a range partly
/// overwritten keeps its text and reads what is there now. Measured in Microsoft Excel for Mac, by cut and paste: with
/// 1, 2, 3 in D3:D5, G3:G5 and J3:J5, and <c>=SUM(D3:D5)</c>, <c>=D4</c>, <c>=SUM(G3:G5)</c> and <c>=SUM(J3:J5)</c> beside
/// them, a cell cut onto D4 left <c>=SUM(D3:D5)</c> (13) and made <c>=D4</c> <c>#REF!</c>; one cut onto G3, a corner, left
/// <c>=SUM(G3:G5)</c> (14); three cut onto J3:J5 made <c>=SUM(J3:J5)</c> <c>=SUM(#REF!)</c>. The formulas of the range move
/// with it, their text as it was but for what they read of the range. A formula the moved range lands on is overwritten,
/// so nothing is answered for it. Whole columns and whole rows are ranges like the others, whose corners lie on the
/// sheet's last row or column: a whole column follows a move of the whole column, is <c>#REF!</c> when a move of whole
/// columns lands on all of it, and keeps its text when it is partly overwritten or not touched.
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
        return _target.Contains(at) ? Gone() : cell;
    }

    protected override FormulaNode Range(FormulaRange range)
    {
        var first = new CellRef(range.First.Row, range.First.Col);
        var last = new CellRef(range.Last.Row, range.Last.Col);
        if (_source.Contains(first) && _source.Contains(last))
            return Spanned(range,
                Placed(range.First, first.Row + _rows, first.Col + _cols),
                Placed(range.Last, last.Row + _rows, last.Col + _cols));
        return Overwrites(range.Area) ? Gone() : range;
    }

    /// <summary>Whether the move overwrites every cell of <paramref name="area"/>: all of it lies in the cells the moved range
    /// lands on, and none of it is a cell of the moved range, whose content moves on with it.</summary>
    private bool Overwrites(SheetRange area)
    {
        var inside = _target.Contains(area.TopLeft) && _target.Contains(new CellRef(area.BottomRow, area.RightCol));
        var apart = area.BottomRow < _source.TopRow || area.TopRow > _source.BottomRow
            || area.RightCol < _source.LeftCol || area.LeftCol > _source.RightCol;
        return inside && apart;
    }
}
