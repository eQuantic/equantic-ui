namespace eQuantic.UI.Sheet;

/// <summary>
/// The sheet's DATA: a sparse map of cells plus per-row/per-column sizes. A cell keeps what was written into it, its
/// input, and what that input means, its value (#987), read once when the input is written, in the culture the app
/// runs in then, as Excel keeps it: by the <see cref="Reader"/>, or by the <see cref="Calculator"/> for an input it
/// claims. The calculator is told of every write and recalculates once per <see cref="SheetStep"/>. Number formats and
/// cell styling are LATER (slice 6). Mutable, owned by the controller; every mutation goes through it so undo can
/// capture the inverse.
/// </summary>
public sealed class SheetDocument
{
    private readonly Dictionary<long, string> _cells = new();
    private readonly Dictionary<long, SheetValue> _values = new();
    private readonly Dictionary<int, float> _rowHeights = new();
    private readonly Dictionary<int, float> _colWidths = new();

    /// <summary>How many steps are open: the outermost one's end recalculates.</summary>
    private int _depth;

    /// <summary>The cells written in the open step, each once, in the order they were first written.</summary>
    private List<CellRef> _stepCells = new();

    /// <summary>For each of those cells, whether its input is one the calculator claims and its value is still to be
    /// computed (written by <see cref="SetCell"/>), as against one that was given its value (<see cref="SetValue"/>), a
    /// removed one, or one that only moved.</summary>
    private Dictionary<long, bool> _stepOpen = new();

