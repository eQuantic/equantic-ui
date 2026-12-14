namespace eQuantic.UI.Components;

/// <summary>
/// What a <see cref="Sliver"/> answers for its <see cref="SliverConstraints"/> (Flutter's <c>SliverGeometry</c>, #2065):
/// the extent it occupies along the scroll axis, the part of it in view, and the range of its children it builds, from
/// <see cref="FirstBuilt"/> to <see cref="LastBuilt"/>, an empty range when it builds none. The range is ours: a scroll
/// that moves no sliver's range builds nothing, as the view builds in its build pass rather than in layout.
/// </summary>
public sealed record SliverGeometry(float ScrollExtent, float PaintExtent, int FirstBuilt = 0, int LastBuilt = -1);
