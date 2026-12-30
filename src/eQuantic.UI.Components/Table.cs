using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The design system's Table (wave 3b): tabular TEXT data over the S4 Grid — a bold Label header
/// row on a BorderStrong hairline, 44dp body rows separated by hairlines, equal flex columns.
/// Write-once by construction: the SAME Grid lowers to CSS Grid on web and the track-sizing pass
/// on Photon. Data changes are the caller's re-render (controlled, like everything).
/// A heading and a cell take the developer's content through <see cref="HeaderBuilder"/> and
/// <see cref="CellBuilder"/> (#1614): the look the content inherits is stated once, on the box of the header and on
/// the box of each row, and a line of text a builder returns is the grid's item itself, with no box of its own around
/// it (#2293). v1 fences: column widths/alignment, sorting, row selection, pinned
/// header (compose with Pinned yourself), virtualization (the List recycling fence).
/// </summary>
public sealed class Table : StatelessComponent
{
    /// <summary>The line between two rows: the one instance at every place of every table, so a table that builds again
    /// builds none of its lines, as a constant widget is one in Flutter.</summary>
    private static readonly Divider Hairline = new();

    public Table(IReadOnlyList<string> columns, IReadOnlyList<IReadOnlyList<string>> rows,
        Func<int, VisualNode>? headerBuilder = null, Func<int, int, VisualNode>? cellBuilder = null,
        TableTheme? style = null, Func<int, string>? rowKey = null, Func<int, object?>? rowValue = null)
    {
        Columns = columns;
        Rows = rows;
        HeaderBuilder = headerBuilder;
        CellBuilder = cellBuilder;
        Style = style;
        RowKey = rowKey;
        RowValue = rowValue;
    }

    /// <summary>The columns' names, drawn as their headings when no <see cref="HeaderBuilder"/> is given.</summary>
    public IReadOnlyList<string> Columns { get; init; }

    /// <summary>The cells' words, row by row, drawn when no <see cref="CellBuilder"/> is given.</summary>
    public IReadOnlyList<IReadOnlyList<string>> Rows { get; init; }

    /// <summary>
    /// Draws what a column's heading shows, by its index in <see cref="Columns"/>. The table keeps the header row,
    /// its padding and the hairline under it, and the content takes the heading's colour and type, which the
    /// header's box states for everything under it, where it names none. Null draws the column's name.
    /// </summary>
    public Func<int, VisualNode>? HeaderBuilder { get; init; }

    /// <summary>
    /// Draws what a cell shows, by its row's index in <see cref="Rows"/> and its column's in <see cref="Columns"/>.
    /// The table keeps the row, its height, its padding and its hover, and the content takes the cell's type, which
    /// the row's box states for everything under it, where it names none. A control keeps its own size at the start
    /// of its cell, however tall the row grows. Null draws the cell's words.
    /// </summary>
    public Func<int, int, VisualNode>? CellBuilder { get; init; }

    /// <summary>
    /// This table's own style, member by member ahead of the theme's <see cref="IAppTheme.Table"/> slot: a member
    /// left null is the slot's, and one the slot leaves null is the default.
    /// </summary>
    public TableTheme? Style { get; init; }

    /// <summary>
    /// What a row is known by, from its index in <see cref="Rows"/>: rows in another order are the same rows moved, with
    /// what each holds (the keyboard, a field's caret, a component's state). Null knows a row by its place.
    /// </summary>
    public Func<int, string>? RowKey { get; init; }

    /// <summary>
    /// Everything a row is drawn from, from its index in <see cref="Rows"/>: the row is kept as it was drawn while the
    /// value is equal to the one before (<see cref="Memo"/>), so a table of a thousand rows where one changed draws one.
    /// What <see cref="CellBuilder"/> reads and the value does not say is not seen to change, the index included. Null
    /// draws every row each time the table builds.
    /// </summary>
    public Func<int, object?>? RowValue { get; init; }

