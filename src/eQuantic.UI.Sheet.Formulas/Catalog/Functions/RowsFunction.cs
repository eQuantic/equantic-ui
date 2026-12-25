using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>ROWS</c>: how many rows the cells given have, or the values an operator or a function makes
/// of them. Of cells it reads where they are and never what they hold.</summary>
internal static class RowsFunction
{
    public static FormulaFunction Create() =>
        new("ROWS", [new FormulaParameter("array", Reading: FormulaReading.Reference)], Evaluate,
            FormulaCategory.Lookup)
        {
            MeasuresArrays = true,
            LocalName = () => FormulaNames.ROWS,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var error = args.Extent(0, out var rows, out _);
        return error != SheetError.None ? SheetValue.FromError(error) : SheetValue.FromNumber(rows);
    }
}
