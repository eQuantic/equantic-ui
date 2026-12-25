using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// How a <see cref="SliverGrid"/> lays its tiles out (Flutter's <c>SliverGridDelegate</c>, #2066): asked for a
/// <see cref="SliverGridLayout"/> by the constraints the grid is handed, the cross-axis extent among them, each time the
/// grid lays out. The catalog's two are <see cref="SliverGridDelegateWithFixedCrossAxisCount"/> and
/// <see cref="SliverGridDelegateWithMaxCrossAxisExtent"/>; an app derives one of its own to count its columns another way
/// (by a breakpoint of the width, say), and it runs on every target as theirs do.
/// </summary>
[ToldByWhatItHolds]
public abstract class SliverGridDelegate
{
    /// <summary>The layout of the grid's tiles for <paramref name="constraints"/>.</summary>
    /// <param name="constraints">Where the grid stands in its view, with the extent across the axis it lays its columns
    /// in.</param>
    /// <param name="context">What the view is drawn in: the theme a spacing of a theme's step would be read from.</param>
    public abstract SliverGridLayout GetLayout(SliverConstraints constraints, SliverContext context);
}
