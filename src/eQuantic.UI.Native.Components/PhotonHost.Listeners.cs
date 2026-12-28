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
    /// <summary>The one pointer Photon's shells report: two fingers are a gesture of the shell's, not two pointers.</summary>
    private const int TheOnePointer = 1;

    /// <summary>The listeners a press went down on, followed to its up or its cancel wherever it goes, by their
    /// position in the tree; null when no press is followed.</summary>
    private List<Element>? _listening;

    /// <summary>The buttons the followed press holds, which every move reports.</summary>
    private PointerButtons _listenedButtons;

    /// <summary>The device of the followed press.</summary>
    private PointerKind _listenedKind;

    /// <summary>Where the followed press was last, which its cancel reports.</summary>
    private Point _listenedAt;

    /// <summary>Where the pointer was at its previous event, which the next move's delta is measured from (#1664); null
    /// before the first.</summary>
    private Point? _travelledFrom;

    /// <summary>The device of the pointer's previous event: a move of another device has no previous event to be
    /// measured from, as a mouse and a finger are two pointers.</summary>
    private PointerKind _travelledKind;

    /// <summary>Whether the followed press is a mouse's that went down on a listener holding the pointer: it is held
    /// once it travels past the slop (#1664).</summary>
    private bool _holdAsked;

    /// <summary>Where the followed press went down, which its travel past the slop is measured from.</summary>
    private Point _holdFrom;

    private bool _holdsPointer;

    /// <summary>
    /// Whether the pointer is held now (#1664): a mouse drag that went down on a <see cref="Listener"/> whose
    /// <see cref="Listener.HoldsPointer"/> is set, from its first move past <see cref="Touch.PressCancelSlop"/> to its
    /// up, its cancel or Escape. The desktop shell reads it after each event it delivers, as it reads
    /// <see cref="CursorAt"/>: while it is set, the cursor is hidden and the moves it hands are where the pointer would
    /// be had the screen no edge; when it clears, the cursor shows again where the hold began. A shell that cannot
    /// hold ignores it, and the drag goes on unheld.
    /// </summary>
    public bool HoldsPointer => _holdsPointer;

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

    /// <summary>A press went down at <paramref name="point"/>: the listeners under it hear it, and follow it. A press
    /// still followed (one whose up never arrived, or a caller driving <see cref="PressDown"/> itself; today's shells
    /// hand the host no second finger) is cancelled first where it was last, with the keys held as this one went down,
    /// as the gesture router ends a pointer that goes down again: the host follows one press, and the one it lets go
    /// of hears that it ended rather than being left in the state its down put it in (#2427).
    /// </summary>
    private void HearDown(Point point, PointerKind kind, PointerButtons buttons, KeyModifiers modifiers, double timeMs,
        StylusReading stylus)
    {
        // The cancel ends a hold still on too (its press ended where the shell did not see it): the new press is
        // measured from its own down.
        HearCancel(modifiers, timeMs);
        _travelledFrom = point;
        _travelledKind = kind;
        if (_lastFrame is not { PointerTargets: { Count: > 0 } targets }) return;
        var heard = HeardAt(targets, point);
        // A detector under the press is hit by the same rule and offers it to its recognizers instead (#1563).
        heard.RemoveAll(index => targets[index].Listener is null);
        if (heard.Count == 0) return;
        _listening = new List<Element>(heard.Count);
        _listenedButtons = buttons;
        _listenedKind = kind;
        _listenedAt = point;
        _holdFrom = point;
        foreach (var index in heard)
        {
            if (targets[index].Element is { } element) _listening.Add(element);
            // A finger and a pen move where they touch: only a mouse's press is ever held.
            _holdAsked |= kind == PointerKind.Mouse && targets[index].Listener!.HoldsPointer;
            Tell(targets[index], PointerPhase.Down, point, default, kind, buttons, modifiers, default, timeMs, stylus);
        }
    }

    /// <summary>How far the pointer went to <paramref name="point"/> since its previous event, which
    /// <paramref name="point"/> now is: read once per move, for the listeners and the recognizers alike. Zero for the
    /// first event of a device.</summary>
    private Point Travel(Point point, PointerKind kind)
    {
        var from = kind == _travelledKind ? _travelledFrom : null;
        _travelledFrom = point;
        _travelledKind = kind;
        return from is { } previous ? new Point(point.X - previous.X, point.Y - previous.Y) : default;
    }

    /// <summary>The followed press is no longer held, nor can it be: its up, its cancel or a new press. A hold that
    /// ends forgets where the pointer was, so the first move after it, where the shell shows the cursor again, reads
    /// no travel from the held position.</summary>
    private void EndHold()
    {
        if (_holdsPointer) _travelledFrom = null;
        _holdAsked = false;
        _holdsPointer = false;
    }

    /// <summary>Escape while the pointer is held (#1664): the hold ends, and the listeners that followed the press hear
    /// its cancel and nothing more of it. Taken before any binding; false when nothing is held.</summary>
    private bool EscapeHold(string key)
    {
        if (key != "Escape" || !_holdsPointer) return false;
        HearCancel(_pointerModifiers, PointerTime(null));
        NeedsRender = true;
        return true;
    }

    /// <summary>The pointer moved: the followed press tells the listeners it went down on, and a mouse or a pen with
    /// nothing pressed hovers the ones under it. A finger never hovers.</summary>
    private void HearMove(Point point, Point delta, PointerKind kind, KeyModifiers modifiers, double timeMs,
        StylusReading stylus)
    {
        if (_listening is { } followed)
        {
            _listenedAt = point;
            TellFollowed(followed, PointerPhase.Move, point, delta, _listenedKind, _listenedButtons, modifiers, timeMs, stylus);
            // The press became a drag: past the slop, the shell holds the pointer from the next event on.
            if (_holdAsked && !_holdsPointer
                && MathF.Sqrt(Square(point.X - _holdFrom.X) + Square(point.Y - _holdFrom.Y)) > Touch.PressCancelSlop)
                _holdsPointer = true;
            return;
        }
        // A press that went down outside every listener is held, and followed by none of them: no hover either.
        if (kind == PointerKind.Touch || _held || _lastFrame is not { PointerTargets: { Count: > 0 } targets }) return;
        foreach (var index in HeardAt(targets, point))
            Tell(targets[index], PointerPhase.Hover, point, delta, kind, PointerButtons.None, modifiers, default, timeMs, stylus);
    }

    private static float Square(float value) => value * value;

    /// <summary>The followed press lifted at <paramref name="point"/> with <paramref name="modifiers"/> held: an up,
    /// with no button held any more.</summary>
    private void HearUp(Point point, KeyModifiers modifiers, double timeMs, StylusReading stylus)
    {
        _travelledFrom = point;
        EndHold();
        if (_listening is not { } followed) return;
        _listening = null;
        TellFollowed(followed, PointerPhase.Up, point, default, _listenedKind, PointerButtons.None, modifiers, timeMs, stylus);
    }

    /// <summary>The followed press was taken away, by the system or by a press that went down after it: a cancel,
    /// where it was last, with <paramref name="modifiers"/> held.</summary>
    private void HearCancel(KeyModifiers modifiers, double timeMs)
    {
        EndHold();
        if (_listening is not { } followed) return;
        _listening = null;
        TellFollowed(followed, PointerPhase.Cancel, _listenedAt, default, _listenedKind, PointerButtons.None, modifiers,
            timeMs, default);
    }

    /// <summary>A wheel or a trackpad scrolled over <paramref name="point"/> by (<paramref name="across"/>,
    /// <paramref name="down"/>) dp toward the content's end.</summary>
    private void HearScroll(Point point, float across, float down, KeyModifiers modifiers, double timeMs)
    {
        if (_lastFrame is not { PointerTargets: { Count: > 0 } targets }) return;
        foreach (var index in HeardAt(targets, point))
            Tell(targets[index], PointerPhase.Scroll, point, default, PointerKind.Mouse, PointerButtons.None, modifiers,
                new Point(across, down), timeMs, default);
    }

    /// <summary>The listeners and the gesture detectors of <paramref name="targets"/> that hear a pointer at
    /// <paramref name="point"/>, as indices, the latest painted first: one hit test for both, as Flutter's is one
    /// for every render object, so an opaque detector hides a listener behind it and the other way round.</summary>
    private List<int> HeardAt(IReadOnlyList<PointerTarget> targets, Point point)
    {
        var under = new List<ListenerHits.Under>();
        var indices = new List<int>();
        for (var i = 0; i < targets.Count; i++)
        {
            // What an anchored panel stands over hears none of the pointer where the panel is (#2321).
            if (!targets[i].Visible.Contains(point) || UnderAPanel(targets, i, point)) continue;
            under.Add(new ListenerHits.Under(i, targets[i].End, targets[i].Solid, targets[i].Behavior));
            indices.Add(i);
        }
        var heard = ListenerHits.Hear(under);
        for (var i = 0; i < heard.Count; i++) heard[i] = indices[heard[i]];
        return heard;
    }

    /// <summary>Tells the followed listeners, each found in the current frame by its position, so a rebuilt
    /// listener is told through its current callbacks, at the point in its current box. One the frame no longer
    /// draws hears nothing.</summary>
    private void TellFollowed(List<Element> followed, PointerPhase phase, Point point, Point delta, PointerKind kind,
        PointerButtons buttons, KeyModifiers modifiers, double timeMs, StylusReading stylus)
    {
        if (_lastFrame is not { PointerTargets: { Count: > 0 } targets }) return;
        foreach (var element in followed)
        {
            for (var i = 0; i < targets.Count; i++)
            {
                if (!ReferenceEquals(targets[i].Element, element) || targets[i].Listener is null) continue;
                Tell(targets[i], phase, point, delta, kind, buttons, modifiers, default, timeMs, stylus);
                break;
            }
        }
    }

    private static void Tell(in PointerTarget target, PointerPhase phase, Point point, Point delta, PointerKind kind,
        PointerButtons buttons, KeyModifiers modifiers, Point scrollDelta, double timeMs, StylusReading stylus)
    {
        if (target.Listener is not { } listener) return;
        var heard = phase switch
        {
            PointerPhase.Down => listener.OnPointerDown,
            PointerPhase.Move => listener.OnPointerMove,
            PointerPhase.Up => listener.OnPointerUp,
            PointerPhase.Cancel => listener.OnPointerCancel,
            PointerPhase.Hover => listener.OnPointerHover,
            PointerPhase.Scroll => listener.OnPointerScroll,
            _ => null,
        };
        heard?.Invoke(new PointerEvent(phase,
            new Point(point.X - target.Bounds.X, point.Y - target.Bounds.Y), delta,
            kind, buttons, modifiers, TheOnePointer, scrollDelta, timeMs, stylus));
    }
}
