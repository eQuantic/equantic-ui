namespace eQuantic.UI.Primitives;

/// <summary>
/// Where a carried <see cref="DragItem"/> lands (#2117): the item's id (<see cref="Item"/>), the <see cref="DropZone"/>
/// it left (<see cref="From"/>) and the one it lands in (<see cref="To"/>), by their ids, and where in that zone.
/// <para>
/// <see cref="Position"/> is where the item's top-start corner would sit, measured from the zone's top and from its
/// reading start (the right edge where the zone reads right to left), snapped to the zone's
/// <see cref="DropZone.Step"/> and kept inside the zone: a block picked up by its middle lands with its top where its
/// top was carried, not where the finger is, so its event starts at the snapped time. <see cref="Pointer"/> is where the
/// pointer is in the same coordinates, unsnapped, which a zone of several columns reads the column under the finger by;
/// under the keyboard it is the item's centre at its place.
/// </para>
/// </summary>
public sealed record ZoneDrop(string Item, string From, string To, Point Position)
{
    /// <summary>The pointer in the zone's coordinates, from its top and reading start, unsnapped; under the keyboard,
    /// the item's centre at its place.</summary>
    public Point Pointer { get; init; }
}
