namespace eQuantic.UI.Primitives;

/// <summary>
/// Where a pointer is in its life: pressed, moving while pressed, lifted, or passing over without a
/// press. The names are Flutter's (<c>PointerDownEvent</c>, <c>PointerMoveEvent</c>,
/// <c>PointerUpEvent</c>, <c>PointerHoverEvent</c>, <c>PointerExitEvent</c>), because a pointer's
/// phases are the same on every target and the web's own words for them would not survive a native
/// shell.
/// </summary>
public enum PointerPhase : byte
{
    /// <summary>A button went down (or a finger touched) over the surface.</summary>
    Down = 0,

    /// <summary>The pointer moved while the press that began on the surface is still held.</summary>
    Move = 1,

    /// <summary>The press ended.</summary>
    Up = 2,

    /// <summary>The pointer moved over the surface with nothing pressed.</summary>
    Hover = 3,

    /// <summary>The pointer left the surface.</summary>
    Exit = 4,

    /// <summary>
    /// The system took the press away without lifting it (Flutter's <c>PointerCancelEvent</c>): a call
    /// arriving, a window losing key, a touch the platform claimed. Nothing the press was doing
    /// lands: a drag ends where it stood and a gesture that commits on release is dropped.
    /// </summary>
    Cancel = 5,

    /// <summary>
    /// A wheel or a trackpad scrolled over the surface (Flutter's <c>PointerScrollEvent</c>), by a delta the
    /// event carries (#1562). A signal rather than a press: it has no down and no up.
    /// </summary>
    Scroll = 6,

    /// <summary>
    /// Two fingers began a gesture on a trackpad (Flutter's <c>PointerPanZoomStartEvent</c>, #1662): not a press,
    /// though it has a start and an end as one does.
    /// </summary>
    PanZoomStart = 7,

    /// <summary>The trackpad's gesture carried, scaled or turned what is under it.</summary>
    PanZoomUpdate = 8,

    /// <summary>The trackpad's gesture ended: the fingers lifted, or nothing more came of it where the platform does not
    /// say so.</summary>
    PanZoomEnd = 9,
}
