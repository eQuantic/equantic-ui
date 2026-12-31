using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A grid of <see cref="Count"/> tiles of one size in a <see cref="CustomScrollView"/>, building only the rows in view and
/// the view's overscan around them (Flutter's <c>SliverGrid.builder</c>, #2066). Its <see cref="GridDelegate"/> answers
/// the columns and the tiles' extents from the width the view hands it; the tiles flow in rows, left to right in the
/// reading direction and top to bottom, and the window is found by arithmetic over the rows, never by measuring a tile.
/// <para>
/// A window is whole rows, from the first tile of the first row the overscan reaches to the last tile of the last one,
/// so a scroll never moves a tile to another column. Each tile is exactly the layout's two extents, whatever
/// <see cref="ItemBuilder"/> returns, as Flutter's tight tiles are. The scroll extent is every row's, so the scrollbar
/// measures the whole grid.
/// </para>
/// <para>
/// The built rows are a <see cref="Grid"/> of the layout's count of equal flexible tracks: the count is the C#'s on every
/// target, and the target divides its own width among them, so tracks that sum to a width rounded by the target never
/// overflow it.
/// </para>
/// </summary>
public sealed class SliverGrid : Sliver
{
    /// <param name="count">How many tiles the grid holds.</param>
    /// <param name="gridDelegate">Lays the tiles out: how many columns, and each tile's two extents.</param>
    /// <param name="itemBuilder">Builds the tile at an index, asked only for the tiles of the rows in view.</param>
    public SliverGrid(int count, SliverGridDelegate gridDelegate, Func<int, VisualNode> itemBuilder)
    {
        if (count < 0)
            throw new ArgumentOutOfRangeException(nameof(count), "A grid holds no fewer than no tiles.");
        Count = count;
        GridDelegate = gridDelegate;
        ItemBuilder = itemBuilder;
    }

    public int Count { get; }

    public SliverGridDelegate GridDelegate { get; }

    public Func<int, VisualNode> ItemBuilder { get; }

    public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context) =>
        LayOut(LayoutFor(constraints, context), constraints);

    public override VisualNode Build(SliverConstraints constraints, SliverContext context)
    {
        var layout = LayoutFor(constraints, context);
        var geometry = LayOut(layout, constraints);
        if (geometry.LastBuilt < geometry.FirstBuilt) return SliverWindow.Empty(geometry.ScrollExtent);
        var firstRow = geometry.FirstBuilt / layout.CrossAxisCount;
        var lastRow = geometry.LastBuilt / layout.CrossAxisCount;
        var rows = new SliverWindow(firstRow * layout.MainAxisStride);
        // The built rows lack the spacing after the last of them, which is what the spacer after them begins with.
        var tiles = new Grid(GridTrack.Repeat(layout.CrossAxisCount, GridTrack.Flex()), layout.CrossAxisSpacing,
            layout.MainAxisSpacing,
            width: SizeValue.Fill);
        for (var i = geometry.FirstBuilt; i <= geometry.LastBuilt; i++)
            tiles.Add(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fixed(layout.ChildMainAxisExtent) },
                ItemBuilder(i)));
        rows.Add(tiles);
        return rows.Close((layout.RowsOf(Count) - lastRow - 1) * layout.MainAxisStride);
    }

    /// <summary>What the delegate answers for these constraints, refused here when it is no grid's layout: a delegate is the
    /// app's own code, and a width under one tile is where a count by division answers no column at all.</summary>
    private SliverGridLayout LayoutFor(SliverConstraints constraints, SliverContext context)
    {
        var layout = GridDelegate.GetLayout(constraints, context);
        if (layout.CrossAxisCount < 1)
            throw new InvalidOperationException(
                $"A SliverGrid's delegate answered {layout.CrossAxisCount} columns, and a row holds one tile or more: "
                + "count at least one, however narrow the view.");
        if (layout.MainAxisStride < layout.ChildMainAxisExtent || layout.CrossAxisStride < layout.ChildCrossAxisExtent)
            throw new InvalidOperationException(
                "A SliverGrid's delegate answered a stride shorter than its tile, and tiles do not overlap: a stride is the "
                + "tile's extent and the spacing after it.");
        return layout;
    }

    /// <summary>The grid's geometry under <paramref name="layout"/>: what is in view, widened by the cache before it and
    /// by the cache that remains after it, in whole rows, and nothing when the grid starts past the cache, ended before
    /// it, has no width to lay a column in or no stride to place a row by.</summary>
    private SliverGeometry LayOut(SliverGridLayout layout, SliverConstraints constraints)
    {
        var extent = layout.ScrollExtentOf(Count);
        var paint = Math.Clamp(extent - constraints.ScrollOffset, 0, constraints.RemainingPaintExtent);
        var from = constraints.ScrollOffset - constraints.CacheExtent;
        var to = constraints.ScrollOffset + constraints.RemainingCacheExtent;
        if (Count == 0 || layout.MainAxisStride <= 0 || constraints.CrossAxisExtent <= 0
            || constraints.RemainingCacheExtent <= 0 || from >= extent)
            return new SliverGeometry(extent, paint);
        var lastOfAll = layout.RowsOf(Count) - 1;
        var firstRow = Math.Min(lastOfAll, layout.RowAt(Math.Max(0, from)));
        var lastRow = Math.Min(lastOfAll, layout.RowAt(Math.Min(extent, to) - 0.001f));
        return new SliverGeometry(extent, paint, layout.FirstIndexOfRow(firstRow),
            Math.Min(Count - 1, layout.FirstIndexOfRow(lastRow + 1) - 1));
    }
}
