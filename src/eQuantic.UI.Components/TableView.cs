using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A table that builds only the cells in view, as Flutter's <c>TableView</c>: the extents of its rows
/// and columns, a builder that answers the cell at a row and a column, and the leading rows and columns
/// it keeps pinned. It hands a <see cref="TableViewport"/> the cells of the window the viewport reports
/// plus an <see cref="Overscan"/> on each side, so a grid of 1 048 576 rows by 16 384 columns costs
/// what a screenful costs, on every target.
/// <para>
/// The window has hysteresis: a scroll that keeps the visible cells inside the ones already built
/// builds nothing, and the viewport moves those cells by itself; the table builds again only when the
/// visible rows or columns leave them. A cell is keyed by its position, so one that stays in the window
/// keeps its element. The scroll is the table's own (<see cref="TableScroll"/>), kept across rebuilds.
/// </para>
/// <para>
/// A mark (<see cref="Marks"/>) is drawn above the cells over the range it covers: one that crosses the
/// edge of a pinned band is handed to the viewport as one piece per band, so it shows in each band it
/// reaches and hides where it passes under one.
/// </para>
/// </summary>
public sealed class TableView : StatefulComponent
{
    /// <summary>What a table builds for before its viewport has said how large it is: a common window,
    /// rather than nothing, so the first frame shows cells.</summary>
    private static readonly Size FirstGuess = new(1024, 768);

    /// <summary>The scroll the table keeps when the configuration hands it none.</summary>
    private readonly TableScroll _ownScroll = new();

    /// <summary>The configuration of the latest build: a parent that builds again hands a new one, and
    /// everything is read from it.</summary>
    private TableView _config;

    private Size _viewport;
    private int _firstRow;
    private int _lastRow = -1;
    private int _firstColumn;
    private int _lastColumn = -1;

    public TableView(TableSpans rows, TableSpans columns, Func<int, int, VisualNode?> cellBuilder,
        int pinnedRows = 0, int pinnedColumns = 0, int overscan = 3, SizeValue width = default,
        SizeValue height = default, IReadOnlyList<TableViewCell>? marks = null, TableScrollRequest? request = null,
        Action<TableOffset>? onScrolled = null, Action<Size>? onViewportChanged = null, string? label = null,
        bool canRequestFocus = true, TableScroll? scroll = null, TableRole role = TableRole.Group,
        Func<int, int, TableCellRole>? cellRole = null, Func<int, int, bool>? selected = null,
        TableRange? current = null)
    {
        Rows = rows;
        Columns = columns;
        CellBuilder = cellBuilder;
        PinnedRows = pinnedRows;
        PinnedColumns = pinnedColumns;
        Overscan = overscan;
        Width = width;
        Height = height;
        Marks = marks;
        Request = request;
        OnScrolled = onScrolled;
        OnViewportChanged = onViewportChanged;
        Label = label;
        CanRequestFocus = canRequestFocus;
        Scroll = scroll;
        Role = role;
        CellRole = cellRole;
        Selected = selected;
        Current = current;
        _config = this;
    }

    /// <summary>The extents of the rows.</summary>
    public TableSpans Rows { get; }

    /// <summary>The extents of the columns.</summary>
    public TableSpans Columns { get; }

    /// <summary>The cell at a row and a column, or nothing for an empty one, which a table or a grid still
    /// holds as a blank cell (see <see cref="Role"/>).</summary>
    public Func<int, int, VisualNode?> CellBuilder { get; }

    /// <summary>How many leading rows stay at the top while the others scroll.</summary>
    public int PinnedRows { get; }

    /// <summary>How many leading columns stay at the leading edge while the others scroll.</summary>
    public int PinnedColumns { get; }

    /// <summary>Rows and columns built past each edge of the window, so a scroll shows cells, not blank.</summary>
    public int Overscan { get; }

    public SizeValue Width { get; }
    public SizeValue Height { get; }

    /// <summary>The marks to draw above the cells, each a <see cref="TableViewCell"/> over its range.</summary>
    public IReadOnlyList<TableViewCell>? Marks { get; }

    /// <summary>A scroll to an offset, or a range to reveal, honoured once per version.</summary>
    public TableScrollRequest? Request { get; }

    /// <summary>Where the grid stands under the window, each time that changes.</summary>
    public Action<TableOffset>? OnScrolled { get; }

    /// <summary>The size of the part of the window the cells scroll in, each time that changes.</summary>
    public Action<Size>? OnViewportChanged { get; }

    /// <summary>Accessible name.</summary>
    public string? Label { get; }

    /// <summary>
    /// The scroll to keep the grid's offset in, when what composes the table must read it between builds
    /// (a scroll step inside the cells already built builds nothing): a spreadsheet's engine reads a press
    /// against it. Null keeps one the table owns. <em>How does Flutter solve it?</em> The
    /// <c>ScrollController</c> a scrollable is handed, kept by its owner across rebuilds.
    /// </summary>
    public TableScroll? Scroll { get; }

