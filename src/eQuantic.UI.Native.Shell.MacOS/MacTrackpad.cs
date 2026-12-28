using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Native.Shell.Apple.ObjC;

namespace eQuantic.UI.Native.Shell.MacOS;

/// <summary>
/// Two fingers on a trackpad, or on a Magic Mouse, told to the host as one gesture (#1662). AppKit tells the swipe, the pinch
/// and the turn apart, each with its own beginning and end, and two fingers may do all three at once. The gesture begins with
/// the first of them and ends with the last. What a flick leaves is a scroll with a momentum and no phase, and a mouse's wheel
/// has neither.
/// </summary>
internal sealed class MacTrackpad
{
    /// <summary>What an <c>NSEventPhase</c> says.</summary>
    internal const ulong Began = 1, Stationary = 2, Changed = 4, Ended = 8, Cancelled = 16, MayBegin = 32;

    /// <summary>What two fingers do.</summary>
    [Flags]
    private enum Movement
    {
        None = 0,
        Swipe = 1,
        Pinch = 2,
        Turn = 4,
    }

    private Movement _going;

    /// <summary>A scroll-wheel event asked the content under (<paramref name="x"/>, <paramref name="y"/>) to go what
    /// <paramref name="wheel"/> says, in dp toward its end.</summary>
    public void Scrolled(PhotonHost host, float x, float y, (float Across, float Down, bool Stepped) wheel, ulong phase,
        ulong momentum, KeyModifiers modifiers, double timeMs)
    {
        Goes(Movement.Swipe, phase, host, x, y, modifiers, timeMs);
        var kind = phase != 0 || momentum != 0 ? PointerKind.Trackpad : PointerKind.Mouse;
        if (wheel.Across != 0 || wheel.Down != 0)
            host.ScrollBy(x, y, wheel.Across, wheel.Down, wheel.Stepped, modifiers, timeMs, kind);
        Stops(Movement.Swipe, phase, host, modifiers, timeMs);
    }

    /// <summary>Two fingers parted: the content is 2 to the <paramref name="magnification"/> times larger than at the event
    /// before.</summary>
    public void Pinched(PhotonHost host, float x, float y, double magnification, ulong phase, KeyModifiers modifiers, double timeMs)
    {
        Goes(Movement.Pinch, phase, host, x, y, modifiers, timeMs);
        var scale = (float)Math.Pow(2, magnification);
        host.PanZoomUpdate(scale, 0, modifiers, timeMs);
        Stops(Movement.Pinch, phase, host, modifiers, timeMs);
    }

    /// <summary>Two fingers turned by <paramref name="degrees"/>, counterclockwise, since the event before.</summary>
    public void Turned(PhotonHost host, float x, float y, float degrees, ulong phase, KeyModifiers modifiers, double timeMs)
    {
        Goes(Movement.Turn, phase, host, x, y, modifiers, timeMs);
        var rotation = (float)(-degrees * Math.PI / 180);
        host.PanZoomUpdate(1, rotation, modifiers, timeMs);
        Stops(Movement.Turn, phase, host, modifiers, timeMs);
    }

    private void Goes(Movement movement, ulong phase, PhotonHost host, float x, float y, KeyModifiers modifiers, double timeMs)
    {
        if ((phase & (Began | Stationary | Changed | MayBegin)) == 0) return;
        if (_going == Movement.None) host.PanZoomStart(x, y, modifiers, timeMs);
        _going |= movement;
    }

    private void Stops(Movement movement, ulong phase, PhotonHost host, KeyModifiers modifiers, double timeMs)
    {
        if ((phase & (Ended | Cancelled)) == 0 || (_going & movement) == 0) return;
        _going &= ~movement;
        if (_going == Movement.None) host.PanZoomEnd(modifiers, timeMs);
    }

    /// <summary>Hands the host what the <paramref name="gesture"/> event says, at (<paramref name="x"/>,
    /// <paramref name="y"/>) of the content. <c>rotation</c> is the one of them AppKit answers as a <c>float</c>.</summary>
    public void Read(IntPtr gesture, PhotonHost host, float x, float y, KeyModifiers modifiers, double timeMs)
    {
        var phase = SendULong(gesture, Sel("phase"));
        switch (SendULong(gesture, Sel("type")))
        {
            case EventTypeScrollWheel:
                Scrolled(host, x, y, MacWheel.Read(gesture), phase, SendULong(gesture, Sel("momentumPhase")), modifiers, timeMs);
                break;
            case EventTypeMagnify:
                Pinched(host, x, y, SendDouble(gesture, Sel("magnification")), phase, modifiers, timeMs);
                break;
            case EventTypeRotate:
                Turned(host, x, y, SendFloat(gesture, Sel("rotation")), phase, modifiers, timeMs);
                break;
        }
    }

    internal const ulong EventTypeRotate = 18;
    internal const ulong EventTypeScrollWheel = 22;
    internal const ulong EventTypeMagnify = 30;
}
