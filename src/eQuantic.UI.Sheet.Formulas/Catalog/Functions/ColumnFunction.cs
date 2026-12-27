using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>COLUMN</c>: the number of the column of the cells given, or of the formula's own where none is; of more
/// columns than one, a row of their numbers. It reads where the cells are and never what they hold.</summary>
internal static class ColumnFunction
{
    public static FormulaFunction Create() =>
        new("COLUMN", [new FormulaParameter("reference", Optional: true, Reading: FormulaReading.Reference)], Evaluate,
            FormulaCategory.Lookup)
        {
            LocalName = () => FormulaNames.COLUMN,
            Placed = true,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        if (args.IsMissing(0)) return SheetValue.FromNumber(args.Cell.Col + 1);
        var error = args.Area(0, out var area);
        if (error != SheetError.None) return SheetValue.FromError(error);
        if (area.ColCount == 1) return SheetValue.FromNumber(area.LeftCol + 1);
        var numbers = new List<SheetValue>();
        for (var col = area.LeftCol; col <= area.RightCol; col++) numbers.Add(SheetValue.FromNumber(col + 1));
        return FormulaOperand.FromArray(new FormulaArray(new FormulaAxis(1, 1),
            new FormulaAxis(area.ColCount, area.ColCount), numbers));
    }
}
