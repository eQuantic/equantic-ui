using System.Globalization;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Sheet;

/// <summary>
/// THE SPREADSHEET, minus the pixels — the code editor's shape in two dimensions. Selection and
/// navigation, cell edits, row/column structure, sizes, TSV in and out, undo/redo: every
/// manipulation Excel and Sheets offer over cells, rows and columns is a method here, on a
/// document, with no idea what any of it looks like. The v1 fence is equally explicit: values are
/// the strings the user typed — no formula engine, no per-cell formatting, no merges, no frozen
/// panes. Those are LATER, and nothing here has to be unlearned for them.
/// <para>
/// The app owns an instance, and the component that draws it renders from it. It is also the
/// <see cref="ISheetSurfaceModel"/> a realizer drives: the host hands it keys, text, the clipboard's
/// events and the pointer, and every decision about what they mean is made here, once, for both
/// targets. Every mutation raises <see cref="Changed"/> with the edit.
/// </para>
/// </summary>
public sealed class SheetController : ISheetSurfaceModel
{
    private SheetRange _selection = new(new CellRef(0, 0));
    private CellRef _active = new(0, 0);

    /// <summary>The ranges selected before the active one, oldest first: what a ⌘ or Ctrl press, and a press
    /// in add mode, set aside as they add a range. Empty when one range is selected.</summary>
    private readonly List<SheetRange> _others = new();

    /// <summary>
    /// A controller over a sheet of <paramref name="rows"/> by <paramref name="cols"/>. A <paramref name="calculator"/>
    /// computes the inputs it claims, <c>=1+1</c> a formula engine's, and recalculates once per command; without one,
    /// every input is read as typed (#989).
    /// </summary>
    public SheetController(int rows = 1000, int cols = 26, ISheetCalculator? calculator = null)
    {
        Document = new SheetDocument(rows, cols);
        Document.Calculator = calculator;
        Entry = new CodeEditorController("", new SheetEntryLanguage());
        // A cell's entry draws every line it holds (EntryLines), so nothing in it folds (#1119).
        Entry.Folding.Enabled = false;
        // A formula's names complete and its calls are hinted by the assist of the calculator the document holds when
        // each is asked (#989), which answers nothing for a text it does not claim, so a plain entry types as it always
        // did, and a calculator set later, taken away or replaced is the one that helps. The two sessions answer later
        // than the key that asked, as a definition provider an app adds to the entry does (#2640), and every view builds
        // again when they do.
        Entry.Completion.Providers.Add(new SheetEntryCompletion(Document));
        Entry.SignatureHelp.Providers.Add(new SheetEntrySignatures(Document));
        Entry.Completion.Changed += Refresh;
        Entry.SignatureHelp.Changed += Refresh;
        Entry.GoTo.Changed += Refresh;
        FormulaBar = new SheetFormulaBar(this);
        NameBox = new SheetNameBox(this);
    }

    /// <summary>The formula bar's model: the entry's second view, which the formula bar component draws.</summary>
    public SheetFormulaBar FormulaBar { get; }

    /// <summary>The name box's model: the address of the selection, and Go To.</summary>
    public SheetNameBox NameBox { get; }

    public SheetDocument Document { get; }
    public SheetHistory History { get; } = new();

    /// <summary>Raised after any change to data or structure — never for selection moves.</summary>
    public Action<SheetEdit>? Changed { get; set; }

    /// <summary>
    /// Raised when the views of this sheet should build again: an input changed what the grid, the formula
    /// bar or the name box shows. The views are separate components the app places, and a keystroke in one
    /// changes what the others show, so every one of them listens, as a Flutter widget listens to its
    /// controller's <c>ChangeNotifier</c>.
    /// </summary>
    public event Action? Refreshed;

    /// <summary>Tells every view of this sheet to build again: what a view calls after an input it handled,
    /// and what an app calls after it changed the sheet itself. It is also where <see cref="Moved"/> is read,
    /// the one call every change of the selection ends with, rather than in each of the many ways the
    /// selection changes.</summary>
    public void Refresh()
    {
        if (_selection != _refreshedSelection && !_selection.IsSingleCell) Moved = SheetMove.ActiveRange;
        else if (_active != _refreshedActive) Moved = SheetMove.ActiveCell;
        var circular = Circular;
        if (circular is null) CircularNoticed = false;
        else if (circular != _refreshedCircular) CircularNoticed = true;
        else if (_active != _refreshedActive || _selection != _refreshedSelection) CircularNoticed = false;
        _refreshedCircular = circular;
        _refreshedActive = _active;
        _refreshedSelection = _selection;
        Refreshed?.Invoke();
    }

    /// <summary>
    /// What the selection's last change moved, since the views last built (#1081): the active range, when it
    /// changed and covers more than one cell (Shift stretched it, a drag drew it, a header selected a band),
    /// or else the active cell, when it moved. A change of anything else leaves it as it was, so a view that
    /// announces it says the same words until the selection moves again, however often it builds.
    /// </summary>
    public SheetMove Moved { get; private set; }

    /// <summary>
    /// A cell of the circular reference the sheet holds, the first of its cells in reading order, or null when no cell
    /// reads itself, directly or through others (#989). What the status bar writes, with the page's words. The cells of a
    /// circular reference hold 0, as Excel shows them, until it is broken.
    /// </summary>
    public CellRef? Circular
    {
        get
        {
            if (Document.Calculator is not { } calculator) return null;
            var cells = calculator.Circular;
            return cells.Count == 0 ? null : cells[0];
        }
    }

    /// <summary>
    /// Whether the circular reference was found since the selection last moved, which is when a view that announces the
    /// grid says it, once (#989): the words are the same until the selection moves or the cycle changes, however often
    /// the view builds, so a reader hears them once.
    /// </summary>
    public bool CircularNoticed { get; private set; }

    private CellRef? _refreshedCircular;
    private CellRef _refreshedActive = new(0, 0);
    private SheetRange _refreshedSelection = new(new CellRef(0, 0));

    /// <summary>The ACTIVE range: the last one selected, the one that holds the active cell, and the one copy,
    /// cut, paste and fill act on. Setting it leaves it the only range, puts the active cell at its anchor,
    /// where Excel keeps it while a drag or Shift stretches the range, and asks the grid to bring that cell into view (<see cref="RevealVersion"/>), as a command that moves
    /// it does.</summary>
    public SheetRange Selection
    {
        get => _selection;
        set
        {
            Select(value);
            Reveal();
        }
    }

    /// <summary>
    /// Every range selected, the active one (<see cref="Selection"/>) last, as Excel's <c>Selection.Areas</c>
    /// lists them beside its active cell: one range, unless a ⌘ or Ctrl press, a press in add mode, or a
    /// header press with one of them, added more. Delete clears all of them and Ctrl+Enter fills all of them.
    /// </summary>
    public IReadOnlyList<SheetRange> Ranges
    {
        get
        {
            var ranges = new List<SheetRange>(_others.Count + 1);
            ranges.AddRange(_others);
            ranges.Add(_selection);
            return ranges;
        }
    }

    /// <summary>Where the selection stands now, every range and the active cell, for an edit to record.</summary>
    private SheetSelection Selected() => new(Ranges, _active);

    /// <summary>The selection an undo or a redo brings back: every range, the active one last, and the active
    /// cell where it was, as Excel restores a step taken over several ranges (#1100).</summary>
    private void Restore(SheetSelection selection)
    {
        _others.Clear();
        _tabRun = null;
        for (var i = 0; i < selection.Ranges.Count - 1; i++) _others.Add(selection.Ranges[i]);
        _selection = selection.Range;
        _active = selection.Active;
    }

    /// <summary>Whether Excel's add mode is on: Shift+F8 enters and leaves it, Escape leaves it, and while it
    /// lasts a plain press or drag adds a range as a ⌘ or Ctrl press does.</summary>
    public bool AddingRanges { get; internal set; }

    /// <summary>The range, clamped into the grid, becomes the only one, with the active cell at its anchor
    /// and nothing asked of the grid: a press and a drag land on cells the person can see.</summary>
    private void Select(SheetRange range)
    {
        _others.Clear();
        _tabRun = null;
        SetActiveRange(range);
    }

    /// <summary>The active range becomes <paramref name="range"/>, clamped, the others kept, with the active
    /// cell at its anchor: a drag stretches the range from the cell it began on, which stays active, as in
    /// Excel and Sheets.</summary>
    private void SetActiveRange(SheetRange range)
    {
        _selection = new SheetRange(Document.Clamp(range.Anchor), Document.Clamp(range.Focus));
        _active = _selection.Anchor;
    }

    /// <summary>After Shift stretched the active range, the active cell stays where it was if the range still
    /// holds it, and goes to the anchor if not (a Tab run inside a range that shrank past it).</summary>
    private void KeepActiveInRange() => _active = _selection.Contains(_active) ? _active : _selection.Anchor;

    /// <summary>The active range is set aside and <paramref name="range"/> becomes the active one: a ⌘ or Ctrl
    /// press, and a press in add mode.</summary>
    private void AddRange(SheetRange range)
    {
        _others.Add(_selection);
        SetActiveRange(range);
    }

    /// <summary>
    /// The cell edits land on. Usually the selection's focus — but Tab/Enter WALK it around inside
    /// a multi-cell selection while the rectangle stands still, exactly Excel's data-entry loop,
    /// which is why it is not merely an alias of the focus.
    /// </summary>
    public CellRef ActiveCell => _active;

    // ---- navigation -----------------------------------------------------------------------------

    /// <summary>
    /// Moves the active cell (extend = false collapses the selection to the landing cell), or, with
    /// extend, the selection's moving end, the focus, with the anchor and the active cell kept: Shift+arrow
    /// stretches the range from the end it last stretched, as Excel's does, and the cell typing lands on
    /// stays where the range began. Motions mirror Excel: a CELL step, a DATA-EDGE jump (Ctrl+arrow: last
    /// populated cell of the run, or the next populated cell across a gap, or the sheet edge), row and
    /// sheet boundaries (Home/End, Ctrl+Home/End).
    /// </summary>
    public void Move(int dRow, int dCol, SheetMotion motion = SheetMotion.Cell, bool extend = false)
    {
        var from = extend ? _selection.Focus : ActiveCell;
        var landed = motion switch
        {
            SheetMotion.DataEdge => DataEdge(from, dRow, dCol),
            SheetMotion.RowBoundary => new CellRef(from.Row, dCol < 0 ? 0 : Document.Cols - 1),
            // ⌘End is Excel's last cell IN USE, never the grid's last cell (D10).
            SheetMotion.SheetBoundary => dRow < 0 || dCol < 0 ? new CellRef(0, 0) : LastCellInUse(),
            _ => new CellRef(from.Row + dRow, from.Col + dCol),
        };
        landed = Document.Clamp(landed);
        Land(landed, extend);
        _tabRun = null;
        Reveal();
    }

    /// <summary>A move lands on <paramref name="landed"/>: alone, the active cell there; with extend, as the
    /// active range's focus, the active cell kept.</summary>
    private void Land(CellRef landed, bool extend)
    {
        if (!extend)
        {
            _others.Clear();
            _selection = new SheetRange(landed);
            _active = landed;
            return;
        }
        _selection = new SheetRange(_selection.Anchor, landed);
        KeepActiveInRange();
    }

    /// <summary>
    /// PageDown and PageUp: the active cell by the rows the grid shows under its headers, the selection
    /// with it, or with extend the selection's focus, the anchor and the active cell kept, Shift's way.
    /// Without a viewport to measure there is no page, and the key is not taken.
    /// </summary>
    public bool MovePage(int direction, bool extend = false)
    {
        if (Grid.Scroll is not { } scroll) return false;
        var at = extend ? _selection.Focus : _active;
        var page = Math.Max(Document.RowSpans.ExtentOf(at.Row), scroll.Viewport.Height - Grid.HeaderHeight);
        var from = Document.RowSpans.OffsetOf(at.Row);
        var row = Document.RowSpans.IndexAt(from + Math.Sign(direction) * page);
        Land(Document.Clamp(new CellRef(row, at.Col)), extend);
        Reveal();
        return true;
    }

    /// <summary>
    /// Counts every command that moved the active cell from the keyboard, a paste, a fill, an undo or a
    /// redo, never a press (the cell is under the pointer): the composing component hands it to its
    /// viewport as a request's version, revealing the active cell once per count.
    /// </summary>
    public int RevealVersion { get; private set; }

    /// <summary>
    /// The cell <see cref="RevealVersion"/> asks to have in view: the active cell as the command that
    /// raised the version left it. A viewport holds a request until the person moves the grid, so a
    /// request built from the active cell as it stands would chase every cell a later drag reaches,
    /// scrolling the grid under the pointer frame after frame.
    /// </summary>
    public CellRef RevealCell { get; private set; }

    private void Reveal()
    {
        RevealVersion++;
        RevealCell = _active;
    }

    /// <summary>The run of Tabs in flight: the column it began in and the cell its last Tab left active, or
    /// null. Every other move forgets it.</summary>
    private (int StartColumn, CellRef At)? _tabRun;

    /// <summary>The active cell moves to <paramref name="cell"/>, alone, and is brought into view.</summary>
    private void MoveTo(CellRef cell)
    {
        var landed = Document.Clamp(cell);
        _others.Clear();
        _selection = new SheetRange(landed);
        _active = landed;
        _tabRun = null;
        Reveal();
    }

    /// <summary>Ctrl+Backspace (⌃Delete on a Mac): the active cell brought into view, nothing moved.</summary>
    public void ShowActiveCell() => Reveal();

