using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// Two fingers on the machine's touchpad (#1662), told to the host as one gesture. A window that asks for it hears each finger
/// from Windows 11 24H2 on (<see cref="Win32.AskForTouchpad"/>), and the wheel Windows makes of them beside it:
/// <list type="bullet">
/// <item>The fingers say when the gesture begins and ends, how far they part and how far they turn. Windows says nothing else
/// of a turn, and a pinch only in whole notches.</item>
/// <item>The wheel says how far the content goes, at the speed and in the direction the person chose. It goes on after a flick,
/// when the gesture is over.</item>
/// </list>
/// Windows makes a pinch's wheel for programs that zoom by Control and the wheel, and it presses the Control key itself while
/// it does. So the key says nothing of the person during a gesture, unless they held it as it began.
/// <para>
/// An older Windows, and a touchpad whose driver only makes a wheel, tell no finger. Their swipe is a gesture that ends once
/// nothing came of it for <see cref="Touch.PanZoomQuietMs"/>, and their pinch is what they make of it: a wheel's notches with
/// the Control key held, which a mouse says the same way.
/// </para>
/// </summary>
/// <param name="tellsFingers">Whether Windows tells the window the fingers. A wheel of less than a notch is then a mouse's fine
/// wheel, when no finger is on the touchpad.</param>
internal sealed class Touchpad(bool tellsFingers)
{
    /// <summary>How far each finger goes, in hundredths of a millimetre, before the two part or turn on purpose. Two that
    /// swipe never keep their distance.</summary>
    internal const double Slop = 200;

    /// <summary>The longest silence inside what a flick leaves behind, in milliseconds.</summary>
    internal const double FlickGapMs = 100;

    /// <summary>The fingers on the touchpad, in the order they came, each where it is on it. The first two make the
    /// gesture.</summary>
    private readonly List<(uint Id, int X, int Y)> _fingers = [];

    /// <summary>The distance between the two and the angle from one to the other, as they were last told.</summary>
    private (double Distance, double Angle) _span;

    /// <summary>Whether the two part, and whether they turn, past the slop.</summary>
    private bool _parts, _turns;

    /// <summary>Whether the person held the Control key as the gesture began.</summary>
    private bool _control;

    /// <summary>Whether the last gesture of the fingers was a pinch, whose Control key Windows lifts a little after them. A
    /// swipe has none, so one pressed while its flick goes on is the person's.</summary>
    private bool _pinched;

    /// <summary>Whether a wheel alone makes the gesture that goes on now.</summary>
    private bool _byWheel;

    /// <summary>When the last gesture of the fingers began, ended or scrolled.</summary>
    private double _lastMs = double.NegativeInfinity;

    private bool Gesturing => _fingers.Count >= 2;

    /// <summary>Whether <paramref name="id"/> is a finger on the touchpad: Windows says so of one it takes away by nothing
    /// but its id.</summary>
    public bool Has(uint id) => _fingers.Exists(finger => finger.Id == id);

    /// <summary>What the person holds, of the <paramref name="modifiers"/> Windows says are down: the Control key it pressed
    /// itself for a pinch is not theirs.</summary>
    public KeyModifiers Held(KeyModifiers modifiers, double timeMs) =>
        !_control && FingersMakeIt(timeMs) && (Gesturing || _pinched) ? modifiers & ~KeyModifiers.Command : modifiers;

    /// <summary>Whether what Windows makes now comes of the fingers: they are on the touchpad, or their flick goes on.</summary>
    private bool FingersMakeIt(double timeMs) => Gesturing || (!_byWheel && timeMs - _lastMs <= FlickGapMs);

    /// <summary>Whether the fingers on the touchpad pinch, by the Control key among the <paramref name="modifiers"/>.</summary>
    private bool Pinches(KeyModifiers modifiers) => (modifiers & KeyModifiers.Command) != 0 && (!_control || _parts);

    /// <summary>A finger landed at (<paramref name="across"/>, <paramref name="down"/>) hundredths of a millimetre of the
    /// touchpad, with the cursor at (<paramref name="x"/>, <paramref name="y"/>) dp of the window's content. One that is the
    /// <paramref name="first"/> finds no other: any still counted lifted where the window could not see it.</summary>
    public void Down(PhotonHost host, uint id, bool first, int across, int down, float x, float y, KeyModifiers modifiers, double timeMs)
    {
        var held = Held(modifiers, timeMs);
        if (first)
        {
            if (Gesturing) host.PanZoomEnd(held);
            _fingers.Clear();
        }
        _fingers.Add((id, across, down));
        if (_fingers.Count != 2) return;
        _lastMs = timeMs;
        _byWheel = _pinched = false;
        _control = (held & KeyModifiers.Command) != 0;
        Measure();
        host.PanZoomStart(x, y, held);
    }

