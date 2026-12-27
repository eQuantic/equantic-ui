using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The part of Flutter's two grid delegates that is one: the spacing between the tiles and how a tile's main-axis
/// extent follows from its cross-axis one, refused where it is written and laid out once for a count of columns. Each
/// of <see cref="SliverGridDelegateWithFixedCrossAxisCount"/> and <see cref="SliverGridDelegateWithMaxCrossAxisExtent"/>
/// holds one and says only how many columns it draws.
/// </summary>
[ToldByWhatItHolds]
internal sealed class SliverGridTiles
{
    public SliverGridTiles(float mainAxisSpacing, float crossAxisSpacing, float childAspectRatio, float? mainAxisExtent)
    {
        if (!(mainAxisSpacing >= 0) || !float.IsFinite(mainAxisSpacing))
            throw new ArgumentOutOfRangeException(nameof(mainAxisSpacing),
                "The spacing between two rows is a finite number of points, zero or more.");
        if (!(crossAxisSpacing >= 0) || !float.IsFinite(crossAxisSpacing))
            throw new ArgumentOutOfRangeException(nameof(crossAxisSpacing),
                "The spacing between two columns is a finite number of points, zero or more.");
        if (!(childAspectRatio > 0) || !float.IsFinite(childAspectRatio))
            throw new ArgumentOutOfRangeException(nameof(childAspectRatio),
                "A tile's aspect ratio, its cross-axis extent over its main-axis extent, is a finite number above zero.");
        if (mainAxisExtent is { } extent && (!(extent >= 0) || !float.IsFinite(extent)))
            throw new ArgumentOutOfRangeException(nameof(mainAxisExtent),
                "A tile's main-axis extent is a finite number of points, zero or more, or null to follow the aspect ratio.");
        MainAxisSpacing = mainAxisSpacing;
        CrossAxisSpacing = crossAxisSpacing;
        ChildAspectRatio = childAspectRatio;
        MainAxisExtent = mainAxisExtent;
    }

    public float MainAxisSpacing { get; }

    public float CrossAxisSpacing { get; }

    public float ChildAspectRatio { get; }

    public float? MainAxisExtent { get; }

    /// <summary>The layout of <paramref name="crossAxisCount"/> columns sharing <paramref name="crossAxisExtent"/>: what
    /// the spacings leave of the width, divided equally, and a tile's main-axis extent as stated or by the aspect ratio
    /// (Flutter's <c>getLayout</c>, the same in both of its delegates).</summary>
    public SliverGridLayout LayOut(int crossAxisCount, float crossAxisExtent)
    {
        var usable = Math.Max(0, crossAxisExtent - CrossAxisSpacing * (crossAxisCount - 1));
        var childCrossAxisExtent = usable / crossAxisCount;
        var childMainAxisExtent = MainAxisExtent ?? childCrossAxisExtent / ChildAspectRatio;
        return new SliverGridLayout(
            CrossAxisCount: crossAxisCount,
            MainAxisStride: childMainAxisExtent + MainAxisSpacing,
            CrossAxisStride: childCrossAxisExtent + CrossAxisSpacing,
            ChildMainAxisExtent: childMainAxisExtent,
            ChildCrossAxisExtent: childCrossAxisExtent);
    }
}