    /// <summary>
    /// Ctrl+. (⌃. on a Mac): the active cell moves to the active range's next corner, clockwise from the
    /// top-left (top-left, top-right, bottom-right, bottom-left), the range unchanged. From a cell on no corner
    /// it goes to the top-left.
    /// </summary>
    public void NextCorner()
    {
        var range = _selection;
        var corners = new[]
        {
            new CellRef(range.TopRow, range.LeftCol), new CellRef(range.TopRow, range.RightCol),
            new CellRef(range.BottomRow, range.RightCol), new CellRef(range.BottomRow, range.LeftCol),
        };
        var at = Array.IndexOf(corners, _active);
        // A range of one row or one column repeats corners: the next one is the next that moves the cell.
        var next = corners[0];
        if (at >= 0)
        {
            for (var step = 1; step <= 4; step++)
            {
                next = corners[(at + step) % 4];
                if (next != _active) break;
            }
        }
        _active = next;
        Reveal();
    }

    /// <summary>
    /// Alt+PageDown and Alt+PageUp: the active cell by the columns the grid shows beside its row numbers, the
    /// selection with it, or with extend the selection's focus, Shift's way, as <see cref="MovePage"/> moves
    /// by rows. Without a viewport to measure there is no page, and the key is not taken.
    /// </summary>
    public bool MovePageAcross(int direction, bool extend = false)
    {
        if (Grid.Scroll is not { } scroll) return false;
        var at = extend ? _selection.Focus : _active;
        var page = Math.Max(Document.ColumnSpans.ExtentOf(at.Col), scroll.Viewport.Width - Grid.HeaderWidth);
        var from = Document.ColumnSpans.OffsetOf(at.Col);
        var col = Document.ColumnSpans.IndexAt(from + Math.Sign(direction) * page);
        Land(Document.Clamp(new CellRef(at.Row, col)), extend);
        _tabRun = null;
        Reveal();
        return true;
    }

    /// <summary>Shift+Space: the whole rows of the active range, the active cell kept, the other ranges too.</summary>
    public void SelectActiveRows()
    {
        var active = _active;
        SetActiveRange(RowBand(_selection.Anchor.Row, _selection.Focus.Row));
        _active = active;
    }

    /// <summary>Ctrl+Space (⌃Space on a Mac): the whole columns of the active range, the active cell kept.</summary>
    public void SelectActiveColumns()
    {
        var active = _active;
        SetActiveRange(ColumnBand(_selection.Anchor.Col, _selection.Focus.Col));
        _active = active;
    }

    /// <summary>
    /// ⌘A (Ctrl+A): the current region around the active cell, the block of cells in use joined to it through
    /// cells in use along its rows, its columns and its diagonals, as Excel's <c>CurrentRegion</c> reads it;
    /// pressed again, or with nothing in use around the active cell, the whole sheet.
    /// </summary>
    public void SelectRegionThenSheet()
    {
        var region = CurrentRegion(_active);
        if (region == _selection || (region.IsSingleCell && !Document.HasValue(_active)))
        {
            SelectAll();
            return;
        }
        var active = _active;
        Select(region);
        _active = active;
    }

    /// <summary>
    /// The current region around <paramref name="cell"/>: a rectangle grown from the cell, one row or column at a
    /// time, while a cell in use touches it on a side or a corner. Each step reads only the line along the side it
    /// grows, so a block costs its perimeter for every row and column it spans.
    /// </summary>
    public SheetRange CurrentRegion(CellRef cell)
    {
        var top = cell.Row;
        var bottom = cell.Row;
        var left = cell.Col;
        var right = cell.Col;
        bool grew;
        do
        {
            grew = false;
            while (top > 0 && AnyInUse(top - 1, left - 1, top - 1, right + 1)) { top--; grew = true; }
            while (bottom < Document.Rows - 1 && AnyInUse(bottom + 1, left - 1, bottom + 1, right + 1)) { bottom++; grew = true; }
            while (left > 0 && AnyInUse(top - 1, left - 1, bottom + 1, left - 1)) { left--; grew = true; }
            while (right < Document.Cols - 1 && AnyInUse(top - 1, right + 1, bottom + 1, right + 1)) { right++; grew = true; }
        }
        while (grew);
        return new SheetRange(new CellRef(top, left), new CellRef(bottom, right));
    }

    /// <summary>Whether any cell of the rectangle, held to the grid, is in use.</summary>
    private bool AnyInUse(int top, int left, int bottom, int right)
    {
        top = Math.Max(0, top);
        left = Math.Max(0, left);
        bottom = Math.Min(Document.Rows - 1, bottom);
        right = Math.Min(Document.Cols - 1, right);
        for (var row = top; row <= bottom; row++)
            for (var col = left; col <= right; col++)
                if (Document.HasValue(new CellRef(row, col))) return true;
        return false;
    }

    /// <summary>
    /// How many cells <see cref="Summary"/> has looked at since this controller was made: each cell of the ranges it
    /// walks, or each cell in use it reads, whichever it chose. It is what the summary costs, counted rather than
    /// timed, so a reader who takes the difference across a read gets the same answer on a quiet machine and a loaded
    /// one (#2508; a test decides on what happened, never on the clock, #2085). A whole sheet selected reads its cells
    /// in use and never its hundred million, and a read the cache answers looks at none. An <see cref="int"/>, as
    /// <c>BuildOwner.Comparisons</c> is, so the twin counts with an integer; a long-lived sheet wraps it, and a reader
    /// takes the difference, which the wrap leaves right.
    /// </summary>
    public int SummaryReads { get; private set; }

    /// <summary>The ranges and the document's version <see cref="Summary"/> was last read at, and what it
    /// answered.</summary>
    private readonly List<SheetRange> _summaryRanges = new();
    private int _summaryAt = -1;
    private SheetSummary _summary;

    /// <summary>
    /// What a status bar shows of the selection: the cells in use the ranges cover, counted once however many
    /// ranges cover them, and of those the ones whose value is a number or a date (#987), with their sum and their
    /// average; no sum and no average where the sum passes what a decimal holds. Read from the cells the ranges
    /// cover or from the cells in use, whichever are fewer, so a whole sheet costs what it holds and a range dragged
    /// over a large sheet costs what it covers, and read again only when the ranges or the document change: a value
    /// was read in the culture it was written in, so a change of culture changes no sum.
    /// </summary>
    public SheetSummary Summary
    {
        get
        {
            var ranges = Ranges;
            if (_summaryAt == Document.Version && SameRanges(ranges)) return _summary;
            var count = 0;
            var numbers = 0;
            var sum = 0m;
            var fits = true;
            void Read(SheetValue value)
            {
                count++;
                if (!value.IsNumeric) return;
                numbers++;
                if (!fits) return;
                // A decimal holds less than 8e28; a double past it, or one that is no number, ends the sum.
                if (!(Math.Abs(value.Number) < 7.9228e28))
                {
                    fits = false;
                    return;
                }
                var number = (decimal)value.Number;
                if (number > 0 ? sum > decimal.MaxValue - number : sum < decimal.MinValue - number) fits = false;
                else sum += number;
            }
            var area = 0d;
            foreach (var range in ranges) area += (double)range.RowCount * range.ColCount;
            if (area <= Document.Cells.Count)
            {
                for (var i = 0; i < ranges.Count; i++)
                {
                    var range = ranges[i];
                    for (var row = range.TopRow; row <= range.BottomRow; row++)
                    {
                        for (var col = range.LeftCol; col <= range.RightCol; col++)
                        {
                            SummaryReads++;
                            var cell = new CellRef(row, col);
                            if (CoveredBefore(ranges, i, cell)) continue;
                            if (Document.HasValue(cell)) Read(Document.GetValue(cell));
                        }
                    }
                }
            }
            else
            {
                foreach (var (key, value) in Document.Values)
                {
                    SummaryReads++;
                    if (CoveredBefore(ranges, ranges.Count, CellRef.FromKey(key))) Read(value);
                }
            }
            decimal? total = fits ? sum : null;
            _summary = new SheetSummary(count, numbers, total, fits && numbers > 0 ? sum / numbers : null);
            _summaryAt = Document.Version;
            _summaryRanges.Clear();
            _summaryRanges.AddRange(ranges);
            return _summary;
        }
    }

    /// <summary>Whether one of the first <paramref name="before"/> ranges holds <paramref name="cell"/>.</summary>
    private static bool CoveredBefore(IReadOnlyList<SheetRange> ranges, int before, CellRef cell)
    {
        for (var i = 0; i < before; i++)
            if (ranges[i].Contains(cell)) return true;
        return false;
    }

    private bool SameRanges(IReadOnlyList<SheetRange> ranges)
    {
        if (ranges.Count != _summaryRanges.Count) return false;
        for (var i = 0; i < ranges.Count; i++)
            if (ranges[i] != _summaryRanges[i]) return false;
        return true;
    }

    /// <summary>The document's version <see cref="LastCellInUse"/> was last read at, and what it answered.</summary>
    private int _lastInUseAt = -1;
    private CellRef _lastInUse;

    /// <summary>
    /// The cell at the last row and the last column that hold a value, Excel's last cell, which ⌘End
    /// (Ctrl+End) goes to: the first cell when nothing is in use. Read from the stored cells once per version
    /// of the document.
    /// </summary>
    public CellRef LastCellInUse()
    {
        if (_lastInUseAt == Document.Version) return _lastInUse;
        var row = 0;
        var col = 0;
        foreach (var key in Document.Cells.Keys)
        {
            var cell = CellRef.FromKey(key);
            row = Math.Max(row, cell.Row);
            col = Math.Max(col, cell.Col);
        }
        _lastInUse = new CellRef(row, col);
        _lastInUseAt = Document.Version;
        return _lastInUse;
    }

    private CellRef DataEdge(CellRef from, int dRow, int dCol)
    {
        var cell = from;
        var next = new CellRef(cell.Row + dRow, cell.Col + dCol);
        if (!InBounds(next)) return cell;

        // Standing on data with data ahead: run to the last populated cell of the block.
        // Standing on empty (or at the block's edge): jump across the gap to the next populated
        // cell, or the sheet edge when there is none. Exactly Excel's Ctrl+arrow.
        if (Document.HasValue(cell) && Document.HasValue(next))
        {
            while (InBounds(next) && Document.HasValue(next))
            {
                cell = next;
                next = new CellRef(cell.Row + dRow, cell.Col + dCol);
            }
            return cell;
        }

        cell = next;
        while (InBounds(cell) && !Document.HasValue(cell))
            cell = new CellRef(cell.Row + dRow, cell.Col + dCol);
        return InBounds(cell) ? cell : Edge(from, dRow, dCol);
    }

    private CellRef Edge(CellRef from, int dRow, int dCol) => new(
        dRow == 0 ? from.Row : dRow < 0 ? 0 : Document.Rows - 1,
        dCol == 0 ? from.Col : dCol < 0 ? 0 : Document.Cols - 1);

    private bool InBounds(CellRef cell) =>
        cell.Row >= 0 && cell.Row < Document.Rows && cell.Col >= 0 && cell.Col < Document.Cols;

    /// <summary>
    /// Tab/Enter stepping: within a MULTI-cell selection the focus walks the rectangle and wraps
    /// (Excel's data-entry loop); on a single cell it just moves — Enter down, Tab right.
    /// </summary>
    public void Step(int dRow, int dCol)
    {
        if (_selection.IsSingleCell)
        {
            // Excel's Tab-Enter column: Tab to the right remembers the column its run began in, and the Enter
            // that ends the run goes down to the next row in that column.
            if (dRow == 0 && dCol > 0)
            {
                var start = _tabRun is { } run && run.At == _active ? run.StartColumn : _active.Col;
                Move(0, dCol);
                _tabRun = (start, _active);
                return;
            }
            if (dRow > 0 && dCol == 0 && _tabRun is { } ended && ended.At == _active)
            {
                MoveTo(new CellRef(_active.Row + dRow, ended.StartColumn));
                return;
            }
            Move(dRow, dCol);
            return;
        }
        var range = _selection;
        var row = _active.Row;
        var col = _active.Col;
        if (dCol != 0)
        {
            col += dCol;
            if (col > range.RightCol) { col = range.LeftCol; row = row == range.BottomRow ? range.TopRow : row + 1; }
            else if (col < range.LeftCol) { col = range.RightCol; row = row == range.TopRow ? range.BottomRow : row - 1; }
        }
        else
        {
            row += dRow;
            if (row > range.BottomRow) { row = range.TopRow; col = col == range.RightCol ? range.LeftCol : col + 1; }
            else if (row < range.TopRow) { row = range.BottomRow; col = col == range.LeftCol ? range.RightCol : col - 1; }
        }
        // The RECTANGLE stays; only the active cell walked inside it.
        _active = new CellRef(row, col);
        Reveal();
    }

    /// <summary>
    /// Whole rows, from the <paramref name="anchor"/> row to the <paramref name="focus"/> row: a press on a row's
    /// header, and a drag across them. With <paramref name="add"/> the band is added as a range of its own, as
    /// ⌘ or Ctrl on a header adds it; without, it is the only range. The active cell is the anchor row's first
    /// cell the grid shows, as Excel leaves it.
    /// </summary>
    public void SelectRows(int anchor, int focus, bool add)
    {
        var band = RowBand(anchor, focus);
        if (add) AddRange(band);
        else Select(band);
        _active = Document.Clamp(new CellRef(anchor, FirstColumnShown()));
    }

    /// <summary>Whole columns, from the <paramref name="anchor"/> column to the <paramref name="focus"/> one, as
    /// <see cref="SelectRows"/> selects rows; the active cell is the anchor column's first cell the grid shows.</summary>
    public void SelectCols(int anchor, int focus, bool add)
    {
        var band = ColumnBand(anchor, focus);
        if (add) AddRange(band);
        else Select(band);
        _active = Document.Clamp(new CellRef(FirstRowShown(), anchor));
    }

