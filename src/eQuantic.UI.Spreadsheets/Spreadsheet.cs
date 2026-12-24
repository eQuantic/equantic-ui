using System;
using System.Collections.Generic;
using eQuantic.UI.Code;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Spreadsheets;

/// <summary>
/// The editable grid, write-once: a <see cref="SheetSurface"/> over a <see cref="TableView"/> whose
/// pinned first row is the column headers, whose pinned first column is the row numbers, and whose cell
/// <c>(r + 1, c + 1)</c> is the sheet's cell <c>(r, c)</c>. Headers and cells share one layout and one
/// scroll, so a cell starts under its column's header at every width and every offset, by construction,
/// and only the cells in view are built, on both axes, up to Excel's 1 048 576 rows by 16 384 columns.
/// <para>
/// A cell is built from its value alone. The selection's band, the active cell's ring, the fill's
/// preview and the fill handle are marks the table draws above the cells, from the engine's rectangles,
/// so a selection change restyles no cell. The surface wraps the whole table, so its coordinates are
/// the table's: the engine reads every press against the scroll this component keeps
/// (<see cref="SheetController.Grid"/>), a key that moves the active cell asks the table to reveal it,
/// and a drag held past an edge scrolls the grid while the engine follows it.
/// </para>
/// <para>
/// All interaction lives in the <see cref="SheetController"/> the app owns (press and drag select,
/// Excel's keyboard, TSV clipboard, in-cell editing), the surface's model.
/// </para>
/// </summary>
public sealed class Spreadsheet : SheetView
{
    /// <summary>What the row-number column is laid out for before the table has said how tall its window
    /// is.</summary>
    private const double FirstGuess = 768;

    private readonly TableScroll _scroll = new();
    private LeadingSpans? _rows;
    private LeadingSpans? _columns;
    private SheetDocument? _document;

    /// <summary>How many digits the widest row number the window shows has.</summary>
    private int _digits = 1;

    /// <summary>The configuration of the latest build: a parent that builds again hands a new one, and
    /// its init-only settings are read from it.</summary>
    private Spreadsheet _config;

    public Spreadsheet(SheetController controller) : base(controller) => _config = this;

    public SizeValue Width { get; init; }
    public SizeValue Height { get; init; }

    /// <summary>Rows and columns built past each edge of the window, so a scroll shows cells, not blank.</summary>
    public int Overscan { get; init; } = 3;

    /// <summary>The narrowest the row-number column is, however few digits its numbers have.</summary>
    public const float HeaderWidth = 44f;
    public const float HeaderHeight = 26f;

    /// <summary>What the row-number column keeps on each side of its widest number.</summary>
    public const float NumberPadding = 8f;

    /// <summary>What a cell keeps between its gridlines and its text: six points on each side, and the body's
    /// 20-point line centred in the default row's 28. A property that builds on read, as every value the
    /// runtime's barrel may evaluate before its module.</summary>
    public static EdgeInsets CellPadding => EdgeInsets.Symmetric(6, 4);

    /// <summary>The type a cell's value and its entry are written in.</summary>
    private const TypeRole CellType = TypeRole.BodyM;

    /// <summary>Resize floors — Excel lets a column vanish; we keep a sliver so it stays grabbable.</summary>
    public const float MinColWidth = 24f;
    public const float MinRowHeight = 14f;

    /// <summary>Grab zone width on a header's trailing edge, where the resize drag lives.</summary>
    public const float Grip = 6f;

    /// <summary>The fill handle's painted size (its grab zone in the surface is a little larger).</summary>
    public const float FillHandle = 7f;

    /// <summary>The size the resized row/col had when the drag engaged; −1 outside a gesture.</summary>
    private float _resizeBase = -1f;

    /// <summary>What the cell's editor offers and explains while a formula is typed in it (#989): the code editor's own
    /// list and hint, with the list's state across builds.</summary>
    private readonly CodeOffers _offers = new CodeOffers();

    /// <summary>The room the surface last said it has, or null until it says one.</summary>
    private SurfaceRoom? _room;

    /// <summary>Whether the cell's editor holds the caret with a list or a hint open, drawn or not.</summary>
    private bool Offering => Controller.Editing && Controller.EntryView == SheetEntryView.Cell
        && (Controller.Entry.Completion.IsOpen || Controller.Entry.SignatureHelp.IsOpen);

