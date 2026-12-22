using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A header in a <see cref="CustomScrollView"/> that occupies <see cref="MaxExtent"/> along the axis and collapses to
/// <see cref="MinExtent"/> as the view scrolls (Flutter's <c>SliverPersistentHeader</c>, #1558). Pinned, it stays at the
/// viewport's start once collapsed, under the headers before it; not pinned, it collapses and then scrolls away with the
/// content. Its extents are the app's statement, as <see cref="SliverList"/>'s are, never a measured child.
/// <para>
/// There is no delegate and no builder of the shrink offset, where Flutter has both: the look of a header that collapses
/// is declared on its boxes as <see cref="BoxStyle.Collapsed"/> and followed by the realizers with nothing built again.
/// What the delegate gave Flutter besides, the two extents, are parameters here.
/// </para>
/// </summary>
public sealed class SliverPersistentHeader : Sliver
{
    /// <param name="child">The header's content, drawn at its full extent and collapsing by what its
    /// <see cref="BoxStyle.Collapsed"/> boxes declare.</param>
    /// <param name="maxExtent">The extent the header occupies along the axis.</param>
    /// <param name="minExtent">The extent it collapses to; <paramref name="maxExtent"/> when it is not given, a header
    /// that does not collapse.</param>
    /// <param name="pinned">Whether it stays at the viewport's start once collapsed.</param>
    /// <exception cref="ArgumentOutOfRangeException">An extent below zero, or a <paramref name="minExtent"/> above
    /// <paramref name="maxExtent"/>.</exception>
    public SliverPersistentHeader(VisualNode child, float maxExtent, float? minExtent = null, bool pinned = false)
    {
        // Compared so that NaN, which is greater than nothing and less than nothing, is refused as well.
        if (!(maxExtent >= 0))
            throw new ArgumentOutOfRangeException(nameof(maxExtent), maxExtent, "A header's extent is zero or more.");
        var min = minExtent ?? maxExtent;
        if (!(min >= 0))
            throw new ArgumentOutOfRangeException(nameof(minExtent), minExtent, "A header's extent is zero or more.");
        if (min > maxExtent)
            throw new ArgumentOutOfRangeException(nameof(minExtent), minExtent,
                "A header collapses to an extent no greater than the one it occupies: its minExtent is at most its maxExtent.");
        Child = child;
        MaxExtent = maxExtent;
        MinExtent = min;
        Pinned = pinned;
    }

    public VisualNode Child { get; }

    /// <summary>The extent the header occupies along the axis, and the scroll extent it answers.</summary>
    public float MaxExtent { get; }

    /// <summary>The extent the header collapses to, <see cref="MaxExtent"/> for one that does not collapse.</summary>
    public float MinExtent { get; }

    /// <summary>Whether the header stays at the viewport's start once it has collapsed, under the headers before it.</summary>
    public bool Pinned { get; }

    public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context) =>
        GeometryFor(MaxExtent, MinExtent, Pinned, constraints);

    public override VisualNode Build(SliverConstraints constraints, SliverContext context)
    {
        var geometry = Layout(constraints, context);
        if (geometry.LastBuilt < geometry.FirstBuilt) return Gap(MaxExtent);
        return Hold(new Box(Extent(MaxExtent), Child), MaxExtent, MinExtent, Pinned, constraints);
    }

    // The arithmetic of a header, kept here for every sliver that is one (SliverAppBar's is its header's): a sliver that
    // answers the header's geometry and writes the header's node answers what a header does.

    /// <summary>The geometry of a header of these extents laid out for <paramref name="constraints"/>.</summary>
    internal static SliverGeometry GeometryFor(float maxExtent, float minExtent, bool pinned, SliverConstraints constraints)
    {
        if (pinned)
        {
            // Built whenever its parent builds: a header that pins is the one thing in view that scrolling must never
            // take away, and one node costs nothing to keep.
            var paint = Math.Min(Math.Max(maxExtent - constraints.ScrollOffset, minExtent), constraints.RemainingPaintExtent);
            return new SliverGeometry(maxExtent, paint, 0, 0, minExtent);
        }
        var shown = Math.Clamp(maxExtent - constraints.ScrollOffset, 0, constraints.RemainingPaintExtent);
        // Out of the cache it builds nothing, and the view writes a spacer of its extent in its place.
        if (constraints.RemainingCacheExtent <= 0 || constraints.ScrollOffset - constraints.CacheExtent >= maxExtent)
            return new SliverGeometry(maxExtent, shown);
        return new SliverGeometry(maxExtent, shown, 0, 0);
    }

    /// <summary>What stands in the view's content for a header it does not build: a spacer of its extent.</summary>
    internal static VisualNode Gap(float maxExtent) => maxExtent > 0 ? Spacer.Fixed(maxExtent) : new Column();

    /// <summary><paramref name="held"/> as a header: a pinned node at the overlap it was given, collapsing by the
    /// difference of the extents, and in a box of exactly <paramref name="maxExtent"/> when it is not pinned.</summary>
    internal static VisualNode Hold(VisualNode held, float maxExtent, float minExtent, bool pinned, SliverConstraints constraints)
    {
        // Pinned at the overlap it was given, less what it collapses by: it scrolls away by that much first, and then
        // the last minExtent of it stays.
        var header = new Pinned(held, constraints.Overlap) { CollapseExtent = maxExtent - minExtent };
        if (pinned) return header;
        // A header that is not pinned is a pinned one in a box of exactly its extent: the box leaves it no room to move,
        // so it scrolls with the content while the realizers still publish how far it has collapsed from where it is
        // drawn. One node and one piece of arithmetic for both kinds of header.
        return new Box(Extent(maxExtent), header);
    }

    private static BoxStyle Extent(float maxExtent) => new() { Width = SizeValue.Fill, Height = SizeValue.Fixed(maxExtent) };
}
