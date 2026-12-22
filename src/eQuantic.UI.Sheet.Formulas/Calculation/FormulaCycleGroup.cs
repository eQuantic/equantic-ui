namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// Cells a walk could not order that name or read each other, or one that waits alone (<see cref="FormulaCycles"/>).
/// </summary>
internal sealed class FormulaCycleGroup
{
    public FormulaCycleGroup(List<FormulaVertex> cells, bool isRing, int evaluated)
    {
        Cells = cells;
        IsRing = isRing;
        Evaluated = evaluated;
    }

    public List<FormulaVertex> Cells { get; }

    /// <summary>Whether the cells name or read each other, or the one alone itself.</summary>
    public bool IsRing { get; }

    /// <summary>How many evaluations the walk had made when the group was found: a cell evaluated since may wait for others
    /// than it did.</summary>
    public int Evaluated { get; }
}
