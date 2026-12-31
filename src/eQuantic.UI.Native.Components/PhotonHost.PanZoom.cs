using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Two fingers on a trackpad are one gesture (#1662), which carries, scales and turns what is under the cursor, and the
/// listeners it began on hear it to its end. A shell says when it begins and ends and what it scaled and turned. How far it
/// carried is the scroll the shell hands meanwhile (<see cref="ScrollBy"/>), at the speed and in the direction the person
/// chose, so a scroll view and a listener move by the same amount.
/// <para>
/// The scroll goes on where it went before: a listener takes nothing from a scroll view. What a flick leaves once the
/// fingers lifted is a scroll and no longer a gesture.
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

    /// <summary>Two fingers began a gesture on a trackpad with the cursor at (<paramref name="x"/>, <paramref name="y"/>).
    /// One that had not ended ends first.</summary>
    public void PanZoomStart(float x, float y, KeyModifiers modifiers = KeyModifiers.None, double? timeMs = null)
    {
        var at = PointerTime(timeMs);
        PanZoomEnd(modifiers, at);
        _panZoomed = [];
        _panZoom = PanZoomReading.None;
        _panZoomAt = new Point(x, y + _lift);
        if (_lastFrame is not { PointerTargets: { Count: > 0 } targets }) return;
        foreach (var index in HeardAt(targets, _panZoomAt))
            if (targets[index] is { Listener.HearsPanZoom: true, Element: { } element }) _panZoomed.Add(element);
        TellPanZoom(PointerPhase.PanZoomStart, modifiers, at);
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
        if (across != 0 || down != 0) Advance(_panZoom.Next(-across, -down, 1, 0), modifiers, timeMs);
    }

    private void Advance(PanZoomReading reading, KeyModifiers modifiers, double timeMs)
    {
        if (_panZoomed is null) return;
        _panZoom = reading;
        TellPanZoom(PointerPhase.PanZoomUpdate, modifiers, timeMs);
    }

    private void TellPanZoom(PointerPhase phase, KeyModifiers modifiers, double timeMs) =>
        TellFollowed(_panZoomed!, Heard(phase, _panZoomAt, default, PointerKind.Trackpad, PointerButtons.None, modifiers, timeMs)
            with { PanZoom = _panZoom });
}
