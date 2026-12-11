namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// A rewrite that moves cells as well as the references to them (#989, 7c): an insert, a delete or a move of a
/// range, which is told where each formula of the sheet lands, or that it goes.
/// </summary>
internal abstract class FormulaStructureRewriter : FormulaRewriter
{
    /// <summary>Where the formula held at <paramref name="cell"/> is after the change, or null when it is no more (its
    /// row or column was deleted, or a moved range lands on it).</summary>
    public abstract CellRef? Landing(CellRef cell);
}
