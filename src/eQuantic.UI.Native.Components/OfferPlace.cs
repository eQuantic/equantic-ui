namespace eQuantic.UI.Native.Components;

/// <summary>
/// Where a surface that offers or explains something stands in the document (#1024). What it shows is drawn by the overlay
/// pass, after the whole page, and a pinned header painted between the two returns to a place before the surface: the place
/// is an object the frame keeps (<see cref="FrameRegions.Offers"/>), so it moves with the surface.
/// </summary>
internal sealed class OfferPlace
{
    /// <summary>The place right after the surface: where the stops, the shortcuts and the live regions of what it shows go
    /// back to.</summary>
    public InputSink.DocumentPlace Document { get; set; }
}
