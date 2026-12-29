namespace eQuantic.UI.Primitives;

/// <summary>Where an <see cref="Anchored"/> panel attaches relative to its anchor: the four corner placements and the
/// two centred ones. It is the side the panel takes when both have room: one that fits only on the other side opens
/// there (#2696), and one past the viewport's start or end edge is moved back inside (#1933). <see cref="PanelPlacement"/>
/// is the rule.</summary>
public enum AnchorPlacement : byte
{
    BottomStart = 0,
    BottomEnd = 1,
    TopStart = 2,
    TopEnd = 3,
    /// <summary>Wave 3b: centered under the anchor (tooltips, hints).</summary>
    BottomCenter = 4,
    /// <summary>Wave 3b: centered above the anchor (the tooltip default).</summary>
    TopCenter = 5,
}
