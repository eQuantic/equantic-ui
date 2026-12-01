namespace eQuantic.UI.Components;

/// <summary>
/// What a <see cref="Sliver"/> receives from its scroll view, in points along the scroll axis (Flutter's
/// <c>SliverConstraints</c>, #2065): how far the view has scrolled past the sliver's start, zero while the sliver still
/// starts below the viewport's top; how much of the viewport remains to paint from where the sliver appears; the
/// viewport's whole extent; and how far beyond each edge the view keeps content built, so a scroll shows content
/// rather than a blank margin while the next window builds.
/// </summary>
public sealed record SliverConstraints(float ScrollOffset, float RemainingPaintExtent, float ViewportExtent, float CacheExtent);
