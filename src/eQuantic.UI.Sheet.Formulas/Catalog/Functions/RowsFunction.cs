using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>ROWS</c>: how many rows the cells given have. It reads where they are and never what they hold.</summary>
internal static class RowsFunction
{
    public static FormulaFunction Create() =>
        new("ROWS", [new FormulaParameter("array", Reading: FormulaReading.Reference)], Evaluate,
            FormulaCategory.Lookup)
        {
            LocalName = () => FormulaNames.ROWS,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var error = args.Area(0, out var area);
        return error != SheetError.None ? SheetValue.FromError(error) : SheetValue.FromNumber(area.RowCount);
    }
}
