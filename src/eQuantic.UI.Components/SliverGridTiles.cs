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
    public SliverGridTiles(Space mainAxisSpacing, Space crossAxisSpacing, float childAspectRatio, float? mainAxisExtent)
    {
        if (!(mainAxisSpacing.Value >= 0) || !float.IsFinite(mainAxisSpacing.Value))
            throw new ArgumentOutOfRangeException(nameof(mainAxisSpacing),
                "The spacing between two rows is a finite number of points, zero or more.");
        if (!(crossAxisSpacing.Value >= 0) || !float.IsFinite(crossAxisSpacing.Value))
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

    public Space MainAxisSpacing { get; }

    public Space CrossAxisSpacing { get; }

    public float ChildAspectRatio { get; }

    public float? MainAxisExtent { get; }

    /// <summary>The layout of <paramref name="crossAxisCount"/> columns sharing <paramref name="crossAxisExtent"/>: what
    /// the spacings leave of the width, divided equally, and a tile's main-axis extent as stated or by the aspect ratio
    /// (Flutter's <c>getLayout</c>, the same in both of its delegates). A spacing is resolved here, against the theme the
    /// view builds in.</summary>
    public SliverGridLayout LayOut(int crossAxisCount, float crossAxisExtent, SliverContext context)
    {
        var betweenRows = context.Theme.Spacing.Resolve(MainAxisSpacing);
        var betweenColumns = context.Theme.Spacing.Resolve(CrossAxisSpacing);
        var usable = Math.Max(0, crossAxisExtent - betweenColumns * (crossAxisCount - 1));
        var childCrossAxisExtent = usable / crossAxisCount;
        var childMainAxisExtent = MainAxisExtent ?? childCrossAxisExtent / ChildAspectRatio;
        return new SliverGridLayout(
            CrossAxisCount: crossAxisCount,
            MainAxisStride: childMainAxisExtent + betweenRows,
            CrossAxisStride: childCrossAxisExtent + betweenColumns,
            ChildMainAxisExtent: childMainAxisExtent,
            ChildCrossAxisExtent: childCrossAxisExtent);
    }
}
