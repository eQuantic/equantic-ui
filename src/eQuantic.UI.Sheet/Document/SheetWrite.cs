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
    private readonly List<CellRef> _written = new();

    public SheetWrite(SheetDocument document, SheetSelection selectionBefore)
    {
        _document = document;
        Edit = new SheetEdit
        {
            Kind = SheetEditKind.SetCells,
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
        _written.Add(cell);
    }

    /// <summary>Writes <paramref name="input"/> into every cell of <paramref name="range"/>.</summary>
    public void PutRange(SheetRange range, string input)
    {
        for (var row = range.TopRow; row <= range.BottomRow; row++)
        {
            for (var col = range.LeftCol; col <= range.RightCol; col++) Put(new CellRef(row, col), input);
        }
    }

    /// <summary>What the cells written hold now, once the step that wrote them has ended: the edit's second half.</summary>
    public void Settle()
    {
        foreach (var cell in _written) Edit.After.Add(_document.Snapshot(cell));
    }
}
