using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A grid of as many columns as keep each tile no wider than <see cref="MaxCrossAxisExtent"/> (Flutter's
/// <c>SliverGridDelegateWithMaxCrossAxisExtent</c>, #2066): the fewest such columns, at least one, sharing the view's
/// width as <see cref="SliverGridDelegateWithFixedCrossAxisCount"/>'s do. A tile is <see cref="MainAxisExtent"/> along the
/// axis when one is given, and its width over <see cref="ChildAspectRatio"/> otherwise. The defaults are Flutter's: no
/// spacing, and square tiles.
/// <para>
/// The maximum is a maximum with spacing too, which is one number apart from Flutter: <c>n</c> tiles and <c>n − 1</c>
/// spacings fill the width <c>W</c> with tiles of <c>(W − (n − 1)s) / n</c>, which is no wider than <c>M</c> exactly when
/// <c>n ≥ (W + s) / (M + s)</c>. Flutter counts <c>ceil(W / (M + s))</c>, and in the last spacing below each multiple
/// of <c>M + s</c>, the multiple included, draws tiles wider than the maximum its name states: at 630 points, a maximum
/// of 200 and a spacing of 10, three of 203.33 where this draws four of 150.
/// </para>
/// </summary>
public sealed class SliverGridDelegateWithMaxCrossAxisExtent : SliverGridDelegate
{
    private readonly SliverGridTiles _tiles;

    /// <param name="maxCrossAxisExtent">The widest a tile may be, above zero.</param>
    /// <param name="mainAxisSpacing">The space between two rows: a step of the theme's scale, or a number of points.</param>
    /// <param name="crossAxisSpacing">The space between two columns, stated as the rows' is.</param>
    /// <param name="childAspectRatio">A tile's cross-axis extent over its main-axis extent, above zero.</param>
    /// <param name="mainAxisExtent">Every tile's extent along the axis, which wins over the aspect ratio when given.</param>
    public SliverGridDelegateWithMaxCrossAxisExtent(float maxCrossAxisExtent, Space mainAxisSpacing = default,
        Space crossAxisSpacing = default, float childAspectRatio = 1, float? mainAxisExtent = null)
    {
        if (!(maxCrossAxisExtent > 0))
            throw new ArgumentOutOfRangeException(nameof(maxCrossAxisExtent), "The widest a tile may be is above zero.");
        MaxCrossAxisExtent = maxCrossAxisExtent;
        _tiles = new SliverGridTiles(mainAxisSpacing, crossAxisSpacing, childAspectRatio, mainAxisExtent);
    }

    public float MaxCrossAxisExtent { get; }

    public Space MainAxisSpacing => _tiles.MainAxisSpacing;

    public Space CrossAxisSpacing => _tiles.CrossAxisSpacing;

    public float ChildAspectRatio => _tiles.ChildAspectRatio;

    public float? MainAxisExtent => _tiles.MainAxisExtent;

    public override SliverGridLayout GetLayout(SliverConstraints constraints, SliverContext context)
    {
        var spacing = context.Theme.Spacing.Resolve(CrossAxisSpacing);
        var count = Math.Max(1, (int)MathF.Ceiling((constraints.CrossAxisExtent + spacing) / (MaxCrossAxisExtent + spacing)));
        return _tiles.LayOut(count, constraints.CrossAxisExtent, context);
    }
}
