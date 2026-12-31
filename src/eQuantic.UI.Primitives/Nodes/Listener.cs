namespace eQuantic.UI.Primitives;

/// <summary>
/// Any subtree hears the raw pointer (#1562): Flutter's <c>Listener</c>. The child is what it wraps, and the
/// callbacks hear every pointer over it, in its own coordinates: a press (<see cref="OnPointerDown"/>), its
/// moves (<see cref="OnPointerMove"/>) and its end (<see cref="OnPointerUp"/>, or <see cref="OnPointerCancel"/>
/// when the system took it away), a mouse or a pen passing over with nothing pressed
/// (<see cref="OnPointerHover"/>), a wheel or a trackpad (<see cref="OnPointerScroll"/>), and two fingers' gesture on a
/// trackpad (<see cref="OnPointerPanZoomUpdate"/>).
/// <para>
/// A pointer that went down on the listener is followed to its up or its cancel, wherever it moves: a drag that
/// leaves the box still reports, in the same coordinates. A listener only listens, as Flutter's does: a button
/// inside it still presses, a scroll view inside it still scrolls, and nothing it hears is taken from anything.
/// Where it hears is <see cref="Behavior"/>'s to say.
/// </para>
/// <para>
/// A block, not a member of <see cref="Pressable"/>: a list, a form or a chart hears the pointer as well as a
/// button does, and a recognizer of the app's own is written over it. Layout-transparent: the child owns every
/// visual. Listeners nest, and every one that hears a pointer is told, the innermost and topmost first.
/// </para>
/// </summary>
public sealed class Listener : SingleChildNode
{
    public override string NodeKind => "listener";

    public Listener(VisualNode child, Action<PointerEvent>? onPointerDown = null,
        Action<PointerEvent>? onPointerMove = null, Action<PointerEvent>? onPointerUp = null,
        Action<PointerEvent>? onPointerCancel = null, Action<PointerEvent>? onPointerHover = null,
        Action<PointerEvent>? onPointerScroll = null, Action<PointerEvent>? onPointerPanZoomStart = null,
        Action<PointerEvent>? onPointerPanZoomUpdate = null, Action<PointerEvent>? onPointerPanZoomEnd = null,
        HitTestBehavior behavior = HitTestBehavior.DeferToChild, bool holdsPointer = false)
        : base(child)
    {
        OnPointerDown = onPointerDown;
        OnPointerMove = onPointerMove;
        OnPointerUp = onPointerUp;
        OnPointerCancel = onPointerCancel;
        OnPointerHover = onPointerHover;
        OnPointerScroll = onPointerScroll;
        OnPointerPanZoomStart = onPointerPanZoomStart;
        OnPointerPanZoomUpdate = onPointerPanZoomUpdate;
        OnPointerPanZoomEnd = onPointerPanZoomEnd;
        Behavior = behavior;
        HoldsPointer = holdsPointer;
    }

    /// <summary>A button went down, or a finger or a pen touched, over the listener.</summary>
    public Action<PointerEvent>? OnPointerDown { get; }

    /// <summary>A pointer that went down on the listener moved, wherever it is now.</summary>
    public Action<PointerEvent>? OnPointerMove { get; }

    /// <summary>A pointer that went down on the listener lifted, wherever it is now.</summary>
    public Action<PointerEvent>? OnPointerUp { get; }

    /// <summary>The system took away a pointer that went down on the listener: nothing it was doing lands.</summary>
    public Action<PointerEvent>? OnPointerCancel { get; }

    /// <summary>A mouse or a pen moved over the listener with nothing pressed. A finger never hovers.</summary>
    public Action<PointerEvent>? OnPointerHover { get; }

    /// <summary>A wheel or a trackpad scrolled over the listener, by <see cref="PointerEvent.ScrollDelta"/>, and the
    /// event's <see cref="PointerEvent.Kind"/> says which. A listener that hears a trackpad's gesture
    /// (<see cref="OnPointerPanZoomUpdate"/>) hears the trackpad there, and only a wheel here.</summary>
    public Action<PointerEvent>? OnPointerScroll { get; }

    /// <summary>Two fingers began a gesture on a trackpad over the listener (Flutter's <c>onPointerPanZoomStart</c>,
    /// #1662).</summary>
    public Action<PointerEvent>? OnPointerPanZoomStart { get; }

    /// <summary>
    /// A trackpad's gesture that began over the listener went on: <see cref="PointerEvent.PanZoom"/> says how far it carried
    /// the content, how many times larger it made it and how far it turned it, since its start. A swipe that would scroll, a
    /// pinch and a turn are one gesture, so a viewer reads all three at once.
    /// <para>
    /// In a browser, a pinch over a listener that hears any of a gesture's three events no longer zooms the page.
    /// </para>
    /// </summary>
    public Action<PointerEvent>? OnPointerPanZoomUpdate { get; }

    /// <summary>
    /// A trackpad's gesture that began over the listener ended: the fingers lifted. A browser does not say when they do, nor
    /// does Windows before 11 24H2, so there it ends once nothing came of it for <see cref="Touch.PanZoomQuietMs"/>, which
    /// counts what a flick leaves behind.
    /// </summary>
    public Action<PointerEvent>? OnPointerPanZoomEnd { get; }

    /// <summary>Whether the listener hears a trackpad's gesture as one, so its movement is not told as a scroll
    /// too.</summary>
    public bool HearsPanZoom =>
        OnPointerPanZoomStart is not null || OnPointerPanZoomUpdate is not null || OnPointerPanZoomEnd is not null;

    /// <summary>Where the listener hears a pointer: only where its child is hit (the default), anywhere in its
    /// box hiding the listeners behind it, or anywhere in its box letting them hear too.</summary>
    public HitTestBehavior Behavior { get; }

    /// <summary>
    /// Whether a drag that went down on the listener holds the pointer (#1664), so it never stops at the screen's edge:
    /// a view orbiting or a value dragged sideways keeps going. A mouse press is held once it travels past
    /// <see cref="Touch.PressCancelSlop"/>, so a click is never held, and until it ends: the cursor hides, the moves
    /// keep coming past the edge, each <see cref="PointerEvent.Position"/> is where the pointer would be had the screen
    /// no edge and each <see cref="PointerEvent.Delta"/> how far it went. The cursor shows again where the hold began.
    /// <para>
    /// Escape, or the system taking the pointer away, ends the hold, and every listener that followed the press hears
    /// <see cref="OnPointerCancel"/> and nothing more of it, so nothing it was doing lands. A finger and a pen move
    /// where they touch and are never held, and a target that cannot hold (a browser that refuses, a phone) leaves
    /// the drag unheld, with its deltas.
    /// </para>
    /// </summary>
    public bool HoldsPointer { get; }

    public sealed override TResult Accept<TState, TResult>(
        IVisualNodeVisitor<TState, TResult> visitor, TState state) => visitor.Visit(this, state);
}
