namespace eQuantic.UI.Sheet;

/// <summary>
/// The sheet's DATA: a sparse map of cells plus per-row/per-column sizes. A cell keeps what was written into it, its
/// input, and what that input means, its value (#987), read once when the input is written, in the culture the app
/// runs in then, as Excel keeps it: by the <see cref="Reader"/>, or by the <see cref="Calculator"/> for an input it
/// claims. Number formats and cell styling are LATER (slice 6). Mutable, owned by the controller; every mutation goes
/// through it so undo can capture the inverse.
/// </summary>
public sealed class SheetDocument
{
    private readonly Dictionary<long, string> _cells = new();
    private readonly Dictionary<long, SheetValue> _values = new();
    private readonly Dictionary<int, float> _rowHeights = new();
    private readonly Dictionary<int, float> _colWidths = new();

    public SheetDocument(int rows = 1000, int cols = 26)
    {
        Rows = Math.Max(1, rows);
        Cols = Math.Max(1, Math.Min(cols, CellRef.MaxCols));
        RowSpans = new SheetSpans(this, SheetAxis.Rows);
        ColumnSpans = new SheetSpans(this, SheetAxis.Cols);
    }

    /// <summary>The rows as a table viewport reads them: where each starts and which one an offset
    /// falls in, a binary search over the rows sized differently.</summary>
    public SheetSpans RowSpans { get; }

    /// <summary>The columns, the same way.</summary>
    public SheetSpans ColumnSpans { get; }

    /// <summary>Counts every change of a size, or of the rows and columns that carry them, so the
    /// spans read the overrides again only when one happened.</summary>
    internal int SizeVersion { get; private set; }

    /// <summary>Counts every change of a cell's value and every insert or delete that moves values, so what is
    /// read from the values (the last cell in use, the status bar's sums) is read again only when one
    /// happened. A write that leaves the value as it was counts nothing.</summary>
    public int Version { get; private set; }

    internal IReadOnlyDictionary<int, float> RowHeights => _rowHeights;

    internal IReadOnlyDictionary<int, float> ColWidths => _colWidths;

    /// <summary>The grid's LOGICAL extent — what scrolling and headers show. Cells outside it hold
    /// nothing; growing it is free (the map is sparse).</summary>
    public int Rows { get; internal set; }
    public int Cols { get; internal set; }

    public const float DefaultRowHeight = 28f;
    public const float DefaultColWidth = 96f;

    /// <summary>Cells that actually HOLD something, by their inputs — iteration for save, copy, and bounds.</summary>
    public IReadOnlyDictionary<long, string> Cells => _cells;

    /// <summary>The same cells, by their values.</summary>
    public IReadOnlyDictionary<long, SheetValue> Values => _values;

    /// <summary>
    /// What reads an input's value: the culture's words for true and false are the component's to hand. Reading
    /// happens when an input is written; a reader set later reads again only the cells whose input is a word for
    /// true or false to it or to the reader before it, so a sheet loaded before its component built holds the
    /// booleans of the app's language.
    /// </summary>
    public SheetValueReader Reader
    {
        get => _reader;
        set
        {
            var before = _reader;
            _reader = value;
            var changed = new List<CellRef>();
            foreach (var (key, input) in _cells)
            {
                var text = input.Trim();
                if (IsWord(text, before) || IsWord(text, value)) changed.Add(CellRef.FromKey(key));
            }
            foreach (var cell in changed)
            {
                var input = GetCell(cell);
                if (Calculator is { } calculator && calculator.Claims(input)) continue;
                var read = value.Read(input);
                if (read == GetValue(cell)) continue;
                _values[cell.Key] = read;
                Version++;
                Recalculate(cell);
            }
        }
    }

    private SheetValueReader _reader = SheetValueReader.Default;

    private static bool IsWord(string text, SheetValueReader reader) =>
        string.Equals(text, reader.TrueWord, StringComparison.OrdinalIgnoreCase)
        || string.Equals(text, reader.FalseWord, StringComparison.OrdinalIgnoreCase);

    /// <summary>What computes the inputs it claims, a formula engine (#989); without one every input is read by the
    /// <see cref="Reader"/>, <c>=7*6</c> as text.</summary>
    public ISheetCalculator? Calculator { get; set; }

