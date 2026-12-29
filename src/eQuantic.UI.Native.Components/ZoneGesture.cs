using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// An item the host is carrying, or may carry, over the zones of a group (#2117): the Photon half of what the browser's
/// <c>dom/drop-zone.ts</c> does, with the same arithmetic (<see cref="ZonePlacement"/>). What every carry keeps, the
/// press, the pointer, the lift and the lean, is <see cref="CarryGesture"/>'s; a keyboard's carry moves a step at a
/// time.
/// </summary>
internal sealed class ZoneGesture(Element item, DragItem itemNode, Element source, DropZone sourceNode)
    : CarryGesture(item, source)
{
    /// <summary>The item's node.</summary>
    public DragItem ItemNode { get; } = itemNode;

    /// <summary>The node of the zone it comes from.</summary>
    public DropZone SourceNode { get; } = sourceNode;

    /// <inheritdoc/>
    public override bool Takes(SortRegion region) => region.Node is DropZone { Enabled: true } zone
        && (SourceNode.Group.Length == 0 ? ReferenceEquals(region.Element, Source) : zone.Group == SourceNode.Group);

    /// <summary>The item's size, which a place keeps inside a zone.</summary>
    public Size Size { get; init; }

    /// <summary>Where the press took hold of the item, from its top-left: its corner keeps that far from the pointer
    /// however far it is carried.</summary>
    public Point Grab { get; init; }

    /// <summary>Where it would land now: the zone, its node, the drop that zone would report, and the corner that tells the
    /// place from the next one (<see cref="ZonePlacement.Carried"/>).</summary>
    public (Element Zone, DropZone Node, ZoneDrop Drop, Point Corner)? Landing { get; set; }

    /// <summary>The last place a pointer offered a zone's guard, and whether the guard took it: a guard is asked once per
    /// place, and a zone given another id where it stands, the next week's Monday, is another place.</summary>
    public (Element Zone, string Id, Point Corner, bool Accepted)? Asked { get; set; }
}
