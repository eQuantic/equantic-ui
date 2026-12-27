using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// <c>OFFSET</c>: the cells a number of rows and columns away from those given, as high and as wide as they are unless a
/// height and a width say otherwise, a negative one reaching up or to the left. The numbers are cut towards zero, and
/// cells outside the grid, or none, are <c>#REF!</c>. It answers cells the formula does not name, so it is volatile.
/// </summary>
internal static class OffsetFunction
{
    public static FormulaFunction Create() =>
        new("OFFSET", [new FormulaParameter("reference", Reading: FormulaReading.Reference), new FormulaParameter("rows"),
            new FormulaParameter("cols"), new FormulaParameter("height", Optional: true),
            new FormulaParameter("width", Optional: true)], Evaluate, FormulaCategory.Lookup, Volatile: true)
        {
            LocalName = () => FormulaNames.OFFSET,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var error = args.Area(0, out var area);
        if (error != SheetError.None) return SheetValue.FromError(error);
        var top = area.TopRow + Math.Truncate(args.Number(1));
        var left = area.LeftCol + Math.Truncate(args.Number(2));
        var height = args.IsMissing(3) ? area.RowCount : Math.Truncate(args.Number(3));
        var width = args.IsMissing(4) ? area.ColCount : Math.Truncate(args.Number(4));
        if (args.Error != SheetError.None) return SheetValue.Empty;
        if (height == 0 || width == 0) return SheetValue.FromError(SheetError.Reference);
        if (height < 0) top += height + 1;
        if (width < 0) left += width + 1;
        var bottom = top + Math.Abs(height) - 1;
        var right = left + Math.Abs(width) - 1;
        if (top < 0 || left < 0 || bottom >= FormulaCell.MaxRows || right >= CellRef.MaxCols)
            return SheetValue.FromError(SheetError.Reference);
        return FormulaOperand.FromReference(new SheetRange(new CellRef((int)top, (int)left),
            new CellRef((int)bottom, (int)right)));
    }
}
