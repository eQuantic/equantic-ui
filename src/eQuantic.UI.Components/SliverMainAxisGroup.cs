using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// Slivers laid out as one section of a <see cref="CustomScrollView"/> (Flutter's <c>SliverMainAxisGroup</c>, #1558): a
/// <see cref="SliverPersistentHeader"/> that pins in it stays above the group's own slivers and is pushed off when the
/// group ends, as a grouped list's section letters are. Its extent is the sum of its slivers', each laid out after those
/// before it from the group's start, and it builds nothing while it lies wholly before or past the view's cache, so a
/// long list of sections costs the ones in reach.
/// <para>
/// It answers no <see cref="SliverGeometry.MaxScrollObstructionExtent"/>: a header pinned in it lets go at its end, so
/// it keeps nothing over the slivers after it. The geometries of its slivers go out as
/// <see cref="SliverGeometry.Inner"/>, so the view builds again when a list inside it moves its window.
/// </para>
/// </summary>
public sealed class SliverMainAxisGroup : Sliver
{
    private readonly SliverSequence _sequence;

    public SliverMainAxisGroup(IReadOnlyList<Sliver> slivers)
    {
        Slivers = slivers;
        _sequence = new SliverSequence(slivers);
    }

    public IReadOnlyList<Sliver> Slivers { get; }

    public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context) =>
        Describe(_sequence.LayOut(constraints, context), constraints);

    public override VisualNode Build(SliverConstraints constraints, SliverContext context)
    {
        var laid = _sequence.LayOut(constraints, context);
        var geometry = Describe(laid, constraints);
        // Always a column of the group's whole extent, even for one sliver: it is what a header pinned in the group is
        // released by, so a group that shared its parent's would let its header go at the wrong end.
        if (geometry.LastBuilt < geometry.FirstBuilt)
        {
            var spacer = new Column { Width = SizeValue.Fill };
            if (geometry.ScrollExtent > 0) spacer.Add(Spacer.Fixed(geometry.ScrollExtent));
            return spacer;
        }
        return _sequence.Build(laid, context);
    }

    private static SliverGeometry Describe(List<(SliverConstraints Constraints, SliverGeometry Geometry)> laid,
        SliverConstraints constraints)
    {
        var extent = 0f;
        var inner = new List<SliverGeometry>();
        foreach (var sliver in laid)
        {
            extent += sliver.Geometry.ScrollExtent;
            inner.Add(sliver.Geometry);
        }
        var paint = Math.Clamp(extent - constraints.ScrollOffset, 0, constraints.RemainingPaintExtent);
        // Nothing in view, and nothing in the cache before it or after it: the group builds none of its slivers.
        if (constraints.RemainingCacheExtent <= 0 || constraints.ScrollOffset - constraints.CacheExtent >= extent)
            return new SliverGeometry(extent, paint);
        return new SliverGeometry(extent, paint, 0, 0, Inner: inner);
    }
}
