namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// Cells a walk could not order that name or read each other, or one that waits alone (<see cref="FormulaCycles"/>).
/// </summary>
internal sealed class FormulaCycleGroup
{
    public FormulaCycleGroup(List<FormulaVertex> cells, bool isRing)
    {
        Cells = cells;
        IsRing = isRing;
    }

    public List<FormulaVertex> Cells { get; }

    /// <summary>Whether the cells name or read each other, or the one alone itself.</summary>
    public bool IsRing { get; }
}
