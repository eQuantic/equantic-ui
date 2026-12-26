using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary><c>ROW</c>: the number of the row of the cells given, or of the formula's own where none is; of more rows than
/// one, a column of their numbers. It reads where the cells are and never what they hold.</summary>
internal static class RowFunction
{
    public static FormulaFunction Create() =>
        new("ROW", [new FormulaParameter("reference", Optional: true, Reading: FormulaReading.Reference)], Evaluate,
            FormulaCategory.Lookup)
        {
            LocalName = () => FormulaNames.ROW,
            Placed = true,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        if (args.IsMissing(0)) return SheetValue.FromNumber(args.Cell.Row + 1);
        var error = args.Area(0, out var area);
        if (error != SheetError.None) return SheetValue.FromError(error);
        if (area.RowCount == 1) return SheetValue.FromNumber(area.TopRow + 1);
        var numbers = new List<SheetValue>();
        for (var row = area.TopRow; row <= area.BottomRow; row++) numbers.Add(SheetValue.FromNumber(row + 1));
        return FormulaOperand.FromArray(new FormulaArray(new FormulaAxis(area.RowCount, area.RowCount),
            new FormulaAxis(1, 1), numbers));
    }
}
