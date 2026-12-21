namespace eQuantic.UI.Components;

/// <summary>
/// What a <see cref="Sliver"/> receives from its scroll view, in points along the scroll axis (Flutter's
/// <c>SliverConstraints</c>, #2065): how far the view has scrolled past the sliver's start, zero while the sliver still
/// starts below the viewport's top; how much of the viewport's start the pinned headers before it keep covered; how
/// much of the viewport remains to paint from where the sliver appears; how much of the viewport and of the cache
/// beyond its far edge remains from there, which is zero for a sliver that starts past the cache; the viewport's whole
/// extent; and how far beyond each edge the view keeps content built, so a scroll shows content rather than a blank
/// margin while the next window builds.
/// <para>
/// <see cref="Overlap"/> is Flutter's <c>overlap</c>, in the sense it has for a pinned header: the sum of the
/// <see cref="SliverGeometry.MaxScrollObstructionExtent"/> the slivers before this one answered in the same parent, and
/// the overlap of that parent. It is constant for a configuration of slivers, so it moves no built range, and a header
/// that pins at it stays under the ones before it.
/// </para>
/// <para>
/// <see cref="RemainingCacheExtent"/> is Flutter's <c>remainingCacheExtent</c>, measured here from
/// <see cref="ScrollOffset"/> rather than from the cache's origin: a sliver builds from <see cref="ScrollOffset"/> less
/// <see cref="CacheExtent"/> to <see cref="ScrollOffset"/> plus <see cref="RemainingCacheExtent"/>.
/// </para>
/// </summary>
public sealed record SliverConstraints(
    float ScrollOffset,
    float Overlap,
    float RemainingPaintExtent,
    float RemainingCacheExtent,
    float ViewportExtent,
    float CacheExtent);
