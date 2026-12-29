using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// An item the host is carrying, or may carry, between the lists of a group (#1537): the Photon half of what
/// the browser's <c>dom/sortable.ts</c> does, with the same arithmetic (<see cref="SortPlacement"/>).
/// What every carry keeps, the press, the pointer, the lift and the lean, is <see cref="CarryGesture"/>'s; a keyboard's
/// carry moves a place at a time.
/// </summary>
internal sealed class SortGesture(Element item, SortableItem itemNode, Element source, Sortable sourceNode)
    : CarryGesture(item, source)
{
    /// <summary>The item's node.</summary>
    public SortableItem ItemNode { get; } = itemNode;

    /// <summary>The node of the list it comes from.</summary>
    public Sortable SourceNode { get; } = sourceNode;

    /// <inheritdoc/>
    public override bool Takes(SortRegion region) => region.Node is Sortable { Enabled: true } list
        && (SourceNode.Group.Length == 0 ? ReferenceEquals(region.Element, Source) : list.Group == SourceNode.Group);

    /// <summary>Where it would land now: the list, its node and the drop that list would report.</summary>
    public (Element List, Sortable Node, SortDrop Drop)? Landing { get; set; }

    /// <summary>The last spot a pointer offered a list's guard, the ids of the items around it (rows that open above
    /// shift what an index means), the depth it asked for (#1594), and the drop the guard took there, or null when it
    /// refused them all: a guard is asked once per place and depth asked for.</summary>
    public (Element List, string Id, int Index, int Into, string? Before, string? At, int Wants, SortDrop? Drop)? Asked { get; set; }

    /// <summary>The list a keyboard's carry is in, and the place in it.</summary>
    public (Element List, Sortable Node)? KeyList { get; set; }
    public int KeyIndex { get; set; }

    /// <summary>The item of that list a keyboard's carry is inside, by its place among the others, or -1.</summary>
    public int KeyInto { get; set; } = -1;

    /// <summary>In a list whose items have depths (#1594), the depth a keyboard's place holds, and the one its cross
    /// arrows last asked for, which the item keeps as it moves along, as a pointer keeps its travel across.</summary>
    public int? KeyDepth { get; set; }
    public int KeyWants { get; set; }
}
