namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// A range the formula reads: the cells between two corners (<c>A1:B2</c>), whole columns (<c>A:C</c>) or whole rows
/// (<c>1:3</c>), as Excel normalises it, the corners ordered. Each end keeps its own anchors, which travel with their
/// axis when the corners swap.
/// </summary>
internal sealed class FormulaRange : FormulaNode
{
    private FormulaRange(FormulaSpan span, FormulaCell first, FormulaCell last)
    {
        Span = span;
        First = first;
        Last = last;
    }

    public FormulaSpan Span { get; }

    /// <summary>The top-left corner.</summary>
    public FormulaCell First { get; }

    /// <summary>The bottom-right corner.</summary>
    public FormulaCell Last { get; }

    /// <summary>The range as the grid addresses it.</summary>
    public SheetRange Area => new(new CellRef(First.Row, First.Col), new CellRef(Last.Row, Last.Col));

    /// <summary>
    /// The range between <paramref name="a"/> and <paramref name="b"/>, ordered on each axis as Excel rewrites it
    /// (<c>B2:A1</c> is <c>A1:B2</c>). For whole columns only the columns of the two ends count, for whole rows only
    /// the rows.
    /// </summary>
    public static FormulaRange Between(FormulaSpan span, FormulaCell a, FormulaCell b)
    {
        var rowFirst = a.Row <= b.Row ? a : b;
        var rowLast = a.Row <= b.Row ? b : a;
        var colFirst = a.Col <= b.Col ? a : b;
        var colLast = a.Col <= b.Col ? b : a;
        var firstRow = span == FormulaSpan.Columns ? 0 : rowFirst.Row;
        var lastRow = span == FormulaSpan.Columns ? FormulaCell.MaxRows - 1 : rowLast.Row;
        var firstCol = span == FormulaSpan.Rows ? 0 : colFirst.Col;
        var lastCol = span == FormulaSpan.Rows ? CellRef.MaxCols - 1 : colLast.Col;
        var first = new FormulaCell(firstRow, firstCol, rowFirst.RowAnchored, colFirst.ColAnchored);
        var last = new FormulaCell(lastRow, lastCol, rowLast.RowAnchored, colLast.ColAnchored);
        return new FormulaRange(span, first, last);
    }
}
