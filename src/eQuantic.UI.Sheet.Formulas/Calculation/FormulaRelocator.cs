namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// A formula copied from one cell to another (#989, 7c): each relative row and column moves by the distance between
/// the cells, an anchored one holds, and a reference that lands off the grid is <c>#REF!</c>. A range is moved corner
/// by corner, so <c>$A$1:A1</c> filled down grows; whole columns keep their rows and whole rows their columns.
/// </summary>
internal sealed class FormulaRelocator : FormulaRewriter
{
    private readonly int _rows;
    private readonly int _cols;

    public FormulaRelocator(CellRef from, CellRef to)
    {
        _rows = to.Row - from.Row;
        _cols = to.Col - from.Col;
    }

    protected override FormulaNode Cell(FormulaCell cell)
    {
        var row = cell.RowAnchored ? cell.Row : cell.Row + _rows;
        var col = cell.ColAnchored ? cell.Col : cell.Col + _cols;
        return OnGrid(row, col) ? Placed(cell, row, col) : Gone();
    }

    protected override FormulaNode Range(FormulaRange range)
    {
        var first = Corner(range.First, range.Span);
        var last = Corner(range.Last, range.Span);
        return OnGrid(first.Row, first.Col) && OnGrid(last.Row, last.Col) ? Spanned(range, first, last) : Gone();
    }

    /// <summary>A corner moved, the axis its range does not name left as it is.</summary>
    private FormulaCell Corner(FormulaCell corner, FormulaSpan span)
    {
        var row = corner.RowAnchored || span == FormulaSpan.Columns ? corner.Row : corner.Row + _rows;
        var col = corner.ColAnchored || span == FormulaSpan.Rows ? corner.Col : corner.Col + _cols;
        return Placed(corner, row, col);
    }
}