    public override VisualNode Build(ComponentContext context)
    {
        var theme = context.Theme;
        var tracks = GridTrack.Repeat(Columns.Count, GridTrack.Flex());
        // The table's own style over the theme's Table slot (§3.10).
        var slot = TableTheme.Merge(theme.Table, Style);
        var gap = slot?.ColumnGap ?? Space.S3;

        var header = new Grid(tracks, gap: gap) { Width = SizeValue.Fill };
        var headerColor = slot?.TableHeaderColor ?? theme.TextSecondary;
        for (var c = 0; c < Columns.Count; c++)
        {
            header.Add(HeaderBuilder is { } heading
                ? Item(heading(c))
                : new Text(Columns[c], TypeRole.Label, headerColor, maxLines: 1));
        }

        var table = new Column(gap: 0) { Width = SizeValue.Fill };
        table.Add(new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            Padding = CellPadding(slot),
            Foreground = headerColor,
            Content = new ContentStyle { Role = TypeRole.Label, MaxLines = 1 },
        }, header));
        table.Add(Hairline);

        for (var r = 0; r < Rows.Count; r++)
        {
            var at = r;
            var key = RowKey?.Invoke(at);
            table.Add(RowValue is { } value
                ? new Memo((value(at), Columns.Count, Style), () => RowAt(at, null, theme, slot)) { Key = key }
                : RowAt(at, key, theme, slot));
            if (r < Rows.Count - 1) table.Add(Hairline);
        }

        return table;
    }

    /// <summary>The row at <paramref name="r"/>: its cells on the header's tracks, in the row's height, padding and hover.</summary>
    private Box RowAt(int r, string? key, IAppTheme theme, TableTheme? slot)
    {
        var row = new Grid(GridTrack.Repeat(Columns.Count, GridTrack.Flex()), gap: slot?.ColumnGap ?? Space.S3)
            { Width = SizeValue.Fill };
        var cells = Rows[r];
        for (var c = 0; c < Columns.Count; c++)
        {
            row.Add(CellBuilder is { } cell
                ? Item(cell(r, c))
                : new Text(c < cells.Count ? cells[c] : string.Empty, TypeRole.BodyM, maxLines: 1));
        }

        return new Box(new BoxStyle
        {
            Width = SizeValue.Fill,
            MinHeight = slot?.RowMinHeight ?? 44,
            Padding = CellPadding(slot),
            Hover = new StyleDiff { Background = slot?.HoverFill ?? theme.SurfaceSubtle },
            Content = new ContentStyle { Role = TypeRole.BodyM, MaxLines = 1 },
        }, Middle(row)) { Key = key };
    }

    private static EdgeInsets CellPadding(TableTheme? slot) =>
        EdgeInsets.Symmetric(slot?.CellPaddingX ?? Space.S3, slot?.CellPaddingY ?? Space.S2);

    /// <summary>What a builder returns, as an item of a grid. A grid stretches its item across the column and down to
    /// the tallest cell of the row. A line of text draws the same stretched, so it is the item. Anything else is held by a
    /// box that is stretched in its place: a control is pressed where it is drawn, and stays there when its row grows. Two
    /// texts are held too, since what they draw follows their own box: one cut to several lines, whose browser paints the
    /// lines past the cut in the height left under them, and one filled with a gradient, which runs over the whole box.</summary>
    private static VisualNode Item(VisualNode content) =>
        content is Text { Gradient: null, MaxLines: not > 1 } ? content : new Box(new BoxStyle(), content);

    /// <summary>A row's cells in the middle of the row's least height, which a grid as tall as its tallest cell does not
    /// reach (#3108): one node for the row, and none for a cell.</summary>
    private static VisualNode Middle(Grid cells)
    {
        var line = new Row(gap: 0) { Width = SizeValue.Fill, Height = SizeValue.Fill, Cross = CrossAlign.Center };
        line.Add(cells);
        return line;
    }
}