    /// <summary>A finger is at (<paramref name="across"/>, <paramref name="down"/>) of the touchpad now. Each report has every
    /// finger, one message each, so the two are read together at the second's.</summary>
    public void Move(PhotonHost host, uint id, int across, int down, KeyModifiers modifiers, double timeMs)
    {
        var at = _fingers.FindIndex(finger => finger.Id == id);
        if (at < 0) return;
        _fingers[at] = (id, across, down);
        if (at != 1) return;

        var (distance, angle) = Span();
        var scale = 1.0;
        if (_parts) scale = distance / _span.Distance;
        else _parts = Math.Abs(distance - _span.Distance) / 2 > Slop;
        if (_parts) _span.Distance = distance;

        var turn = Math.IEEERemainder(angle - _span.Angle, 2 * Math.PI);
        var rotation = _turns ? turn : 0;
        if (!_turns) _turns = Math.Abs(turn) * distance / 2 > Slop;
        if (_turns) _span.Angle = angle;

        _pinched |= Pinches(modifiers);
        var held = Held(modifiers, timeMs);
        host.PanZoomUpdate((float)scale, (float)rotation, held);
    }

    /// <summary>A finger lifted, or Windows took it for a gesture of its own.</summary>
    public void Up(PhotonHost host, uint id, KeyModifiers modifiers, double timeMs)
    {
        var at = _fingers.FindIndex(finger => finger.Id == id);
        if (at < 0) return;
        var (gesturing, held) = (Gesturing, Held(modifiers, timeMs));
        _fingers.RemoveAt(at);
        if (gesturing) _lastMs = timeMs;
        if (gesturing && !Gesturing) host.PanZoomEnd(held);
        // Another finger takes its place, from where it is.
        else if (Gesturing && at < 2) Measure();
    }

    /// <summary>
    /// A wheel message arrived over (<paramref name="x"/>, <paramref name="y"/>) dp of the window's content: it asks the content
    /// to go (<paramref name="across"/>, <paramref name="down"/>) dp toward its end, by <paramref name="notch"/> of
    /// <see cref="Win32.WHEEL_DELTA"/>. Answers whether to call <see cref="Quiet"/> once nothing came for
    /// <see cref="Touch.PanZoomQuietMs"/>.
    /// </summary>
    public bool Wheel(PhotonHost host, float x, float y, float across, float down, int notch, KeyModifiers modifiers, double timeMs)
    {
        if (FingersMakeIt(timeMs))
        {
            if (Gesturing) _pinched |= Pinches(modifiers);
            var held = Held(modifiers, timeMs);
            _lastMs = timeMs;
            // A pinch: the fingers say how far they parted, and better.
            var pinch = (modifiers & KeyModifiers.Command) != 0 && (Gesturing ? Pinches(modifiers) : _pinched);
            if (!pinch) host.ScrollBy(x, y, across, down, stepped: false, held, kind: PointerKind.Trackpad);
            return false;
        }

        var whole = Math.Abs(notch) >= Win32.WHEEL_DELTA;
        if (!_byWheel && (tellsFingers || whole))
        {
            host.ScrollBy(x, y, across, down, stepped: whole, modifiers);
            return false;
        }

        if (!_byWheel) host.PanZoomStart(x, y, modifiers);
        _byWheel = true;
        host.ScrollBy(x, y, across, down, stepped: false, modifiers, kind: PointerKind.Trackpad);
        return true;
    }

    /// <summary>Nothing came of a wheel's gesture for a while: it ended.</summary>
    public void Quiet(PhotonHost host, KeyModifiers modifiers)
    {
        if (!_byWheel) return;
        _byWheel = false;
        host.PanZoomEnd(modifiers);
    }

    private void Measure()
    {
        _span = Span();
        _parts = _turns = false;
    }

    private (double Distance, double Angle) Span()
    {
        var (across, down) = (_fingers[1].X - _fingers[0].X, _fingers[1].Y - _fingers[0].Y);
        return (Math.Max(1, Math.Sqrt((double)across * across + (double)down * down)), Math.Atan2(down, across));
    }
}
