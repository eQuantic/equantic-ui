namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// What an expression of a formula is while it is evaluated (#989): a value, or an area of the grid that is not read
/// until something asks. An operator reads an area as the one value implicit intersection leaves of it; a function asks
/// for the cells themselves, so <c>SUM(A1:A100000)</c> never builds a hundred thousand values it does not need.
/// </summary>
internal sealed class FormulaOperand
{
    private readonly SheetValue _value;
    private readonly SheetRange _area;

    private FormulaOperand(SheetValue value, SheetRange area, bool isArea)
    {
        _value = value;
        _area = area;
        IsArea = isArea;
    }

    public static FormulaOperand FromValue(SheetValue value) => new(value, default, false);

    public static FormulaOperand FromArea(SheetRange area) => new(SheetValue.Empty, area, true);

    public static FormulaOperand FromError(SheetError error) => FromValue(SheetValue.FromError(error));

    public bool IsArea { get; }

    /// <summary>The area, for an operand that is one.</summary>
    public SheetRange Area => _area;

    /// <summary>How many cells it covers: one for a value.</summary>
    public long Size => IsArea ? (long)_area.RowCount * _area.ColCount : 1;

    /// <summary>
    /// The one value this operand is where the formula stands at <paramref name="at"/>: a value as it is, a single cell's
    /// value, and for a column or a row the cell of it on the formula's own row or column, as Excel intersects them
    /// implicitly. Any other area is <c>#VALUE!</c>.
    /// </summary>
    public SheetValue Scalar(SheetDocument document, CellRef at)
    {
        if (!IsArea) return _value;
        if (_area.IsSingleCell) return document.GetValue(_area.TopLeft);
        if (_area.ColCount == 1 && at.Row >= _area.TopRow && at.Row <= _area.BottomRow)
            return document.GetValue(new CellRef(at.Row, _area.LeftCol));
        if (_area.RowCount == 1 && at.Col >= _area.LeftCol && at.Col <= _area.RightCol)
            return document.GetValue(new CellRef(_area.TopRow, at.Col));
        return SheetValue.FromError(SheetError.Value);
    }

    /// <summary>
    /// The values of the cells the area holds, row by row, or the value alone. The cells of an area that hold nothing are
    /// not in it: the walk follows whichever is fewer, the area's cells or the sheet's, so a whole column costs what the
    /// sheet holds.
    /// </summary>
    public List<SheetValue> Held(SheetDocument document)
    {
        var values = new List<SheetValue>();
        if (!IsArea)
        {
            values.Add(_value);
            return values;
        }
        var held = document.Values;
        if (Size <= held.Count)
        {
            for (var row = _area.TopRow; row <= _area.BottomRow; row++)
            {
                for (var col = _area.LeftCol; col <= _area.RightCol; col++)
                {
                    if (held.TryGetValue(new CellRef(row, col).Key, out var value)) values.Add(value);
                }
            }
            return values;
        }
        var cells = new List<CellRef>();
        foreach (var pair in held)
        {
            var cell = CellRef.FromKey(pair.Key);
            if (_area.Contains(cell)) cells.Add(cell);
        }
        cells.Sort((a, b) => a.Row != b.Row ? a.Row - b.Row : a.Col - b.Col);
        foreach (var cell in cells) values.Add(held[cell.Key]);
        return values;
    }
}
