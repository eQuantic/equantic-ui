namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// What a formula reads (#989): the cells it names, the rectangles it names, and whether it calls a function that answers
/// something else each time. The tree is walked with a stack of its own, so a formula of thousands of terms costs the
/// browser no frames.
/// </summary>
internal sealed class FormulaReferences
{
    public FormulaReferences(FormulaNode root, FormulaCatalog catalog)
    {
        var pending = new List<FormulaNode> { root };
        while (pending.Count > 0)
        {
            var node = pending[pending.Count - 1];
            pending.RemoveAt(pending.Count - 1);
            switch (node)
            {
                case FormulaCell cell:
                    Cells.Add(new CellRef(cell.Row, cell.Col));
                    break;
                case FormulaRange range:
                    Ranges.Add(range.Area);
                    break;
                case FormulaCall call:
                    if (catalog.Find(call.Name) is { Volatile: true }) Volatile = true;
                    break;
            }
            foreach (var child in node.Children) pending.Add(child);
        }
    }

    /// <summary>The cells the formula names one by one, each as often as it names it.</summary>
    public List<CellRef> Cells { get; } = new();

    /// <summary>The rectangles it names; a range of one cell is the cell, <c>A1:A1</c> being <c>A1</c>.</summary>
    public List<SheetRange> Ranges { get; } = new();

    /// <summary>Whether it calls a function that is volatile.</summary>
    public bool Volatile { get; }
}
