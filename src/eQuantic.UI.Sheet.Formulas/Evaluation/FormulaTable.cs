using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// An argument a lookup or <c>INDEX</c> reads by rows and columns (#989), cells of the sheet or an array computed place by
/// place, a single value being one of one. A part of it is a reference where it is cells, so <c>SUM(INDEX(A1:C3,0,2))</c>
/// sums a column, and a date stays a date.
/// </summary>
internal sealed class FormulaTable
{
    private readonly FormulaArguments _args;
    private readonly SheetRange _area;
    private readonly FormulaArray? _array;

    private FormulaTable(FormulaArguments args, SheetRange area, FormulaArray? array)
    {
        _args = args;
        _area = area;
        _array = array;
        Rows = array is null ? area.RowCount : array.Rows.Length;
        Cols = array is null ? area.ColCount : array.Cols.Length;
    }

    public int Rows { get; }

    public int Cols { get; }

    /// <summary>The argument at <paramref name="index"/> as a table, or null with <paramref name="error"/> where it is an
    /// error.</summary>
    public static FormulaTable? Of(FormulaArguments args, int index, out SheetValue error)
    {
        error = SheetValue.Empty;
        if (args.Reference(index) is { } area) return new FormulaTable(args, area, null);
        var operand = args.Argument(index);
        if (operand.Array is { } array) return new FormulaTable(args, new SheetRange(new CellRef(0, 0)), array);
        var value = operand.Value;
        if (value.Kind != SheetValueKind.Error)
        {
            var one = new FormulaAxis(1, 1);
            return new FormulaTable(args, new SheetRange(new CellRef(0, 0)),
                new FormulaArray(one, one, new List<SheetValue> { value }));
        }
        error = value;
        return null;
    }

    /// <summary>The value at a place, read where it is a cell.</summary>
    public SheetValue At(int row, int col) =>
        _array is null ? _args.Read(new CellRef(_area.TopRow + row, _area.LeftCol + col)) : _array.At(row, col);

    /// <summary>The column at <paramref name="col"/> for a lookup to search.</summary>
    public FormulaVector Column(int col) =>
        _array is null
            ? FormulaVector.OfCells(_args.Cells(Part(-1, col)))
            : FormulaVector.OfArray(_array.Column(col));

    /// <summary>The row at <paramref name="row"/> for a lookup to search.</summary>
    public FormulaVector Row(int row) =>
        _array is null
            ? FormulaVector.OfCells(_args.Cells(Part(row, -1)))
            : FormulaVector.OfArray(_array.Row(row));

    /// <summary>The one row or one column the table is, which a lookup searches.</summary>
    public FormulaVector Vector() => Cols == 1 ? Column(0) : Row(0);

    /// <summary>The part at a row and a column, each -1 for all of them: the whole table, a row, a column or one place.</summary>
    public FormulaOperand Slice(int row, int col)
    {
        if (_array is null) return FormulaOperand.FromReference(Part(row, col));
        if (row >= 0 && col >= 0) return _array.At(row, col);
        if (row >= 0) return FormulaOperand.FromArray(_array.Row(row));
        return FormulaOperand.FromArray(col >= 0 ? _array.Column(col) : _array);
    }

    private SheetRange Part(int row, int col)
    {
        var top = row < 0 ? _area.TopRow : _area.TopRow + row;
        var bottom = row < 0 ? _area.BottomRow : top;
        var left = col < 0 ? _area.LeftCol : _area.LeftCol + col;
        var right = col < 0 ? _area.RightCol : left;
        return new SheetRange(new CellRef(top, left), new CellRef(bottom, right));
    }
}