    protected override bool Adopts(SheetView fresh)
    {
        if (fresh is not Spreadsheet sheet) return false;
        _config = sheet;
        return true;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var palette = SheetPalette.Of(theme);
        var document = Controller.Document;
        _digits = DigitsShown(document);

        // As wide as the widest number the window shows, in the header's type: row 10 000 needs a column
        // row 10 does not. Measured, and never narrower than the floor, which is also what a render with
        // no measurer gets.
        var numbers = Math.Max(HeaderWidth,
            MathF.Ceiling(context.MeasureText(new string('0', _digits), theme.Type(TypeRole.Caption))) + 2 * NumberPadding);
        if (_rows is null || _columns is null || _document != document || _columns.Lead != numbers)
        {
            _document = document;
            _rows = new LeadingSpans(document.RowSpans, HeaderHeight);
            _columns = new LeadingSpans(document.ColumnSpans, numbers);
        }

        // THE geometry, handed to the engine: the scroll that places the cells, read live, the bands
        // pinned in front of them, and the cells' type, measured here. The only thing that turns a press into
        // a cell, the selection's corner into the fill handle's place and a column of the entry into its
        // caret, so the cells drawn and the cells pressed cannot disagree.
        var cellType = theme.Type(CellType);
        Func<string, float> measure = text => context.MeasureText(text, cellType);
        _measure = measure;
        _runs.Clear();
        _before.Clear();
        // A cell reads true and false in the app's language, as Excel does (#987): the engine holds no strings. Only
        // the engine's default reader, or the one set here, is replaced: a reader the app gave keeps its words.
        var reader = document.Reader;
        var ours = ReferenceEquals(reader, _reader) || ReferenceEquals(reader, SheetValueReader.Default);
        if (ours && (reader.TrueWord != SdkStrings.SheetTrue || reader.FalseWord != SdkStrings.SheetFalse))
        {
            _reader = new SheetValueReader(SdkStrings.SheetTrue, SdkStrings.SheetFalse);
            document.Reader = _reader;
        }
        Controller.Grid = new SheetGrid(_scroll, numbers, HeaderHeight)
        {
            Measure = measure,
            LineHeight = cellType.LineHeight,
            CellPadding = CellPadding,
            ResizeGrip = Grip,
        };

        var revealed = Controller.RevealCell;
        var ranges = Controller.Ranges;
        var active = Controller.ActiveCell;
        var table = new TableView(_rows, _columns, (row, column) => Cell(row, column, document, palette, numbers))
        {
            PinnedRows = 1,
            PinnedColumns = 1,
            Overscan = _config.Overscan,
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Scroll = _scroll,
            Marks = Marks(palette, theme),
            Request = new TableScrollRequest(Controller.RevealVersion) { Reveal = new TableRange(revealed.Row + 1, revealed.Col + 1) },
            OnScrolled = Scrolled,
            OnViewportChanged = ViewportChanged,
            // The surface is the sheet's one stop of the Tab order, and an arrow moves the active cell.
            CanRequestFocus = false,
            // The grid a reader walks (#1081): the letters and the numbers head their columns and rows, the
            // cells of every range are selected and the active cell is current.
            Role = TableRole.Grid,
            Label = SdkStrings.Spreadsheet,
            CellRole = (row, column) => CellRoleAt(row, column),
            Selected = (row, column) => row > 0 && column > 0 && InAny(ranges, new CellRef(row - 1, column - 1)),
            Current = new TableRange(active.Row + 1, active.Col + 1),
        };

        var offers = Offers(context, numbers);
        return new Box(new BoxStyle
        {
            Width = _config.Width,
            Height = _config.Height,
            BorderColor = palette.Gridline,
            BorderWidth = 1f,
            Clip = true,
        }, new SheetSurface(
            // The surface fills by what it holds, and a component says nothing until it builds: the box
            // says it, so the sheet takes the room the page gives it rather than its table's first guess.
            new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }, table), Controller)
        {
            // Every view of the sheet builds again, this one among them: a key here moves what the formula
            // bar and the name box show.
            OnChanged = () => Controller.Refresh(),
            Label = SdkStrings.Spreadsheet,
            CaretColor = palette.CellText,
            Announcement = Announcement(document),
            Options = offers.Options,
            OptionsOrigin = offers.OptionsOrigin,
            HighlightedOption = offers.HighlightedOption,
            Notes = offers.Notes,
            // Kept while nothing shows, so what opens next is placed right in the first frame it is seen in.
            OnRoomChanged = room =>
            {
                if (_room is { } known && known == room) return;
                if (Offering) SetState(() => _room = room);
                else _room = room;
            },
        });
    }

    /// <summary>
    /// What the surface offers and explains while a formula is typed in the cell's editor (#989): the completion list
    /// at the name being typed and the hint of the call, the code editor's own (<see cref="CodeOffers"/>), drawn in the
    /// code face over the page, in the grid's coordinates, kept inside the window (#1024), the hint under the cell as Excel
    /// stands its ScreenTip, its left under the call it explains. Neither is drawn while the cell is scrolled out of the
    /// cells the sheet shows, under its headers included. Nothing while the formula bar holds the caret, which draws its own.
    /// </summary>
    private (VisualNode? Options, Point OptionsOrigin, int HighlightedOption, IReadOnlyList<Positioned> Notes) Offers(
        ComponentContext context, float numbers)
    {
        var entry = Controller.Entry;
        // Nothing offered and nothing explained, so nothing measured: the list and the hint are the entry's sessions'.
        if (!Offering)
        {
            _offers.Forget();
            return (null, Point.Zero, -1, new List<Positioned>());
        }
        // The caret's rectangles are read on the cell's editor's grid, in the surface's coordinates, and the list and the
        // hint stand beside the cell's editor, above or under it, never over its padding.
        _ = Controller.CellEditorGrid;
        var editor = Controller.EditorBounds;
        var viewport = _scroll.Viewport;
        // The cells the sheet shows, inside its headers: all of them until the viewport is measured.
        var measured = viewport.Width > 0 && viewport.Height > 0;
        var cells = measured
            ? new Rect(numbers, HeaderHeight, MathF.Max(0, viewport.Width - numbers), MathF.Max(0, viewport.Height - HeaderHeight))
            : new Rect(numbers, HeaderHeight, 0, (float)Controller.Document.RowSpans.Total);
        var room = new SurfaceRoom(cells, cells);
        if (measured)
        {
            var shown = _room is { } told ? told.Shown.Intersect(cells) : cells;
            // A cell scrolled out sideways is out of sight, as one scrolled out down is: nothing of the sheet shows its line.
            if (editor.Right <= shown.Left || editor.Left >= shown.Right) shown = new Rect(shown.X, shown.Y, 0, 0);
            room = new SurfaceRoom(_room is { } known ? known.Window : cells, shown);
        }
        return _offers.Build(context, entry, CodeBlock.MetricsFor(context, SizeVariant.Small, false, 0),
            room, notesAbove: false, notesUnderList: false,
            line => new Rect(line.X, editor.Y, line.Width, editor.Height), Controller.EntryCallStart, index =>
            {
                if (entry.Completion.Select(index)) entry.Completion.Accept();
                Controller.Refresh();
            });
    }

    /// <summary>What a cell of the table is to a reader: the headers' row heads the columns, and the headers' column
    /// heads the rows. The corner between them keeps its place in the row (TableCellRole says why) as a cell, which it
    /// is: a header with no words heads nothing, and a reader heard an empty header there (#2319).</summary>
    private static TableCellRole CellRoleAt(int row, int column) =>
        row == 0 && column == 0 ? TableCellRole.Cell
        : row == 0 ? TableCellRole.ColumnHeader
        : column == 0 ? TableCellRole.RowHeader
        : TableCellRole.Cell;

    /// <summary>Whether <paramref name="cell"/> lies in one of <paramref name="ranges"/>.</summary>
    private static bool InAny(IReadOnlyList<SheetRange> ranges, CellRef cell)
    {
        for (var i = 0; i < ranges.Count; i++)
            if (ranges[i].Contains(cell)) return true;
        return false;
    }

    /// <summary>
    /// What the grid says now (<see cref="SheetSurface.Announcement"/>, #1081): the active range's address
    /// and size, when it changed and covers more than one cell, or else the active cell's address and what
    /// it shows, as it moves (<see cref="SheetController.Moved"/>): a formula's value, as Excel's narrator reads it, and
    /// never its text, which the formula bar holds. The same words for the same selection,
    /// however often the grid builds, so a reader hears a move once. Nothing while an entry is open: the
    /// grid says nothing of its own over the editing, a move still owed to Photon's quiet window included,
    /// and says the cell the entry closed on once it closes. A circular reference found since the selection
    /// last moved is said instead, once (<see cref="SheetController.CircularNoticed"/>).
    /// </summary>
    private string Announcement(SheetDocument document)
    {
        if (Controller.Editing) return "";
        if (Controller.CircularNoticed && Controller.Circular is { } circular)
            return SdkStrings.CircularReference(circular.ToA1());
        var range = Controller.Selection;
        if (Controller.Moved == SheetMove.ActiveRange && !range.IsSingleCell)
            return SdkStrings.RangeAnnouncement(
                range.TopLeft.ToA1() + ":" + new CellRef(range.BottomRow, range.RightCol).ToA1(),
                range.RowCount, range.ColCount);
        var cell = Controller.ActiveCell;
        return SdkStrings.CellAnnouncement(cell.ToA1(), document.Shown(cell));
    }

    /// <summary>How many digits the last row number the window shows has, at the scroll's offset now.</summary>
    private int DigitsShown(SheetDocument document)
    {
        var height = _scroll.Viewport.Height > 0 ? _scroll.Viewport.Height : FirstGuess;
        var last = document.RowSpans.IndexAt(_scroll.Offset.Down + height) + 1;
        return last.ToString().Length;
    }

    /// <summary>The grid moved: a drag in flight reaches what scrolled in under it, a row number that
    /// gained a digit widens its column, and the outline of a range being pointed is cut to the window the grid shows
    /// now, which the reveal that moved it, or the wheel, changed after the build that drew it (#989).</summary>
    private void Scrolled(TableOffset offset)
    {
        if (Controller.Follow()) Controller.Refresh();
        else if (DigitsShown(Controller.Document) != _digits || Controller.Pointed is not null) SetState(() => { });
    }

    /// <summary>The window changed size (a resize, a rotation, a phone keyboard going away): a row number that gained a digit
    /// widens its column, and the outline of a range being pointed is cut to the window the grid has now (#989).</summary>
    private void ViewportChanged(Size viewport)
    {
        if (DigitsShown(Controller.Document) != _digits || Controller.Pointed is not null) SetState(() => { });
    }

    /// <summary>The table's cell at a row and a column: the corner, a column header, a row number, or the
    /// sheet's own cell one up and one to the left.</summary>
    private VisualNode Cell(int row, int column, SheetDocument document, SheetPalette palette, float numbers)
    {
        // A header is drawn here and READ by the engine: a press on it reaches the sheet's surface with its
        // modifiers, so Shift and ⌘ or Ctrl on a header, and a drag across headers, mean what they mean on a cell.
        if (row == 0 && column == 0) return HeaderCell("", palette);
        if (row == 0) return ColumnHeader(column - 1, palette);
        if (column == 0) return RowHeader(row - 1, palette, numbers);
        return SheetCell(new CellRef(row - 1, column - 1), document, palette);
    }

    private static VisualNode HeaderCell(string label, SheetPalette palette, bool selected = false, bool whole = false)
    {
        // A header inside a range's band shades, exactly as Excel marks it, and strongly when a range covers
        // its whole column or row.
        var background = whole ? palette.HeaderWholeBackground
            : selected ? palette.HeaderSelectedBackground : palette.HeaderBackground;
        var ink = whole ? palette.HeaderWholeText : selected ? palette.HeaderSelectedText : palette.HeaderText;
        var cell = new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = background,
            BorderColor = palette.Gridline,
            BorderWidth = 0.5f,
        }, label.Length == 0 ? null : new Text(label, TypeRole.Caption, ink, maxLines: 1).Centered());
        return cell;
    }

    // ---- resize grips: an invisible Draggable riding each header's trailing edge ----------------
    // The grip clamps in the COMPONENT (not via the node's Min/Max — those would rebuild mid-drag),
    // previews straight into the document every move, and the release replays the whole gesture as
    // ONE undoable Controller.Resize.

    private VisualNode ColumnHeader(int c, SheetPalette palette)
    {
        var col = c;   // the loop variable would be shared by every closure
        var (inBand, whole) = ColumnEmphasis(c);
        var stack = new Stack();
        stack.Add(HeaderCell(CellRef.ColumnName(c), palette, selected: inBand, whole: whole));
        stack.Add(new Positioned(new Draggable(new Box(new BoxStyle
        {
            Width = SizeValue.Fixed(Grip),
            Height = SizeValue.Fixed(HeaderHeight),
            Cursor = PointerCursor.ColResize,
        }),
            onReleased: delta => CommitResize(SheetAxis.Cols, col, delta),
            axis: DragAxis.Horizontal,
            min: -4000,
            max: 4000,
            onMoved: delta => PreviewResize(SheetAxis.Cols, col, delta),
            follows: false), top: 0, end: 0) { Layer = 1 });
        return stack;
    }

    private VisualNode RowHeader(int r, SheetPalette palette, float width)
    {
        var row = r;
        var (inBand, whole) = RowEmphasis(r);
        var stack = new Stack();
        stack.Add(HeaderCell($"{r + 1}", palette, selected: inBand, whole: whole));
        stack.Add(new Positioned(new Draggable(new Box(new BoxStyle
        {
            Width = SizeValue.Fixed(width),
            Height = SizeValue.Fixed(Grip),
            Cursor = PointerCursor.RowResize,
        }),
            onReleased: delta => CommitResize(SheetAxis.Rows, row, delta),
            axis: DragAxis.Vertical,
            min: -4000,
            max: 4000,
            onMoved: delta => PreviewResize(SheetAxis.Rows, row, delta),
            follows: false), bottom: 0, start: 0) { Layer = 1 });
        return stack;
    }

    /// <summary>Whether a range crosses column <paramref name="col"/>, and whether one covers it whole, top to
    /// bottom.</summary>
    private (bool InBand, bool Whole) ColumnEmphasis(int col)
    {
        var inBand = false;
        var lastRow = Controller.Document.Rows - 1;
        foreach (var range in Controller.Ranges)
        {
            if (col < range.LeftCol || col > range.RightCol) continue;
            if (range.TopRow == 0 && range.BottomRow == lastRow) return (true, true);
            inBand = true;
        }
        return (inBand, false);
    }

    /// <summary>Whether a range crosses row <paramref name="row"/>, and whether one covers it whole, edge to
    /// edge.</summary>
    private (bool InBand, bool Whole) RowEmphasis(int row)
    {
        var inBand = false;
        var lastCol = Controller.Document.Cols - 1;
        foreach (var range in Controller.Ranges)
        {
            if (row < range.TopRow || row > range.BottomRow) continue;
            if (range.LeftCol == 0 && range.RightCol == lastCol) return (true, true);
            inBand = true;
        }
        return (inBand, false);
    }

    private void PreviewResize(SheetAxis axis, int index, float delta)
    {
        var document = Controller.Document;
        if (_resizeBase < 0)
            _resizeBase = axis == SheetAxis.Cols ? document.ColWidth(index) : document.RowHeight(index);
        var floor = axis == SheetAxis.Cols ? MinColWidth : MinRowHeight;
        var size = Math.Max(floor, _resizeBase + delta);
        SetState(() =>
        {
            if (axis == SheetAxis.Cols) document.SetColWidth(index, size);
            else document.SetRowHeight(index, size);
        });
    }

    private void CommitResize(SheetAxis axis, int index, float delta)
    {
        if (_resizeBase < 0) return;   // a tap on the grip never armed the gesture
        var document = Controller.Document;
        var floor = axis == SheetAxis.Cols ? MinColWidth : MinRowHeight;
        var final = Math.Max(floor, _resizeBase + delta);

        // Rewind the preview without touching history, then land the gesture as one inverse.
        if (axis == SheetAxis.Cols) document.SetColWidth(index, _resizeBase);
        else document.SetRowHeight(index, _resizeBase);
        _resizeBase = -1f;
        Controller.Resize(axis, index, final);
        SetState(() => { });
    }

    /// <summary>How far each cell's text was found to run this build: the last column it is drawn over, by the
    /// cell's key. Read again every build, for a value, a column's width or the type may have changed.</summary>
    private readonly Dictionary<long, int> _runs = new();

    /// <summary>For each empty cell asked this build, the column of the cell in use nearest before it in its row, −1 for
    /// none within reach: the cells of a row are built from its start, so each asks its neighbour's answer.</summary>
    private readonly Dictionary<long, int> _before = new();

    /// <summary>The reader this component gave the document, with the app's language's words.</summary>
    private SheetValueReader? _reader;

    /// <summary>The cells' type measured, this build's.</summary>
    private Func<string, float>? _measure;

    /// <summary>What a cell's padding takes from its width, both sides.</summary>
    private static float Inset => CellPadding.Start + CellPadding.End;

    /// <summary>How many columns to the left an empty cell looks for a text running over it.</summary>
    private const int RunReach = 256;

    /// <summary>
    /// A cell of the sheet, from its value alone (#987): what it shows, at the end of the cell when its value is a
    /// number or a date, at its start when it is text and in its middle when it is a boolean or an error. A text
    /// wider than its cell runs over the empty cells after it, with no gridline through it, as far as it needs and
    /// no further than the first cell in use; a number or a date wider than its cell shows <c>#</c> across it. Every
    /// cell of a run draws its own slice of the text, laid out across the whole run and cut by its own box, over its
    /// own ground: the text shows whichever of them the table builds, a scroll that leaves the first one behind
    /// included, and no cell is drawn over another's text. Only the text's own cell is heard: the others' slices are
    /// passed over, so each cell stays its own to a reader, and an empty one under a text reads blank. The entry being
    /// typed into a cell is drawn over it, as a mark, by the cell's editor.
    /// </summary>
    private VisualNode SheetCell(CellRef cell, SheetDocument document, SheetPalette palette)
    {
        var shown = document.Shown(cell);
        if (shown.Length == 0)
        {
            var before = Before(cell, document);
            if (before < 0) return CellBox(palette, BorderSides.All, null);
            var source = new CellRef(cell.Row, before);
            var reach = Run(source, document);
            if (reach < cell.Col) return CellBox(palette, BorderSides.All, null);
            var through = reach == cell.Col
                ? BorderSides.Top | BorderSides.Bottom | BorderSides.End
                : BorderSides.Top | BorderSides.Bottom;
            var slice = Slice(source, cell, reach, document,
                new Text(document.Shown(source), CellType, palette.CellText, maxLines: 1));
            return CellBox(palette, through, new ExcludeSemantics(slice));
        }
        if (shown.Contains('\n'))
        {
            // A value of several lines shows them from the top, each on its own, as many as the row's
            // height holds: the row does not grow with them until wrapping rows come (slice 6).
            var lines = new Column(gap: 0);
            foreach (var line in shown.Split('\n'))
                lines.Add(new Text(line, CellType, palette.CellText, maxLines: 1));
            return CellBox(palette, BorderSides.All, lines);
        }

        var value = document.GetValue(cell);
        if (value.IsNumeric && _measure is { } measure)
        {
            var room = document.ColWidth(cell.Col) - Inset;
            if (measure(shown) > room) shown = Hashes(room, measure);
        }
        var text = new Text(shown, CellType, palette.CellText, maxLines: 1);
        var run = Run(cell, document);
        if (run == cell.Col) return CellBox(palette, BorderSides.All, Aligned(text, value.Kind));
        return CellBox(palette, BorderSides.Top | BorderSides.Bottom | BorderSides.Start, Slice(cell, cell, run, document, text));
    }

    /// <summary>The part of <paramref name="source"/>'s text that falls in <paramref name="cell"/>: the text laid out
    /// from <paramref name="source"/>'s start to the end of the run's last column, <paramref name="run"/>, placed where
    /// it stands relative to <paramref name="cell"/>, which cuts it.</summary>
    private static Stack Slice(CellRef source, CellRef cell, int run, SheetDocument document, Text text)
    {
        var before = 0f;
        for (var col = source.Col; col < cell.Col; col++) before += document.ColWidth(col);
        var across = 0f;
        for (var col = source.Col; col <= run; col++) across += document.ColWidth(col);
        var slice = new Stack { Width = SizeValue.Fill, Height = SizeValue.Fill };
        slice.Children.Add(new Positioned(Aligned(text, SheetValueKind.Text),
            top: 0, end: before + document.ColWidth(cell.Col) - across, bottom: 0, start: -before));
        return slice;
    }

    private static Box CellBox(SheetPalette palette, BorderSides sides, VisualNode? content) =>
        new(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = palette.CellBackground,
            BorderColor = palette.Gridline,
            BorderWidth = 0.5f,
            BorderSides = sides,
            Padding = CellPadding,
            Clip = true,
        }, content);

    /// <summary>A cell's text where its value's kind stands it across the cell, and at the top of the cell's padding,
    /// which sets the body's line in the middle of a row of the default height.</summary>
    private static Row Aligned(Text text, SheetValueKind kind)
    {
        var row = new Row(gap: 0)
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Cross = CrossAlign.Start,
            Main = kind switch
            {
                SheetValueKind.Number or SheetValueKind.Date => MainAlign.End,
                SheetValueKind.Boolean or SheetValueKind.Error => MainAlign.Center,
                _ => MainAlign.Start,
            },
        };
        row.Add(text);
        return row;
    }

    /// <summary>As many <c>#</c> as <paramref name="room"/> holds, Excel's sign of a number too wide for its
    /// column; one at least.</summary>
    private static string Hashes(float room, Func<string, float> measure)
    {
        var one = measure("#");
        var count = one > 0 ? (int)MathF.Floor(room / one) : 1;
        return new string('#', Math.Max(1, count));
    }

    /// <summary>
    /// The last column <paramref name="cell"/>'s text is drawn over: its own, unless its value is a text of one line
    /// wider than the cell, which runs over the empty cells after it until it fits or meets a cell in use.
    /// </summary>
    private int Run(CellRef cell, SheetDocument document)
    {
        if (_runs.TryGetValue(cell.Key, out var known)) return known;
        var run = cell.Col;
        if (_measure is { } measure && document.GetValue(cell).Kind == SheetValueKind.Text)
        {
            var shown = document.Shown(cell);
            var needed = shown.Contains('\n') ? 0 : measure(shown) + Inset;
            var width = document.ColWidth(cell.Col);
            while (width < needed && run - cell.Col < RunReach && run + 1 < document.Cols
                && !document.HasValue(new CellRef(cell.Row, run + 1)))
            {
                run++;
                width += document.ColWidth(run);
            }
        }
        _runs[cell.Key] = run;
        return run;
    }

    /// <summary>The column of the cell in use nearest before an empty <paramref name="cell"/> in its row, −1 when none
    /// lies within <see cref="RunReach"/>; read from the neighbour's answer when it was asked first.</summary>
    private int Before(CellRef cell, SheetDocument document)
    {
        if (_before.TryGetValue(cell.Key, out var known)) return known;
        var found = -1;
        for (var col = cell.Col - 1; col >= 0 && cell.Col - col <= RunReach; col--)
        {
            var left = new CellRef(cell.Row, col);
            if (document.HasValue(left))
            {
                found = col;
                break;
            }
            if (_before.TryGetValue(left.Key, out var asked))
            {
                found = asked >= 0 && cell.Col - asked <= RunReach ? asked : -1;
                break;
            }
        }
        _before[cell.Key] = found;
        return found;
    }

    /// <summary>
    /// What the selection draws above the cells, from the engine's rectangles in the table's indices: every
    /// range as one rectangle (a translucent fill, the active cell left unfilled, under one outline), the
    /// fill's preview, the active cell's ring, and the fill handle on the active range's bottom-right corner;
    /// in the dimmed colours while the sheet does not hold the keyboard.
    /// </summary>
    private List<TableViewCell> Marks(SheetPalette palette, IAppTheme theme)
    {
        var marks = new List<TableViewCell>();
        var selection = Controller.Selection;
        var focused = Controller.HasKeyboard;
        var fill = focused ? palette.RangeFill : palette.DimmedRangeFill;
        var outline = focused ? palette.RangeOutline : palette.DimmedOutline;
        var ranges = Controller.Ranges;
        for (var i = 0; i < ranges.Count; i++)
        {
            var range = ranges[i];
            var active = i == ranges.Count - 1;
            // A lone active cell is the ring's alone.
            if (active && range.IsSingleCell) continue;
            foreach (var piece in Around(range, active ? Controller.ActiveCell : null))
                marks.Add(Mark(piece, new Box(new BoxStyle
                {
                    Width = SizeValue.Fill,
                    Height = SizeValue.Fill,
                    Background = fill,
                })));
            marks.Add(Mark(range, new Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Height = SizeValue.Fill,
                BorderColor = outline,
                BorderWidth = 1.5f,
            })));
        }
        if (Controller.FillTarget is { } preview)
        {
            marks.Add(Mark(preview, new Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Height = SizeValue.Fill,
                BorderColor = palette.FillPreview,
                BorderWidth = 1.5f,
            })));
        }
        if (Controller.FillClear is { } cleared)
        {
            // The handle dragged back over its own cells shades the ones a release clears, as Excel greys them.
            marks.Add(Mark(cleared, new Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Height = SizeValue.Fill,
                Background = palette.DimmedOutline.WithOpacity(0.45f),
            })));
        }
        if (Controller.Editing)
        {
            References(marks, palette);
            marks.Add(Mark(Controller.EditorRange, Editor(palette, theme)));
            return marks;
        }
        // The cell cursor GLIDES to where a key or a press moves it, over the theme's base motion, and jumps
        // under reduced motion: its key keeps it the same mark from one build to the next.
        marks.Add(Mark(new SheetRange(Controller.ActiveCell), new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            BorderColor = focused ? palette.ActiveOutline : palette.DimmedOutline,
            BorderWidth = 2f,
        }), CursorKey, Motion.State));
        // Excel's little square on the selection's corner. Grabbing it, and the crosshair over it, are
        // the engine's answers; this is only the pixels.
        // The Stack takes the cell's size from a box that draws nothing, and the handle sits on its
        // corner.
        var corner = new Stack();
        corner.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }));
        corner.Add(new Positioned(new Box(new BoxStyle
        {
            Width = SizeValue.Fixed(FillHandle),
            Height = SizeValue.Fixed(FillHandle),
            Background = focused ? palette.FillHandle : palette.DimmedOutline,
            BorderColor = palette.CellBackground,
            BorderWidth = 1f,
        }), bottom: -1, end: -1));
        marks.Add(Mark(new SheetRange(new CellRef(selection.BottomRow, selection.RightCol)), corner));
        return marks;
    }

    /// <summary>
    /// The ranges a formula being typed names (#989), each outlined once in the tone of its tint, solid, and the range
    /// being pointed in Point mode dashed (<see cref="DashedOutline"/>), as Excel outlines them, the same tone as the
    /// reference's text in the entry.
    /// </summary>
    private void References(List<TableViewCell> marks, SheetPalette palette)
    {
        var references = Controller.EntryReferences;
        if (references.Count == 0) return;
        var pointed = Controller.Pointed;
        var outlined = new List<int>();
        foreach (var reference in references)
        {
            if (outlined.Contains(reference.Tint)) continue;
            outlined.Add(reference.Tint);
            var tone = palette.Reference(reference.Tint);
            var range = reference.Range;
            if (pointed is { } point && point.TopRow == range.TopRow && point.LeftCol == range.LeftCol
                && point.BottomRow == range.BottomRow && point.RightCol == range.RightCol)
            {
                if (Dashed(range, tone) is { } dashed) marks.Add(dashed);
                continue;
            }
            marks.Add(Mark(range, new Box(new BoxStyle
            {
                Width = SizeValue.Fill,
                Height = SizeValue.Fill,
                BorderColor = tone,
                BorderWidth = DashedOutline.Thickness,
            })));
        }
    }

    /// <summary>The dashed outline of <paramref name="range"/>, over the part of it the viewport shows, its own edges
    /// dashed; none when no part of it shows.</summary>
    private TableViewCell? Dashed(SheetRange range, ColorToken tone)
    {
        var document = Controller.Document;
        var firstRow = 0;
        var lastRow = document.Rows - 1;
        var firstCol = 0;
        var lastCol = document.Cols - 1;
        var viewport = _scroll.Viewport;
        if (viewport.Width > 0 && viewport.Height > 0)
        {
            // As the engine reads the grid's window (SheetController.LastInView): the offset counts the cells alone.
            var offset = _scroll.Offset;
            var lead = _columns?.Lead ?? HeaderWidth;
            firstRow = document.RowSpans.IndexAt(offset.Down);
            lastRow = document.RowSpans.IndexAt(offset.Down + Math.Max(0, viewport.Height - HeaderHeight) - 0.5);
            firstCol = document.ColumnSpans.IndexAt(offset.Across);
            lastCol = document.ColumnSpans.IndexAt(offset.Across + Math.Max(0, viewport.Width - lead) - 0.5);
        }
        var top = Math.Max(range.TopRow, firstRow);
        var bottom = Math.Min(range.BottomRow, lastRow);
        var left = Math.Max(range.LeftCol, firstCol);
        var right = Math.Min(range.RightCol, lastCol);
        if (top > bottom || left > right) return null;
        var sides = BorderSides.None;
        if (top == range.TopRow) sides |= BorderSides.Top;
        if (bottom == range.BottomRow) sides |= BorderSides.Bottom;
        if (left == range.LeftCol) sides |= BorderSides.Start;
        if (right == range.RightCol) sides |= BorderSides.End;
        var width = (float)(document.ColumnSpans.OffsetOf(right + 1) - document.ColumnSpans.OffsetOf(left));
        var height = (float)(document.RowSpans.OffsetOf(bottom + 1) - document.RowSpans.OffsetOf(top));
        return Mark(new SheetRange(new CellRef(top, left), new CellRef(bottom, right)),
            new DashedOutline(width, height, tone, sides));
    }

    /// <summary>
    /// The cell's editor, over the cells the engine says it covers: the cells' background, hiding what it
    /// covers, the active outline around it, and the entry's lines on the grid the engine placed them on,
    /// with its selection and its composition while the editor holds the caret. It clips, so a line slid
    /// to keep the caret in view shows its part that fits.
    /// </summary>
    private Box Editor(SheetPalette palette, IAppTheme theme)
    {
        var grid = Controller.CellEditorGrid;
        var bounds = Controller.EditorBounds;
        return new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Height = SizeValue.Fill,
            Background = palette.CellBackground,
            // An entry the calculator refused is outlined as the name box outlines a Go To that named nothing; its words
            // are the formula bar's.
            BorderColor = Controller.EntryProblem == SheetEntryProblem.None ? palette.ActiveOutline : theme.Colors(Variant.Destructive).Base,
            BorderWidth = 2f,
            Clip = true,
        }, new EntryLines(Controller.Entry, grid, new Point(bounds.X, bounds.Y), CellType, palette,
            active: Controller.EntryView == SheetEntryView.Cell, references: Controller.EntryReferences));
    }

    /// <summary>
    /// <paramref name="range"/> as the rectangles its fill is drawn in: the whole range, or, around the active
    /// cell it holds, the rows above and below it and the cells beside it on its row, so the active cell stays
    /// unfilled without a mark covering its value.
    /// </summary>
    private static List<SheetRange> Around(SheetRange range, CellRef? hole)
    {
        if (hole is not { } cell || !range.Contains(cell)) return [range];
        var pieces = new List<SheetRange>();
        if (cell.Row > range.TopRow)
            pieces.Add(new SheetRange(new CellRef(range.TopRow, range.LeftCol), new CellRef(cell.Row - 1, range.RightCol)));
        if (cell.Row < range.BottomRow)
            pieces.Add(new SheetRange(new CellRef(cell.Row + 1, range.LeftCol), new CellRef(range.BottomRow, range.RightCol)));
        if (cell.Col > range.LeftCol)
            pieces.Add(new SheetRange(new CellRef(cell.Row, range.LeftCol), new CellRef(cell.Row, cell.Col - 1)));
        if (cell.Col < range.RightCol)
            pieces.Add(new SheetRange(new CellRef(cell.Row, cell.Col + 1), new CellRef(cell.Row, range.RightCol)));
        return pieces;
    }

    /// <summary>The key of the cell cursor's mark, which keeps it one mark from build to build so it glides.</summary>
    private const string CursorKey = "cursor";

    /// <summary>A mark over a range of the sheet, in the table's indices (one past the headers), keyed and gliding
    /// when <paramref name="glide"/> is given.</summary>
    private static TableViewCell Mark(SheetRange range, VisualNode child, string? key = null, MotionSpec? glide = null) =>
        new(range.TopRow + 1, range.LeftCol + 1, child, mark: true)
        {
            Rows = range.BottomRow - range.TopRow + 1,
            Columns = range.RightCol - range.LeftCol + 1,
            Key = key,
            Glide = glide,
        };
}
