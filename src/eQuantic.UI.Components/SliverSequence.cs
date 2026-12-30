using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// Slivers laid out along an axis, one after the other: the loop <see cref="CustomScrollView"/> runs over its slivers and
/// <see cref="SliverMainAxisGroup"/> over its own, written once. Each sliver is handed its constraints after the extents
/// of those before it, the <see cref="SliverConstraints.Overlap"/> of the pinned headers before it, the
/// <see cref="SliverConstraints.CrossAxisExtent"/> it was itself handed, which no sliver along the axis changes, and the
/// context of its place (<see cref="SliverContext.At"/>).
/// <para>
/// The view is the sequence's outermost parent: it hands the loop the viewport as the constraints of a sliver that
/// starts at the viewport's top. A group is handed the constraints its own parent computed, and what it hands each of its
/// slivers is computed from those by the same arithmetic, so a sliver is laid out the same whether it stands in the view
/// or in a group in it.
/// </para>
/// </summary>
[ToldByWhatItHolds]
internal sealed class SliverSequence
{
    public SliverSequence(IReadOnlyList<Sliver> slivers)
    {
        Slivers = slivers;
    }

    public IReadOnlyList<Sliver> Slivers { get; }

    /// <summary>Each sliver's constraints and geometry within <paramref name="within"/>, in order, each placed after the
    /// extents of those before it.</summary>
    public List<(SliverConstraints Constraints, SliverGeometry Geometry)> LayOut(SliverConstraints within, SliverContext context)
    {
        var laid = new List<(SliverConstraints, SliverGeometry)>();
        var start = 0f;
        var overlap = within.Overlap;
        for (var i = 0; i < Slivers.Count; i++)
        {
            var sliver = Slivers[i];
            // How far below the start of what holds the sliver it begins: what it has left of the viewport, and of
            // the cache beyond the viewport's far edge, is what remains past that gap.
            var gap = Math.Max(0, start - within.ScrollOffset);
            var constraints = new SliverConstraints(
                ScrollOffset: Math.Max(0, within.ScrollOffset - start),
                Overlap: overlap,
                RemainingPaintExtent: Math.Max(0, within.RemainingPaintExtent - gap),
                RemainingCacheExtent: Math.Max(0, within.RemainingCacheExtent - gap),
                ViewportExtent: within.ViewportExtent,
                CacheExtent: within.CacheExtent,
                CrossAxisExtent: within.CrossAxisExtent);
            var geometry = sliver.Layout(constraints, context.At(i, sliver));
            laid.Add((constraints, geometry));
            start += geometry.ScrollExtent;
            // A pinned header keeps its minimum over the viewport's start, so the next one pins under it.
            overlap += geometry.MaxScrollObstructionExtent;
        }
        return laid;
    }

    /// <summary>What the slivers build, stacked along the axis in order, each as it laid out.</summary>
    public Column Build(List<(SliverConstraints Constraints, SliverGeometry Geometry)> laid, SliverContext context)
    {
        var stacked = Holder();
        for (var i = 0; i < Slivers.Count; i++)
            stacked.Add(Slivers[i].Build(laid[i].Constraints, context.At(i, Slivers[i])));
        return stacked;
    }

    /// <summary>The column that holds what slivers build along the axis, a group's and a scroll view's alike: a header is
    /// held by the node that holds it, so a header always has one.</summary>
    public static Column Holder() => new Column { Width = SizeValue.Fill };
}