    /// <summary>Whether the table is a stop of the Tab order itself and scrolls by the keys
    /// (<see cref="TableViewport.CanRequestFocus"/>): false leaves the keyboard to what composes it.</summary>
    public bool CanRequestFocus { get; }

    /// <summary>What the table is to a reader (<see cref="TableViewport.Role"/>): a group, as by default, a
    /// table or a grid.</summary>
    public TableRole Role { get; }

    /// <summary>What the cell at a row and a column is in a table or a grid
    /// (<see cref="TableViewCell.Role"/>); null makes every one a cell. <em>How does Flutter solve it?</em>
    /// Its builder returns a <c>TableViewCell</c> that says it; here the table builds the cell around what
    /// its builder returns, so it asks this beside it.</summary>
    public Func<int, int, TableCellRole>? CellRole { get; }

    /// <summary>Whether the cell at a row and a column is in a grid's selection
    /// (<see cref="TableViewCell.Selected"/>); null selects none.</summary>
    public Func<int, int, bool>? Selected { get; }

    /// <summary>A grid's current cell (<see cref="TableViewCell.Current"/>), a range of one cell; null has
    /// none.</summary>
    public TableRange? Current { get; }

    public override void AdoptConfig(UiComponent next)
    {
        if (next is not TableView fresh) return;
        // Other extents, bands or margin make the window built for the old ones mean nothing: it is
        // chosen again, or a grid that shrank would be asked for rows it no longer has.
        if (fresh.Rows != _config.Rows || fresh.Columns != _config.Columns
            || fresh.PinnedRows != _config.PinnedRows || fresh.PinnedColumns != _config.PinnedColumns
            || fresh.Overscan != _config.Overscan)
        {
            _lastRow = -1;
            _lastColumn = -1;
        }
        _config = fresh;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var config = _config;
        var rows = config.Rows;
        var columns = config.Columns;
        var pinnedRows = Math.Clamp(config.PinnedRows, 0, rows.Count);
        var pinnedColumns = Math.Clamp(config.PinnedColumns, 0, columns.Count);
        var scroll = config.Scroll ?? _ownScroll;
        // An axis can shrink IN PLACE, the same object answering fewer rows (a spreadsheet's document
        // after a delete), which AdoptConfig cannot see: the window built before it then reaches past
        // the end, and is chosen again rather than asking the builder for rows the grid no longer has.
        if (!Covers(scroll.Offset) || _lastRow >= rows.Count || _lastColumn >= columns.Count) Window(scroll.Offset);

        var viewport = new TableViewport(rows, columns, scroll,
            pinnedRows: pinnedRows,
            pinnedColumns: pinnedColumns,
            width: config.Width,
            height: config.Height,
            request: config.Request,
            onScrolled: Scrolled,
            onViewportChanged: ViewportChanged,
            label: config.Label,
            canRequestFocus: config.CanRequestFocus,
            role: config.Role);

        // The corner, the pinned rows over the columns in the window, the pinned columns down the rows
        // in the window, and the window itself.
        for (var row = 0; row < pinnedRows; row++)
        {
            for (var column = 0; column < pinnedColumns; column++) Place(viewport, row, column);
            for (var column = _firstColumn; column <= _lastColumn; column++) Place(viewport, row, column);
        }
        for (var row = _firstRow; row <= _lastRow; row++)
        {
            for (var column = 0; column < pinnedColumns; column++) Place(viewport, row, column);
            for (var column = _firstColumn; column <= _lastColumn; column++) Place(viewport, row, column);
        }

        if (config.Marks is { } marks)
            for (var index = 0; index < marks.Count; index++)
                AddMark(viewport, marks[index], index, pinnedRows, pinnedColumns);
        return viewport;
    }

    private void Place(TableViewport viewport, int row, int column)
    {
        var config = _config;
        // An empty cell of a table or a grid is still a cell, which a reader reaches as blank: one left out
        // of its row would move every cell after it onto the column before (TableCellRole says why). A
        // group has no rows to keep, and builds nothing for it.
        var child = config.CellBuilder(row, column);
        if (child is null && config.Role == TableRole.Group) return;
        viewport.Add(new TableViewCell(row, column, child ?? new Box(),
            role: config.CellRole?.Invoke(row, column) ?? TableCellRole.Cell,
            selected: config.Selected?.Invoke(row, column) ?? false,
            current: config.Current is { } current && current.Row == row && current.Column == column));
    }

