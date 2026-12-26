using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// <c>INDIRECT</c>: the cells a text names, read by the formula grammar in Excel's own form: a cell, a range, or
/// whole columns or rows. A text that names none is <c>#REF!</c>, one that names two references and what they share too, and
/// so is every text read as R1C1, which the SDK does not write. It answers cells the formula does not name, so it is volatile.
/// </summary>
internal static class IndirectFunction
{
    public static FormulaFunction Create() =>
        new("INDIRECT", [new FormulaParameter("ref_text"), new FormulaParameter("a1", Optional: true)], Evaluate,
            FormulaCategory.Lookup, Volatile: true)
        {
            LocalName = () => FormulaNames.INDIRECT,
        };

    private static FormulaOperand Evaluate(FormulaArguments args)
    {
        var text = args.Text(0);
        var a1 = args.Count < 2 || (!args.IsMissing(1) && args.Boolean(1));
        if (args.Error != SheetError.None) return SheetValue.Empty;
        // The text may begin as a formula does, and a space at either end is no reference.
        var written = text.StartsWith('=') ? text.Substring(1) : text;
        if (a1 && written == written.Trim() && new FormulaParser("=" + written, FormulaDialect.Excel).Parse().Root is { } root) return Refer(root);
        return SheetValue.FromError(SheetError.Reference);
    }

    private static FormulaOperand Refer(FormulaNode node)
    {
        if (node is FormulaCell cell) return FormulaOperand.FromReference(new SheetRange(new CellRef(cell.Row, cell.Col)));
        if (node is FormulaRange range) return FormulaOperand.FromReference(range.Area);
        return SheetValue.FromError(SheetError.Reference);
    }
}
