using System;

namespace eQuantic.UI.Components;

/// <summary>
/// What a <see cref="SliverGridDelegate"/> answers for a <see cref="SliverGrid"/>'s constraints (Flutter's
/// <c>SliverGridRegularTileLayout</c>, #2066): tiles of one size, <see cref="CrossAxisCount"/> to a row, each
/// <see cref="ChildCrossAxisExtent"/> across the axis and <see cref="ChildMainAxisExtent"/> along it, a row starting
/// <see cref="MainAxisStride"/> after the one before it and a column <see cref="CrossAxisStride"/> after its neighbour.
/// <para>
/// The arithmetic that turns an offset into a row and a row into its tiles is written here, once, and runs on every
/// target as it is written: the grid's window and the grid it builds read the same answer, so they cannot disagree on a
/// column. A row's spacing is what its stride adds to its tile, as Flutter derives it.
/// </para>
/// </summary>
/// <param name="CrossAxisCount">How many tiles a row holds, one or more.</param>
/// <param name="MainAxisStride">From a row's start to the next row's: a tile's main-axis extent and the spacing after
/// it.</param>
/// <param name="CrossAxisStride">From a column's start to the next column's: a tile's cross-axis extent and the spacing
/// after it.</param>
/// <param name="ChildMainAxisExtent">Every tile's extent along the axis.</param>
/// <param name="ChildCrossAxisExtent">Every tile's extent across the axis.</param>
public sealed record SliverGridLayout(
    int CrossAxisCount,
    float MainAxisStride,
    float CrossAxisStride,
    float ChildMainAxisExtent,
    float ChildCrossAxisExtent)
{
    /// <summary>The spacing between two rows: what a row's stride adds to its tile.</summary>
    public float MainAxisSpacing => MainAxisStride - ChildMainAxisExtent;

    /// <summary>The spacing between two columns: what a column's stride adds to its tile.</summary>
    public float CrossAxisSpacing => CrossAxisStride - ChildCrossAxisExtent;

    /// <summary>The row that holds the point <paramref name="offset"/> along the axis, its spacing after it included, and
    /// row 0 for a layout with no stride (Flutter's <c>scrollOffset ~/ mainAxisStride</c>).</summary>
    public int RowAt(float offset) => MainAxisStride > 0 ? (int)MathF.Floor(offset / MainAxisStride) : 0;

    /// <summary>The index of the first tile of <paramref name="row"/>: a window always starts at a row's first tile.</summary>
    public int FirstIndexOfRow(int row) => row * CrossAxisCount;

    /// <summary>How many rows hold <paramref name="count"/> tiles, the last of them partial when the count does not
    /// fill it.</summary>
    public int RowsOf(int count) => count <= 0 ? 0 : (count - 1) / CrossAxisCount + 1;

    /// <summary>The extent of <paramref name="count"/> tiles along the axis: every row's stride, less the spacing after
    /// the last row, and nothing for no tile (Flutter's <c>computeMaxScrollOffset</c>).</summary>
    public float ScrollExtentOf(int count)
    {
        var rows = RowsOf(count);
        if (rows == 0) return 0;
        return Math.Max(0, rows * MainAxisStride - MainAxisSpacing);
    }
}
