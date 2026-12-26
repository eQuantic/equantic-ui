using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The cells of a range that hold something, row by row (#989), which the conditional functions and the lookups walk: an
/// empty cell adds nothing to a sum and is met by no lookup, so a whole column costs what the sheet holds. The first
/// function of a step that reads a range leaves these for the others (<see cref="FormulaRangeCache"/>), so a column of
/// conditional sums over one range reads the range's cells once.
/// </summary>
internal sealed class FormulaCells
{
    private FormulaVector? _vector;
    private FormulaRanking? _ranking;

    public FormulaCells(SheetRange area, List<FormulaHeld> held)
    {
        Area = area;
        Held = held;
    }

    public SheetRange Area { get; }

    /// <summary>The held cells, row by row.</summary>
    public List<FormulaHeld> Held { get; }

    public int Rows => Area.RowCount;

    public int Cols => Area.ColCount;

    /// <summary>How many places the range has, the empty ones too.</summary>
    public double Size => (double)Area.RowCount * Area.ColCount;

    /// <summary>The cells of one row or one column as a lookup searches them, made once: a column of lookups halves one
    /// table's column and never walks it to begin.</summary>
    public FormulaVector Vector() => _vector ??= FormulaVector.OfCells(this);

    /// <summary>The numbers of the cells, gathered once and sorted once at most.</summary>
    public FormulaRanking Ranking() => _ranking ??= FormulaRanking.Of(Held.Select(held => held.Value));

    /// <summary>Whether <paramref name="other"/> has as many rows and as many columns.</summary>
    public bool SameShape(SheetRange other) => Area.RowCount == other.RowCount && Area.ColCount == other.ColCount;

    /// <summary>The range of the shape of <paramref name="shape"/> that starts at the first cell of
    /// <paramref name="from"/>, which is what <c>SUMIF</c> reads of its sum range, cut at the grid's last row and
    /// column.</summary>
    public static SheetRange InShapeOf(SheetRange shape, SheetRange from)
    {
        var top = from.TopRow;
        var left = from.LeftCol;
        return new SheetRange(new CellRef(top, left), new CellRef(
            Math.Min(top + shape.RowCount - 1, FormulaCell.MaxRows - 1),
            Math.Min(left + shape.ColCount - 1, CellRef.MaxCols - 1)));
    }
}
