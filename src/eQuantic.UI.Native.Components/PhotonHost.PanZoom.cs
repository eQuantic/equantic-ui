using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Two fingers on a trackpad are one gesture (#1662), which carries, scales and turns what is under the cursor, and the
/// listeners it began on hear it to its end. A shell says when it begins and ends and what it scaled and turned. How far it
/// carried is the scroll the shell hands meanwhile (<see cref="ScrollBy"/>), at the speed and in the direction the person
/// chose, so a scroll view and a listener move by the same amount.
/// <para>
/// A listener takes nothing from a scroll view. A recognizer may (#1663): those of the detectors under the cursor that want
/// a trackpad compete for the gesture with the scroll view there, in an arena of its own. The scroll view takes it at the
/// first movement along an axis it scrolls. Until then nothing scrolls, and a recognizer that took it keeps everything still,
/// what a flick leaves once the fingers lifted included. Where no recognizer took it, that is a scroll, and no longer a gesture.
/// </para>
/// </summary>
public sealed partial class PhotonHost
{
    /// <summary>The listeners the gesture began on, or null while there is none.</summary>
    private List<Element>? _panZoomed;

    /// <summary>What the gesture did so far.</summary>
    private PanZoomReading _panZoom;

    /// <summary>Where the cursor is, in the content's coordinates.</summary>
    private Point _panZoomAt;

    /// <summary>What scrolls under the gesture, in its arena, or null where nothing competes for it.</summary>
    private TrackpadScroll? _panZoomScroll;

    /// <summary>Whether what scrolls under the latest gesture stays still: a recognizer took it, or may still take it.</summary>
    private bool PanZoomHeld => _panZoomScroll is { Decided: false } or { Lost: true };

    /// <summary>Two fingers began a gesture on a trackpad with the cursor at (<paramref name="x"/>, <paramref name="y"/>).
    /// One that had not ended ends first.</summary>
    public void PanZoomStart(float x, float y, KeyModifiers modifiers = KeyModifiers.None, double? timeMs = null)
    {
        var at = PointerTime(timeMs);
        PanZoomEnd(modifiers, at);
        _panZoomed = [];
        _panZoom = PanZoomReading.None;
        _panZoomAt = new Point(x, y + _lift);
        _panZoomScroll = null;
        if (_lastFrame is not { PointerTargets: { Count: > 0 } targets }) return;
        foreach (var index in HeardAt(targets, _panZoomAt))
            if (targets[index] is { Listener.HearsPanZoom: true, Element: { } element }) _panZoomed.Add(element);
        var start = HeardPanZoom(PointerPhase.PanZoomStart, modifiers, at);
        TellFollowed(_panZoomed, start);
        OpenPanZoomArena(start);
    }

    /// <summary>The gesture made what is under it <paramref name="scale"/> times larger and turned it by
    /// <paramref name="rotation"/> radians, clockwise, since the last time the shell said. Nothing without a
    /// gesture.</summary>
    public void PanZoomUpdate(float scale, float rotation, KeyModifiers modifiers = KeyModifiers.None, double? timeMs = null)
    {
        if (scale != 1 || rotation != 0) Advance(_panZoom.Next(0, 0, scale, rotation), modifiers, PointerTime(timeMs));
    }

    /// <summary>The fingers lifted, or the system took the gesture away. Nothing without one.</summary>
    public void PanZoomEnd(KeyModifiers modifiers = KeyModifiers.None, double? timeMs = null)
    {
        if (_panZoomed is null) return;
        // The whole gesture, and no step of its own.
        _panZoom = _panZoom with { PanDelta = Point.Zero };
        TellPanZoom(PointerPhase.PanZoomEnd, modifiers, PointerTime(timeMs));
        _panZoomed = null;
    }

    /// <summary>The trackpad scrolled by (<paramref name="across"/>, <paramref name="down"/>) dp toward the content's end:
    /// the gesture carried the content the other way.</summary>
    private void Carry(Point at, float across, float down, KeyModifiers modifiers, double timeMs)
    {
        _panZoomAt = at;
        if (_panZoomed is null || across == 0 && down == 0) return;
        if (_panZoomScroll is { Decided: false } scroll
            && ScrollsAlong(MathF.Abs(across) > MathF.Abs(down) ? ScrollAxis.Horizontal : ScrollAxis.Vertical, at))
            scroll.Entry?.Resolve(GestureDisposition.Accepted);
        Advance(_panZoom.Next(-across, -down, 1, 0), modifiers, timeMs);
    }

    private void Advance(PanZoomReading reading, KeyModifiers modifiers, double timeMs)
    {
        if (_panZoomed is null) return;
        _panZoom = reading;
        TellPanZoom(PointerPhase.PanZoomUpdate, modifiers, timeMs);
    }

    /// <summary>The listeners hear the gesture, and then the recognizers competing for it or holding it.</summary>
    private void TellPanZoom(PointerPhase phase, KeyModifiers modifiers, double timeMs)
    {
        var heard = HeardPanZoom(phase, modifiers, timeMs);
        TellFollowed(_panZoomed!, heard);
        var routed = heard with { Pointer = GestureRouter.Trackpad };
        _router.Route(routed, InBoxOf(routed));
        // As a finger's: a deadline asked for meanwhile counts from the next frame.
        if (_router.DeadlineAsked) NeedsRender = true;
    }

    private PointerEvent HeardPanZoom(PointerPhase phase, KeyModifiers modifiers, double timeMs) =>
        Heard(phase, _panZoomAt, default, PointerKind.Trackpad, PointerButtons.None, modifiers, timeMs) with { PanZoom = _panZoom };

    /// <summary>The gesture's arena: the recognizers of the detectors under the cursor, the innermost first, and what
    /// scrolls there.</summary>
    private void OpenPanZoomArena(PointerEvent start)
    {
        var detectors = DetectorsAt(_panZoomAt);
        if (detectors.Count == 0) return;
        var members = new List<IGestureArenaMember>();
        foreach (var (_, _, recognizers) in detectors) members.AddRange(recognizers);
        if (ScrollsAlong(ScrollAxis.Vertical, _panZoomAt) || ScrollsAlong(ScrollAxis.Horizontal, _panZoomAt))
            members.Add(_panZoomScroll = new TrackpadScroll());
        var down = start with { Pointer = GestureRouter.Trackpad };
        var entries = _router.Down(down, members, InBoxOf(down));
        if (_panZoomScroll is { } scroll) scroll.Entry = entries[^1];
        if (_router.DeadlineAsked) NeedsRender = true;
    }

    /// <summary>What scrolls under a trackpad's gesture, as its arena sees it.</summary>
    private sealed class TrackpadScroll : IGestureArenaMember
    {
        public GestureArenaEntry? Entry { get; set; }

        /// <summary>Whether the arena said who took the gesture.</summary>
        public bool Decided { get; private set; }

        /// <summary>Whether a recognizer did.</summary>
        public bool Lost { get; private set; }

        public void AcceptGesture(int pointer) => Decided = true;

        public void RejectGesture(int pointer) => Decided = Lost = true;
    }
}
