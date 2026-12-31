using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// A part of a <see cref="CustomScrollView"/> that lays itself out along the view's axis and builds only what is in
/// view (Flutter's <c>RenderSliver</c>, #2065). The view hands each sliver its <see cref="SliverConstraints"/> in turn,
/// after the extents of those before it; the sliver answers its <see cref="SliverGeometry"/>, and builds a node that
/// spans its whole scroll extent, its children where they show and a spacer for the rest.
/// <para>
/// An app writes a sliver of its own by deriving from this class: it crosses to the browser as the catalog's do, and
/// runs on every target. The protocol runs in the view's build pass, where the catalog's windowed lists already run,
/// rather than in layout, which is the difference from Flutter the parity table states.
/// </para>
/// </summary>
[ToldByWhatItHolds]
public abstract class Sliver
{
    /// <summary>What tells this sliver from its siblings where the view keeps a box's measurement, which
    /// <see cref="SliverContext.At"/> reads: null for a sliver placed by its index, as every one but a box is.</summary>
    internal virtual string? PlaceKey => null;

    /// <summary>The extent this sliver occupies, the part of it in view, and the children it builds, for
    /// <paramref name="constraints"/> in the view <paramref name="context"/> describes. Called before <see cref="Build"/>,
    /// and on a scroll to learn whether its built range moved.</summary>
    /// <param name="constraints">Where the sliver stands in the view: geometric, and its own.</param>
    /// <param name="context">What the view is drawn in, the same for every sliver: the theme a bar's toolbar height is read
    /// from.</param>
    public abstract SliverGeometry Layout(SliverConstraints constraints, SliverContext context);

    /// <summary>The node this sliver writes for <paramref name="constraints"/>: its whole scroll extent along the axis,
    /// the children <see cref="Layout"/> said it builds where they stand, and a spacer for what it does not build.</summary>
    /// <param name="constraints">The constraints <see cref="Layout"/> was given.</param>
    /// <param name="context">The context <see cref="Layout"/> was given.</param>
    public abstract VisualNode Build(SliverConstraints constraints, SliverContext context);
}
