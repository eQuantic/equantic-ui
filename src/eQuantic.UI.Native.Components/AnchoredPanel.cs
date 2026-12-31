using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// An open anchored panel waiting for its layer to be laid out, which is when its size is known: what
/// <see cref="Anchored"/> asked for, and the box it hangs from. <see cref="In"/> puts it in the window by the rule both
/// targets share (<see cref="PanelPlacement"/>, #1933, #2696).
/// </summary>
/// <param name="Panel">The panel itself, never the node that places it, which for a centred placement is a row twice as
/// wide as the anchor's centre.</param>
/// <param name="Place">The node that places it in the layer. It keeps nothing of its own, so its position keeps how far
/// the panel is scrolled.</param>
/// <param name="Anchor">The anchor's box in the window.</param>
/// <param name="At">How far down the anchor the panel hangs from, for one at a point of it (<see cref="Anchored.At"/>),
/// or null for one along an edge.</param>
/// <param name="Above">Whether its placement names the side over the anchor.</param>
/// <param name="Gap">The distance it keeps from the anchor.</param>
/// <param name="Lists">Whether it is a menu or a listbox, whose rows the keyboard walks from the anchor.</param>
/// <param name="Active">The row the keyboard is on (<see cref="Anchored.ActiveIndex"/>), or -1.</param>
internal sealed record AnchoredPanel(VisualNode Panel, Positioned Place, Rect Anchor, float? At, bool Above, float Gap,
    bool Lists, int Active)
{
    /// <summary>What <paramref name="anchored"/> asks for, shown as <paramref name="panel"/> in
    /// <paramref name="place"/> and hung <paramref name="gap"/> dp from <paramref name="anchor"/>.</summary>
    public static AnchoredPanel Of(Anchored anchored, VisualNode panel, Positioned place, Rect anchor, float gap) => new(panel, place,
        anchor, anchored.At?.Y,
        anchored.At is null
            && anchored.Placement is AnchorPlacement.TopStart or AnchorPlacement.TopEnd or AnchorPlacement.TopCenter,
        gap, anchored.PanelRole is AnchorPanelRole.Menu or AnchorPanelRole.Listbox, anchored.ActiveIndex);

    /// <summary>
    /// Puts the panel laid out in <paramref name="layer"/> where it stands in a window <paramref name="width"/> by
    /// <paramref name="height"/>, cut to the room it has there: its own box keeps its border and its corners and scrolls
    /// what it holds, as the web's does, and a panel with no box of its own scrolls whole. Null when the layer laid no
    /// panel out.
    /// </summary>
    public PlacedPanel? In(LayoutNode layer, float width, float height)
    {
        if (LaidOut(layer, Panel) is not { } panel || LaidOut(layer, Place) is not { Element: { } keeps } place) return null;
        var b = panel.Bounds;
        var (over, under) = At is { } at ? PanelPlacement.Edges(Anchor.Height, at) : (0, Anchor.Height);
        var (top, room) = PanelPlacement.Down(Anchor.Y + over, Anchor.Y + under, Above, Gap, b.Height, height);
        panel.Offset(PanelPlacement.Across(b.X, b.Width, width) - b.X, top - b.Y);

        var shown = panel.Bounds with { Height = room };
        ScrollRegion? scroll = null;
        if (b.Height - room is > 0 and var range)
        {
            var offset = Math.Clamp(ScrollClock.OffsetOf(keeps) ?? 0, 0, range);
            ScrollClock.Settle(keeps, offset, range);
            Cut(panel, place, shown, range, offset);
            scroll = new ScrollRegion(shown, keeps, range, ScrollAxis.Vertical) { Drawn = offset };
        }
        var row = PanelRow.Find(panel, Lists ? Active : -1);
        return new PlacedPanel(panel, shown, scroll,
            row?.Element is { } rowAt && layer.Element is { } layerAt ? new PanelRow(layerAt, Active, rowAt, row.Bounds) : null);
    }

    /// <summary>
    /// Shows <paramref name="panel"/> through <paramref name="room"/>. The box that draws it is the panel, or what the
    /// component that is the panel builds, with nothing around it but nodes its own size: it is cut, and so are they. With
    /// no such box, the node that places the panel shows it through.
    /// </summary>
    private static void Cut(LayoutNode panel, LayoutNode place, Rect room, float range, float offset)
    {
        var box = panel;
        while (box.Source is not Box)
        {
            if (box.Children.Count != 1 || box.Children[0].Bounds != box.Bounds)
            {
                place.ShowThrough(room, range, offset);
                return;
            }
            box = box.Children[0];
        }
        for (var around = panel; !ReferenceEquals(around, box); around = around.Children[0]) around.ShowThrough(room, 0, 0);
        box.ShowThrough(room, range, offset);
    }

    /// <summary>The laid-out node of <paramref name="source"/> in <paramref name="node"/>'s tree, or null.</summary>
    private static LayoutNode? LaidOut(LayoutNode node, VisualNode source)
    {
        if (ReferenceEquals(node.Source, source)) return node;
        foreach (var child in node)
            if (LaidOut(child, source) is { } found) return found;
        return null;
    }
}