    /// <summary>What was written into <paramref name="cell"/>; empty when nothing was.</summary>
    public string GetCell(CellRef cell) =>
        _cells.TryGetValue(cell.Key, out var input) ? input : "";

    /// <summary>What <paramref name="cell"/>'s input means; <see cref="SheetValue.Empty"/> when it holds nothing.</summary>
    public SheetValue GetValue(CellRef cell) =>
        _values.TryGetValue(cell.Key, out var value) ? value : SheetValue.Empty;

    /// <summary>
    /// Writes a cell's input DIRECTLY — the LOADING path (an app filling the sheet from its source, as a user would
    /// type it), which is deliberately not undoable — and reads its value. A user's edit goes through
    /// <see cref="SheetController.SetCell"/>, which records the inverse. An empty input REMOVES the entry — sparse
    /// means empty is absent.
    /// </summary>
    public void SetCell(CellRef cell, string input)
    {
        if (GetCell(cell) == input) return;
        Write(cell, input, input.Length == 0 ? SheetValue.Empty : ValueOf(cell, input));
    }

    /// <summary>
    /// Writes a cell's input and the value it holds, as they are: the loading path of an import that knows its
    /// values (a workbook's cached results), and how undo puts a cell back as it was read. Not undoable.
    /// </summary>
    public void SetValue(CellRef cell, string input, SheetValue value)
    {
        if (GetCell(cell) == input && GetValue(cell) == value) return;
        Write(cell, input, input.Length == 0 ? SheetValue.Empty : value);
    }

    /// <summary>What <paramref name="cell"/> shows: its input as it was written, or, for an input the calculator
    /// claims, its value as Excel's General format writes it.</summary>
    public string Shown(CellRef cell)
    {
        var input = GetCell(cell);
        return input.Length > 0 && Calculator is { } calculator && calculator.Claims(input)
            ? Reader.Write(GetValue(cell))
            : input;
    }

    /// <summary>A cell's input and value, captured for undo.</summary>
    public SheetCellSnapshot Snapshot(CellRef cell) => new(cell, GetCell(cell), GetValue(cell));

    /// <summary>Puts a cell back as a snapshot captured it, its value as it was read then.</summary>
    internal void Restore(SheetCellSnapshot snapshot) => SetValue(snapshot.Cell, snapshot.Input, snapshot.Value);

    /// <summary>What <paramref name="input"/> means written into <paramref name="cell"/>: the calculator's answer
    /// when it claims the input, the reader's otherwise.</summary>
    private SheetValue ValueOf(CellRef cell, string input) =>
        Calculator is { } calculator && calculator.Claims(input)
            ? calculator.Evaluate(cell, input, this)
            : Reader.Read(input);

    private void Write(CellRef cell, string input, SheetValue value)
    {
        if (input.Length == 0)
        {
            _cells.Remove(cell.Key);
            _values.Remove(cell.Key);
        }
        else
        {
            _cells[cell.Key] = input;
            _values[cell.Key] = value;
        }
        Version++;
        Recalculate(cell);
    }

    /// <summary>Evaluates again, in the calculator's order, every claimed cell whose value follows
    /// <paramref name="cell"/>'s.</summary>
    private void Recalculate(CellRef cell)
    {
        if (Calculator is not { } calculator) return;
        foreach (var dependent in calculator.Dependents(cell))
        {
            var input = GetCell(dependent);
            if (input.Length == 0 || !calculator.Claims(input)) continue;
            var value = calculator.Evaluate(dependent, input, this);
            if (value == GetValue(dependent)) continue;
            _values[dependent.Key] = value;
            Version++;
        }
    }

    public float RowHeight(int row) =>
        _rowHeights.TryGetValue(row, out var height) ? height : DefaultRowHeight;

    public float ColWidth(int col) =>
        _colWidths.TryGetValue(col, out var width) ? width : DefaultColWidth;

    /// <summary>
    /// Sizes a row DIRECTLY — the loading/PREVIEW path (a resize drag repaints every move through
    /// here), deliberately not undoable. The drag's release goes through
    /// <see cref="SheetController.Resize"/>, which records ONE inverse for the whole gesture.
    /// </summary>
    public void SetRowHeight(int row, float height)
    {
        if (Math.Abs(height - DefaultRowHeight) < 0.01f) _rowHeights.Remove(row);
        else _rowHeights[row] = Math.Max(12f, height);
        SizeVersion++;
    }

