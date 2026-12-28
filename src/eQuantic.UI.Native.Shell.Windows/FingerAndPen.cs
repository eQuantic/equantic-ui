using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// The finger or the pen on a window (#3261), told to the host as what it is. Windows sends each as <c>WM_POINTER…</c>
/// messages, and turns the ones a window leaves unread into a mouse's: a tap whose press arrives after the lift, a
/// finger held still as a right click, and a hover the finger leaves behind. The host has a finger's rules and a pen's
/// already, the phones' shells use them, so this only says which pointer did what.
/// <para>
/// One pointer owns the window at a time, as on the phones: the first to touch, until it lifts or Windows takes it
/// away. A second finger, and a finger that lands while the mouse's button is held, are heard by nobody, since the host
/// follows one pointer and would jump between two.
/// </para>
/// </summary>
internal sealed class FingerAndPen
{
    /// <summary>The pointer touches the surface (<c>POINTER_MESSAGE_FLAG_INCONTACT</c>).</summary>
    internal const uint InContact = 0x0004;

    /// <summary>A pen's barrel button is held (<c>POINTER_MESSAGE_FLAG_SECONDBUTTON</c>).</summary>
    internal const uint SecondButton = 0x0020;

    /// <summary>The first pointer of its kind to touch (<c>POINTER_MESSAGE_FLAG_PRIMARY</c>): while it does, no other of
    /// its kind was touching before it.</summary>
    internal const uint Primary = 0x2000;

    /// <summary>Windows took the pointer away, a palm it rejected for one (<c>POINTER_MESSAGE_FLAG_CANCELED</c>).</summary>
    internal const uint Canceled = 0x8000;

    /// <summary>One message of a pointer: which one, what it is, the flags the message carries, where it is in dp of the
    /// window's content, the keys held, and what a pen reads of itself (#1669).</summary>
    internal readonly record struct Contact(
        uint Id, PointerKind Kind, uint Flags, float X, float Y, KeyModifiers Modifiers = KeyModifiers.None,
        StylusReading Stylus = default);

    /// <summary>What a pen reads of itself (#1669), each part only where Windows says its device gives it: a 0 without its
    /// mask is no reading.</summary>
    internal static StylusReading ReadingOf(in Win32.POINTER_PEN_INFO pen) => StylusReading.FromAxes(
        (pen.Mask & Win32.PEN_MASK_PRESSURE) != 0 ? pen.Pressure / Win32.PenPressureMost : null,
        (pen.Mask & Win32.PEN_MASK_TILT_X) != 0 ? pen.TiltX : null,
        (pen.Mask & Win32.PEN_MASK_TILT_Y) != 0 ? pen.TiltY : null,
        (pen.Mask & Win32.PEN_MASK_ROTATION) != 0 ? pen.Rotation : null);

    private uint? _owner;
    private PointerKind _kind;

    /// <summary>The owner went down with the pen's barrel button held: the gesture asks for a menu at its lift, and
    /// presses nothing, as a mouse's right button does.</summary>
    private bool _asksForMenu;

    /// <summary>Whether a finger or a pen owns the window now: what the mouse does meanwhile is not heard.</summary>
    public bool Owns => _owner is not null;

    /// <summary>
    /// Whether the window is still a finger's or a pen's when the mouse does something in it. <paramref name="exists"/>
    /// asks Windows for the owner: one it no longer knows lifted where the window could not see it, on the desktop of a
    /// password prompt or the lock screen. It ends as a cancel, and the mouse is heard again.
    /// </summary>
    public bool KeepsTheMouseOut(PhotonHost host, Func<uint, bool> exists)
    {
        if (_owner is not { } owner) return false;
        if (exists(owner)) return true;
        TakenAny(host);
        return false;
    }

    /// <summary>A pointer touched the surface. <paramref name="mouseHeld"/> says the mouse's button is down, and the
    /// window is the mouse's until it lifts. <paramref name="clickCount"/> is asked only of the pointer that takes the
    /// window, so a second finger is never the second tap of a double one.
    /// <para>
    /// A first finger that lands while another is thought to own the window says that one is gone, its lift lost to
    /// another desktop: it ends as a cancel, or the window would answer no pointer again.
    /// </para>
    /// </summary>
    public void Down(PhotonHost host, in Contact contact, Func<int> clickCount, bool mouseHeld)
    {
        if (contact.Kind == _kind && (contact.Flags & Primary) != 0) TakenAny(host);
        if (_owner is not null || mouseHeld) return;
        _owner = contact.Id;
        _kind = contact.Kind;
        _asksForMenu = (contact.Flags & SecondButton) != 0;
        if (!_asksForMenu)
            host.PressDown(contact.X, contact.Y, clickCount(), contact.Modifiers, contact.Kind, stylus: contact.Stylus);
    }

    /// <summary>A pointer moved: the owner's press follows it, and a pen over the surface hovers. A finger is never over
    /// the surface without touching it, and a pen hovers nothing while the mouse's button is held
    /// (<paramref name="mouseHeld"/>): the host would take its moves for the press's.</summary>
    public void Move(PhotonHost host, in Contact contact, bool mouseHeld)
    {
        var follows = _owner == contact.Id && !_asksForMenu;
        var hovers = _owner is null && !mouseHeld && contact.Kind == PointerKind.Stylus && (contact.Flags & InContact) == 0;
        if (follows || hovers)
            host.PointerMove(contact.X, contact.Y, contact.Kind, contact.Modifiers, stylus: contact.Stylus);
    }

    /// <summary>A pointer left the surface: the owner's press ends there, its menu is asked for there, or, when Windows
    /// took it away, nothing it was doing lands.</summary>
    public void Up(PhotonHost host, in Contact contact)
    {
        if (_owner != contact.Id) return;
        if ((contact.Flags & Canceled) != 0)
        {
            Taken(host, contact.Id);
            return;
        }
        _owner = null;
        if (_asksForMenu) host.ContextRequest(contact.X, contact.Y, contact.Kind, modifiers: contact.Modifiers);
        else host.PressUp(contact.X, contact.Y, contact.Kind, stylus: contact.Stylus);
    }

    /// <summary>A pointer went out of the digitizer's range, or off the window: a pen's hover ends. A finger left none,
    /// and an owner is still followed, the mouse's press too (<paramref name="mouseHeld"/>).</summary>
    public void Leave(PhotonHost host, in Contact contact, bool mouseHeld)
    {
        if (_owner is null && !mouseHeld && contact.Kind == PointerKind.Stylus) host.PointerLeave();
    }

    /// <summary>Another window took the pointer <paramref name="id"/>, or the system did: when it is the owner, its press
    /// is a cancel.</summary>
    public void Taken(PhotonHost host, uint id)
    {
        if (_owner == id) TakenAny(host);
    }

    /// <summary>The system ended the mode the window was in, whichever pointer it follows: the owner's press is a
    /// cancel.</summary>
    public void TakenAny(PhotonHost host)
    {
        if (_owner is null) return;
        _owner = null;
        if (!_asksForMenu) host.PointerCancel(_kind);
    }
}