    private SheetRange RowBand(int anchor, int focus) =>
        new(new CellRef(anchor, 0), new CellRef(focus, Document.Cols - 1));

    private SheetRange ColumnBand(int anchor, int focus) =>
        new(new CellRef(0, anchor), new CellRef(Document.Rows - 1, focus));

    /// <summary>The first row the grid shows under its column headers; the first row when nothing scrolls.</summary>
    private int FirstRowShown() => Document.RowSpans.IndexAt(Grid.Offset.Down);

    /// <summary>The first column the grid shows beside its row numbers; the first when nothing scrolls.</summary>
    private int FirstColumnShown() => Document.ColumnSpans.IndexAt(Grid.Offset.Across);

    public void SelectAll()
    {
        _others.Clear();
        _selection = new SheetRange(new CellRef(0, 0), new CellRef(Document.Rows - 1, Document.Cols - 1));
        // The active cell stays where it was, as Excel's Ctrl+A and its select-all corner leave it.
        _active = Document.Clamp(_active);
    }

    /// <summary>Shift+click: the active range stretches from its anchor to the clicked cell, the other ranges
    /// kept. The active cell stays put — exactly what Excel leaves standing.</summary>
    public void SelectTo(CellRef cell) =>
        _selection = new SheetRange(_selection.Anchor, Document.Clamp(cell));

    /// <summary>Whether a press with <paramref name="modifiers"/> adds a range rather than replacing the
    /// selection: ⌘ (Ctrl outside Apple's keyboards), or any press in add mode.</summary>
    private bool Adds(KeyModifiers modifiers) => AddingRanges || (modifiers & KeyModifiers.Command) != 0;

    // ---- in-cell editing -------------------------------------------------------------------------
    //
    // The ENTRY is a text document, the code engine's: a caret, a selection, word moves, a composition and
    // an undo of its own. It lives here, not in a surface: both targets edit the same way, and the cell's
    // editor and the formula bar are two views of it (EntryView says which one holds the caret), so they
    // cannot disagree. The sheet's document changes only on COMMIT: Escape leaves the cell as it was, like
    // every spreadsheet.

    /// <summary>Whether the active cell is being edited (its editor is drawn over it).</summary>
    public bool Editing { get; private set; }

    /// <summary>
    /// The entry being typed, the cell's value-to-be until it is committed or cancelled: the code engine's
    /// editor over one cell's text, in a language that pairs nothing and indents nothing
    /// (<see cref="SheetEntryLanguage"/>). Its text is <c>Entry.Document.Text</c>; between entries it is
    /// empty.
    /// </summary>
    public CodeEditorController Entry { get; }

    private SheetEditMode _editMode;

    /// <summary>What the arrows do while editing: commit and move, move the caret, or move the reference being pointed.
    /// Leaving <see cref="SheetEditMode.Point"/> forgets the reference pointed, whose text stays written.</summary>
    public SheetEditMode EditMode
    {
        get => _editMode;
        private set
        {
            _editMode = value;
            if (value != SheetEditMode.Point) _pointSpan = null;
        }
    }

    /// <summary>Which view of the entry holds its caret: the cell's editor or the formula bar.</summary>
    public SheetEntryView EntryView { get; private set; }

    /// <summary>
    /// Starts editing the ACTIVE cell with <paramref name="seed"/>, the caret at its end. Typing starts with
    /// nothing in <see cref="SheetEditMode.Enter"/> mode (Excel: typing REPLACES); F2 and a double click
    /// start with the cell's value in <see cref="SheetEditMode.Edit"/> mode. The entry's own undo starts
    /// empty.
    /// </summary>
    public void BeginEdit(string seed, SheetEditMode mode)
    {
        Editing = true;
        EditMode = mode;
        EntryView = SheetEntryView.Cell;
        _slide = 0;
        _rise = 0;
        Entry.Document = CodeDocument.FromText(seed);
        Entry.Selection = new CodeRange(Entry.Document.End);
    }

    /// <summary>A press in the cell's editor or the formula bar: the arrows move the caret from now on.</summary>
    internal void EnterEditMode()
    {
        if (Editing) EditMode = SheetEditMode.Edit;
    }

    /// <summary>Makes <paramref name="view"/> the one that holds the entry's caret, its geometry the entry's.</summary>
    internal void HoldEntryIn(SheetEntryView view)
    {
        EntryView = view;
        UseView();
    }

    /// <summary>Puts the entry on the geometry of the view that holds its caret, the one the next geometric
    /// answer is read on: the cell's editor's, or the formula bar's.</summary>
    internal void UseView()
    {
        if (EntryView == SheetEntryView.FormulaBar) Entry.Grid = FormulaBar.Grid;
        else _ = CellEditorGrid;
    }

    /// <summary>
    /// Excel's Go To: <paramref name="reference"/>, a cell, a range, whole rows or whole columns
    /// (<see cref="SheetReference"/>), becomes the selection with its first cell active and in view, and the
    /// grid takes the keyboard. Answers false, changing nothing, for text that names nothing in the grid.
    /// </summary>
    public bool GoTo(string reference)
    {
        if (!SheetReference.TryParse(reference, Document.Rows, Document.Cols, out var range)) return false;
        if (!CloseEntry()) return false;
        _others.Clear();
        _selection = range;
        _active = range.TopLeft;
        Reveal();
        RequestFocus();
        return true;
    }

    /// <summary>Whether a drag from a plain press is drawing a range of more than one cell: what the name box
    /// shows the size of while it lasts.</summary>
    public bool Selecting => _selecting && !_selection.IsSingleCell;

    /// <summary>F2 while editing: Enter mode becomes Edit mode, Edit mode Enter mode, and Point mode Edit mode, where the
    /// next arrow moves the caret and writes nothing.</summary>
    public void ToggleEditMode()
    {
        if (Editing) EditMode = EditMode == SheetEditMode.Edit ? SheetEditMode.Enter : SheetEditMode.Edit;
    }

    /// <summary>
    /// The entry becomes the cell's value (one undo step), in the form the calculator stores it. An entry the calculator
    /// claims and cannot read is not committed: the entry stays open, marked (<see cref="EntryProblem"/>), until it is
    /// corrected or cancelled. Answers whether the cell changed.
    /// </summary>
    public bool CommitEdit()
    {
        if (!Editing) return false;
        if (!Accept(Entry.Document.Text, out var input)) return false;
        var changed = SetCell(ActiveCell, input);
        EndEdit();
        return changed;
    }

    /// <summary>Commits the entry when one is open, and answers whether none is open now: false when the calculator
    /// refused it, in which case whatever asked for the entry to close (a press elsewhere, a key that moves) waits.</summary>
    private bool CloseEntry()
    {
        if (Editing) CommitEdit();
        return !Editing;
    }

    private string _refused = "";
    private SheetEntryProblem _refusal;

    /// <summary>
    /// Why the entry being typed cannot be committed, after a commit was refused, and until the text changes: the
    /// problem the calculator named, which the component says in the page's words and marks the entry invalid for.
    /// <see cref="SheetEntryProblem.None"/> otherwise.
    /// </summary>
    public SheetEntryProblem EntryProblem =>
        Editing && _refusal != SheetEntryProblem.None && _refused == Entry.Document.Text ? _refusal : SheetEntryProblem.None;

    /// <summary>What an entry the person typed is stored as, asking the calculator of an entry it claims; false, with
    /// the refusal kept, when it cannot be read.</summary>
    private bool Accept(string typed, out string input)
    {
        input = typed;
        _refusal = SheetEntryProblem.None;
        if (Document.Calculator is not { } calculator || !calculator.Claims(typed)) return true;
        var reading = calculator.Store(typed);
        if (reading.Problem == SheetEntryProblem.None)
        {
            input = reading.Input;
            return true;
        }
        _refused = typed;
        _refusal = reading.Problem;
        return false;
    }

    /// <summary>Excel's Escape: the entry is discarded and the cell keeps what it had.</summary>
    public void CancelEdit()
    {
        if (Editing) EndEdit();
    }

    /// <summary>
    /// Excel's Ctrl+Enter: the entry is written into EVERY cell of the selection, as one undo step, and the
    /// selection stays where it was. Answers whether a cell changed.
    /// </summary>
    public bool FillSelectionWithEntry()
    {
        if (!Editing) return false;
        if (!Accept(Entry.Document.Text, out var value)) return false;
        EndEdit();
        return FillSelection(value);
    }

    private void EndEdit()
    {
        EndCopy();
        LeavePoint();
        Editing = false;
        _refusal = SheetEntryProblem.None;
        EntryView = SheetEntryView.Cell;
        Entry.Document = CodeDocument.FromText("");
    }

    // ---- a formula, written with help (#989, 7d) ----------------------------------------------------
    //
    // An entry the calculator claims is edited with its assist: each reference it holds is coloured and outlined
    // (EntryReferences), an arrow or a press where an operand may start points a reference from the grid (Point mode,
    // Pointed), F4 cycles a reference's anchors, and the entry's two sessions complete the catalogue's names and hint
    // the call being typed. Every rule is here, so the web's door and Photon's host carry it with no code of their own.

    /// <summary>What the calculator offers the entry, or null for a sheet with none.</summary>
    private ISheetEntryAssist? Assist => Document.Calculator?.Assist;

    /// <summary>Whether a cell is edited with text the calculator claims and helps with.</summary>
    private bool Assisted =>
        Editing && Document.Calculator is { } calculator && calculator.Assist is not null
        && calculator.Claims(Entry.Document.Text);

    /// <summary>The entry's document <see cref="EntryReferences"/> was last read for, and what it answered.</summary>
    private CodeDocument? _referencesOf;
    private IReadOnlyList<SheetReferenceMark> _references = [];

    /// <summary>
    /// The references of the entry being typed (#989): where each stands in the text, the range it names and its tint,
    /// the same for the same range and in order of first appearance. What the cell's editor and the formula bar colour
    /// and the grid outlines, read once per text. Empty while nothing is edited, for a text the calculator does not
    /// claim, and for a sheet whose calculator offers no help.
    /// </summary>
    public IReadOnlyList<SheetReferenceMark> EntryReferences
    {
        get
        {
            if (!Editing || Assist is not { } assist) return [];
            var document = Entry.Document;
            if (!ReferenceEquals(document, _referencesOf))
            {
                _referencesOf = document;
                _references = assist.References(document.Text);
            }
            return _references;
        }
    }

    /// <summary>
    /// Where the name of the innermost call around the entry's caret starts (#989): the call the hint explains, which a
    /// view stands the hint under. Null while nothing is edited, outside a call, and for a sheet whose calculator offers
    /// no help.
    /// </summary>
    public CodePosition? EntryCallStart =>
        Editing && Assist is { } assist ? assist.CallStart(Entry.Document.Text, Entry.Caret) : null;

    /// <summary>Where the pointed reference's text stands in the entry while one is pointed; null otherwise.</summary>
    private CodeRange? _pointSpan;

    /// <summary>The pointed range's fixed end and its moving end: a Shift+arrow, a Shift+press and a drag move the
    /// second.</summary>
    private CellRef _pointAnchor;
    private CellRef _pointFocus;

    /// <summary>Whole columns or whole rows when a header was pressed; null for cells.</summary>
    private SheetAxis? _pointBand;

    /// <summary>Whether the press in flight points a reference, so its drag stretches it.</summary>
    private bool _pointing;

    /// <summary>
    /// The range being pointed while the entry is in <see cref="SheetEditMode.Point"/> mode (#989), which the grid
    /// outlines dashed; null in any other mode.
    /// </summary>
    public SheetRange? Pointed =>
        Editing && EditMode == SheetEditMode.Point && _pointSpan is not null ? PointedRange() : null;

    private SheetRange PointedRange() => _pointBand switch
    {
        SheetAxis.Cols => ColumnBand(_pointAnchor.Col, _pointFocus.Col),
        SheetAxis.Rows => RowBand(_pointAnchor.Row, _pointFocus.Row),
        _ => new SheetRange(_pointAnchor, _pointFocus),
    };

    /// <summary>The pointed reference as it is written, relative and in A1: <c>B2</c>, <c>B2:B3</c>, <c>F:F</c>,
    /// <c>3:3</c>.</summary>
    private string PointedText()
    {
        var range = PointedRange();
        var bottomRight = new CellRef(range.BottomRow, range.RightCol);
        return _pointBand switch
        {
            SheetAxis.Cols => CellRef.ColumnName(range.LeftCol) + ":" + CellRef.ColumnName(range.RightCol),
            SheetAxis.Rows => (range.TopRow + 1) + ":" + (range.BottomRow + 1),
            _ => range.IsSingleCell ? range.TopLeft.ToA1() : range.TopLeft.ToA1() + ":" + bottomRight.ToA1(),
        };
    }

    /// <summary>Writes the pointed reference over its span, the caret after it.</summary>
    private void WritePointed()
    {
        var span = _pointSpan!.Value;
        Entry.Apply(span, PointedText());
        _pointSpan = new CodeRange(span.Start, Entry.Caret);
    }

    /// <summary>Points a reference into <paramref name="slot"/>, from <paramref name="anchor"/> to
    /// <paramref name="focus"/>: the entry is in Point mode from now on.</summary>
    private void StartPoint(CodeRange slot, CellRef anchor, CellRef focus, SheetAxis? band)
    {
        EditMode = SheetEditMode.Point;
        _pointSpan = slot;
        _pointAnchor = anchor;
        _pointFocus = focus;
        _pointBand = band;
        WritePointed();
    }

