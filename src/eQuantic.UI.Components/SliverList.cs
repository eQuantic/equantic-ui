using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A list of <see cref="Count"/> items in a <see cref="CustomScrollView"/>, building only the items in view and the
/// view's overscan around them (Flutter's <c>SliverList</c>, #2065). Each item's extent is the app's statement: one
/// <see cref="ItemExtent"/> for all, or an <see cref="ItemExtentBuilder"/> answering it by index (Flutter's
/// <c>itemExtentBuilder</c>). The window is found by arithmetic over those extents, never by measuring a child.
/// </summary>
public sealed class SliverList : Sliver
{
    /// <summary>The extents' running sums, item <c>i</c> starting at <c>_starts[i]</c>, kept once for an extent
    /// builder: the first item in view is then a search, and the scroll extent the last sum.</summary>
    private float[]? _starts;

    /// <param name="count">How many items the list holds.</param>
    /// <param name="itemBuilder">Builds the item at an index, asked only for the items in view.</param>
    /// <param name="itemExtent">Every item's extent along the axis, when they share one.</param>
    /// <param name="itemExtentBuilder">The extent of the item at an index, when each states its own.</param>
    public SliverList(int count, Func<int, VisualNode> itemBuilder, float itemExtent = 0,
        Func<int, float>? itemExtentBuilder = null)
    {
        if (count < 0)
            throw new ArgumentOutOfRangeException(nameof(count), "A list holds no fewer than no items.");
        if ((itemExtent > 0) == (itemExtentBuilder is not null))
            throw new ArgumentException(
                "A SliverList takes its items' extent once: an itemExtent for all of them, or an itemExtentBuilder for "
                + "each, and not both.", nameof(itemExtent));
        Count = count;
        ItemBuilder = itemBuilder;
        ItemExtent = itemExtent;
        ItemExtentBuilder = itemExtentBuilder;
    }

    public int Count { get; }

    public Func<int, VisualNode> ItemBuilder { get; }

    /// <summary>Every item's extent, or zero when <see cref="ItemExtentBuilder"/> answers each.</summary>
    public float ItemExtent { get; }

    /// <summary>Each item's extent by index, or null when <see cref="ItemExtent"/> holds for all.</summary>
    public Func<int, float>? ItemExtentBuilder { get; }

    public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context)
    {
        var extent = StartOf(Count);
        var paint = Math.Clamp(extent - constraints.ScrollOffset, 0, constraints.RemainingPaintExtent);
        if (Count == 0) return new SliverGeometry(0, 0);
        // What is in view, widened by the cache before it and by the cache that remains after it, and nothing when the
        // list starts past the cache or ended before it.
        var from = constraints.ScrollOffset - constraints.CacheExtent;
        var to = constraints.ScrollOffset + constraints.RemainingCacheExtent;
        if (constraints.RemainingCacheExtent <= 0 || from >= extent)
            return new SliverGeometry(extent, paint);
        return new SliverGeometry(extent, paint, IndexAt(Math.Max(0, from)), IndexAt(Math.Min(extent, to) - 0.001f));
    }

    public override VisualNode Build(SliverConstraints constraints, SliverContext context)
    {
        var geometry = Layout(constraints, context);
        var items = new Column { Width = SizeValue.Fill };
        if (geometry.LastBuilt < geometry.FirstBuilt)
        {
            // Nothing in view: the whole extent is a spacer, so the view's content keeps its true extent.
            if (geometry.ScrollExtent > 0) items.Add(Spacer.Fixed(geometry.ScrollExtent));
            return items;
        }
        var before = StartOf(geometry.FirstBuilt);
        if (before > 0) items.Add(Spacer.Fixed(before));
        for (var i = geometry.FirstBuilt; i <= geometry.LastBuilt; i++)
            items.Add(ItemBuilder(i));
        var after = geometry.ScrollExtent - StartOf(geometry.LastBuilt + 1);
        if (after > 0) items.Add(Spacer.Fixed(after));
        return items;
    }

    /// <summary>Where the item at <paramref name="index"/> starts, and the list's extent at <see cref="Count"/>.</summary>
    private float StartOf(int index)
    {
        if (ItemExtentBuilder is null) return index * ItemExtent;
        return Starts()[index];
    }

    /// <summary>The item that holds the point <paramref name="offset"/> along the axis.</summary>
    private int IndexAt(float offset)
    {
        if (ItemExtentBuilder is null) return Math.Min(Count - 1, (int)MathF.Floor(offset / ItemExtent));
        var starts = Starts();
        // The last item starting at or before the offset.
        var low = 0;
        var high = Count - 1;
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (starts[middle] <= offset) low = middle;
            else high = middle - 1;
        }
        return low;
    }

    private float[] Starts()
    {
        if (_starts is not null) return _starts;
        var starts = new float[Count + 1];
        for (var i = 0; i < Count; i++) starts[i + 1] = starts[i] + Math.Max(0, ItemExtentBuilder!(i));
        _starts = starts;
        return starts;
    }
}
