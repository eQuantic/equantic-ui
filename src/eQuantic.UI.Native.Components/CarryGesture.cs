using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What every item the host carries keeps, whether a sortable list's (<see cref="SortGesture"/>, #1537) or a drop
/// zone's (<see cref="ZoneGesture"/>, #2117): the press that may pick it up, the pointer, the lift its position keeps
/// and the copy's lean. What a carry MEANS, a place among a list's items or in a zone's coordinates, is each gesture's.
/// <para>
/// A pointer's candidate starts at the press, over an item, and is the host's to ARM: a mouse or a pen past
/// <see cref="SortPlacement.PickUpTravel"/>, a finger after holding still for <see cref="SortPlacement.HoldMs"/>. A
/// keyboard's starts armed, from the focused item.
/// </para>
/// </summary>
internal abstract class CarryGesture(Element item, Element source)
{
    /// <summary>The item carried.</summary>
    public Element Item { get; } = item;

    /// <summary>The list or the zone it comes from, whose live region a keyboard's carry speaks in.</summary>
    public Element Source { get; } = source;

    /// <summary>Whether <paramref name="region"/> may take the item: a list for a list's, a zone for a zone's, one of its
    /// group that is not off, or with no group its own alone.</summary>
    public abstract bool Takes(SortRegion region);

    /// <summary>What pressed it, and where, in the host's points. A keyboard's carry has no press.</summary>
    public PointerKind Kind { get; init; }
    public Point Start { get; init; }

    /// <summary>The pointer that pressed it, whose moves and release are its own; null when the keyboard carries it.</summary>
    public PointerPress? Press { get; init; }

    /// <summary>Whether the keyboard carries it rather than a pointer.</summary>
    public bool ByKeyboard => Press is null;

    /// <summary>What a reader hears the item called, in each step a keyboard's carry says (#1564).</summary>
    public string Name { get; init; } = "";

    /// <summary>The frame time a finger's press was first seen at, which its hold is counted from: a press
    /// carries no time of its own, so the frame it asks for stamps it.</summary>
    public double? PressedAtMs { get; set; }

    /// <summary>Whether it was picked up: a candidate that never arms leaves the press to press.</summary>
    public bool Active { get; set; }

    /// <summary>The lift its position keeps, once picked up.</summary>
    public SortLiftState? Lift { get; set; }

    /// <summary>Whether the next frame is the first to show the item lifted, without the tooltip that was over the page: its
    /// place is asked again there.</summary>
    public bool JustLifted { get; set; }

    /// <summary>Where the pointer is now.</summary>
    public Point Pointer { get; set; }

    /// <summary>Where the pointer was across, and the frame time, when the lean was last measured.</summary>
    public float TiltFromX { get; set; }
    public double TiltFromMs { get; set; }

    /// <summary>The frame time the pointer last moved at: a copy left still that long stands up again.</summary>
    public double MovedAtMs { get; set; }

    /// <summary>The lean the pointer's speed asks for, and the lean drawn, which eases toward it.</summary>
    public float Lean { get; set; }
    public float Angle { get; set; }

    /// <summary>The frame time the copy's lean and the scroll under it last advanced at.</summary>
    public double? TickedAtMs { get; set; }
}