    /// <summary>Point mode ends, the reference written: the cell's editor goes back to Enter mode, and the formula bar,
    /// which is in Edit mode but while it points, to Edit mode.</summary>
    private void LeavePoint()
    {
        if (EditMode == SheetEditMode.Point)
            EditMode = EntryView == SheetEntryView.FormulaBar ? SheetEditMode.Edit : SheetEditMode.Enter;
    }

    /// <summary>The cell one step from <paramref name="from"/>, or the data's edge that way, held to the grid.</summary>
    private CellRef Stepped(CellRef from, int dRow, int dCol, bool dataEdge) =>
        Document.Clamp(dataEdge ? DataEdge(from, dRow, dCol) : new CellRef(from.Row + dRow, from.Col + dCol));

    /// <summary>
    /// An arrow while a formula is entered (#989), Excel's Point mode: in Enter mode with the caret where an operand may
    /// start and no list open, it writes the reference of the cell one step from the EDITED cell at the caret, or with
    /// <paramref name="extend"/> the range from the edited cell to it, and the entry is in Point mode; in Point mode it
    /// moves the pointed cell, or with <paramref name="extend"/> stretches the range from its anchor, and rewrites the
    /// reference. <paramref name="dataEdge"/> moves to the data's edge, as Ctrl does at rest. The grid reveals the pointed
    /// cell. Answers false, doing nothing, where the arrow is not the point's.
    /// </summary>
    internal bool PointByKey(int dRow, int dCol, bool extend, bool dataEdge)
    {
        if (!Editing) return false;
        if (EditMode == SheetEditMode.Point && _pointSpan is not null)
        {
            var landed = Stepped(_pointFocus, dRow, dCol, dataEdge);
            _pointBand = null;
            if (!extend) _pointAnchor = landed;
            _pointFocus = landed;
            WritePointed();
        }
        else
        {
            if (EditMode != SheetEditMode.Enter || !Assisted || Entry.Completion.IsOpen) return false;
            if (PointSlot() is not { } slot) return false;
            var edited = ActiveCell;
            var first = Stepped(edited, dRow, dCol, dataEdge);
            StartPoint(slot, extend ? edited : first, first, null);
        }
        RevealVersion++;
        RevealCell = _pointFocus;
        return true;
    }

    /// <summary>
    /// Where a reference pointed on the grid goes: the entry's selection when it starts where an operand may, which the
    /// pointed reference replaces as Excel replaces a selected reference, whichever way it was selected, or else the
    /// caret's own slot. Null where the entry offers none.
    /// </summary>
    private CodeRange? PointSlot()
    {
        var selection = Entry.Selection;
        if (Assist!.ReferenceSlot(Entry.Document.Text, selection.Start) is not { } slot) return null;
        return selection.IsEmpty ? slot : new CodeRange(selection.Start, selection.End);
    }

    /// <summary>Whether a press on the grid points a reference into the entry rather than committing it: an assisted
    /// entry in Point mode, or one whose caret stands where an operand may start, in any mode.</summary>
    private bool PointsByPress() =>
        Assisted && (EditMode == SheetEditMode.Point
            || PointSlot() is not null);

    // Whether the formula bar showed the hint of its call when the press that is going on began: the keyboard leaves the bar
    // for the grid before the press is heard, and that blur closes the hint (PressBegins).
    private bool _hintAtPress;

    /// <inheritdoc />
    /// <remarks>
    /// The press that moves the keyboard off the formula bar to the grid blurs the bar before the sheet hears the press, and
    /// the blur closes the hint of the call being written. When the press then points a reference into the call
    /// (<see cref="PointByPress"/>) the hint is asked again, as it stays when the same press is made from the cell. The sheet
    /// is told here, before the keyboard moves, and so remembers only what this press took the keyboard from: the keyboard
    /// leaving the bar for anything else (a page's field, another window, the platform's hide-keyboard key) is no press of
    /// the grid, and the hint it closed stays closed, as the cell's does.
    /// </remarks>
    public void PressBegins() => _hintAtPress = EntryView == SheetEntryView.FormulaBar && Entry.SignatureHelp.IsOpen;

    /// <summary>
    /// A press that points (#989): the pressed cell, or with <paramref name="band"/> its whole column or row, becomes
    /// the pointed reference, written at the caret's slot when none was pointed and over the pointed one when one was;
    /// with <paramref name="stretch"/> (Shift) the pointed one stretches to it from its anchor. The entry keeps the
    /// keyboard, in whichever view held it.
    /// </summary>
    private void PointByPress(SheetAxis? band, CellRef cell, bool stretch)
    {
        var resume = _hintAtPress;
        if (EditMode != SheetEditMode.Point || _pointSpan is null)
        {
            StartPoint(PointSlot()!.Value, cell, cell, band);
        }
        else
        {
            if (!stretch || _pointBand != band)
            {
                _pointBand = band;
                _pointAnchor = cell;
            }
            _pointFocus = cell;
            WritePointed();
        }
        _pointing = true;
        if (EntryView == SheetEntryView.FormulaBar) FormulaBar.RequestFocus();
        // The press took the keyboard from the bar, whose blur closed the hint of the call this reference is written into.
        if (resume) Entry.SignatureHelp.Invoke();
    }

    /// <summary>
    /// F4, and ⌘T on Apple's keyboards, while a formula is entered (#989): every cell reference the entry's selection
    /// touches, or the one its caret is in or stands right after, or in Point mode the pointed one whole, cycles its
    /// anchors, as ONE edit of the entry, which its own undo takes back; the references changed are left selected, so a
    /// second F4 cycles them again and typing replaces them. Claimed only while an assisted entry is edited.
    /// </summary>
    internal bool CycleAnchor()
    {
        if (!Assisted) return false;
        var before = Entry.Document.Text;
        var pointed = EditMode == SheetEditMode.Point ? _pointSpan : null;
        var (text, selected) = Assist!.CycleAnchor(before, pointed ?? Entry.Selection);
        if (text == before) return true;
        UseView();
        // The edit covers what changed, from the first character that differs to the last.
        var start = 0;
        while (start < before.Length && start < text.Length && before[start] == text[start]) start++;
        var end = 0;
        while (end < before.Length - start && end < text.Length - start
               && before[before.Length - 1 - end] == text[text.Length - 1 - end])
            end++;
        var document = Entry.Document;
        Entry.Apply(new CodeRange(document.PositionOf(start), document.PositionOf(before.Length - end)),
            text.Substring(start, text.Length - end - start));
        Entry.Selection = selected;
        if (pointed is not null) _pointSpan = selected;
        return true;
    }

    /// <summary>
    /// Today's date, or the time, written by the culture's short date or short time pattern: what Excel's
    /// date and time chords type. At rest the text begins an entry in Enter mode; while editing it goes in
    /// at the caret. The moment is the document's clock's (<see cref="SheetDocument.Now"/>).
    /// </summary>
    public void TypeNow(bool time)
    {
        var text = Document.Now().ToString(time ? "t" : "d", CultureInfo.CurrentCulture);
        if (!Editing) BeginEdit(text, SheetEditMode.Enter);
        else
        {
            // Text the entry takes that no pointing wrote leaves the pointed reference written, and Point mode.
            LeavePoint();
            Entry.Insert(text);
        }
    }

    /// <summary>Alt+Enter: a line break inside the entry.</summary>
    public void BreakLine()
    {
        if (!Editing) return;
        LeavePoint();
        Entry.Insert("\n");
    }

    // ---- cell edits ------------------------------------------------------------------------------

    /// <summary>One cell gets a value — the in-cell editor's commit. No-op if nothing changes.</summary>
    public bool SetCell(CellRef cell, string value)
    {
        cell = Document.Clamp(cell);
        var old = Document.Snapshot(cell);
        if (old.Input == value) return false;
        var selected = Selected();
        using (Document.BeginStep())
        {
            Document.SetCell(cell, value);
        }
        var edit = new SheetEdit
        {
            Kind = SheetEditKind.SetCells,
            Before = new List<SheetCellSnapshot> { old },
            After = new List<SheetCellSnapshot> { Document.Snapshot(cell) },
            RowsBefore = Document.Rows,
            ColsBefore = Document.Cols,
            SelectionBefore = selected,
            SelectionAfter = selected,
        };
        Commit(edit);
        return true;
    }

    /// <summary>Delete over a selection: every populated cell of every range empties, as one undo step. A
    /// cell two ranges share empties once: the second finds it empty already.</summary>
    public bool ClearSelection() => FillRanges("");

    /// <summary>Every cell of every range gets <paramref name="value"/>, as one undo step: Excel's Ctrl+Enter
    /// over several ranges. A formula is written as if it had been typed into the active cell and copied to each
    /// cell, its relative references moved by the distance from it (<c>=A1</c> over B1:B3 is <c>=A1</c>,
    /// <c>=A2</c>, <c>=A3</c>).</summary>
    public bool FillSelection(string value) => FillRanges(value);

    private bool FillRanges(string value)
    {
        var selected = Selected();
        var write = new SheetWrite(Document, selected);
        using (Document.BeginStep())
        {
            foreach (var range in Ranges) write.PutRange(range, value, _active);
        }
        if (write.IsEmpty) return false;
        write.Settle();
        write.Edit.SelectionAfter = selected;
        Commit(write.Edit);
        return true;
    }

    // ---- structure -------------------------------------------------------------------------------

    /// <summary>
    /// Inserts <paramref name="count"/> rows or columns before the line <paramref name="at"/>, as one undo step. An insert
    /// that would push a cell that holds something off the sheet's last row or column is refused, as Excel refuses it:
    /// nothing changes, and the answer is false.
    /// </summary>
    public bool Insert(SheetAxis axis, int at, int count = 1)
    {
        if (count < 1 || at < 0 || !Document.HasRoom(axis, at, count)) return false;
        Restructure(axis, at, count);
        return true;
    }

    /// <summary>
    /// Deletes <paramref name="count"/> rows or columns from the line <paramref name="at"/>, as one undo step: as many of
    /// them as the sheet has, so a band that reaches past its last line ends there. Where it has none, nothing changes,
    /// and the answer is false.
    /// </summary>
    public bool Delete(SheetAxis axis, int at, int count = 1)
    {
        var deleted = Math.Min(count, (axis == SheetAxis.Rows ? Document.Rows : Document.Cols) - at);
        if (deleted < 1 || at < 0) return false;
        Restructure(axis, at, -deleted);
        return true;
    }

    /// <summary>
    /// Inserts (<paramref name="delta"/> above zero) or deletes lines as one undo step. The references of the formulas
    /// follow, as Excel's do (#989): the document asks the calculator, and the edit records the formulas it rewrote
    /// as they were and are, which is what undo and redo put back.
    /// </summary>
    private void Restructure(SheetAxis axis, int at, int delta)
    {
        EndCopy();
        var inserting = delta > 0;
        var edit = new SheetEdit
        {
            Kind = axis == SheetAxis.Rows
                ? inserting ? SheetEditKind.InsertRows : SheetEditKind.DeleteRows
                : inserting ? SheetEditKind.InsertCols : SheetEditKind.DeleteCols,
            At = at,
            Count = Math.Abs(delta),
            RowsBefore = Document.Rows,
            ColsBefore = Document.Cols,
            SelectionBefore = Selected(),
        };
        using (Document.BeginStep())
        {
            Document.Shift(axis, at, delta, edit);
        }
        Document.Settle(edit);
        if (!inserting)
        {
            // Re-clamped into the smaller grid, every range.
            for (var i = 0; i < _others.Count; i++)
                _others[i] = new SheetRange(Document.Clamp(_others[i].Anchor), Document.Clamp(_others[i].Focus));
            SetActiveRange(_selection);
        }
        edit.SelectionAfter = Selected();
        Commit(edit);
    }

    public void Resize(SheetAxis axis, int index, float size)
    {
        var old = axis == SheetAxis.Rows ? Document.RowHeight(index) : Document.ColWidth(index);
        if (Math.Abs(old - size) < 0.01f) return;
        if (axis == SheetAxis.Rows) Document.SetRowHeight(index, size);
        else Document.SetColWidth(index, size);
        var selected = Selected();
        Commit(new SheetEdit
        {
            Kind = axis == SheetAxis.Rows ? SheetEditKind.ResizeRow : SheetEditKind.ResizeCol,
            At = index,
            OldSize = old,
            NewSize = axis == SheetAxis.Rows ? Document.RowHeight(index) : Document.ColWidth(index),
            RowsBefore = Document.Rows,
            ColsBefore = Document.Cols,
            SelectionBefore = selected,
            SelectionAfter = selected,
        });
    }

    // ---- clipboard -------------------------------------------------------------------------------

    /// <summary>The selection as TSV — hand it to the platform clipboard and Excel pastes it. While a cell
    /// is being edited, the entry's selected text, and nothing when nothing is selected in it.</summary>
    public string CopyText() => Editing ? Entry.Document.TextIn(Entry.Selection) : Copy();

    /// <summary>The selection's text for the clipboard, what its cells SHOW, and what the sheet remembers of it: the
    /// inputs, where they stood and the size of the selection, so that a paste of this text is the sheet's own, keeps the
    /// formulas and empties what the empty cells land on (<see cref="SheetCopy"/>).</summary>
    private string Copy()
    {
        var copy = new SheetCopy(Document, _selection, false);
        // More than a text holds: nothing was copied, and the clipboard still has the copy before it.
        if (copy.Text.Length > 0) _copy = copy;
        return copy.Text;
    }

    private SheetCopy? _copy;

    /// <summary>Ends the copy the sheet remembers, as Excel ends its copy mode: a paste is text from now on.</summary>
    internal void EndCopy() => _copy = null;

