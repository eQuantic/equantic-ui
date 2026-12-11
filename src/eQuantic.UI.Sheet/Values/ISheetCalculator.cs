namespace eQuantic.UI.Sheet;

/// <summary>
/// What computes the inputs it claims (#987), given to a document: the seam a formula engine plugs into (#989). The
/// document asks it whether an input is one it computes when the input is written, keeps the value it answers, and
/// asks it again for the cells whose values follow a cell's every time that cell's value changes. The order of those
/// cells, their references and their cycles are the calculator's to answer; the document only keeps the values.
/// </summary>
public interface ISheetCalculator
{
    /// <summary>Whether <paramref name="input"/> is one this calculator computes, a formula's <c>=</c> being the usual
    /// sign.</summary>
    bool Claims(string input);

    /// <summary>The value of <paramref name="input"/>, written into <paramref name="cell"/> of
    /// <paramref name="document"/>.</summary>
    SheetValue Evaluate(CellRef cell, string input, SheetDocument document);

    /// <summary>The cells whose values follow <paramref name="cell"/>'s, in the order to evaluate them, each once;
    /// none when no claimed input reads it.</summary>
    IReadOnlyList<CellRef> Dependents(CellRef cell);
}
