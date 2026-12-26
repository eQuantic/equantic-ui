namespace eQuantic.UI.Sheet;

/// <summary>
/// One undoable step, stored as its own INVERSE: enough to put the sheet back exactly. Snapshots
/// are per-populated-cell, never per-grid — a sparse document undoes sparsely.
/// </summary>
public sealed class SheetEdit
{
    public SheetEditKind Kind { get; init; }

    /// <summary>SetCells: what each touched cell held BEFORE and holds AFTER.</summary>
    public List<SheetCellSnapshot> Before { get; init; } = new();
    public List<SheetCellSnapshot> After { get; init; } = new();

    /// <summary>Structure edits: the axis index the band starts at and how many lines it spans.</summary>
    public int At { get; init; }
    public int Count { get; init; }

    /// <summary>DeleteRows/DeleteCols: the removed band's populated cells, for restore.</summary>
    public List<SheetCellSnapshot> Removed { get; init; } = new();

    /// <summary>Structure edits: the sizes that went with a deleted band or past the last line, by the line each stood at,
    /// for restore.</summary>
    public Dictionary<int, float> RemovedSizes { get; init; } = new();

    /// <summary>The rows and columns the sheet had before the edit and has after it, whatever its kind: an insert, a delete
    /// and a paste past the last line change them, and an undo and a redo put them back, so that a redo never writes a cell
    /// outside the sheet. The controller fills them in for each of its own edits; null, as in one an app pushes onto the
    /// history without them, leaves the sheet the size the step makes it.</summary>
    public int? RowsBefore { get; init; }
    public int? ColsBefore { get; init; }
    public int? RowsAfter { get; set; }
    public int? ColsAfter { get; set; }

    /// <summary>Resize edits: the size the line had and the size it has.</summary>
    public float OldSize { get; init; }
    public float NewSize { get; init; }

    /// <summary>Where the selection stood when the edit happened / after it — undo restores the
    /// cursor to where the user was, which is half of what makes undo feel safe: every range and the
    /// active cell, so a step taken over several ranges gives all of them back (#1100). Settable because
    /// a paste only knows its landing rectangle after walking the grid.</summary>
    public SheetSelection SelectionBefore { get; set; } = new(new SheetRange(new CellRef(0, 0)));
    public SheetSelection SelectionAfter { get; set; } = new(new SheetRange(new CellRef(0, 0)));
}
