using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>COLUMNS</c>: how many columns the cells given have. It reads where they are and never what they hold.</summary>
internal static class ColumnsFunction
{
    public static FormulaFunction Create() =>
        new("COLUMNS", [new FormulaParameter("array", Reading: FormulaReading.Reference)], Evaluate,
            FormulaCategory.Lookup)
        {
            LocalName = () => FormulaNames.COLUMNS,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var error = args.Area(0, out var area);
        return error != SheetError.None ? SheetValue.FromError(error) : SheetValue.FromNumber(area.ColCount);
    }
}
