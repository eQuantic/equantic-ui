namespace eQuantic.UI.Sheet;

/// <summary>
/// A rectangular selection: the ANCHOR is where it started, the FOCUS is the corner the keyboard
/// moves — the same two-ended shape the code editor's range has, in two dimensions. A single cell
/// is a range whose ends agree.
/// </summary>
public readonly record struct SheetRange(CellRef Anchor, CellRef Focus)
{
    public SheetRange(CellRef cell) : this(cell, cell) { }

    public bool IsSingleCell => Anchor == Focus;

    public int TopRow => Math.Min(Anchor.Row, Focus.Row);
    public int BottomRow => Math.Max(Anchor.Row, Focus.Row);
    public int LeftCol => Math.Min(Anchor.Col, Focus.Col);
    public int RightCol => Math.Max(Anchor.Col, Focus.Col);

    public int RowCount => BottomRow - TopRow + 1;
    public int ColCount => RightCol - LeftCol + 1;

    /// <summary>The cell after <paramref name="cell"/> in reading order, the top row first: the next one to its right, or the
    /// first of the next row, which lies outside the range after its last cell. A walk of the range is
    /// <c>for (var cell = range.TopLeft; range.Contains(cell); cell = range.After(cell))</c>, which counts no cells, so a
    /// range of Excel's whole size has no count to overflow.</summary>
    internal CellRef After(CellRef cell) => cell.Col < RightCol ? new CellRef(cell.Row, cell.Col + 1) : new CellRef(cell.Row + 1, LeftCol);

    /// <summary>
    /// The range as a formula reads it. A column picked by its header spans every row of the sheet, and a row every column,
    /// whatever size the sheet is; a formula's <c>A:A</c> spans the grid's, Excel's. So a range that holds all of a sheet's
    /// <paramref name="rows"/> reaches the grid's last row and one that holds all its <paramref name="cols"/> the grid's last
    /// column, and the rule that reads whole columns and rows reads the same on a sheet of any size.
    /// </summary>
    internal SheetRange OnTheGrid(int rows, int cols) => new(
        new CellRef(TopRow, LeftCol),
        new CellRef(TopRow == 0 && BottomRow == rows - 1 ? CellRef.MaxRows - 1 : BottomRow,
            LeftCol == 0 && RightCol == cols - 1 ? CellRef.MaxCols - 1 : RightCol));

    public bool Contains(CellRef cell) =>
        cell.Row >= TopRow && cell.Row <= BottomRow && cell.Col >= LeftCol && cell.Col <= RightCol;

    /// <summary>The top-left corner — where a paste lands, where reading starts.</summary>
    public CellRef TopLeft => new(TopRow, LeftCol);
}
