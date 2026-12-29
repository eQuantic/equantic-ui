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
                case FormulaBinary { Operator: FormulaOperator.Range }:
                    // The range covers cells neither end names, so no edge reaches them: it is computed in every step.
                    Volatile = true;
                    break;
                case FormulaCall call:
                    var function = catalog.Find(call.Name);
                    if (function is { Volatile: true }) Volatile = true;
                    if (function is { Placed: true }) Placed = true;
                    if (function is { ShapedLikeFirst: { } shaped }) Shape(call, shaped);
                    for (var i = 0; i < call.Arguments.Count; i++)
                    {
                        var argument = call.Arguments[i];
                        if (function is not null && function.ReadingOf(i) == FormulaReading.Reference && Names(argument)) continue;
                        pending.Add(argument);
                    }
                    continue;
            }
            foreach (var child in node.Children) pending.Add(child);
        }
    }

    /// <summary>The cells the formula names one by one, each as often as it names it.</summary>
    public List<CellRef> Cells { get; } = new();

    /// <summary>The rectangles it names; a range of one cell is the cell, <c>A1:A1</c> being <c>A1</c>.</summary>
    public List<SheetRange> Ranges { get; } = new();

    /// <summary>Whether it calls a function that is volatile, or spans a range between references one of which is computed.</summary>
    public bool Volatile { get; private set; }

    /// <summary>Whether its value depends on where it stands: it calls a placed function, as <c>ROW()</c> is. A range read
    /// as the one cell of the formula's own row does not make it so: an insert or a delete moves the range's rows with the
    /// formula's, so it meets the same cell, and any other move writes the formula again.</summary>
    public bool Placed { get; }

    /// <summary>What a call reads of the argument at <paramref name="shaped"/>, which it reads in the shape of its first
    /// one (<see cref="FormulaFunction.ShapedLikeFirst"/>): where both are written, the range that shape starting there is,
    /// and where either is computed, cells no edge can name, so the formula is computed in every step.</summary>
    private void Shape(FormulaCall call, int shaped)
    {
        if (call.Arguments.Count <= shaped) return;
        if (Written(call.Arguments[0]) is { } shape && Written(call.Arguments[shaped]) is { } from)
            Ranges.Add(FormulaCells.InShapeOf(shape, from));
        else Volatile = true;
    }

    /// <summary>The cells a node names directly, a cell or a range, in parentheses or not; null for any other.</summary>
    private static SheetRange? Written(FormulaNode node)
    {
        while (node is FormulaGroup group) node = group.Inner;
        if (node is FormulaCell cell) return new SheetRange(new CellRef(cell.Row, cell.Col));
        if (node is FormulaRange range) return range.Area;
        return null;
    }

    /// <summary>Whether a node names cells directly: a cell or a range, in parentheses or not.</summary>
    private static bool Names(FormulaNode node) => Written(node) is not null;
}
