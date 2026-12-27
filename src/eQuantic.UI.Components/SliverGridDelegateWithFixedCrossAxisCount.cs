using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A grid of <see cref="CrossAxisCount"/> columns sharing the view's width (Flutter's
/// <c>SliverGridDelegateWithFixedCrossAxisCount</c>, #2066): what the spacings leave of the width, divided equally. A
/// tile is <see cref="MainAxisExtent"/> along the axis when one is given, and its width over
/// <see cref="ChildAspectRatio"/> otherwise. The defaults are Flutter's: no spacing, and square tiles.
/// </summary>
public sealed class SliverGridDelegateWithFixedCrossAxisCount : SliverGridDelegate
{
    private readonly SliverGridTiles _tiles;

    /// <param name="crossAxisCount">How many tiles a row holds, one or more.</param>
    /// <param name="mainAxisSpacing">The space between two rows: a step of the theme's scale, or a number of points.</param>
    /// <param name="crossAxisSpacing">The space between two columns, stated as the rows' is.</param>
    /// <param name="childAspectRatio">A tile's cross-axis extent over its main-axis extent, above zero.</param>
    /// <param name="mainAxisExtent">Every tile's extent along the axis, which wins over the aspect ratio when given.</param>
    public SliverGridDelegateWithFixedCrossAxisCount(int crossAxisCount, Space mainAxisSpacing = default,
        Space crossAxisSpacing = default, float childAspectRatio = 1, float? mainAxisExtent = null)
    {
        if (crossAxisCount < 1)
            throw new ArgumentOutOfRangeException(nameof(crossAxisCount), "A grid holds one column or more.");
        CrossAxisCount = crossAxisCount;
        _tiles = new SliverGridTiles(mainAxisSpacing, crossAxisSpacing, childAspectRatio, mainAxisExtent);
    }

    public int CrossAxisCount { get; }

    public Space MainAxisSpacing => _tiles.MainAxisSpacing;

    public Space CrossAxisSpacing => _tiles.CrossAxisSpacing;

    public float ChildAspectRatio => _tiles.ChildAspectRatio;

    public float? MainAxisExtent => _tiles.MainAxisExtent;

    public override SliverGridLayout GetLayout(SliverConstraints constraints, SliverContext context) =>
        _tiles.LayOut(CrossAxisCount, constraints.CrossAxisExtent, context);
}
