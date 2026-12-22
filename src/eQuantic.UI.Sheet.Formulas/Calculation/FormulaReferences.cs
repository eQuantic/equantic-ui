namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// What a formula reads (#989): the cells it names, the rectangles it names, whether it answers something else each time
/// and whether its value depends on where it stands. An argument a function reads as a reference
/// (<see cref="FormulaReading.Reference"/>) is where cells are and never what they hold, so what it names directly is not
/// read, and <c>=ROW(A1)</c> does not follow A1 (#2212). The tree is walked with a stack of its own, so a formula of
/// thousands of terms costs the browser no frames.
/// </summary>
internal sealed class FormulaReferences
{
    public FormulaReferences(FormulaNode root, FormulaCatalog catalog)
    {
        var pending = new List<FormulaNode> { root };
        // Whether each pending node stands outside any call, where a range is the cell the formula's own place meets.
        var outside = new List<bool> { true };
        while (pending.Count > 0)
        {
            var node = pending[pending.Count - 1];
            var alone = outside[outside.Count - 1];
            pending.RemoveAt(pending.Count - 1);
            outside.RemoveAt(outside.Count - 1);
            switch (node)
            {
                case FormulaCell cell:
                    Cells.Add(new CellRef(cell.Row, cell.Col));
                    break;
                case FormulaRange range:
                    Ranges.Add(range.Area);
                    if (alone && !range.Area.IsSingleCell) Placed = true;
                    break;
                case FormulaBinary { Operator: FormulaOperator.Range }:
                    // The range covers cells neither end names, so no edge reaches them: it is computed in every step.
                    Volatile = true;
                    if (alone) Placed = true;
                    break;
                case FormulaCall call:
                    var function = catalog.Find(call.Name);
                    if (function is { Volatile: true }) Volatile = true;
                    if (function is { Placed: true }) Placed = true;
                    for (var i = 0; i < call.Arguments.Count; i++)
                    {
                        var argument = call.Arguments[i];
                        if (function is not null && function.ReadingOf(i) == FormulaReading.Reference && Names(argument)) continue;
                        pending.Add(argument);
                        outside.Add(false);
                    }
                    continue;
            }
            foreach (var child in node.Children)
            {
                pending.Add(child);
                outside.Add(alone);
            }
        }
    }

    /// <summary>The cells the formula names one by one, each as often as it names it.</summary>
    public List<CellRef> Cells { get; } = new();

    /// <summary>The rectangles it names; a range of one cell is the cell, <c>A1:A1</c> being <c>A1</c>.</summary>
    public List<SheetRange> Ranges { get; } = new();

    /// <summary>Whether it calls a function that is volatile, or spans a range between references one of which is computed.</summary>
    public bool Volatile { get; }

    /// <summary>Whether its value depends on where it stands: it calls a placed function, as <c>ROW()</c> is, or holds a
    /// range outside any call.</summary>
    public bool Placed { get; }

    /// <summary>Whether a node names cells directly: a cell or a range, in parentheses or not.</summary>
    private static bool Names(FormulaNode node)
    {
        while (node is FormulaGroup group) node = group.Inner;
        return node is FormulaCell || node is FormulaRange;
    }
}
