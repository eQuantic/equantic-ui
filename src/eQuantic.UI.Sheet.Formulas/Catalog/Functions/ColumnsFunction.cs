using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>COLUMNS</c>: how many columns the cells given have, or the values an operator or a function makes
/// of them. Of cells it reads where they are and never what they hold.</summary>
internal static class ColumnsFunction
{
    public static FormulaFunction Create() =>
        new("COLUMNS", [new FormulaParameter("array", Reading: FormulaReading.Reference)], Evaluate,
            FormulaCategory.Lookup)
        {
            MeasuresArrays = true,
            LocalName = () => FormulaNames.COLUMNS,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var error = args.Extent(0, out _, out var cols);
        return error != SheetError.None ? SheetValue.FromError(error) : SheetValue.FromNumber(cols);
    }
}