    /// <summary>A copy that also empties what it took, as one undo step. Answers the text for the
    /// clipboard.</summary>
    public string Cut()
    {
        if (Editing)
        {
            if (Entry.Selection.IsEmpty) return "";
            // The text cut may be the pointed reference itself, selected where F4 left it: its span is gone, and Point
            // mode ends as it does for every other edit the entry did not make by pointing (#989).
            LeavePoint();
            return Entry.Cut();
        }
        var cut = new SheetCopy(Document, _selection, true);
        // More than a text holds: nothing was copied, so nothing is emptied.
        if (cut.Text.Length == 0) return "";
        // The clear is the cut's own edit and does not end it, as every other edit of the sheet does.
        ClearSelection();
        _copy = cut;
        return cut.Text;
    }

    /// <summary>
    /// Pastes what <paramref name="clipboard"/> holds once it hands it over, and tells the views to build again:
    /// at once on Photon, whose shells answer at once, and on the web when the browser has, after the key that
    /// asked (#1028). A clipboard that holds no text, or was refused it, pastes nothing.
    /// </summary>
    internal async Task PasteFromAsync(ITextClipboard clipboard)
    {
        if (await clipboard.ReadAsync() is not { Length: > 0 } pasted) return;
        Paste(pasted);
        Refresh();
    }

    /// <summary>
    /// Pastes a TSV grid with its top-left at the selection's top-left (growing the sheet if it
    /// must), selects the pasted rectangle, and records ONE undo step. The text this sheet copied pastes as the cells
    /// it copied, a formula with its relative references moved by the distance it travelled; any other text is
    /// written as it was typed.
    /// </summary>
    public bool Paste(string text)
    {
        // While editing, the clipboard's text is TEXT: it goes in at the caret, tabs and line breaks as
        // they are, as one step of the entry's undo.
        if (Editing)
        {
            LeavePoint();
            return Entry.Paste(text);
        }
        // The text this sheet copied is its own: what it remembers is written, its formulas moved to where they land.
        var copy = _copy is not null && _copy.Matches(text) ? _copy : null;
        // A cut is spent: Excel empties its clipboard with the first paste, so another paste of that text does nothing.
        if (copy is { Consumed: true }) return false;
        var grid = copy is null ? TsvCodec.Parse(text) : new List<List<string>>();
        var rows = copy is null ? grid.Count : copy.Rows;
        if (rows == 0) return false;
        copy?.Consume();
        _copy = copy;
        var origin = _selection.TopLeft;

        var cols = copy is null ? 0 : copy.Cols;
        foreach (var line in grid) cols = Math.Max(cols, line.Count);
        // Made before the sheet grows, so that its undo gives back the size the sheet had.
        var write = new SheetWrite(Document, Selected());
        if (origin.Row + rows > Document.Rows) Document.Rows = origin.Row + rows;
        if (origin.Col + cols > Document.Cols) Document.Cols = origin.Col + cols;
        var landed = new SheetRange(origin, Document.Clamp(new CellRef(origin.Row + rows - 1, origin.Col + cols - 1)));

        using (Document.BeginStep())
        {
            copy?.PasteInto(Document, landed, write);
            for (var r = 0; r < grid.Count; r++)
            {
                var line = grid[r];
                for (var c = 0; c < line.Count; c++)
                {
                    var cell = new CellRef(origin.Row + r, origin.Col + c);
                    if (InBounds(cell)) write.Put(cell, line[c]);
                }
            }
        }
        // The active cell is where the paste landed, as in Excel: one left elsewhere in the old range could
        // fall outside the pasted one, and a redo brings back the active cell the edit recorded.
        return Landed(write, landed, origin);
    }

    /// <summary>
    /// Ends a command that wrote cells and leaves the selection on what it wrote, the active cell at
    /// <paramref name="active"/>: a paste, a move. Records the write as one undo step, unless it changed nothing.
    /// </summary>
    private bool Landed(SheetWrite write, SheetRange selection, CellRef active)
    {
        write.Settle();
        _others.Clear();
        _selection = selection;
        _active = active;
        Reveal();
        if (write.IsEmpty) return false;
        write.Edit.SelectionAfter = Selected();
        var kept = _copy;
        Commit(write.Edit);
        // The paste of a live copy is no edit that ends it: Excel's copy mode serves more than one paste.
        _copy = kept;
        return true;
    }

    /// <summary>
    /// Moves the cells of <paramref name="source"/> so that its top-left is at <paramref name="to"/>, as one undo step,
    /// and selects where they landed (#989, 7c). The inputs and values move as they are, a formula keeping its text, and
    /// every reference to the moved cells follows them, as Excel's cut and paste moves them; what the range lands on is
    /// overwritten. A move whose range would leave the sheet, or that goes nowhere, changes nothing and answers false.
    /// No gesture calls it yet: cut and paste, and the drag of the selection's border, are bound to it by a later slice.
    /// </summary>
    public bool MoveRange(SheetRange source, CellRef to)
    {
        var target = new SheetRange(to, new CellRef(to.Row + source.RowCount - 1, to.Col + source.ColCount - 1));
        if (to == source.TopLeft || !InBounds(to) || !InBounds(target.Focus)) return false;
        EndCopy();

        // What each cell the move writes holds afterwards: the cells it leaves are empty, then the moved inputs land,
        // then the formulas the calculator rewrote (the moved ones among them, at their new place).
        var inputs = new Dictionary<long, string>();
        // Only the cells the sheet holds move or are overwritten, so a move of a whole column costs what the column holds.
        var moving = Document.HeldIn(source);
        foreach (var cell in moving) inputs[cell.Key] = "";
        foreach (var cell in Document.HeldIn(target)) inputs[cell.Key] = "";
        foreach (var cell in moving)
            inputs[new CellRef(cell.Row + to.Row - source.TopRow, cell.Col + to.Col - source.LeftCol).Key] = Document.GetCell(cell);
        if (Document.Calculator is { } calculator)
        {
            foreach (var formula in calculator.Move(source.OnTheGrid(Document.Rows, Document.Cols), to)) inputs[formula.Cell.Key] = formula.Input;
        }

        var write = new SheetWrite(Document, Selected());
        using (Document.BeginStep())
        {
            foreach (var (key, input) in inputs) write.Put(CellRef.FromKey(key), input);
        }
        return Landed(write, target, to);
    }

    // ---- the fill handle (Excel's little square) ---------------------------------------------

    /// <summary>The fill drag in flight: the SOURCE block the gesture started from, or null.</summary>
    public SheetRange? FillSource { get; private set; }

    /// <summary>Where a release would pour values — the painted preview. Never overlaps the
    /// source, and always a straight extension of it (Excel picks ONE axis per drag).</summary>
    public SheetRange? FillTarget { get; private set; }

    /// <summary>The cells a release would clear: the handle dragged back into its own selection shades the cells it
    /// leaves, as Excel does (#987). Never set beside a <see cref="FillTarget"/>.</summary>
    public SheetRange? FillClear { get; private set; }

    public bool Filling => FillSource is not null;

    /// <summary>The drag grabbed the little square: the current selection becomes the source.</summary>
    public void BeginFill()
    {
        FillSource = _selection;
        FillTarget = null;
        FillClear = null;
    }

    /// <summary>
    /// The pointer reached a cell: pick the DOMINANT axis out from the source — Excel's rule — and
    /// preview the stretch a release would fill. Back inside the source, the preview clears.
    /// </summary>
    public void UpdateFill(CellRef at)
    {
        if (FillSource is not { } source) return;
        at = Document.Clamp(at);
        var dRow = at.Row < source.TopRow ? at.Row - source.TopRow
            : at.Row > source.BottomRow ? at.Row - source.BottomRow : 0;
        var dCol = at.Col < source.LeftCol ? at.Col - source.LeftCol
            : at.Col > source.RightCol ? at.Col - source.RightCol : 0;
        FillClear = null;
        if (dRow == 0 && dCol == 0)
        {
            FillTarget = null;
            // Back inside the source: the rows or the columns after the pointer's are the ones a release clears,
            // along the axis the pointer went furthest back on, and never the first.
            var rows = source.BottomRow - at.Row;
            var cols = source.RightCol - at.Col;
            if (rows > 0 && rows >= cols)
                FillClear = new SheetRange(new CellRef(at.Row + 1, source.LeftCol), new CellRef(source.BottomRow, source.RightCol));
            else if (cols > 0)
                FillClear = new SheetRange(new CellRef(source.TopRow, at.Col + 1), new CellRef(source.BottomRow, source.RightCol));
            return;
        }
        FillTarget = Math.Abs(dRow) >= Math.Abs(dCol)
            ? dRow > 0
                ? new SheetRange(new CellRef(source.BottomRow + 1, source.LeftCol),
                    new CellRef(at.Row, source.RightCol))
                : new SheetRange(new CellRef(at.Row, source.LeftCol),
                    new CellRef(source.TopRow - 1, source.RightCol))
            : dCol > 0
                ? new SheetRange(new CellRef(source.TopRow, source.RightCol + 1),
                    new CellRef(source.BottomRow, at.Col))
                : new SheetRange(new CellRef(source.TopRow, at.Col),
                    new CellRef(source.BottomRow, source.LeftCol - 1));
    }

    /// <summary>
    /// Release: the source continues across the target as a series (one undo step) and the selection grows to
    /// cover both — exactly what Excel leaves selected after the handle drops. <paramref name="swapped"/>, Ctrl or ⌥
    /// held at the release, asks for the other of a series and a copy. A release back inside the source clears the
    /// cells it shaded, and the selection shrinks to what is left.
    /// </summary>
    public bool CommitFill(bool swapped = false)
    {
        var source = FillSource;
        var target = FillTarget;
        var clear = FillClear;
        FillSource = null;
        FillTarget = null;
        FillClear = null;
        if (source is { } kept && clear is { } gone) return ClearBack(kept, gone);
        if (source is null || target is null) return false;
        var selectionBefore = Selected();
        _others.Clear();
        _selection = new SheetRange(
            new CellRef(Math.Min(source.Value.TopRow, target.Value.TopRow),
                Math.Min(source.Value.LeftCol, target.Value.LeftCol)),
            new CellRef(Math.Max(source.Value.BottomRow, target.Value.BottomRow),
                Math.Max(source.Value.RightCol, target.Value.RightCol)));
        _active = source.Value.TopLeft;
        return Fill(source.Value, target.Value, selectionBefore, series: true, swapped: swapped);
    }

    /// <summary>The cells of <paramref name="source"/> the handle was dragged back over empty, as one undo step, and
    /// the selection is what is left of it.</summary>
    private bool ClearBack(SheetRange source, SheetRange gone)
    {
        var write = new SheetWrite(Document, Selected());
        using (Document.BeginStep()) write.PutRange(gone, "");
        write.Settle();
        _others.Clear();
        _selection = gone.TopRow > source.TopRow
            ? new SheetRange(source.TopLeft, new CellRef(gone.TopRow - 1, source.RightCol))
            : new SheetRange(source.TopLeft, new CellRef(source.BottomRow, gone.LeftCol - 1));
        _active = source.TopLeft;
        Reveal();
        if (write.IsEmpty)
        {
            Refresh();
            return false;
        }
        write.Edit.SelectionAfter = Selected();
        Commit(write.Edit);
        return true;
    }

    /// <summary>
    /// A double-click on the fill handle: the selection fills down to the last row of the block of data the column
    /// to its left holds from the selection's first row, or the column to its right when the left one holds nothing
    /// there, as a drag of the handle to that row would (#987).
    /// </summary>
    public bool FillToData()
    {
        var source = _selection;
        var beside = source.LeftCol > 0 && Document.HasValue(new CellRef(source.TopRow, source.LeftCol - 1))
            ? source.LeftCol - 1
            : source.RightCol + 1;
        if (beside >= Document.Cols || !Document.HasValue(new CellRef(source.TopRow, beside))) return false;
        var last = source.TopRow;
        while (last + 1 < Document.Rows && Document.HasValue(new CellRef(last + 1, beside))) last++;
        if (last <= source.BottomRow) return false;
        FillSource = source;
        FillTarget = new SheetRange(new CellRef(source.BottomRow + 1, source.LeftCol), new CellRef(last, source.RightCol));
        FillClear = null;
        return CommitFill();
    }

    /// <summary>The drag left the surface without releasing over a target.</summary>
    public void CancelFill()
    {
        FillSource = null;
        FillTarget = null;
        FillClear = null;
    }

    /// <summary>
    /// The fill ENGINE the handle and ⌘D/⌘R share, as one undo step. A copy (⌘D, ⌘R) tiles the source block across
    /// the target, wrap-around indexing keeping the pattern in phase in all four directions. A
    /// <paramref name="series"/> (the handle) continues each line of the source along the fill, as
    /// <see cref="SheetSeries"/> reads it, and <paramref name="swapped"/> asks it for the other of a series and a copy.
    /// </summary>
    public bool Fill(SheetRange source, SheetRange target, SheetSelection? selectionBefore = null, bool series = false,
        bool swapped = false)
    {
        var down = target.TopRow > source.BottomRow || target.BottomRow < source.TopRow;
        var lines = new Dictionary<int, SheetSeries?>();
        var write = new SheetWrite(Document, selectionBefore ?? Selected());
        var sourceRows = source.BottomRow - source.TopRow + 1;
        var sourceCols = source.RightCol - source.LeftCol + 1;
        using (Document.BeginStep())
        {
            for (var cell = target.TopLeft; target.Contains(cell); cell = target.After(cell))
            {
                if (!InBounds(cell) || source.Contains(cell)) continue;
                var line = down ? cell.Col : cell.Row;
                if (series && !lines.ContainsKey(line)) lines[line] = Line(source, line, down, swapped);
                var run = series ? lines[line] : null;
                if (run is not null)
                {
                    write.Put(cell, run.At(down ? cell.Row - source.TopRow : cell.Col - source.LeftCol));
                    continue;
                }
                // A copy, which is what a line of formulas always is: each formula as it reads at the cell it lands on.
                var from = new CellRef(
                    source.TopRow + Mod(cell.Row - source.TopRow, sourceRows),
                    source.LeftCol + Mod(cell.Col - source.LeftCol, sourceCols));
                write.Put(cell, Document.Relocated(Document.GetCell(from), from, cell));
            }
        }
        if (write.IsEmpty) return false;
        write.Settle();
        write.Edit.SelectionAfter = Selected();
        Commit(write.Edit);
        Reveal();
        return true;
    }

