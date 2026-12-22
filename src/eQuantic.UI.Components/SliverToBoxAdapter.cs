using System;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A box in a <see cref="CustomScrollView"/> or a <see cref="SliverMainAxisGroup"/> (Flutter's
/// <c>SliverToBoxAdapter</c>, #2067): its child across the whole width of the view and as tall as its content, with no
/// number asked for. The height is measured where the box stands, the slivers after it are laid out from it, and again
/// whenever it changes: an image that loads, a disclosure that opens, a window made narrower. When it changes above the
/// view's offset, the view moves its offset with it, so what is being read stays put.
/// <para>
/// A box never measured counts as 0: the first build, and the page a server sends, hold the box whole and window the
/// slivers after it as if it were not there. The box is built whenever its parent builds, wherever the view has scrolled
/// to, so what it holds (typed text, a playing video) survives the scroll. A list of many items is a
/// <see cref="SliverList"/>, which builds only the items in view.
/// </para>
/// </summary>
public sealed class SliverToBoxAdapter : Sliver
{
    /// <param name="child">The box. Its <see cref="VisualNode.Key"/> is what keeps its measurement and its state when the
    /// slivers around it are inserted or removed.</param>
    public SliverToBoxAdapter(VisualNode child)
    {
        Child = child;
    }

    public VisualNode Child { get; }

    internal override string? PlaceKey => SliverExtents.KeyOf(Child);

    public override SliverGeometry Layout(SliverConstraints constraints, SliverContext context)
    {
        var extent = context.MeasuredExtent(constraints);
        var paint = Math.Clamp(extent - constraints.ScrollOffset, 0, constraints.RemainingPaintExtent);
        return new SliverGeometry(extent, paint, 0, 0);
    }

    public override VisualNode Build(SliverConstraints constraints, SliverContext context)
    {
        // A column of the view's width, which stretches the box across it as it stretches any child.
        var column = new Column { Width = SizeValue.Fill, Key = Child.Key };
        column.Add(Child);
        return context.Measure(column);
    }
}
