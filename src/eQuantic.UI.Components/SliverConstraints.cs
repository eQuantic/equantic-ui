namespace eQuantic.UI.Components;

/// <summary>
/// What a <see cref="Sliver"/> receives from its scroll view, in points along the scroll axis (Flutter's
/// <c>SliverConstraints</c>, #2065): how far the view has scrolled past the sliver's start, zero while the sliver still
/// starts below the viewport's top; how much of the viewport remains to paint from where the sliver appears; how much
/// of the viewport and of the cache beyond its far edge remains from there, which is zero for a sliver that starts past
/// the cache; the viewport's whole extent; and how far beyond each edge the view keeps content built, so a scroll shows
/// content rather than a blank margin while the next window builds.
/// <para>
/// <see cref="RemainingCacheExtent"/> is Flutter's <c>remainingCacheExtent</c>, measured here from
/// <see cref="ScrollOffset"/> rather than from the cache's origin: a sliver builds from <see cref="ScrollOffset"/> less
/// <see cref="CacheExtent"/> to <see cref="ScrollOffset"/> plus <see cref="RemainingCacheExtent"/>.
/// </para>
/// </summary>
public sealed record SliverConstraints(
    float ScrollOffset,
    float RemainingPaintExtent,
    float RemainingCacheExtent,
    float ViewportExtent,
    float CacheExtent);