    private static int Mod(int value, int size) => ((value % size) + size) % size;

    /// <summary>One line of <paramref name="source"/> along the fill — a column filled down or up, a row filled
    /// across — as the series it continues. Null for a line that holds a formula, which is copied and never continued as
    /// a series of its results: Excel copies a formula, with its relative references moved to the cell it lands on.</summary>
    private SheetSeries? Line(SheetRange source, int line, bool down, bool swapped)
    {
        var inputs = new List<string>();
        var values = new List<SheetValue>();
        var first = down ? source.TopRow : source.LeftCol;
        var last = down ? source.BottomRow : source.RightCol;
        for (var at = first; at <= last; at++)
        {
            var cell = down ? new CellRef(at, line) : new CellRef(line, at);
            var input = Document.GetCell(cell);
            if (Document.Claims(input)) return null;
            inputs.Add(input);
            values.Add(Document.GetValue(cell));
        }
        return new SheetSeries(inputs, values, Document.Reader, !swapped);
    }

    /// <summary>⌘D: the selection's first row pours down through the rest of it. A single-row
    /// selection takes from the row ABOVE instead — Excel's exact reading.</summary>
    public bool FillDown()
    {
        var selection = _selection;
        if (selection.TopRow == selection.BottomRow)
        {
            if (selection.TopRow == 0) return false;
            var above = new SheetRange(new CellRef(selection.TopRow - 1, selection.LeftCol),
                new CellRef(selection.TopRow - 1, selection.RightCol));
            return Fill(above, selection);
        }
        var first = new SheetRange(new CellRef(selection.TopRow, selection.LeftCol),
            new CellRef(selection.TopRow, selection.RightCol));
        return Fill(first, selection);
    }

    /// <summary>⌘R: the selection's first column pours right — or a single-column selection takes
    /// from the column to its LEFT.</summary>
    public bool FillRight()
    {
        var selection = _selection;
        if (selection.LeftCol == selection.RightCol)
        {
            if (selection.LeftCol == 0) return false;
            var left = new SheetRange(new CellRef(selection.TopRow, selection.LeftCol - 1),
                new CellRef(selection.BottomRow, selection.LeftCol - 1));
            return Fill(left, selection);
        }
        var first = new SheetRange(new CellRef(selection.TopRow, selection.LeftCol),
            new CellRef(selection.BottomRow, selection.LeftCol));
        return Fill(first, selection);
    }

    // ---- the surface: what a realizer drives ---------------------------------------------------

    /// <summary>How far from the selection's bottom-right corner a press still grabs the fill
    /// handle, in dp: the little square is drawn smaller than a fingertip.</summary>
    public const float FillHandleGrab = 8f;

    /// <summary>
    /// The viewport the surface draws: the scroll that places its cells and the pinned headers in front
    /// of them. The composing component hands it over on every build, before it reads the selection;
    /// this is the only place that turns a point into a cell with it, and the selection's corner back
    /// into a point.
    /// </summary>
    public SheetGrid Grid { get; set; } = SheetGrid.Default;

    /// <summary>Whether the press in flight began as a plain single press, whose drag moves the
    /// selection's far corner. A press on the fill handle is <see cref="Filling"/> instead.</summary>
    private bool _selecting;

    /// <summary>The cell a finger landed on, which its release selects; none once a pan took it.</summary>
    private CellRef? _tapped;

    /// <summary>The header a finger landed on, which its release selects; none once a pan took it.</summary>
    private (SheetAxis? Axis, int Index, bool Corner)? _tappedHeader;

    /// <summary>The axis of the header band a press in flight is stretching, or null: a drag across column
    /// headers stretches columns, across row numbers rows.</summary>
    private SheetAxis? _headerDrag;

    /// <summary>Whether the press in flight began inside the cell's editor, whose moves and release are the
    /// entry's: they place its caret and draw its selection.</summary>
    private bool _entryPressed;

    /// <summary>How far the cell's editor has slid its text to the left, to keep the caret inside it when the
    /// entry's line is wider than the editor can grow.</summary>
    private float _slide;

    /// <summary>How far the cell's editor has slid its text up, to keep the caret's line inside it when the
    /// entry has more lines than the editor can grow rows for.</summary>
    private float _rise;

    /// <summary>Where the drag in flight last stood, which <see cref="Follow"/> reads again when the grid
    /// moves under it.</summary>
    private Point? _dragAt;

    /// <summary>
    /// The cell a point in the surface's own coordinates lands on, read through the document's spans at
    /// the grid's offset at this moment. A point over a pinned header reads the first cell shown past it,
    /// and one past the grid's end its last, so a drag past an edge holds the edge.
    /// </summary>
    public CellRef CellAt(Point point)
    {
        var offset = Grid.Offset;
        var across = Math.Max(point.X - Grid.HeaderWidth, 0) + offset.Across;
        var down = Math.Max(point.Y - Grid.HeaderHeight, 0) + offset.Down;
        return Document.Clamp(new CellRef(Document.RowSpans.IndexAt(down), Document.ColumnSpans.IndexAt(across)));
    }

    /// <summary>The bottom-right corner of the selection's bottom-right cell, in the surface's own
    /// coordinates: where the fill handle sits. The inverse of <see cref="CellAt"/>.</summary>
    private Point FillHandleCorner()
    {
        var offset = Grid.Offset;
        return new Point(
            (float)(Grid.HeaderWidth + Document.ColumnSpans.OffsetOf(_selection.RightCol + 1) - offset.Across),
            (float)(Grid.HeaderHeight + Document.RowSpans.OffsetOf(_selection.BottomRow + 1) - offset.Down));
    }

    /// <summary>A range of cells as a rectangle in the surface's own coordinates, at the grid's offset now.</summary>
    private Rect BoundsOf(SheetRange range)
    {
        var offset = Grid.Offset;
        var left = Grid.HeaderWidth + Document.ColumnSpans.OffsetOf(range.LeftCol) - offset.Across;
        var top = Grid.HeaderHeight + Document.RowSpans.OffsetOf(range.TopRow) - offset.Down;
        var right = Grid.HeaderWidth + Document.ColumnSpans.OffsetOf(range.RightCol + 1) - offset.Across;
        var bottom = Grid.HeaderHeight + Document.RowSpans.OffsetOf(range.BottomRow + 1) - offset.Down;
        return new Rect((float)left, (float)top, (float)(right - left), (float)(bottom - top));
    }

    /// <summary>The last column and the last row the viewport shows any of; the grid's last ones when
    /// nothing scrolls it.</summary>
    private CellRef LastInView()
    {
        if (Grid.Scroll is not { } scroll || scroll.Viewport.Width <= 0 || scroll.Viewport.Height <= 0)
            return new CellRef(Document.Rows - 1, Document.Cols - 1);
        var offset = Grid.Offset;
        var across = offset.Across + Math.Max(0, scroll.Viewport.Width - Grid.HeaderWidth) - 0.5;
        var down = offset.Down + Math.Max(0, scroll.Viewport.Height - Grid.HeaderHeight) - 0.5;
        return Document.Clamp(new CellRef(Document.RowSpans.IndexAt(down), Document.ColumnSpans.IndexAt(across)));
    }

    /// <summary>How tall a line of the cells' type is: what the grid says, or the body's 20 points when
    /// nothing said.</summary>
    private float LineHeight => Grid.LineHeight > 0 ? Grid.LineHeight : 20f;

    /// <summary>
    /// The cells the cell's editor covers while the active cell is edited: the active cell, widened to the
    /// right in whole columns while the entry's widest line needs more room, and down in whole rows while its
    /// lines need more height, never past the last column and the last row in view. At rest, the active cell.
    /// </summary>
    public SheetRange EditorRange
    {
        get
        {
            var active = _active;
            if (!Editing) return new SheetRange(active);
            var padding = Grid.CellPadding.Resolve(SpaceScale.Default);
            var wide = WidestEntryLine() + padding.Start + padding.End + CodeEditorController.CaretWidth;
            var tall = Entry.Document.LineCount * LineHeight + padding.Top + padding.Bottom;
            var last = LastInView();
            var right = active.Col;
            var width = Document.ColumnSpans.ExtentOf(right);
            while (width < wide && right < last.Col)
            {
                right++;
                width += Document.ColumnSpans.ExtentOf(right);
            }
            var bottom = active.Row;
            var height = Document.RowSpans.ExtentOf(bottom);
            while (height < tall && bottom < last.Row)
            {
                bottom++;
                height += Document.RowSpans.ExtentOf(bottom);
            }
            return new SheetRange(active, new CellRef(bottom, right));
        }
    }

    /// <summary>The document and the measurer the widest line was last measured for, and its width: an entry
    /// is measured once per edit, not on every pointer move that asks where the editor is.</summary>
    private CodeDocument? _widestOf;
    private Func<string, float>? _widestBy;
    private float _widest;

    /// <summary>How wide the entry's widest line is in the cells' type; 0 where nothing measures.</summary>
    private float WidestEntryLine()
    {
        if (Grid.Measure is not { } measure) return 0;
        var document = Entry.Document;
        if (ReferenceEquals(document, _widestOf) && ReferenceEquals(measure, _widestBy)) return _widest;
        var widest = 0f;
        for (var line = 0; line < document.LineCount; line++)
            widest = Math.Max(widest, measure(document.Line(line)));
        _widestOf = document;
        _widestBy = measure;
        _widest = widest;
        return widest;
    }

    /// <summary>The cell's editor as a rectangle in the surface's own coordinates.</summary>
    public Rect EditorBounds => BoundsOf(EditorRange);

    /// <summary>
    /// The grid the entry is drawn on in the cell's editor, in the surface's own coordinates: the editor's
    /// corner inside the cell's padding, slid left and up as far as it has to be for the caret to stay inside
    /// the editor, a line of the cells' type tall, measured in the cells' type. What the composing component
    /// draws the entry's lines on, what a press and a drag are read on, and what places the caret the host
    /// paints and the input method's window stands at.
    /// </summary>
    public CodeGrid CellEditorGrid
    {
        get
        {
            var bounds = EditorBounds;
            var padding = Grid.CellPadding.Resolve(SpaceScale.Default);
            // Kept inside the part of the editor that SHOWS: its last column or row may be one the view
            // shows only some of, and a caret at the editor's own edge stood past the viewport's.
            var shown = bounds.Intersect(Body());
            var left = Math.Max(bounds.X + padding.Start, shown.X);
            var right = Math.Min(bounds.Right - padding.End, shown.Right) - CodeEditorController.CaretWidth;
            var top = Math.Max(bounds.Y + padding.Top, shown.Y);
            var bottom = Math.Min(bounds.Bottom - padding.Bottom, shown.Bottom);
            Entry.Grid = CellGrid(bounds, _slide, _rise);
            var caret = Entry.CaretRect(Entry.Caret);
            var slide = _slide;
            if (caret.X > right) slide += caret.X - right;
            else if (caret.X < left) slide -= left - caret.X;
            var rise = _rise;
            if (caret.Bottom > bottom) rise += caret.Bottom - bottom;
            else if (caret.Y < top) rise -= top - caret.Y;
            // The start wins where what shows is narrower or shorter than the caret (a last row the scroll
            // bar half covers): never past the slide that stands the caret at the start, or the two rules
            // undid each other on every call.
            slide = Math.Min(slide, caret.X + _slide - left);
            rise = Math.Min(rise, caret.Y + _rise - top);
            // Never further than the text needs: a line that shrank back shows from its start again, and an
            // entry that lost lines shows from its first.
            slide = Math.Clamp(slide, 0, Math.Max(0, WidestEntryLine() - (right - left)));
            rise = Math.Clamp(rise, 0, Math.Max(0, Entry.Document.LineCount * LineHeight - (bottom - top)));
            if (slide != _slide || rise != _rise)
            {
                _slide = slide;
                _rise = rise;
                Entry.Grid = CellGrid(bounds, slide, rise);
            }
            return Entry.Grid;
        }
    }

    private CodeGrid CellGrid(Rect bounds, float slide, float rise)
    {
        var padding = Grid.CellPadding.Resolve(SpaceScale.Default);
        var origin = new Point(bounds.X + padding.Start - slide, bounds.Y + padding.Top - rise);
        // Measured, a cell of the grid is only the room a band leaves for a line's break.
        return Grid.Measure is { } measure
            ? new CodeGrid(origin, new Size(Math.Max(measure(" "), 4f), LineHeight), Measure: measure)
            : new CodeGrid(origin, new Size(8, LineHeight));
    }

    /// <summary>Puts the entry on the cell's editor's grid, the one the next geometric answer is read on.</summary>
    private void UseCellView()
    {
        EntryView = SheetEntryView.Cell;
        _ = CellEditorGrid;
    }

    /// <summary>Whether a point lies inside the cell's editor while a cell is edited.</summary>
    private bool InEditor(Point position) => Editing && EditorBounds.Contains(position);

    /// <summary>Whether a press at <paramref name="position"/> grabs the fill handle: within
    /// <see cref="FillHandleGrab"/> of the selection's corner, while no cell is being edited and the corner
    /// is drawn, which it is not under a pinned header.</summary>
    private bool OnFillHandle(Point position)
    {
        if (Editing) return false;
        var corner = FillHandleCorner();
        return corner.X > Grid.HeaderWidth && corner.Y > Grid.HeaderHeight
            && Math.Abs(position.X - corner.X) <= FillHandleGrab
            && Math.Abs(position.Y - corner.Y) <= FillHandleGrab;
    }

