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
    /// How much of the top of the view at <paramref name="view"/> is covered over <paramref name="node"/>: the lowest end a
    /// header written before the node has once pinned, among the sections that hold both. Walked up from the node, and what
    /// is pinned in a scroll view between the two moves with that view and covers nothing of this one.
    /// </summary>
    public static float Over(LayoutNode node, Element view)
    {
        var covered = 0f;
        var at = node;
        for (var parent = at.Parent; parent is not null; at = parent, parent = parent.Parent)
        {
            foreach (var child in parent)
            {
                if (ReferenceEquals(child, at)) break;
                covered = MathF.Max(covered, EndOf(child));
            }

            if (parent.Source is not ScrollView) continue;
            if (ReferenceEquals(parent.Element, view)) return covered;
            covered = 0;
        }

        return 0;
    }

    /// <summary>The lowest end, from the window's top, of the floating headers in the tree that holds
    /// <paramref name="node"/>, a layer's own or the page's.</summary>
    public static float FloatingOver(LayoutNode node)
    {
        var root = node;
        while (root.Parent is { } parent) root = parent;
        return FloatingIn(root, node);
    }

    /// <summary>Where the headers of <paramref name="node"/> that belong to the section around it end once pinned: its own
    /// where it is one, and those a node that draws no box holds, which stick in the section above it.</summary>
    private static float EndOf(LayoutNode node)
    {
        if (node.Source is Pinned { Float: false } pinned)
            return pinned.Offset - pinned.CollapseExtent + node.Bounds.Height;
        if (!MeasureVisitor.DrawsNoBox(node)) return 0;
        var end = 0f;
        foreach (var child in node) end = MathF.Max(end, EndOf(child));
        return end;
    }

    private static float FloatingIn(LayoutNode at, LayoutNode node)
    {
        // What stands inside a header is not covered by it.
        var end = at.Source is Pinned { Float: true } && !Holds(at, node) ? at.Bounds.Y + at.Bounds.Height : 0f;
        foreach (var child in at) end = MathF.Max(end, FloatingIn(child, node));
        return end;
    }

    private static bool Holds(LayoutNode header, LayoutNode node)
    {
        for (var at = node; at is not null; at = at.Parent)
            if (ReferenceEquals(at, header)) return true;
        return false;
    }
}
