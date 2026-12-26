using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// <c>INDEX</c>: the part of a table at a row and a column, each 0 for all of them; in a table of one row or one column the
/// one number given is the place along it. It answers the cells where it is given cells, so a sum of a column of it sums
/// the column and a date of it is a date. A table has one area.
/// </summary>
internal static class IndexFunction
{
    public static FormulaFunction Create() =>
        new("INDEX", [new FormulaParameter("array", Reading: FormulaReading.Values), new FormulaParameter("row_num"),
            new FormulaParameter("column_num", Optional: true), new FormulaParameter("area_num", Optional: true)],
            Evaluate, FormulaCategory.Lookup)
        {
            LocalName = () => FormulaNames.INDEX,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var table = FormulaTable.Of(args, 0, out var error);
        if (table is null) return error;
        var row = args.Integer(1);
        var col = args.Count > 2 ? args.Integer(2) : 0;
        var area = args.Option(3, 1);
        if (args.Error != SheetError.None) return SheetValue.Empty;
        if (area != 1) return SheetValue.FromError(SheetError.Reference);
        if (row < 0 || col < 0) return SheetValue.FromError(SheetError.Value);
        if (args.Count < 3)
        {
            if (table.Rows == 1 && table.Cols > 1)
            {
                col = row;
                row = 0;
            }
            else if (table.Cols > 1 && row != 0) return SheetValue.FromError(SheetError.Reference);
        }
        if (row > table.Rows || col > table.Cols) return SheetValue.FromError(SheetError.Reference);
        return table.Slice(row - 1, col - 1);
    }
}