    /// <inheritdoc />
    public PointerCursor CursorAt(Point position) =>
        InEditor(position) ? PointerCursor.Text
        : OnFillHandle(position) ? PointerCursor.Crosshair
        : PointerCursor.Default;

    /// <inheritdoc />
    public bool HandleKey(string key, KeyModifiers modifiers, KeyboardConvention convention, ITextClipboard? clipboard) =>
        SheetKeymap.Handle(this, key, modifiers, convention, clipboard);

    /// <inheritdoc />
    public bool ClaimsEscape(KeyboardConvention convention) => SheetKeymap.ClaimsEscape(this);

    /// <summary>
    /// Typed text, Excel's way: the first character of an entry REPLACES the active cell (a fresh, empty
    /// entry in Enter mode takes it), and the rest go in at the entry's caret. The document changes on
    /// commit.
    /// </summary>
    public bool HandleText(string text)
    {
        if (text.Length == 0) return false;
        TabReleased = false;
        if (!Editing) BeginEdit("", SheetEditMode.Enter);
        UseCellView();
        // Text typed after a pointed reference leaves it written, and Point mode for Enter mode.
        LeavePoint();
        if (!Entry.HandleText(text)) return false;
        Complete();
        return true;
    }

    /// <summary>How many cells above and below the active one AutoComplete reads for the column's texts.</summary>
    private const int CompletionReach = 10_000;

    /// <summary>
    /// Excel's AutoComplete (#987): while a cell is entered with its caret at the end, when what was typed starts
    /// exactly one text the column holds in the cells above and below without a gap, the entry shows that text, its
    /// rest selected after the caret. Typing on replaces the rest, Backspace takes it away, and a commit takes the
    /// whole. A start that two texts share, or a number, offers nothing.
    /// </summary>
    private void Complete()
    {
        var document = Entry.Document;
        var end = document.End;
        if (document.LineCount != 1 || Entry.Selection != new CodeRange(end, end)) return;
        var typed = document.Text;
        if (typed.Trim().Length == 0 || Document.Reader.Read(typed).IsNumeric) return;
        // A formula being typed is never completed, as Excel turns AutoComplete off for an entry that starts with =.
        if (Document.Calculator is { } calculator && calculator.Claims(typed)) return;
        string? found = null;
        foreach (var candidate in ColumnTexts(ActiveCell))
        {
            if (candidate.Length <= typed.Length || !candidate.StartsWith(typed, StringComparison.OrdinalIgnoreCase))
                continue;
            if (found is null) found = candidate;
            else if (!string.Equals(found, candidate, StringComparison.OrdinalIgnoreCase)) return;
        }
        if (found is null) return;
        Entry.Apply(new CodeRange(CodePosition.Start, end), found);
        Entry.Selection = new CodeRange(new CodePosition(0, typed.Length), Entry.Document.End);
    }

    /// <summary>The texts of the cells above and below <paramref name="cell"/> in its column, as far as the first
    /// empty cell each way.</summary>
    private List<string> ColumnTexts(CellRef cell)
    {
        var texts = new List<string>();
        for (var row = cell.Row - 1; row >= 0 && cell.Row - row <= CompletionReach; row--)
        {
            var at = new CellRef(row, cell.Col);
            if (!Document.HasValue(at)) break;
            if (IsWord(at)) texts.Add(Document.GetCell(at));
        }
        for (var row = cell.Row + 1; row < Document.Rows && row - cell.Row <= CompletionReach; row++)
        {
            var at = new CellRef(row, cell.Col);
            if (!Document.HasValue(at)) break;
            if (IsWord(at)) texts.Add(Document.GetCell(at));
        }
        return texts;
    }

    /// <summary>Whether <paramref name="at"/> holds a word AutoComplete may offer: a text, and never a formula's, whose
    /// value is text while its input is the formula.</summary>
    private bool IsWord(CellRef at) =>
        Document.GetValue(at).Kind == SheetValueKind.Text
        && !(Document.Calculator is { } calculator && calculator.Claims(Document.GetCell(at)));

    /// <inheritdoc />
    public bool SetComposition(string text)
    {
        if (!Editing)
        {
            if (text.Length == 0) return false;
            TabReleased = false;
            BeginEdit("", SheetEditMode.Enter);
        }
        UseCellView();
        if (text.Length > 0) LeavePoint();
        return Entry.SetComposition(text);
    }

    /// <inheritdoc />
    public IReadOnlyList<Rect> Carets
    {
        get
        {
            if (!Editing || EntryView != SheetEntryView.Cell) return [];
            _ = CellEditorGrid;
            // Clipped to the part of the editor that shows: an editor scrolled partly under the pinned
            // headers is drawn clipped by the body, and a caret drawn whole stood over the headers.
            var shown = EditorBounds.Intersect(Body());
            var carets = new List<Rect>();
            foreach (var caret in Entry.Carets)
            {
                var clipped = caret.Intersect(shown);
                if (clipped.Width > 0 && clipped.Height > 0) carets.Add(clipped);
            }
            return carets;
        }
    }

    /// <summary>The cells' part of the surface, past the pinned headers, as far as the viewport shows; the
    /// whole editor when nothing scrolls the grid.</summary>
    private Rect Body() =>
        Grid.Scroll is { } scroll && scroll.Viewport.Width > 0 && scroll.Viewport.Height > 0
            ? Rect.FromLTRB(Grid.HeaderWidth, Grid.HeaderHeight, scroll.Viewport.Width, scroll.Viewport.Height)
            : EditorBounds;

    /// <inheritdoc />
    public Rect InputBounds =>
        Carets is { Count: > 0 } carets ? carets[0] : BoundsOf(new SheetRange(_active));

    private int _focusVersion;

    /// <inheritdoc />
    public int FocusVersion => _focusVersion;

    /// <summary>Asks for the keyboard: whichever host draws this sheet gives it to the surface on its next
    /// frame. What the formula bar and the name box call when they are done with it.</summary>
    public void RequestFocus() => _focusVersion++;

    /// <inheritdoc />
    public void FocusChanged(bool focused)
    {
        HasKeyboard = focused;
        // Coming back takes Tab again, as a code editor's does; leaving cancels a composition and keeps the
        // entry open, as Excel keeps it while another window has the keyboard.
        if (focused) TabReleased = false;
        else if (Editing && EntryView == SheetEntryView.Cell) Entry.FocusChanged(false);
    }

    /// <summary>Whether the sheet holds the keyboard, as its host last said (<see cref="FocusChanged"/>): the
    /// selection is drawn dimmed while it does not, as Excel draws it while another window has the keys.</summary>
    public bool HasKeyboard { get; private set; }

    /// <summary>
    /// Whether the next Tab LEAVES the sheet instead of moving the active cell: Escape at rest sets it, the
    /// one way out a keyboard has from a grid that takes Tab, and any other key, or coming back to the sheet,
    /// clears it (WCAG 2.1.2, as the code editor's <c>TabMovesFocus</c>).
    /// </summary>
    public bool TabReleased { get; set; }

    /// <summary>
    /// Whether <paramref name="command"/> is one a cell's entry has no use for, among the code engine's
    /// chords: indenting, comments, the line operations, and the completion, signature, hover and problem
    /// keys until a language for formulas brings them (slice 7). The entry gives them back to the host
    /// rather than run them.
    /// </summary>
    private static bool NotACellsCommand(CodeCommand command) =>
        command is CodeCommand.Indent or CodeCommand.Outdent or CodeCommand.ToggleLineComment
            or CodeCommand.MoveLinesUp or CodeCommand.MoveLinesDown or CodeCommand.CopyLinesUp
            or CodeCommand.CopyLinesDown or CodeCommand.DeleteLines or CodeCommand.JoinLines
            or CodeCommand.InsertLineAbove or CodeCommand.InsertLineBelow or CodeCommand.CompletionShow
            or CodeCommand.SignatureHelpShow or CodeCommand.HoverShow or CodeCommand.ProblemNext
            or CodeCommand.ProblemPrevious;

    /// <summary>The keyboard tradition the entry's given-back chords were read for, or null before any.</summary>
    private KeyboardConvention? _entryKeysFor;

    /// <summary>
    /// A key for the entry, through the code engine's keymap in the keyboard's own tradition, once the chords
    /// a cell has no use for are given back (<see cref="CodeEditorController.KeyBindings"/>). Answers whether
    /// the entry claimed it.
    /// </summary>
    internal bool EntryKey(string key, KeyModifiers modifiers, KeyboardConvention convention)
    {
        if (_entryKeysFor != convention)
        {
            Entry.KeyBindings.Clear();
            foreach (var binding in CodeKeymap.Defaults(convention))
            {
                if (NotACellsCommand(binding.Command))
                    Entry.KeyBindings.Add(binding with { Command = CodeCommand.None });
            }
            _entryKeysFor = convention;
        }
        UseView();
        var claimed = Entry.HandleKey(key, modifiers, convention, null);
        // A key the entry takes (Backspace, Delete, a move of the caret) ends Point mode, the reference written.
        if (claimed) LeavePoint();
        return claimed;
    }

    /// <summary>
    /// What a pointer MEANS on a sheet, for every host. A press lands a draft first, as clicking away
    /// does in Excel; then it grabs the fill handle when it falls within <see cref="FillHandleGrab"/> of
    /// the selection's corner, or selects the cell under it, stretching the selection from its anchor
    /// with Shift, and the second press of a double click begins editing that cell with its value. A
    /// drag that began with a plain single press moves the selection's far corner with the pointer;
    /// one that grabbed the handle previews the fill, and the release lands it as one undo step. Either
    /// drag hands its position to the grid's scroll, which scrolls while it is held past an edge. A
    /// press the system cancels lands nothing, and a press that finds a fill still in flight drops it.
    /// <para>
    /// A finger is the exception, as a touch platform reads one: its press means nothing until it
    /// lifts, because the grid may take it as a pan; its release selects the cell it began on, and a
    /// cancel (the pan) selects nothing.
    /// </para>
    /// </summary>
    public bool HandlePointer(PointerPhase phase, Point position, KeyModifiers modifiers, int clicks, PointerKind kind)
    {
        var changed = PointerAt(phase, position, modifiers, clicks, kind);
        // The press is over, and what it remembered of the bar's hint with it (PressBegins).
        if (phase is PointerPhase.Up or PointerPhase.Cancel) _hintAtPress = false;
        return changed;
    }

    private bool PointerAt(PointerPhase phase, Point position, KeyModifiers modifiers, int clicks, PointerKind kind)
    {
        switch (phase)
        {
            case PointerPhase.Down:
            {
                // A fill whose release never came is over: this press starts afresh.
                _selecting = false;
                _headerDrag = null;
                _tapped = null;
                _tappedHeader = null;
                _entryPressed = false;
                _pointing = false;
                if (Filling) CancelFill();
                var header = HeaderAt(position);
                // The resize grip's press is the grip's: it resizes, and selects nothing.
                if (header.Grip) return false;
                var onHeader = header.Corner || header.Axis is not null;
                if (kind == PointerKind.Touch)
                {
                    if (onHeader) _tappedHeader = (header.Axis, header.Index, header.Corner);
                    else _tapped = CellAt(position);
                    return false;
                }
                var stretch = (modifiers & KeyModifiers.Shift) != 0;
                if (onHeader)
                {
                    // A header pressed while a formula is pointed into writes its whole column or row (#989).
                    if (header.Axis is { } band && PointsByPress())
                    {
                        PointByPress(band, BandCell(band, header.Index), stretch);
                        _headerDrag = band;
                        _dragAt = position;
                        return true;
                    }
                    if (!CloseEntry()) return true;
                    PressHeader(header.Axis, header.Index, header.Corner, modifiers);
                    _selecting = !header.Corner;
                    _headerDrag = header.Axis;
                    if (_selecting) _dragAt = position;
                    return true;
                }
                // Inside the cell's editor a press is the entry's: it places the caret, a double click
                // selects a word and a drag selects text, in Edit mode, as a press in Excel's editor does.
                if (InEditor(position))
                {
                    EditMode = SheetEditMode.Edit;
                    UseCellView();
                    _entryPressed = true;
                    Entry.HandlePointer(PointerPhase.Down, position, modifiers, clicks);
                    return true;
                }
                // A cell pressed while a formula is pointed into writes its reference instead of committing (#989).
                if (PointsByPress())
                {
                    PointByPress(null, CellAt(position), stretch);
                    _dragAt = position;
                    return true;
                }
                if (!CloseEntry()) return true;
                if (OnFillHandle(position))
                {
                    if (clicks >= 2)
                    {
                        FillToData();
                        return true;
                    }
                    BeginFill();
                    _dragAt = position;
                    return true;
                }
                Press(CellAt(position), position, modifiers, clicks);
                _selecting = clicks < 2 && (modifiers & KeyModifiers.Shift) == 0;
                if (_selecting) _dragAt = position;
                return true;
            }
            case PointerPhase.Move:
            {
                if (_entryPressed)
                {
                    UseCellView();
                    return Entry.HandlePointer(PointerPhase.Move, position, modifiers, clicks);
                }
                if (!Filling && !_selecting && !_pointing) return false;
                // A drag along the headers reads only its own axis: the column headers stand over the cells,
                // and their height would read as a pointer past the cells' top edge.
                position = AlongTheHeaders(position);
                _dragAt = position;
                // Past an edge of the cells the grid scrolls toward the pointer, and the move answers
                // true whatever cell it reached, so the host asks for the frames that scroll it. Inside
                // them nothing scrolls, and a glide in flight goes on.
                var past = PastTheCells(position);
                Grid.Scroll?.AutoScroll(past ? position : null);
                return Drag(position) || past;
            }
            case PointerPhase.Up:
            {
                // A drag that drew a range ends here, and what shows its size changes with it.
                var wasSelecting = Selecting;
                var wasPointing = _pointing;
                StopDrag();
                if (wasPointing) return true;
                if (_entryPressed)
                {
                    _entryPressed = false;
                    UseCellView();
                    Entry.HandlePointer(PointerPhase.Up, position, modifiers, clicks);
                    return true;
                }
                if (_tappedHeader is { } tappedHeader)
                {
                    _tappedHeader = null;
                    // A finger that lifts on a header while a formula is pointed writes its column or row, as a press does.
                    if (tappedHeader.Axis is { } tappedBand && PointsByPress())
                    {
                        PointByPress(tappedBand, BandCell(tappedBand, tappedHeader.Index), (modifiers & KeyModifiers.Shift) != 0);
                        StopDrag();
                        return true;
                    }
                    if (!CloseEntry()) return true;
                    PressHeader(tappedHeader.Axis, tappedHeader.Index, tappedHeader.Corner, modifiers);
                    return true;
                }
                if (_tapped is { } tapped)
                {
                    _tapped = null;
                    // A finger that lifts inside the editor places the caret there, in Edit mode.
                    if (InEditor(position))
                    {
                        EditMode = SheetEditMode.Edit;
                        UseCellView();
                        Entry.Selection = new CodeRange(Entry.PositionAt(position));
                        return true;
                    }
                    // A finger that lifts on a cell while a formula is pointed writes its reference, as a press does. The
                    // finger is up, so no drag is left in flight to stretch it.
                    if (PointsByPress())
                    {
                        PointByPress(null, tapped, (modifiers & KeyModifiers.Shift) != 0);
                        StopDrag();
                        return true;
                    }
                    if (!CloseEntry()) return true;
                    Press(tapped, position, modifiers, clicks);
                    return true;
                }
                if (!Filling) return wasSelecting;
                // Ctrl swaps a series and a copy, and ⌥ on a Mac; a browser reports Ctrl as the platform's
                // command key, so any of the three does.
                CommitFill((modifiers & (KeyModifiers.Command | KeyModifiers.Control | KeyModifiers.Alt)) != 0);
                return true;
            }
            case PointerPhase.Cancel:
            {
                // Taken away, not released: the selection stays where the drag left it, a fill pours
                // nothing, and a finger the grid took as a pan selects nothing.
                StopDrag();
                _tapped = null;
                _tappedHeader = null;
                if (_entryPressed)
                {
                    _entryPressed = false;
                    Entry.HandlePointer(PointerPhase.Cancel, position, modifiers, clicks);
                    return true;
                }
                if (!Filling) return false;
                CancelFill();
                return true;
            }
            default:
                return false;
        }
    }

