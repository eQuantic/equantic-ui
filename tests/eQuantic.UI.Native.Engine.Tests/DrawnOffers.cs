using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>Where what a code surface or a sheet offers and explains was drawn in a frame, on screen: read from the panels
/// the overlay pass recorded, which are what a press and the pointer are asked against.</summary>
internal static class DrawnOffers
{
    /// <summary>The list the frame's one code surface offers, or null where it draws none.</summary>
    public static Rect? Offered(this RealizeResult frame) => frame.OfferedBy(frame.CodeRegions.Single());

    /// <summary>The notes of the frame's one code surface, or null where it draws none.</summary>
    public static IReadOnlyList<Rect>? Notes(this RealizeResult frame) => frame.NotesOf(frame.CodeRegions.Single());

    public static Rect? OfferedBy(this RealizeResult frame, CodeRegion region) =>
        region.Surface.Options is null ? null : Drawn(frame, region.Element).First();

    public static IReadOnlyList<Rect>? NotesOf(this RealizeResult frame, CodeRegion region) =>
        Drawn(frame, region.Element).Skip(region.Surface.Options is null ? 0 : 1).ToList() is { Count: > 0 } notes ? notes : null;

    /// <summary>Every panel the surface at <paramref name="surface"/> drew: its list, when it offers one, then its notes.</summary>
    public static IEnumerable<Rect> Drawn(this RealizeResult frame, Element surface) =>
        frame.PanelLayers.Where(panel => ReferenceEquals(panel.Surface, surface)).Select(panel => panel.Bounds);
}
