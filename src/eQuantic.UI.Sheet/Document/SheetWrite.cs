namespace eQuantic.UI.Sheet;

/// <summary>
/// The cells one user action wrote, recorded as the undoable edit they are: each cell that really changes is
/// written through the document and snapshotted as it was, and once the action's <see cref="SheetStep"/> has ended,
/// <see cref="Settle"/> snapshots them again as they are, which includes the values the step computed, so redo puts
/// back what was computed and not what was written. A fill, a paste, a clear and a drag back over the source all
/// write cells this way, and the rule for what counts as a write, an input that differs from the one the cell holds,
/// is here once.
/// </summary>
internal sealed class SheetWrite
{
    private readonly SheetDocument _document;

    public SheetWrite(SheetDocument document, SheetSelection selectionBefore)
    {
        _document = document;
        Edit = new SheetEdit
        {
            Kind = SheetEditKind.SetCells,
            RowsBefore = document.Rows,
            ColsBefore = document.Cols,
            SelectionBefore = selectionBefore,
        };
    }

    /// <summary>The edit the writes are recorded in.</summary>
    public SheetEdit Edit { get; }

    /// <summary>Whether no cell changed.</summary>
    public bool IsEmpty => Edit.Before.Count == 0;

    /// <summary>Writes <paramref name="input"/> into <paramref name="cell"/> unless it holds it already.</summary>
    public void Put(CellRef cell, string input)
    {
        var old = _document.Snapshot(cell);
        if (old.Input == input) return;
        _document.SetCell(cell, input);
        Edit.Before.Add(old);
    }

    /// <summary>Writes <paramref name="input"/> into every cell of <paramref name="range"/>; when it is given the cell
    /// <paramref name="from"/> it was written in, each cell gets it as it reads there (<see cref="SheetDocument.Relocated"/>),
    /// which is how Excel's Ctrl+Enter writes a formula.</summary>
    public void PutRange(SheetRange range, string input, CellRef? from = null)
    {
        // Emptying cells is writing what they hold, so only the cells the document holds are walked: a selection of the
        // whole sheet is cleared in the time of what the sheet holds, not of Excel's seventeen billion cells.
        if (input.Length == 0)
        {
            foreach (var held in _document.HeldIn(range)) Put(held, "");
            return;
        }
        for (var cell = range.TopLeft; range.Contains(cell); cell = range.After(cell))
            Put(cell, from is { } source ? _document.Relocated(input, source, cell) : input);
    }

    /// <summary>What the cells written hold now, once the step that wrote them has ended: the edit's second half.</summary>
    public void Settle() => _document.Settle(Edit);
}
