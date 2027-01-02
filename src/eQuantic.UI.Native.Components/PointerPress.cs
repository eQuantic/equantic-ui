using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What one pointer is doing in a <see cref="PhotonHost"/> (#3223): the control, the link, the canvas or the surface its
/// press began on, the gestures the press armed, their arena's outcome, and the listeners that follow it. The host keeps
/// one for each pointer that is down, and one for the mouse, which hovers with nothing pressed, so what one finger does
/// changes nothing of what another holds.
/// </summary>
/// <param name="id">The pointer's id, as its shell names it from its down to its up, which every event of it carries.</param>
internal sealed class PointerPress(int id)
{
    public int Id { get; } = id;

    /// <summary>The device of its last press.</summary>
    public PointerKind Kind { get; set; }

    /// <summary>Where its last press went down, in the window.</summary>
    public Point LandedAt { get; set; }

    /// <summary>The control the press began on, drawn pressed while it is held.</summary>
    public Pressable? Control { get; set; }

    /// <summary>An inert control consumed the press — the release must not fall through to links.</summary>
    public bool Swallowed { get; set; }

    /// <summary>The pressed control's position, so the release finds it in whatever frame is current
    /// by then. The node itself does not survive a Build; its position does, for as long as the same
    /// control stands there, and a control that took its place is not the one pressed.</summary>
    public Element? ControlAt { get; set; }

    /// <summary>The position of the innermost <see cref="Primitives.Control"/> the press is in (#2602): a press on a part of
    /// it that is no pressable presses the control all the same.</summary>
    public Element? InControlAt { get; set; }

    /// <summary>The id of the region the held press began on: its position's, or the shape's for an input
    /// shape of a drawing, since every shape of one drawing shares its position (#674).</summary>
    public int ControlId { get; set; }

    /// <summary>The link the held press began on, where no control took it: its position, and the id that tells apart the
    /// links of one paragraph, which share theirs. Only that link follows on the release (#2756).</summary>
    public (Element At, int Id)? Link { get; set; }

    /// <summary>
    /// A finger on a scrollable surface. Armed on press and only ACTIVE once it has travelled past
    /// the slop along the view's own axis — so a tap inside a list is still a tap, and a sideways
    /// swipe never scrolls a vertical list. It holds the view's position, which keeps the offset: a
    /// view that leaves under the finger takes the gesture with it, rather than handing it to the
    /// next view drawn at its place.
    /// </summary>
    public ScrollPan? Pan { get; set; }

    /// <summary>
    /// The nearest scroller around <see cref="Pan"/>'s on the other axis, a candidate beside it. The finger takes the one
    /// it has travelled further along, once for the gesture, and the other lets go: a strip in a page scrolls sideways and
    /// the page scrolls down, from the same place (#2809). Under a finger's candidate pan of a table both go on, and what
    /// the table cannot follow passes on along each axis to the scroller around it on that axis, as the web passes it
    /// (#1007).
    /// </summary>
    public ScrollPan? PanBeside { get; set; }

    /// <summary>
    /// A press a table viewport's scroll took. On a scrollbar it is the scroll's from the start
    /// (<c>Active</c>). A finger's is a CANDIDATE, as a pan of a scroll view is: the press goes on to the
    /// cell under it, and the table takes it only once it travels past the slop, cancelling that press,
    /// so a tap on a cell is still a tap.
    /// <para>
    /// The press keeps where it began in the table's own space (<c>Local</c>) and how a step on screen
    /// maps into it (<c>PerX</c>, <c>PerY</c>), read once from the frame it began in: a pan that passes to
    /// the scroller around the table moves the table on screen, and a point read against the next frame
    /// would have the finger travel by however far the page moved (#1007). <c>From</c> is where the grid
    /// stood, so what it did not follow is the finger's travel less what it took.
    /// </para>
    /// </summary>
    public (TableViewport Viewport, Rect Bounds, Element Element, float StartX, float StartY, Point Local,
        Point PerX, Point PerY, TableOffset From, bool Active)? Table { get; set; }

    /// <summary>The in-flight drag candidate: armed on press inside a drag region, ACTIVATED once
    /// the pointer travels past the slop (which cancels the pressable press), resolved on release.</summary>
    // The armed gesture surface. `Node` is a DragDismiss or a Draggable — the rules live on it, so
    // the host only tracks where the finger started and whether the slop has been passed. `Element`
    // is its position, which keeps the drag. Its start and its extent are in the surface's own space
    // (see InGestureSpace), and `Space` is what takes a point there.
    public (Element Element, VisualNode Node, float StartX, float StartY, float Extent, bool Active, Matrix2D? Space)? Drag { get; set; }

    /// <summary>A press that began inside a field: the pointer is drawing a selection until it lifts.</summary>
    public bool SelectsText { get; set; }

    /// <summary>The field a finger pressed, with the count of its taps and where it went down, in the window and in the
    /// field: lifted without having gone past the slop, the finger puts the caret there.</summary>
    public (Element Field, int Clicks, Point At, Point Within)? Taps { get; set; }

    /// <summary>A finger on the text of a field, which may come to select in it (#3432).</summary>
    public TextTouch? Text { get; set; }

    /// <summary>Whether the menu of the text was shown as it went down (<see cref="PhotonHost.TextMenu"/>): a touch that opens
    /// the menu puts away the one that stood.</summary>
    public bool MenuStood { get; set; }

    /// <summary>A press that began in a code surface is drawing a selection until it lifts.</summary>
    public bool SelectsCode { get; set; }

    /// <summary>A press is held, wherever it began: the pointer moving then is dragging, and rests over
    /// no code (the web twin reads the same from a move's <c>buttons</c>).</summary>
    public bool Held { get; set; }

    /// <summary>A press that began in a sheet belongs to it until it lifts: its moves and its release
    /// go to that sheet's model, which knows whether the press is growing the selection or dragging
    /// a fill, as a code surface's does.</summary>
    public bool InSheet { get; set; }

    /// <summary>The canvas being dragged — it keeps the pointer until the release, wherever that
    /// lands.</summary>
    public CanvasRegion? Canvas { get; set; }

    /// <summary>The canvas the pointer is over, so leaving one can be announced exactly once.</summary>
    public CanvasRegion? OverCanvas { get; set; }

    /// <summary>A finger pressing a target that may become a long press: where, the frame time its press was first
    /// seen at (a press carries no time of its own), and the target's position, by which it takes its place in the
    /// pointer's arena (#1563).</summary>
    public (Point At, double? PressedAtMs, Element Target, PointerKind Kind)? ContextHold { get; set; }

    /// <summary>The host's own gestures in its arena. A member of an earlier arena is not here,
    /// and what it hears changes nothing.</summary>
    public List<BuiltInGesture> Gestures { get; } = [];

    /// <summary>Whether one of the host's own gestures took the pointer, or is taking it: what the others armed
    /// ended there (<c>TakePress</c>), and they lose it with nothing more dropped.</summary>
    public bool BuiltInWins { get; set; }

    /// <summary>Whether a recognizer took the pointer from the host's gestures: what they armed is gone, and
    /// the release presses nothing and follows no link.</summary>
    public bool GestureTaken { get; set; }

    /// <summary>Where the pointer the router follows was last, which its cancel is reported at.</summary>
    public Point RoutedAt { get; set; }

    /// <summary>Whether the router is taking the pointer away from every member, which drops nothing the host's own
    /// cancel does not drop itself.</summary>
    public bool Cancelling { get; set; }

    /// <summary>The listeners a press went down on, followed to its up or its cancel wherever it goes, by their
    /// position in the tree; null when no press is followed.</summary>
    public List<Element>? Listening { get; set; }

    /// <summary>The buttons the followed press holds, which every move reports.</summary>
    public PointerButtons ListenedButtons { get; set; }

    /// <summary>The device of the followed press.</summary>
    public PointerKind ListenedKind { get; set; }

    /// <summary>Where the followed press was last, which its cancel reports.</summary>
    public Point ListenedAt { get; set; }

    /// <summary>Where the pointer was at its previous event, which the next move's delta is measured from (#1664); null
    /// before the first.</summary>
    public Point? TravelledFrom { get; set; }

    /// <summary>The device of the pointer's previous event: a move of another device has no previous event to be
    /// measured from, as a mouse and a finger are two pointers.</summary>
    public PointerKind TravelledKind { get; set; }

    /// <summary>Whether the followed press is a mouse's that went down on a listener holding the pointer: it is held
    /// once it travels past the slop (#1664).</summary>
    public bool HoldAsked { get; set; }

    /// <summary>Where the followed press went down, which its travel past the slop is measured from.</summary>
    public Point HoldFrom { get; set; }

    /// <summary>Whether the pointer is held now: <see cref="PhotonHost.HoldsPointer"/>, which is the mouse's.</summary>
    public bool Holds { get; set; }
}