    /// <summary>
    /// The grid moved under a drag in flight (the viewport reports every offset, and the component hands
    /// it here): the drag's last position is read again as a move, so a selection held past an edge
    /// keeps reaching the cells that scroll in under it. Answers whether the selection or the fill's
    /// preview changed; with no drag in flight it changes nothing.
    /// </summary>
    public bool Follow() => _dragAt is { } at && (Filling || _selecting || _pointing) && Drag(at);

    /// <summary>The cell a whole column or row is pointed from: the first of the column, or of the row.</summary>
    private static CellRef BandCell(SheetAxis band, int index) =>
        band == SheetAxis.Cols ? new CellRef(0, index) : new CellRef(index, 0);

    /// <summary>A press that selects: the cell, the active range stretched to it with Shift, the cell added as a
    /// range of its own with ⌘ or Ctrl or in add mode, and the second press of a double click editing it in
    /// Edit mode, with the caret where it landed.</summary>
    private void Press(CellRef cell, Point position, KeyModifiers modifiers, int clicks)
    {
        if ((modifiers & KeyModifiers.Shift) != 0) SelectTo(cell);
        else if (Adds(modifiers)) AddRange(new SheetRange(cell));
        else Select(new SheetRange(cell));
        if (clicks < 2) return;
        BeginEdit(Document.Entered(cell), SheetEditMode.Edit);
        UseCellView();
        Entry.Selection = new CodeRange(Entry.PositionAt(position));
    }

    /// <summary>The drag in flight reaches the cell under <paramref name="position"/>, held to the cells
    /// the grid shows: past an edge it holds the edge, as Excel's does, and the rows beyond reach it as
    /// the grid scrolls them in.</summary>
    private bool Drag(Point position)
    {
        var cell = CellAt(InsideTheCells(position));
        if (_pointing)
        {
            // The pointed reference stretches from where the press began to the cell, or the column or row, under it.
            var focus = _pointBand switch
            {
                SheetAxis.Cols => new CellRef(0, cell.Col),
                SheetAxis.Rows => new CellRef(cell.Row, 0),
                _ => cell,
            };
            if (focus == _pointFocus) return false;
            _pointFocus = focus;
            WritePointed();
            return true;
        }
        if (_headerDrag is { } axis)
        {
            // The band stretches from the anchor's row or column to the one under the pointer; the active
            // cell stays where the press left it.
            var active = _active;
            var band = axis == SheetAxis.Cols
                ? ColumnBand(_selection.Anchor.Col, cell.Col)
                : RowBand(_selection.Anchor.Row, cell.Row);
            if (band == _selection) return false;
            SetActiveRange(band);
            _active = active;
            return true;
        }
        if (Filling)
        {
            var before = FillTarget;
            UpdateFill(cell);
            return FillTarget != before;
        }
        if (cell == _selection.Focus) return false;
        // The ACTIVE range stretches: a drag from a ⌘ or Ctrl press grows the range it added, and the others
        // stay.
        SetActiveRange(new SheetRange(_selection.Anchor, cell));
        return true;
    }

    /// <summary>
    /// What a point over the pinned headers names: the corner where they meet, a column's header, a row's
    /// number, a header's resize grip, or nothing, for a point over the cells. Read from the bands' sizes and
    /// the grid's offset at this moment, as <see cref="CellAt"/> reads a cell; a grid with no headers has none.
    /// </summary>
    private (SheetAxis? Axis, int Index, bool Corner, bool Grip) HeaderAt(Point point)
    {
        var overColumns = point.Y >= 0 && point.Y < Grid.HeaderHeight;
        var overRows = point.X >= 0 && point.X < Grid.HeaderWidth;
        if (!overColumns && !overRows) return (null, 0, false, false);
        if (overColumns && overRows) return (null, 0, true, false);
        var offset = Grid.Offset;
        if (overColumns)
        {
            var col = Document.ColumnSpans.IndexAt(Math.Max(0, point.X - Grid.HeaderWidth) + offset.Across);
            col = Math.Clamp(col, 0, Document.Cols - 1);
            var right = Grid.HeaderWidth + Document.ColumnSpans.OffsetOf(col + 1) - offset.Across;
            return (SheetAxis.Cols, col, false, Grid.ResizeGrip > 0 && point.X >= right - Grid.ResizeGrip);
        }
        var row = Document.RowSpans.IndexAt(Math.Max(0, point.Y - Grid.HeaderHeight) + offset.Down);
        row = Math.Clamp(row, 0, Document.Rows - 1);
        var bottom = Grid.HeaderHeight + Document.RowSpans.OffsetOf(row + 1) - offset.Down;
        return (SheetAxis.Rows, row, false, Grid.ResizeGrip > 0 && point.Y >= bottom - Grid.ResizeGrip);
    }

    /// <summary>
    /// A press on a header: the corner selects the sheet; a column's header its whole column and a row's
    /// number its whole row, Shift stretching the active range's band from its anchor to the pressed one with
    /// the active cell kept, and ⌘ or Ctrl, or add mode, adding the band as a range of its own.
    /// </summary>
    private void PressHeader(SheetAxis? axis, int index, bool corner, KeyModifiers modifiers)
    {
        if (corner || axis is not { } along)
        {
            SelectAll();
            return;
        }
        if ((modifiers & KeyModifiers.Shift) != 0)
        {
            var active = _active;
            SetActiveRange(along == SheetAxis.Cols
                ? ColumnBand(_selection.Anchor.Col, index)
                : RowBand(_selection.Anchor.Row, index));
            _active = _selection.Contains(active) ? active : _selection.Anchor;
            return;
        }
        if (along == SheetAxis.Cols) SelectCols(index, index, Adds(modifiers));
        else SelectRows(index, index, Adds(modifiers));
    }

    /// <summary>A drag along the headers held to its own axis: a column-header drag reads only across, as if the
    /// pointer stood just under the headers, and a row-number drag only down; any other drag as it is.</summary>
    private Point AlongTheHeaders(Point position) => _headerDrag switch
    {
        SheetAxis.Cols => new Point(position.X, Math.Max(position.Y, Grid.HeaderHeight)),
        SheetAxis.Rows => new Point(Math.Max(position.X, Grid.HeaderWidth), position.Y),
        _ => position,
    };

    /// <summary>Whether a point lies past an edge of the part of the viewport where the cells scroll:
    /// over a pinned header, or past the window. Without a viewport, nothing is past.</summary>
    private bool PastTheCells(Point position) =>
        Grid.Scroll is { } scroll
        && (position.X < Grid.HeaderWidth || position.Y < Grid.HeaderHeight
            || position.X >= scroll.Viewport.Width || position.Y >= scroll.Viewport.Height);

    /// <summary>The point held inside the cells the viewport shows; without a viewport, the point.</summary>
    private Point InsideTheCells(Point position)
    {
        if (Grid.Scroll is not { } scroll || scroll.Viewport.Width <= 0 || scroll.Viewport.Height <= 0) return position;
        return new Point(
            Math.Clamp(position.X, Grid.HeaderWidth, Math.Max(Grid.HeaderWidth, scroll.Viewport.Width - 1)),
            Math.Clamp(position.Y, Grid.HeaderHeight, Math.Max(Grid.HeaderHeight, scroll.Viewport.Height - 1)));
    }

    private void StopDrag()
    {
        _selecting = false;
        _pointing = false;
        _headerDrag = null;
        if (_dragAt is null) return;
        _dragAt = null;
        Grid.Scroll?.AutoScroll(null);
    }

    // ---- undo/redo -------------------------------------------------------------------------------

    public bool Undo()
    {
        var edit = History.PopUndo();
        if (edit is null) return false;
        EndCopy();
        using (Document.BeginStep())
        {
            Apply(edit, forward: false);
            Document.Rows = edit.RowsBefore ?? Document.Rows;
            Document.Cols = edit.ColsBefore ?? Document.Cols;
        }
        Restore(edit.SelectionBefore);
        Reveal();
        Changed?.Invoke(edit);
        return true;
    }

    public bool Redo()
    {
        var edit = History.PopRedo();
        if (edit is null) return false;
        EndCopy();
        using (Document.BeginStep())
        {
            Apply(edit, forward: true);
            Document.Rows = edit.RowsAfter ?? Document.Rows;
            Document.Cols = edit.ColsAfter ?? Document.Cols;
        }
        Restore(edit.SelectionAfter);
        Reveal();
        Changed?.Invoke(edit);
        return true;
    }

    private void Apply(SheetEdit edit, bool forward)
    {
        switch (edit.Kind)
        {
            case SheetEditKind.SetCells:
                var cells = forward ? edit.After : edit.Before;
                foreach (var snapshot in cells) Document.Restore(snapshot);
                break;
            case SheetEditKind.InsertRows:
            case SheetEditKind.DeleteRows:
                Restructured(edit, SheetAxis.Rows, forward);
                break;
            case SheetEditKind.InsertCols:
            case SheetEditKind.DeleteCols:
                Restructured(edit, SheetAxis.Cols, forward);
                break;
            case SheetEditKind.ResizeRow:
                Document.SetRowHeight(edit.At, forward ? edit.NewSize : edit.OldSize);
                break;
            case SheetEditKind.ResizeCol:
                Document.SetColWidth(edit.At, forward ? edit.NewSize : edit.OldSize);
                break;
        }
    }

    /// <summary>
    /// An insert or a delete done again or undone. The lines move WITHOUT the references following (they followed once,
    /// when the user asked), and the formulas the step rewrote are put back as the edit recorded them: after the lines
    /// have moved on redo, and before they move back on undo, since the snapshots stand where the cells stood after
    /// the step. The cells a delete removed are restored where they stood.
    /// </summary>
    private void Restructured(SheetEdit edit, SheetAxis axis, bool forward)
    {
        var deleting = edit.Kind == SheetEditKind.DeleteRows || edit.Kind == SheetEditKind.DeleteCols;
        var grows = deleting != forward;
        if (!forward)
        {
            foreach (var snapshot in edit.Before) Document.Restore(snapshot);
        }
        Document.Shift(axis, edit.At, grows ? edit.Count : -edit.Count, null);
        if (forward)
        {
            foreach (var snapshot in edit.After) Document.Restore(snapshot);
        }
        else
        {
            Document.RestoreSizes(axis, edit.RemovedSizes);
            foreach (var snapshot in edit.Removed) Document.Restore(snapshot);
        }
    }

    private void Commit(SheetEdit edit)
    {
        // An edit of the cells ends Excel's copy mode; the size of a row or a column does not touch them.
        if (edit.Kind != SheetEditKind.ResizeRow && edit.Kind != SheetEditKind.ResizeCol) EndCopy();
        edit.RowsAfter = Document.Rows;
        edit.ColsAfter = Document.Cols;
        History.Push(edit);
        Changed?.Invoke(edit);
    }
}
