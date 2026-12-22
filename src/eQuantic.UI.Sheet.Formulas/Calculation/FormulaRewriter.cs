namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// What becomes of the references a formula names when the grid moves under it (#989, 7c): an insert or a delete, a
/// fill or a copy, a move. The writer asks it once for each reference it writes, and writes what it answers in its
/// place, so a formula is read once and its text is written once. A reference it answers with the same node is
/// unchanged; one it cannot place on the grid is answered with <c>#REF!</c>, as Excel writes it.
/// </summary>
internal abstract class FormulaRewriter
{
    /// <summary>What <paramref name="reference"/>, a cell or a range, becomes: itself, another reference, or an error.</summary>
    public FormulaNode Rewrite(FormulaNode reference) =>
        reference is FormulaRange range ? Range(range) : Cell((FormulaCell)reference);

    /// <summary>What a cell reference becomes.</summary>
    protected abstract FormulaNode Cell(FormulaCell cell);

    /// <summary>What a range reference becomes.</summary>
    protected abstract FormulaNode Range(FormulaRange range);

    /// <summary>The reference to a cell that is no more, or lies off the grid: <c>#REF!</c>.</summary>
    protected static FormulaNode Gone() => new FormulaError(SheetError.Reference);

    /// <summary>Whether a cell of this row and column is on Excel's grid.</summary>
    protected static bool OnGrid(int row, int col) =>
        row >= 0 && row < FormulaCell.MaxRows && col >= 0 && col < CellRef.MaxCols;

    /// <summary><paramref name="cell"/> at another row and column, its anchors kept; the cell itself when it did not
    /// move.</summary>
    protected static FormulaCell Placed(FormulaCell cell, int row, int col) =>
        row == cell.Row && col == cell.Col ? cell : new FormulaCell(row, col, cell.RowAnchored, cell.ColAnchored);

    /// <summary>The range of <paramref name="range"/>'s kind between two corners, as Excel orders them; the range itself
    /// when neither corner moved.</summary>
    protected static FormulaNode Spanned(FormulaRange range, FormulaCell first, FormulaCell last) =>
        ReferenceEquals(first, range.First) && ReferenceEquals(last, range.Last)
            ? range
            : FormulaRange.Between(range.Span, first, last);
}