    /// <summary>A mark, one piece per band it reaches: the viewport draws a cell in the band of its first
    /// row and column, so a range that crosses a band's edge is cut there. Each piece is keyed by the
    /// mark's own key, or its place in <see cref="Marks"/> when it has none, and its own, so it keeps its
    /// element while the window, and with it the number of cells before it, changes; a keyed mark keeps it
    /// however many marks come before it, which is what lets it glide (<see cref="TableViewCell.Glide"/>).</summary>
    private static void AddMark(TableViewport viewport, TableViewCell mark, int index, int pinnedRows,
        int pinnedColumns)
    {
        var lastRow = mark.Row + Math.Max(1, mark.Rows);
        var lastColumn = mark.Column + Math.Max(1, mark.Columns);
        var piece = 0;
        foreach (var (rowFrom, rowTo) in Cut(mark.Row, lastRow, pinnedRows))
        {
            foreach (var (columnFrom, columnTo) in Cut(mark.Column, lastColumn, pinnedColumns))
            {
                viewport.Add(new TableViewCell(rowFrom, columnFrom, mark.Child, mark: true,
                    rows: rowTo - rowFrom, columns: columnTo - columnFrom, glide: mark.Glide)
                {
                    // A keyed mark's piece is named by the band it is drawn in, so the piece that glides is the
                    // same band's from one build to the next however many bands the mark crosses.
                    Key = mark.Key is { } key
                        ? key + "/" + (rowFrom < pinnedRows ? "p" : "b") + (columnFrom < pinnedColumns ? "p" : "b")
                        : "mark:" + index + "/" + piece,
                });
                piece++;
            }
        }
    }

    /// <summary>A run from <paramref name="from"/> to before <paramref name="to"/>, cut where the pinned
    /// band ends.</summary>
    private static List<(int From, int To)> Cut(int from, int to, int pinned)
    {
        var pieces = new List<(int From, int To)>();
        if (from < pinned) pieces.Add((from, Math.Min(to, pinned)));
        if (to > pinned) pieces.Add((Math.Max(from, pinned), to));
        return pieces;
    }

    /// <summary>Whether the cells already built hold every row and column the window shows at
    /// <paramref name="offset"/>.</summary>
    private bool Covers(TableOffset offset)
    {
        if (_lastRow < _firstRow && _lastColumn < _firstColumn) return false;
        var (firstRow, lastRow, firstColumn, lastColumn) = Visible(offset);
        return firstRow >= _firstRow && lastRow <= _lastRow && firstColumn >= _firstColumn && lastColumn <= _lastColumn;
    }

    /// <summary>The window to build: the visible rows and columns, and the overscan past each edge,
    /// held inside the part of the grid that scrolls.</summary>
    private void Window(TableOffset offset)
    {
        var (firstRow, lastRow, firstColumn, lastColumn) = Visible(offset);
        var overscan = Math.Max(0, _config.Overscan);
        var pinnedRows = Math.Clamp(_config.PinnedRows, 0, _config.Rows.Count);
        var pinnedColumns = Math.Clamp(_config.PinnedColumns, 0, _config.Columns.Count);
        _firstRow = Math.Max(pinnedRows, firstRow - overscan);
        _lastRow = Math.Min(_config.Rows.Count - 1, lastRow + overscan);
        _firstColumn = Math.Max(pinnedColumns, firstColumn - overscan);
        _lastColumn = Math.Min(_config.Columns.Count - 1, lastColumn + overscan);
    }

    /// <summary>The first and last row and column of the scrolling part that the window shows at
    /// <paramref name="offset"/>.</summary>
    private (int FirstRow, int LastRow, int FirstColumn, int LastColumn) Visible(TableOffset offset)
    {
        var config = _config;
        var size = _viewport.Width > 0 && _viewport.Height > 0 ? _viewport : FirstGuess;
        var pinnedRows = Math.Clamp(config.PinnedRows, 0, config.Rows.Count);
        var pinnedColumns = Math.Clamp(config.PinnedColumns, 0, config.Columns.Count);
        var pinnedDown = config.Rows.OffsetOf(pinnedRows);
        var pinnedAcross = config.Columns.OffsetOf(pinnedColumns);
        var firstRow = Math.Max(pinnedRows, config.Rows.IndexAt(offset.Down + pinnedDown));
        var lastRow = config.Rows.IndexAt(offset.Down + Math.Max(pinnedDown, size.Height) - 0.5);
        var firstColumn = Math.Max(pinnedColumns, config.Columns.IndexAt(offset.Across + pinnedAcross));
        var lastColumn = config.Columns.IndexAt(offset.Across + Math.Max(pinnedAcross, size.Width) - 0.5);
        return (firstRow, lastRow, firstColumn, lastColumn);
    }

    private void Scrolled(TableOffset offset)
    {
        _config.OnScrolled?.Invoke(offset);
        if (!Covers(offset)) SetState(() => { });
    }

    private void ViewportChanged(Size viewport)
    {
        _config.OnViewportChanged?.Invoke(viewport);
        if (viewport == _viewport) return;
        SetState(() =>
        {
            _viewport = viewport;
            _lastRow = -1;
            _lastColumn = -1;
        });
    }
}