    public SheetDocument(int rows = 1000, int cols = 26)
    {
        Rows = rows;
        Cols = cols;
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
    /// nothing; growing it is free (the map is sparse). It is one line at least and Excel's grid at most, 1,048,576 rows
    /// by 16,384 columns: a cell past the last column would take the key of a cell of the next row.</summary>
    public int Rows { get; internal set => field = Math.Clamp(value, 1, CellRef.MaxRows); }
    public int Cols { get; internal set => field = Math.Clamp(value, 1, CellRef.MaxCols); }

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
    /// booleans of the app's language. Other words recalculate every formula too, since a formula writes a boolean as
    /// text, and reads one from text, in the reader's words, as Excel's does after a change of locale.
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
            using var step = BeginStep();
            foreach (var cell in changed)
            {
                var input = GetCell(cell);
                if (_calculator is { } calculator && calculator.Claims(input)) continue;
                var read = value.Read(input);
                if (read == GetValue(cell)) continue;
                _values[cell.Key] = read;
                Version++;
                Touch(cell, false);
            }
            var words = !string.Equals(before.TrueWord, value.TrueWord, StringComparison.Ordinal)
                || !string.Equals(before.FalseWord, value.FalseWord, StringComparison.Ordinal);
            if (words && _calculator is { } calculating)
                foreach (var (key, input) in _cells)
                    if (calculating.Claims(input)) Touch(CellRef.FromKey(key), true);
        }
    }

    private SheetValueReader _reader = SheetValueReader.Default;

    /// <summary>The clock of the sheet: what Excel's date and time chords type, and what a formula that reads the date
    /// or the time is computed from. <see cref="DateTime.Now"/> until set; setting it recalculates nothing by itself, and
    /// a test names its own moment.</summary>
    public Func<DateTime> Now { get; set; } = () => DateTime.Now;

    private static bool IsWord(string text, SheetValueReader reader) =>
        string.Equals(text, reader.TrueWord, StringComparison.OrdinalIgnoreCase)
        || string.Equals(text, reader.FalseWord, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// What computes the inputs it claims, a formula engine (#989); without one every input is read by the
    /// <see cref="Reader"/>, <c>=7*6</c> as text. Setting one tells it every input the sheet holds, claimed or not, and
    /// computes the claimed ones, so a sheet loaded before its calculator arrived calculates; setting another, or none,
    /// lets the first go, and the inputs only it claimed are read by the reader again. A calculator serves one document:
    /// one another document holds is refused (<see cref="InvalidOperationException"/>).
    /// </summary>
    public ISheetCalculator? Calculator
    {
        get => _calculator;
        set
        {
            if (ReferenceEquals(_calculator, value)) return;
            if (value is not null && value.Holder is not null && !ReferenceEquals(value.Holder, this))
                throw new InvalidOperationException(
                    "A calculator serves one sheet: its graph is that sheet's, and another document already holds it.");
            using var step = BeginStep();
            var former = new List<CellRef>();
            if (_calculator is { } before)
            {
                foreach (var (key, input) in _cells)
                {
                    var cell = CellRef.FromKey(key);
                    if (before.Claims(input)) former.Add(cell);
                    before.Bind(cell, "");
                }
                before.Holder = null;
            }
            _calculator = value;
            if (value is not null)
            {
                value.Holder = this;
                foreach (var (key, input) in _cells) value.Bind(CellRef.FromKey(key), input);
            }
            foreach (var cell in former)
            {
                var input = GetCell(cell);
                if (value is not null && value.Claims(input)) continue;
                _values[cell.Key] = Reader.Read(input);
                Version++;
                Touch(cell, false);
            }
            if (value is null) return;
            foreach (var (key, input) in _cells)
                if (value.Claims(input)) Touch(CellRef.FromKey(key), true);
        }
    }

    private ISheetCalculator? _calculator;

    /// <summary>
    /// Opens a step: the writes made until it is disposed are collected, and the calculator recalculates what follows
    /// them once, when the outermost step ends (a commit, a paste, a fill, a clear, an insert, a delete, an undo). A
    /// write outside a step is a step of its own. <c>using var step = document.BeginStep();</c>
    /// </summary>
    public SheetStep BeginStep()
    {
        _depth++;
        return new SheetStep(this);
    }

    /// <summary>What was written into <paramref name="cell"/>; empty when nothing was.</summary>
    public string GetCell(CellRef cell) =>
        _cells.TryGetValue(cell.Key, out var input) ? input : "";

    /// <summary>What an entry opened on <paramref name="cell"/> shows, and the formula bar at rest: its input, and for one
    /// the calculator claims, that input in the form the person types in the culture (the culture's decimal separator,
    /// list separator and words for true and false), which <see cref="ISheetCalculator.Store"/> reads back.</summary>
    public string Entered(CellRef cell)
    {
        var input = GetCell(cell);
        return Claims(input) ? _calculator!.Display(input) : input;
    }

    /// <summary>What <paramref name="cell"/>'s input means; <see cref="SheetValue.Empty"/> when it holds nothing.</summary>
    public SheetValue GetValue(CellRef cell) =>
        _values.TryGetValue(cell.Key, out var value) ? value : SheetValue.Empty;

    /// <summary>
    /// Writes a cell's input DIRECTLY — the LOADING path (an app filling the sheet from its source, as a user would
    /// type it), which is deliberately not undoable — and reads its value. A user's edit goes through
    /// <see cref="SheetController.SetCell"/>, which records the inverse. An empty input REMOVES the entry — sparse
    /// means empty is absent. An input the calculator claims holds its value when the step ends.
    /// </summary>
    public void SetCell(CellRef cell, string input)
    {
        if (GetCell(cell) == input) return;
        using var step = BeginStep();
        if (_calculator is { } calculator) calculator.Bind(cell, input);
        var open = Claims(input);
        Store(cell, input, input.Length == 0 || open ? SheetValue.Empty : Reader.Read(input), open);
    }

    /// <summary>
    /// Writes a cell's input and the value it holds, as they are: the loading path of an import that knows its
    /// values (a workbook's cached results), and how undo puts a cell back as it was read. Not undoable. The calculator
    /// does not compute it, and follows it as it follows any cell: what reads it is computed again.
    /// </summary>
    public void SetValue(CellRef cell, string input, SheetValue value)
    {
        // An empty input holds no value, whatever value comes with it: compared as it will be kept.
        if (input.Length == 0) value = SheetValue.Empty;
        if (GetCell(cell) == input && GetValue(cell) == value) return;
        using var step = BeginStep();
        if (_calculator is { } calculator) calculator.Bind(cell, input);
        Store(cell, input, value, false);
    }

    /// <summary>What <paramref name="cell"/> shows: its input as it was written, or, for an input the calculator
    /// claims, its value as Excel's General format writes it.</summary>
    public string Shown(CellRef cell)
    {
        var input = GetCell(cell);
        return Claims(input) ? Reader.Write(GetValue(cell)) : input;
    }

    /// <summary>
    /// The cells of <paramref name="range"/> that hold an input, in reading order. It walks whichever is fewer, the range's
    /// cells or the cells the document holds, so clearing a selection costs what is there to clear.
    /// </summary>
    internal List<CellRef> HeldIn(SheetRange range)
    {
        var held = new List<CellRef>();
        if ((double)range.RowCount * range.ColCount <= _cells.Count)
        {
            for (var cell = range.TopLeft; range.Contains(cell); cell = range.After(cell))
                if (_cells.ContainsKey(cell.Key)) held.Add(cell);
            return held;
        }
        foreach (var key in _cells.Keys)
        {
            var cell = CellRef.FromKey(key);
            if (range.Contains(cell)) held.Add(cell);
        }
        held.Sort((a, b) => a.CompareTo(b));
        return held;
    }

    /// <summary>Whether the calculator claims <paramref name="input"/>: a sheet without one claims none.</summary>
    internal bool Claims(string input) => input.Length > 0 && _calculator is { } calculator && calculator.Claims(input);

    /// <summary><paramref name="input"/> as it reads written into <paramref name="to"/> when it was held at
    /// <paramref name="from"/>: a claimed input has its relative references moved by the distance between the cells (a
    /// fill, a copy, Ctrl+Enter), any other is the same.</summary>
    internal string Relocated(string input, CellRef from, CellRef to) =>
        Claims(input) ? _calculator!.Relocate(input, from, to) : input;

    /// <summary>A cell's input and value, captured for undo.</summary>
    public SheetCellSnapshot Snapshot(CellRef cell) => new(cell, GetCell(cell), GetValue(cell));

    /// <summary>What the cells <paramref name="edit"/> recorded as they were hold now, once the step that wrote them has
    /// ended: the edit's second half, which includes the values the step computed, so a redo puts back what was
    /// computed and not what was written.</summary>
    internal void Settle(SheetEdit edit)
    {
        foreach (var snapshot in edit.Before) edit.After.Add(Snapshot(snapshot.Cell));
    }

    /// <summary>Puts a cell back as a snapshot captured it, its value as it was read then.</summary>
    internal void Restore(SheetCellSnapshot snapshot) => SetValue(snapshot.Cell, snapshot.Input, snapshot.Value);

    /// <summary>Keeps a cell's input and value, and counts the change unless the value is still to be computed: that
    /// one counts when it is.</summary>
    private void Store(CellRef cell, string input, SheetValue value, bool open)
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
        if (!open) Version++;
        Touch(cell, open);
    }

    /// <summary>Records that the open step wrote <paramref name="cell"/>, <paramref name="open"/> when its value is
    /// still to be computed. A calculator that is not there has nothing to follow it.</summary>
    private void Touch(CellRef cell, bool open)
    {
        if (_calculator is null) return;
        if (!_stepOpen.ContainsKey(cell.Key)) _stepCells.Add(cell);
        _stepOpen[cell.Key] = open;
    }

    /// <summary>Ends a step; the outermost one recalculates.</summary>
    internal void EndStep()
    {
        _depth--;
        if (_depth == 0) Recalculate();
    }

    /// <summary>Hands the calculator, once, what the step's writes changed, for it to compute what they left to compute
    /// and what follows them (<see cref="ISheetCalculator.Recalculate"/>).</summary>
    private void Recalculate()
    {
        var cells = _stepCells;
        var open = _stepOpen;
        _stepCells = new List<CellRef>();
        _stepOpen = new Dictionary<long, bool>();
        if (cells.Count == 0 || _calculator is not { } calculator) return;
        calculator.Recalculate(new SheetRecalculation(this, cells, open));
    }

    /// <summary>Keeps a computed value of a cell that holds an input: a value that is the one held changes nothing,
    /// unless it is the first the cell was written to hold (<paramref name="open"/>).</summary>
    internal void Hold(CellRef cell, SheetValue value, bool open)
    {
        if (GetCell(cell).Length == 0) return;
        if (!open && value == GetValue(cell)) return;
        _values[cell.Key] = value;
        Version++;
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
    /// Whether <paramref name="count"/> lines inserted at <paramref name="at"/> leave every cell the document holds on the
    /// sheet: Excel refuses an insert that would push a cell off its last row or column, since what falls off is lost.
    /// </summary>
    internal bool HasRoom(SheetAxis axis, int at, int count)
    {
        var rows = axis == SheetAxis.Rows;
        var last = (rows ? CellRef.MaxRows : CellRef.MaxCols) - count;
        if (at > last) return false;
        foreach (var key in _cells.Keys)
        {
            var cell = CellRef.FromKey(key);
            if ((rows ? cell.Row : cell.Col) >= last) return false;
        }
        return true;
    }

    /// <summary>
    /// Shifts every populated cell and size of <paramref name="axis"/> to make room for (or close over) inserted or
    /// deleted lines at <paramref name="at"/>, a row or a column: positive <paramref name="delta"/> inserts, negative
    /// deletes. When <paramref name="followed"/> is given the references follow, which is the user's step: the
    /// calculator rewrites the formulas that read what moved, the edit records the removed band's cells and sizes and what
    /// each rewritten formula held before (<see cref="Settle"/> records what it holds after). An undo and a redo pass none:
    /// they move the cells and put the recorded formulas back, never deriving a text from what the step wrote, so an
    /// undone delete gives back <c>=A5</c> and not <c>=#REF!</c>.
    /// </summary>
    internal void Shift(SheetAxis axis, int at, int delta, SheetEdit? followed)
    {
        var rows = axis == SheetAxis.Rows;
        using var step = BeginStep();
        IReadOnlyList<SheetCellInput> rewritten = new List<SheetCellInput>();
        if (followed is not null && _calculator is { } calculator) rewritten = calculator.Shift(new SheetShift(axis, at, delta));
        var removed = new List<SheetCellSnapshot>();
        var moved = new List<SheetCellSnapshot>();
        foreach (var key in _cells.Keys)
        {
            var cell = CellRef.FromKey(key);
            var line = rows ? cell.Row : cell.Col;
            if (line < at) continue;
            if (delta < 0 && line < at - delta)
            {
                removed.Add(Snapshot(cell));
                continue;
            }
            moved.Add(Snapshot(cell));
        }
        Move(removed, moved, rows ? delta : 0, rows ? 0 : delta);

        var gone = rows
            ? ShiftSizes(_rowHeights, at, delta, CellRef.MaxRows)
            : ShiftSizes(_colWidths, at, delta, CellRef.MaxCols);
        if (rows) Rows += delta;
        else Cols += delta;
        SizeVersion++;
        Version++;
        if (followed is null) return;
        followed.Removed.AddRange(removed);
        foreach (var size in gone) followed.RemovedSizes[size.Key] = size.Value;
        foreach (var formula in rewritten)
        {
            followed.Before.Add(Snapshot(formula.Cell));
            SetCell(formula.Cell, formula.Input);
        }
    }

    /// <summary>Takes the removed band's cells out and moves the others by <paramref name="rows"/> and
    /// <paramref name="cols"/>, their inputs and values together. The calculator is told what each place held and holds
    /// now, and what read any of those places is computed again when the step ends.</summary>
    private void Move(List<SheetCellSnapshot> removed, List<SheetCellSnapshot> moved, int rows, int cols)
    {
        foreach (var snapshot in removed) Vacate(snapshot.Cell);
        foreach (var snapshot in moved) Vacate(snapshot.Cell);
        foreach (var snapshot in moved)
        {
            var to = new CellRef(snapshot.Cell.Row + rows, snapshot.Cell.Col + cols);
            _cells[to.Key] = snapshot.Input;
            _values[to.Key] = snapshot.Value;
            if (_calculator is { } calculator) calculator.Bind(to, snapshot.Input);
            Touch(to, false);
        }
    }

    /// <summary>Takes <paramref name="cell"/>'s input and value out, and tells the calculator the place is empty.</summary>
    private void Vacate(CellRef cell)
    {
        _cells.Remove(cell.Key);
        _values.Remove(cell.Key);
        if (_calculator is { } calculator) calculator.Bind(cell, "");
        Touch(cell, false);
    }

    /// <summary>Moves the sizes with their lines, and answers the ones that went: the deleted band's, and those an insert
    /// pushed past <paramref name="limit"/>, the last line a sheet can have.</summary>
    private static Dictionary<int, float> ShiftSizes(Dictionary<int, float> sizes, int at, int delta, int limit)
    {
        var gone = new Dictionary<int, float>();
        var entries = new List<KeyValuePair<int, float>>(sizes);
        foreach (var entry in entries)
        {
            if (entry.Key < at) continue;
            sizes.Remove(entry.Key);
        }
        foreach (var entry in entries)
        {
            if (entry.Key < at) continue;
            if (entry.Key < at - delta || entry.Key + delta >= limit) gone[entry.Key] = entry.Value;
            else sizes[entry.Key + delta] = entry.Value;
        }
        return gone;
    }

    /// <summary>Puts back the sizes a shift took and the number of lines the sheet had: the undo of an insert or a delete,
    /// which the lines moved back alone do not answer. An insert at Excel's last line adds none to the count, and a delete
    /// never leaves fewer than one.</summary>
    internal void RestoreLines(SheetAxis axis, int count, Dictionary<int, float> sizes)
    {
        var held = axis == SheetAxis.Rows ? _rowHeights : _colWidths;
        foreach (var size in sizes) held[size.Key] = size.Value;
        if (axis == SheetAxis.Rows) Rows = count;
        else Cols = count;
        SizeVersion++;
    }
}
