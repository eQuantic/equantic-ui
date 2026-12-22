using eQuantic.UI.Sheet;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// <c>INDIRECT</c>: the cells a text names, read by the formula grammar in Excel's own form: a cell, a range, whole
/// columns or rows, or the cells two of them share. A text that names none is <c>#REF!</c>, and so is every text read as
/// R1C1, which the SDK does not write. It answers cells the formula does not name, so it is volatile.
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
        if (a1 && new FormulaParser("=" + text, FormulaDialect.Excel).Parse().Root is { } root) return Refer(root);
        return SheetValue.FromError(SheetError.Reference);
    }

    private static FormulaOperand Refer(FormulaNode node)
    {
        if (node is FormulaCell cell) return FormulaOperand.FromReference(new SheetRange(new CellRef(cell.Row, cell.Col)));
        if (node is FormulaRange range) return FormulaOperand.FromReference(range.Area);
        if (node is FormulaBinary { Operator: FormulaOperator.Intersect } shared)
        {
            var left = Refer(shared.Left);
            if (!left.IsReference) return left;
            var right = Refer(shared.Right);
            return right.IsReference ? FormulaEvaluator.Intersect(left, right) : right;
        }
        return SheetValue.FromError(SheetError.Reference);
    }
}
