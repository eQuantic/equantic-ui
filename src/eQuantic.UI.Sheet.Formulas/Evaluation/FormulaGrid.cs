namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// The one door an evaluation reads the sheet's cells through (#2212): before a cell or a range is read, the step is asked
/// whether the walk still owes any of it (<see cref="FormulaStep.Awaits"/>). Where it does, nothing is answered, the
/// evaluation being thrown away and run again when those cells hold their values.
/// </summary>
internal sealed class FormulaGrid
{
    private readonly SheetDocument _document;
    private readonly FormulaStep _step;

    public FormulaGrid(SheetDocument document, FormulaStep step)
    {
        _document = document;
        _step = step;
    }

    /// <summary>The value a cell holds.</summary>
    public SheetValue Read(CellRef cell)
    {
        if (_step.Owed is not null && _step.Awaits(new SheetRange(cell))) return SheetValue.Empty;
        return _document.GetValue(cell);
    }

    /// <summary>The values <paramref name="area"/> holds, row by row; the cells that hold nothing are not in it. The walk
    /// follows whichever is fewer, the area's cells or the sheet's, so a whole column costs what the sheet holds.</summary>
    public List<SheetValue> Held(SheetRange area)
    {
        var values = new List<SheetValue>();
        if (_step.Owed is not null && _step.Awaits(area)) return values;
        var held = _document.Values;
        if (Fewer(area))
        {
            for (var row = area.TopRow; row <= area.BottomRow; row++)
            {
                for (var col = area.LeftCol; col <= area.RightCol; col++)
                {
                    if (held.TryGetValue(new CellRef(row, col).Key, out var value)) values.Add(value);
                }
            }
            return values;
        }
        foreach (var cell in Sorted(area)) values.Add(held[cell.Key]);
        return values;
    }

    /// <summary>The held cells of <paramref name="area"/>, each with its place in it, read once a step.</summary>
    public FormulaCells Cells(SheetRange area)
    {
        if (_step.Owed is not null && _step.Awaits(area)) return new FormulaCells(area, new List<FormulaHeld>());
        if (_step.Ranges.Find(area) is { } read) return read;
        var held = new List<FormulaHeld>();
        foreach (var cell in HeldCells(area))
            held.Add(new FormulaHeld(cell.Row - area.TopRow, cell.Col - area.LeftCol, _document.GetValue(cell)));
        var cells = new FormulaCells(area, held);
        _step.Ranges.Keep(cells);
        return cells;
    }

    /// <summary>The cells of <paramref name="area"/> that hold something, row by row.</summary>
    public List<CellRef> HeldCells(SheetRange area)
    {
        if (_step.Owed is not null && _step.Awaits(area)) return new List<CellRef>();
        if (!Fewer(area)) return Sorted(area);
        var cells = new List<CellRef>();
        var held = _document.Values;
        for (var row = area.TopRow; row <= area.BottomRow; row++)
        {
            for (var col = area.LeftCol; col <= area.RightCol; col++)
            {
                var cell = new CellRef(row, col);
                if (held.ContainsKey(cell.Key)) cells.Add(cell);
            }
        }
        return cells;
    }

    /// <summary>Whether the area has no more cells than the sheet holds, so walking it is the shorter way.</summary>
    private bool Fewer(SheetRange area) => (double)area.RowCount * area.ColCount <= _document.Values.Count;

    /// <summary>The held cells inside the area, from a walk of the sheet's, in the order the sheet reads.</summary>
    private List<CellRef> Sorted(SheetRange area)
    {
        var cells = new List<CellRef>();
        foreach (var pair in _document.Values)
        {
            var cell = CellRef.FromKey(pair.Key);
            if (area.Contains(cell)) cells.Add(cell);
        }
        cells.Sort((a, b) => a.Row != b.Row ? a.Row - b.Row : a.Col - b.Col);
        return cells;
    }
}
