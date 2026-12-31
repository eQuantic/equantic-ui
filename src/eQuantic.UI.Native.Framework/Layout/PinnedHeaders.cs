using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>
/// What the <see cref="Pinned"/> headers of a scroll view cover of it once they are pinned, for a node the view is about to
/// bring to its start (#676). A header that sticks covers what comes after it in its own section and nothing else, and a
/// floating one is fixed to the window, over whatever stands there.
/// </summary>
internal static class PinnedHeaders
{
    /// <summary>
    /// How much of the top of the view at <paramref name="view"/> is covered over <paramref name="node"/>, which the view shows
    /// from <paramref name="start"/> to <paramref name="end"/> across, counted from its own edge: the lowest end a header
    /// written before the node has once pinned, among the sections that hold both and the headers that stand over it. Walked up
    /// from the node, and what is pinned in a scroll view between the two moves with that view and covers nothing of this one.
    /// </summary>
    public static float Over(LayoutNode node, Element view, float start, float end)
    {
        var scroller = node.Parent;
        while (scroller is not null && !(scroller.Source is ScrollView && ReferenceEquals(scroller.Element, view)))
            scroller = scroller.Parent;
        if (scroller is null) return 0;
        var (left, right) = (scroller.Bounds.X + start, scroller.Bounds.X + end);
        var covered = 0f;
        var at = node;
        for (var parent = at.Parent; parent is not null; at = parent, parent = parent.Parent)
        {
            foreach (var child in parent)
            {
                if (ReferenceEquals(child, at)) break;
                covered = MathF.Max(covered, EndOf(child, left, right));
            }

            if (parent.Source is not ScrollView) continue;
            if (ReferenceEquals(parent, scroller)) return covered;
            covered = 0;
        }

        return 0;
    }

    /// <summary>
    /// The header pinned in the view at <paramref name="view"/> that <paramref name="node"/> stands in, itself included, or
    /// null: the view moves the node no further than the header. From the view's own top, where the header stands
    /// (<c>Top</c>), where it pins (<c>Line</c>), and where the end of its section leaves it no room to (<c>Last</c>).
    /// </summary>
    public static (float Top, float Line, float Last)? Holding(LayoutNode node, Element view)
    {
        LayoutNode? header = null;
        for (var at = node; at is not null; at = at.Parent)
        {
            if (at.Source is ScrollView)
            {
                if (ReferenceEquals(at.Element, view))
                    return header is { Source: Pinned pinned }
                        ? (header.Bounds.Y - at.Bounds.Y, header.Distance - pinned.CollapseExtent,
                            EndOfSection(header) - header.Bounds.Height - at.Bounds.Y)
                        : null;
                header = null;
            }
            else if (at.Source is Pinned { Float: false }) header = at;
        }

        return null;
    }

    /// <summary>Where the box a header stays inside ends: the nearest around it that draws one.</summary>
    private static float EndOfSection(LayoutNode header)
    {
        var section = header.Parent!;
        while (section.Parent is { } around && MeasureVisitor.DrawsNoBox(section)) section = around;
        return section.Bounds.Y + section.Bounds.Height;
    }

    /// <summary>The floating header <paramref name="node"/> stands in, itself included, or null: it is fixed to the window, so
    /// no view around it moves the node.</summary>
    public static LayoutNode? FloatingAround(LayoutNode node)
    {
        for (var at = node; at is not null; at = at.Parent)
            if (at.Source is Pinned { Float: true }) return at;
        return null;
    }

    /// <summary>The lowest end, from the window's top, of the headers that float over <paramref name="node"/>: those of the
    /// tree that holds it, a layer's own or the page's, or of the floating header it stands in.</summary>
    public static float FloatingOver(LayoutNode node)
    {
        var over = FloatingAround(node);
        if (over is null)
        {
            over = node;
            while (over.Parent is { } parent) over = parent;
        }

        var end = 0f;
        foreach (var child in over) end = MathF.Max(end, FloatingIn(child));
        return end;
    }

    /// <summary>Where the headers of <paramref name="node"/> that belong to the section around it and stand over what runs from
    /// <paramref name="left"/> to <paramref name="right"/> end once pinned: its own where it is one, and those a node that draws
    /// no box holds, which stick in the section above it.</summary>
    private static float EndOf(LayoutNode node, float left, float right)
    {
        if (node.Source is Pinned { Float: false } pinned)
            return ScrollReveal.StandsOver(node.Bounds.X, node.Bounds.X + node.Bounds.Width, left, right)
                ? node.Distance - pinned.CollapseExtent + node.Bounds.Height
                : 0;
        if (!MeasureVisitor.DrawsNoBox(node)) return 0;
        var end = 0f;
        foreach (var child in node) end = MathF.Max(end, EndOf(child, left, right));
        return end;
    }

    private static float FloatingIn(LayoutNode at)
    {
        if (at.Source is Pinned { Float: true }) return at.Bounds.Y + at.Bounds.Height;
        var end = 0f;
        foreach (var child in at) end = MathF.Max(end, FloatingIn(child));
        return end;
    }
}
