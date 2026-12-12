namespace eQuantic.UI.Sheet.Formulas;

/// <summary>A name that is no function, no boolean and no cell: the sheet defines none (named ranges are slice 10's),
/// so it is <c>#NAME?</c>. Kept upper-cased, as Excel normalises it.</summary>
internal sealed class FormulaName : FormulaNode
{
    public FormulaName(string name) => Name = name;

    public string Name { get; }
}
