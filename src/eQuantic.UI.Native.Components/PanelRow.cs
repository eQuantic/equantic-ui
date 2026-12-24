using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The row of an open list the keyboard is on (<see cref="Anchored.ActiveIndex"/>), laid out: what an editable
/// combobox says from its field (#1088) and what a list with more rows than room brings into view (#2696).
/// </summary>
/// <param name="Keeps">The position that keeps which row was last shown (<see cref="PanelRowState"/>): the layer's own,
/// which leaves the tree with the list, so a list opened again shows its row again.</param>
/// <param name="Index">Which row it is, counted as <see cref="Find(LayoutNode, int)"/> counts.</param>
/// <param name="Element">The row's position.</param>
/// <param name="Bounds">Where it is laid out.</param>
internal readonly record struct PanelRow(Element Keeps, int Index, Element Element, Rect Bounds)
{
    /// <summary>
    /// The item row numbered <paramref name="index"/> under <paramref name="layer"/>, counting the options and the menu
    /// items in tree order, as the web numbers the rows its active descendant names: never the one marked selected, which
    /// in a list of choices is the one picked. Null when no row has that number, or for -1, no row at all.
    /// </summary>
    public static LayoutNode? Find(LayoutNode layer, int index)
    {
        var seen = 0;
        return index < 0 ? null : Find(layer, index, ref seen);
    }

    private static LayoutNode? Find(LayoutNode node, int index, ref int seen)
    {
        if (node.Source is Pressable { Role: PressableRole.Option or PressableRole.MenuItem })
        {
            if (seen == index) return node;
            seen++;
        }
        foreach (var child in node)
            if (Find(child, index, ref seen) is { } row) return row;
        return null;
    }
}
