namespace eQuantic.UI.Sheet.Formulas;

/// <summary>A formula that reads a rectangle of the grid (<c>SUM(A1:A100000)</c>), which is not a hundred thousand edges:
/// the rectangle is registered once, and a cell inside it reaches the formula through it.</summary>
internal sealed class FormulaArea
{
    public FormulaArea(FormulaVertex reader, SheetRange range)
    {
        Reader = reader;
        Range = range;
    }

    /// <summary>The formula that reads the rectangle.</summary>
    public FormulaVertex Reader { get; }

    public SheetRange Range { get; }
}
