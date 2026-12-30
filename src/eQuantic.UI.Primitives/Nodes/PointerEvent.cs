namespace eQuantic.UI.Primitives;

/// <summary>
/// What a <see cref="Listener"/> hears of a pointer (#1562): Flutter's <c>PointerEvent</c>, in the listener's
/// own coordinates.
/// </summary>
/// <param name="Phase">Where the pointer is in its life: down, move, up, cancel, hover, scroll or a
/// trackpad's gesture.</param>
/// <param name="Position">Where it is, relative to the listener's top-left corner. A pointer followed past the
/// listener's edge reads negative or past its size, and so does a pointer the listener holds
/// (<see cref="Listener.HoldsPointer"/>): where it would be had the screen no edge.</param>
/// <param name="Delta">How far the pointer moved since its previous event, in dp (Flutter's <c>delta</c>, #1664): on
/// a move or a hover, the difference of the two positions; zero on a down, an up, a cancel and a scroll. While the
/// pointer is held, the deltas add up to the travel the screen's edge would have stopped.</param>
/// <param name="Kind">The device: a mouse, a finger, a pen, or two fingers on a trackpad for a scroll or a gesture of
/// theirs.</param>
/// <param name="Buttons">The buttons held, none on an up and on a hover.</param>
/// <param name="Modifiers">The modifier keys held.</param>
/// <param name="Pointer">Which pointer it is, the same from its down to its up or its cancel: two fingers are two
/// pointers.</param>
/// <param name="ScrollDelta">How far a scroll moves, in dp toward the content's end (right and down), and zero
/// for every other phase.</param>
/// <param name="TimeMs">When the platform saw it, in milliseconds on a monotonic clock (Flutter's
/// <c>timeStamp</c>, #1563): the web's event <c>timeStamp</c>, a native shell's event time, or the host's own
/// clock when the shell hands none. The unit is the same on every target and the origin is each target's own,
/// so the difference of two events' times is the time between them, which is what a recognizer measures a
/// velocity by. A double, because a shell's clock counts from the boot and a float would round it to tens of
/// milliseconds.</param>
/// <param name="Stylus">How hard a pen is pressed, how it leans and how it is turned (#1669), on its down, its moves, its
/// up and its hovers. Nothing is read of a mouse or a finger, nor on a
/// cancel, a scroll and a secondary click Photon's shells report whole, its down and its up at once.</param>
/// <param name="PanZoom">What a trackpad's gesture did since its start (#1662): <see cref="PanZoomReading.None"/> on every
/// other event, and on the gesture's start.</param>
public sealed record PointerEvent(
    PointerPhase Phase,
    Point Position,
    Point Delta,
    PointerKind Kind,
    PointerButtons Buttons,
    KeyModifiers Modifiers,
    int Pointer,
    Point ScrollDelta,
    double TimeMs,
    StylusReading Stylus,
    PanZoomReading PanZoom);