    /// <summary>Column twin of <see cref="SetRowHeight"/> — preview/load, not undoable.</summary>
    public void SetColWidth(int col, float width)
    {
        if (Math.Abs(width - DefaultColWidth) < 0.01f) _colWidths.Remove(col);
        else _colWidths[col] = Math.Max(24f, width);
        SizeVersion++;
    }

    public CellRef Clamp(CellRef cell) => new(
        Math.Clamp(cell.Row, 0, Rows - 1),
        Math.Clamp(cell.Col, 0, Cols - 1));

    /// <summary>
    /// Whether the cell holds a value — the building block of Excel's Ctrl+arrow "jump to the edge
    /// of the data block" motion.
    /// </summary>
    public bool HasValue(CellRef cell) => _cells.ContainsKey(cell.Key);

    /// <summary>
    /// Shifts every populated cell and row size to make room for (or close over) inserted or
    /// deleted rows at <paramref name="atRow"/>: positive <paramref name="delta"/> inserts,
    /// negative deletes. The REMOVED band's cells are returned so the edit can restore them on undo.
    /// </summary>
    internal List<SheetCellSnapshot> ShiftRows(int atRow, int delta)
    {
        var removed = new List<SheetCellSnapshot>();
        var moved = new List<SheetCellSnapshot>();
        foreach (var key in _cells.Keys)
        {
            var cell = CellRef.FromKey(key);
            if (cell.Row < atRow) continue;
            if (delta < 0 && cell.Row < atRow - delta)
            {
                removed.Add(Snapshot(cell));
                continue;
            }
            moved.Add(Snapshot(cell));
        }
        Move(removed, moved, delta, 0);

        ShiftSizes(_rowHeights, atRow, delta);
        Rows = Math.Max(1, Rows + delta);
        SizeVersion++;
        Version++;
        return removed;
    }

    /// <summary>
    /// The same along the other axis: columns at <paramref name="atCol"/>, positive
    /// <paramref name="delta"/> inserting and negative deleting, the removed band returned for undo.
    /// </summary>
    internal List<SheetCellSnapshot> ShiftCols(int atCol, int delta)
    {
        var removed = new List<SheetCellSnapshot>();
        var moved = new List<SheetCellSnapshot>();
        foreach (var key in _cells.Keys)
        {
            var cell = CellRef.FromKey(key);
            if (cell.Col < atCol) continue;
            if (delta < 0 && cell.Col < atCol - delta)
            {
                removed.Add(Snapshot(cell));
                continue;
            }
            moved.Add(Snapshot(cell));
        }
        Move(removed, moved, 0, delta);

        ShiftSizes(_colWidths, atCol, delta);
        Cols = Math.Max(1, Math.Min(Cols + delta, CellRef.MaxCols));
        SizeVersion++;
        Version++;
        return removed;
    }

    /// <summary>Takes the removed band's cells out and moves the others by <paramref name="rows"/> and
    /// <paramref name="cols"/>, their inputs and values together.</summary>
    private void Move(List<SheetCellSnapshot> removed, List<SheetCellSnapshot> moved, int rows, int cols)
    {
        foreach (var snapshot in removed)
        {
            _cells.Remove(snapshot.Cell.Key);
            _values.Remove(snapshot.Cell.Key);
        }
        foreach (var snapshot in moved)
        {
            _cells.Remove(snapshot.Cell.Key);
            _values.Remove(snapshot.Cell.Key);
        }
        foreach (var snapshot in moved)
        {
            var key = new CellRef(snapshot.Cell.Row + rows, snapshot.Cell.Col + cols).Key;
            _cells[key] = snapshot.Input;
            _values[key] = snapshot.Value;
        }
    }

    private static void ShiftSizes(Dictionary<int, float> sizes, int at, int delta)
    {
        if (sizes.Count == 0) return;
        var entries = new List<KeyValuePair<int, float>>(sizes);
        foreach (var entry in entries)
        {
            if (entry.Key < at) continue;
            sizes.Remove(entry.Key);
        }
        foreach (var entry in entries)
        {
            if (entry.Key < at) continue;
            if (delta < 0 && entry.Key < at - delta) continue;   // the deleted band's sizes go with it
            sizes[entry.Key + delta] = entry.Value;
        }
    }
}
