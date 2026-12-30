using System.Diagnostics;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Any subtree hears the raw pointer (#1562): the listeners under a pointer hear it, by the frame's pointer targets
/// and the rule both targets share (<see cref="ListenerHits"/>), from the presses, moves, cancels and scrolls the
/// shells already deliver. A listener only listens, so everything here runs BESIDE the press, drag and scroll
/// routing and changes none of it.
/// <para>
/// Every event carries how far the pointer went since its previous one (<see cref="PointerEvent.Delta"/>, #1664),
/// and a mouse drag that went down on a listener that holds the pointer is held from past the slop to its end
/// (<see cref="HoldsPointer"/>): the shell hides the cursor and keeps the moves coming past the screen's edge.
/// </para>
/// </summary>
public sealed partial class PhotonHost
{
    /// <summary>
    /// Whether the pointer is held now (#1664): a mouse drag that went down on a <see cref="Listener"/> whose
    /// <see cref="Listener.HoldsPointer"/> is set, from its first move past <see cref="Touch.PressCancelSlop"/> to its
    /// up, its cancel or Escape. The desktop shell reads it after each event it delivers, as it reads
    /// <see cref="CursorAt"/>: while it is set, the cursor is hidden and the moves it hands are where the pointer would
    /// be had the screen no edge; when it clears, the cursor shows again where the hold began. A shell that cannot
    /// hold ignores it, and the drag goes on unheld.
    /// </summary>
    public bool HoldsPointer => _mouse.Holds;

    /// <summary>The host's own monotonic clock, which times a pointer event a shell hands no time with (#1563).</summary>
    private readonly long _pointerClockStart = Stopwatch.GetTimestamp();

    /// <summary>When a pointer event was seen, in milliseconds: the shell's own time when it hands one, the host's
    /// monotonic clock when it does not.</summary>
    private double PointerTime(double? shellMs) =>
        shellMs ?? Stopwatch.GetElapsedTime(_pointerClockStart).TotalMilliseconds;

    /// <summary>What the pen reads for the app (#1669): nothing of a mouse or a finger, whatever a shell hands. One that
    /// does not touch (<paramref name="touches"/>) presses nothing, though a device may repeat its last pressure.</summary>
    private static StylusReading ReadingOf(StylusReading stylus, PointerKind kind, bool touches) =>
        kind != PointerKind.Stylus ? default
        : touches || stylus.Pressure is null ? stylus
        : stylus with { Pressure = 0 };

    /// <summary>A press went down at <paramref name="point"/>: the listeners under it hear it, and follow it. A press of
    /// the same pointer still followed (one whose up never arrived, or a caller driving <see cref="PressDown"/> itself) is
    /// cancelled first where it was last, with the keys held as this one went down, as the gesture router ends a pointer
    /// that goes down again: it hears that it ended rather than being left in the state its down put it in (#2427).
    /// </summary>
    private void HearDown(Point point, PointerKind kind, PointerButtons buttons, KeyModifiers modifiers, double timeMs,
        StylusReading stylus)
    {
        // The cancel ends a hold still on too (its press ended where the shell did not see it): the new press is
        // measured from its own down.
        HearCancel(modifiers, timeMs);
        _press.TravelledFrom = point;
        _press.TravelledKind = kind;
        if (_lastFrame is not { PointerTargets: { Count: > 0 } targets }) return;
        var heard = HeardAt(targets, point);
        // A detector under the press is hit by the same rule and offers it to its recognizers instead (#1563).
        heard.RemoveAll(index => targets[index].Listener is null);
        if (heard.Count == 0) return;
        _press.Listening = new List<Element>(heard.Count);
        _press.ListenedButtons = buttons;
        _press.ListenedKind = kind;
        _press.ListenedAt = point;
        _press.HoldFrom = point;
        foreach (var index in heard)
        {
            if (targets[index].Element is { } element) _press.Listening.Add(element);
            // A finger and a pen move where they touch: only a mouse's press is ever held.
            _press.HoldAsked |= kind == PointerKind.Mouse && targets[index].Listener!.HoldsPointer;
            Tell(targets[index], Heard(PointerPhase.Down, point, default, kind, buttons, modifiers, timeMs, stylus));
        }
    }

    /// <summary>How far the pointer went to <paramref name="point"/> since its previous event, which
    /// <paramref name="point"/> now is: read once per move, for the listeners and the recognizers alike. Zero for the
    /// first event of a device.</summary>
    private Point Travel(Point point, PointerKind kind)
    {
        var from = kind == _press.TravelledKind ? _press.TravelledFrom : null;
        _press.TravelledFrom = point;
        _press.TravelledKind = kind;
        return from is { } previous ? new Point(point.X - previous.X, point.Y - previous.Y) : default;
    }

    /// <summary>The followed press is no longer held, nor can it be: its up, its cancel or a new press. A hold that
    /// ends forgets where the pointer was, so the first move after it, where the shell shows the cursor again, reads
    /// no travel from the held position.</summary>
    private void EndHold()
    {
        if (_press.Holds) _press.TravelledFrom = null;
        _press.HoldAsked = false;
        _press.Holds = false;
    }

    /// <summary>Escape while the pointer is held (#1664): the hold ends, and the listeners that followed the press hear
    /// its cancel and nothing more of it. Taken before any binding; false when nothing is held.</summary>
    private bool EscapeHold(string key)
    {
        if (key != "Escape" || !_press.Holds) return false;
        HearCancel(_pointerModifiers, PointerTime(null));
        NeedsRender = true;
        return true;
    }

    /// <summary>The pointer moved: the followed press tells the listeners it went down on, and a mouse or a pen with
    /// nothing pressed hovers the ones under it. A finger never hovers.</summary>
    private void HearMove(Point point, Point delta, PointerKind kind, KeyModifiers modifiers, double timeMs,
        StylusReading stylus)
    {
        if (_press.Listening is { } followed)
        {
            _press.ListenedAt = point;
            TellFollowed(followed, Heard(PointerPhase.Move, point, delta, _press.ListenedKind, _press.ListenedButtons, modifiers, timeMs, stylus));
            // The press became a drag: past the slop, the shell holds the pointer from the next event on.
            if (_press.HoldAsked && !_press.Holds
                && MathF.Sqrt(Square(point.X - _press.HoldFrom.X) + Square(point.Y - _press.HoldFrom.Y)) > Touch.PressCancelSlop)
                _press.Holds = true;
            return;
        }
        // A press that went down outside every listener is held, and followed by none of them: no hover either.
        if (kind == PointerKind.Touch || _press.Held || _lastFrame is not { PointerTargets: { Count: > 0 } targets }) return;
        foreach (var index in HeardAt(targets, point))
            Tell(targets[index], Heard(PointerPhase.Hover, point, delta, kind, PointerButtons.None, modifiers, timeMs, stylus));
    }

    private static float Square(float value) => value * value;

    /// <summary>The followed press lifted at <paramref name="point"/> with <paramref name="modifiers"/> held: an up,
    /// with no button held any more.</summary>
    private void HearUp(Point point, KeyModifiers modifiers, double timeMs, StylusReading stylus)
    {
        _press.TravelledFrom = point;
        EndHold();
        if (_press.Listening is not { } followed) return;
        _press.Listening = null;
        TellFollowed(followed, Heard(PointerPhase.Up, point, default, _press.ListenedKind, PointerButtons.None, modifiers, timeMs, stylus));
    }

    /// <summary>The followed press was taken away, by the system or by a press that went down after it: a cancel,
    /// where it was last, with <paramref name="modifiers"/> held.</summary>
    private void HearCancel(KeyModifiers modifiers, double timeMs)
    {
        EndHold();
        if (_press.Listening is not { } followed) return;
        _press.Listening = null;
        TellFollowed(followed, Heard(PointerPhase.Cancel, _press.ListenedAt, default, _press.ListenedKind, PointerButtons.None,
            modifiers, timeMs));
    }

    /// <summary>A wheel or a trackpad scrolled over <paramref name="point"/> by (<paramref name="across"/>,
    /// <paramref name="down"/>) dp toward the content's end. A listener that hears a trackpad's gesture as one hears this
    /// there (<see cref="Carry"/>), or not at all once the fingers lifted, and never as a scroll beside it.</summary>
    private void HearScroll(Point point, float across, float down, KeyModifiers modifiers, double timeMs, PointerKind kind)
    {
        if (_lastFrame is not { PointerTargets: { Count: > 0 } targets }) return;
        var scrolled = Heard(PointerPhase.Scroll, point, default, kind, PointerButtons.None, modifiers, timeMs)
            with { ScrollDelta = new Point(across, down) };
        foreach (var index in HeardAt(targets, point))
        {
            if (kind == PointerKind.Trackpad && targets[index].Listener is { HearsPanZoom: true }) continue;
            Tell(targets[index], scrolled);
        }
    }

    /// <summary>The listeners and the gesture detectors of <paramref name="targets"/> that hear a pointer at
    /// <paramref name="point"/>, as indices, the latest painted first: one hit test for both, as Flutter's is one
    /// for every render object, so an opaque detector hides a listener behind it and the other way round. The rule reads what
    /// lies under the point as the browser's <c>elementsFromPoint</c> does, by its place there: what one is around ends at the
    /// first entry it does not hold.</summary>
    private List<int> HeardAt(IReadOnlyList<PointerTarget> targets, Point point)
    {
        var at = TargetsAt(targets, point);
        at.RemoveAll(i => targets[i] is { Solid: false, Behavior: null });
        var under = new List<ListenerHits.Under>(at.Count);
        for (var i = 0; i < at.Count; i++)
        {
            var end = i + 1;
            while (targets[at[i]].Behavior is not null && end < at.Count && Contains(targets, at[i], at[end])) end++;
            under.Add(new ListenerHits.Under(i, end, targets[at[i]].Solid, targets[at[i]].Behavior));
        }
        var heard = ListenerHits.Hear(under);
        for (var i = 0; i < heard.Count; i++) heard[i] = at[heard[i]];
        return heard;
    }

    /// <summary>
    /// The holders of <paramref name="targets"/> a drop at <paramref name="point"/> would reach (#2834), as indices, the first
    /// asked first (web twin: <c>holderUnder</c> in <c>dom/carry.ts</c>). Going down from the topmost entry, what holds it is
    /// asked, the innermost first; and once one that draws or answers is met, nothing behind it is asked. So what stands over a
    /// holder keeps the drop from it, and what the holder holds does not, wherever that is painted: a header fixed to the window
    /// is its zone's past the zone's own box, and over whatever lies beneath it there. A carry goes
    /// <paramref name="through"/> all its item holds, a panel or a header painted elsewhere included, and through the scrim
    /// that hears a press outside an open panel: one that paints is covered by what it paints. With <paramref name="behind"/>,
    /// the ones behind what covers them there are asked too, after those a drop reaches.
    /// </summary>
    private List<int> HoldersAt(IReadOnlyList<PointerTarget> targets, Point point, Element? through = null, bool behind = false)
    {
        var found = new List<int>();
        var holders = new List<int>();
        for (var i = targets.Count - 1; i >= 0; i--) if (targets[i].Holder) holders.Add(i);
        if (holders.Count == 0) return found;
        var at = TargetsAt(targets, point, through);
        for (var i = at.Count - 1; i >= 0; i--)
        {
            var front = targets[at[i]];
            foreach (var holder in holders)
                if ((holder == at[i] || Contains(targets, holder, at[i])) && !found.Contains(holder)) found.Add(holder);
            if (!behind && (front.Behavior == HitTestBehavior.Opaque || (front.Solid && !(front.Scrim && through is not null)))) break;
        }
        return found;
    }

    /// <summary>What lies under <paramref name="point"/>, in paint order, as indices into <paramref name="targets"/>. Each
    /// stands where it is drawn: one a transform turned is asked in its own space, so the empty corners of the box around it
    /// hide nothing, and what an anchored panel stands over is not there where the panel is (<see cref="Covers"/>, #2321).
    /// What only lays out is not there either, as it disclaims the pointer in a browser, and what <paramref name="through"/>
    /// holds is aside.</summary>
    private List<int> TargetsAt(IReadOnlyList<PointerTarget> targets, Point point, Element? through = null)
    {
        var at = new List<int>();
        for (var i = 0; i < targets.Count; i++)
            if (targets[i] is not { Solid: false, Holder: false, Behavior: null }
                && Covers(targets, i, targets[i].Visible, point, through: through)
                && (through is null || targets[i].Element is not { } element || !Holds(through, element))) at.Add(i);
        return at;
    }

    /// <summary>Whether the <paramref name="entry"/>th entry is inside the <paramref name="outer"/>th: painted inside it, or
    /// written inside it and painted elsewhere, as a header fixed to the window is at the end of its layer
    /// (<see cref="PointerTargets.KeepPlace"/>), or part of one that is.</summary>
    private static bool Contains(IReadOnlyList<PointerTarget> targets, int outer, int entry)
    {
        for (int? at = entry; at is { } place; at = targets[place].WrittenAt)
            if (place > outer && place < targets[outer].End) return true;
        return false;
    }

    /// <summary>Tells the followed listeners, each found in the current frame by its position, so a rebuilt
    /// listener is told through its current callbacks, at the point in its current box. One the frame no longer
    /// draws hears nothing.</summary>
    private void TellFollowed(List<Element> followed, PointerEvent heard)
    {
        if (_lastFrame is not { PointerTargets: { Count: > 0 } targets }) return;
        foreach (var element in followed)
        {
            for (var i = 0; i < targets.Count; i++)
            {
                if (!ReferenceEquals(targets[i].Element, element) || targets[i].Listener is null) continue;
                Tell(targets[i], heard);
                break;
            }
        }
    }

    /// <summary>What the pointer whose event is handled did, at <paramref name="point"/> of the content: each listener is
    /// told it in its own box (<see cref="Tell"/>).</summary>
    private PointerEvent Heard(PointerPhase phase, Point point, Point delta, PointerKind kind, PointerButtons buttons,
        KeyModifiers modifiers, double timeMs, StylusReading stylus = default) =>
        new(phase, point, delta, kind, buttons, modifiers, _press.Id, default, timeMs, stylus, PanZoomReading.None);

    /// <summary>Tells one listener what a pointer did, from the content's coordinates to its own.</summary>
    private static void Tell(in PointerTarget target, PointerEvent heard)
    {
        if (target.Listener is not { } listener) return;
        var told = heard.Phase switch
        {
            PointerPhase.Down => listener.OnPointerDown,
            PointerPhase.Move => listener.OnPointerMove,
            PointerPhase.Up => listener.OnPointerUp,
            PointerPhase.Cancel => listener.OnPointerCancel,
            PointerPhase.Hover => listener.OnPointerHover,
            PointerPhase.Scroll => listener.OnPointerScroll,
            PointerPhase.PanZoomStart => listener.OnPointerPanZoomStart,
            PointerPhase.PanZoomUpdate => listener.OnPointerPanZoomUpdate,
            PointerPhase.PanZoomEnd => listener.OnPointerPanZoomEnd,
            _ => null,
        };
        told?.Invoke(heard with
        {
            Position = new Point(heard.Position.X - target.Bounds.X, heard.Position.Y - target.Bounds.Y),
        });
    }
}
