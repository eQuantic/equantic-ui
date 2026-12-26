using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// What the flexible space of a collapsing bar is asked for (Flutter's <c>FlexibleSpaceBar</c>, #1558): a background that
/// fills the bar and fades as it collapses, how that background moves meanwhile, and how large the bar's title is drawn
/// while the bar is expanded.
/// <para>
/// A parameter object <c>SliverAppBar</c> reads, and not a node: Flutter's reads what the bar is doing from an inherited
/// widget, which the web and the server cannot answer until #1395. It takes no title, because the bar has one,
/// <c>SliverAppBar.Title</c>, which moves into the toolbar as the bar collapses.
/// </para>
/// </summary>
[ToldByWhatItHolds]
public sealed class FlexibleSpaceBar
{
    /// <param name="background">What fills the bar behind its toolbar, a cover image by convention.</param>
    /// <param name="collapseMode">How the background moves while the bar collapses.</param>
    /// <param name="expandedTitleScale">How many times larger the title is drawn while the bar is expanded, shrinking to 1
    /// as it collapses.</param>
    /// <exception cref="ArgumentOutOfRangeException">A scale below one, or one that is not a finite number: a title
    /// that is drawn smaller expanded than collapsed would grow as the bar collapses (Flutter asserts the same).</exception>
    public FlexibleSpaceBar(VisualNode? background = null, CollapseMode collapseMode = CollapseMode.Parallax,
        float expandedTitleScale = 1.5f)
    {
        // Compared so that NaN, which is greater than nothing and less than nothing, is refused as well.
        if (!(expandedTitleScale >= 1) || float.IsInfinity(expandedTitleScale))
            throw new ArgumentOutOfRangeException(nameof(expandedTitleScale), expandedTitleScale,
                "The expanded title is drawn at one times its size or more, and shrinks to one as the bar collapses.");
        Background = background;
        CollapseMode = collapseMode;
        ExpandedTitleScale = expandedTitleScale;
    }

    public VisualNode? Background { get; }

    public CollapseMode CollapseMode { get; }

    public float ExpandedTitleScale { get; }
}
