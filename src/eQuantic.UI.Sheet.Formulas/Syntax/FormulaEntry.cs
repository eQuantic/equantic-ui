namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// An entry typed into a cell (#989), read in the dialect the person types in: what the cell stores for it, or the
/// problem that refuses it. The entry is read by the same grammar as a stored formula and written back in Excel's own
/// form, so what is committed is the formula normalised, the culture's punctuation and names turned into Excel's.
/// </summary>
internal sealed class FormulaEntry
{
    private readonly FormulaDialect _typed;

    public FormulaEntry(FormulaDialect typed) => _typed = typed;

    public SheetEntryReading Store(string typed)
    {
        var read = new FormulaParser(typed, _typed).Parse();
        if (read.Root is not { } root) return new SheetEntryReading(typed, read.Problem);
        return new SheetEntryReading(new FormulaWriter(FormulaDialect.Excel).Write(root), SheetEntryProblem.None);
    }
}
