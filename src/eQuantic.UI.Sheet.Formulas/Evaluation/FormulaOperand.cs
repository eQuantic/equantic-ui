namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// What a function answers and what an argument is while a formula is evaluated (#2212): a value, or a reference to cells
/// that are not read until something asks for them. A <see cref="SheetValue"/> converts to it, so a function that answers
/// a value returns the value itself, and one that answers a reference returns <see cref="FromReference"/>.
/// </summary>
/// <remarks>
/// A third kind is the engine's own: the array an operator or a function of one value makes of a range, where many values
/// are read. A reference is never read by being made, so <c>SUM(A1:A100000)</c> builds no list it does not need.
/// </remarks>
public sealed class FormulaOperand
{
    private readonly SheetValue _value;
    private readonly SheetRange _area;

    private FormulaOperand(SheetValue value, SheetRange area, bool isReference, FormulaArray? array)
    {
        _value = value;
        _area = area;
        IsReference = isReference;
        Array = array;
    }

    /// <summary>A reference to <paramref name="cells"/>, which a function answers as <c>OFFSET</c> and <c>INDEX</c> do. A
    /// function that is not <see cref="FormulaFunction.Volatile"/> may only answer cells one of its arguments reads, and
    /// one read as a <see cref="FormulaReading.Reference"/> reads none: nothing would recalculate any other, so its cell holds
    /// <c>#REF!</c>.</summary>
    public static FormulaOperand FromReference(SheetRange cells) => new(SheetValue.Empty, cells, true, null);

    /// <summary>The value itself, as an operand.</summary>
    public static implicit operator FormulaOperand(SheetValue value) => new(value, default, false, null);

    internal static FormulaOperand FromArray(FormulaArray array) => new(SheetValue.Empty, default, false, array);

    internal static FormulaOperand FromError(SheetError error) => SheetValue.FromError(error);

    internal bool IsReference { get; }

    /// <summary>The cells, for an operand that is a reference.</summary>
    internal SheetRange Area => _area;

    /// <summary>The values, for an operand that is an array.</summary>
    internal FormulaArray? Array { get; }

    /// <summary>Whether it stands for values one by one, a reference or an array, rather than for one value.</summary>
    internal bool IsList => IsReference || Array is not null;

    /// <summary>Whether it holds more than one value.</summary>
    internal bool IsMany => (IsReference && !_area.IsSingleCell) || (Array is not null && Array.Size > 1);

    /// <summary>How many places it covers: one for a value.</summary>
    internal double Size
    {
        get
        {
            if (IsReference) return (double)_area.RowCount * _area.ColCount;
            return Array is not null ? Array.Size : 1;
        }
    }

    /// <summary>The value written, for an operand that is neither a reference nor an array.</summary>
    internal SheetValue Value => _value;

    /// <summary>
    /// The one value this operand is where the formula stands at <paramref name="at"/>: a value as it is, the first element
    /// of an array, a single cell's value, and for a column or a row the cell of it on the formula's own row or column, as
    /// Excel intersects them implicitly. Any other reference is <c>#VALUE!</c>.
    /// </summary>
    internal SheetValue Scalar(FormulaGrid grid, CellRef at)
    {
        if (!IsReference) return Array is null ? _value : Array.At(0, 0);
        if (_area.IsSingleCell) return grid.Read(_area.TopLeft);
        if (_area.ColCount == 1 && at.Row >= _area.TopRow && at.Row <= _area.BottomRow)
            return grid.Read(new CellRef(at.Row, _area.LeftCol));
        if (_area.RowCount == 1 && at.Col >= _area.LeftCol && at.Col <= _area.RightCol)
            return grid.Read(new CellRef(_area.TopRow, at.Col));
        return SheetValue.FromError(SheetError.Value);
    }
}
