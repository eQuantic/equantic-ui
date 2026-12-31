using eQuantic.UI.Native.Components;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// The fingers and the pen on a window (#3261), each told to the host as what it is. Windows sends each as <c>WM_POINTER…</c>
/// messages, and turns the ones a window leaves unread into a mouse's: a tap whose press arrives after the lift, a
/// finger held still as a right click, and a hover the finger leaves behind. The host has a finger's rules and a pen's
/// already, the phones' shells use them, so this only says which pointer did what.
/// <para>
/// Each contact is a pointer of its own, by the id Windows gives it from its down to its lift, and so is the mouse, which
/// goes on meanwhile (#3223): the host follows them apart, and says what only one of them may have.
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

    /// <summary>The contacts that touch now, by id: what each is, and whether its gesture asks for a menu at its lift and
    /// presses nothing, as a mouse's right button does. A pen's does when it went down with its barrel button held.</summary>
    private readonly Dictionary<uint, (PointerKind Kind, bool AsksForMenu)> _down = [];

    /// <summary>The pointer the host knows a contact by: 1 is its name for the mouse, and nothing says Windows gives it to no
    /// finger.</summary>
    private static int PointerOf(uint id) => (int)id + 1;

    /// <summary>Whether a finger or a pen touches the window now.</summary>
    public bool Touching => _down.Count > 0;

    /// <summary>
    /// Ends each contact Windows no longer knows, which <paramref name="exists"/> asks it by id: one that lifted where the
    /// window could not see it, on the desktop of a password prompt or the lock screen. It ends as a cancel, or it would
    /// hold what it pressed for good. Asked when another pointer does something, which is when the person is back.
    /// </summary>
    public void LetGoOfTheGone(PhotonHost host, Func<uint, bool> exists)
    {
        foreach (var id in _down.Keys.ToArray())
            if (!exists(id)) Taken(host, id);
    }

    /// <summary>A pointer touched the surface. <paramref name="clickCount"/> is asked only of one that touches alone, so a
    /// second finger is never the second tap of a double one.
    /// <para>
    /// A first finger that lands while others are thought to touch says they are gone, their lifts lost to another desktop:
    /// each ends as a cancel.
    /// </para>
    /// </summary>
    public void Down(PhotonHost host, in Contact contact, Func<int> clickCount)
    {
        if ((contact.Flags & Primary) != 0)
        {
            foreach (var (id, other) in _down.ToArray())
                if (other.Kind == contact.Kind) Taken(host, id);
        }
        var alone = _down.Count == 0;
        var asksForMenu = (contact.Flags & SecondButton) != 0;
        _down[contact.Id] = (contact.Kind, asksForMenu);
        if (!asksForMenu)
            host.PressDown(contact.X, contact.Y, alone ? clickCount() : 1, contact.Modifiers, contact.Kind,
                stylus: contact.Stylus, pointer: PointerOf(contact.Id));
    }

    /// <summary>A pointer moved: its press follows it, and a pen over the surface hovers. A finger is never over the
    /// surface without touching it.</summary>
    public void Move(PhotonHost host, in Contact contact)
    {
        var follows = _down.TryGetValue(contact.Id, out var held) && !held.AsksForMenu;
        var hovers = !_down.ContainsKey(contact.Id) && contact.Kind == PointerKind.Stylus && (contact.Flags & InContact) == 0;
        if (follows || hovers)
            host.PointerMove(contact.X, contact.Y, contact.Kind, contact.Modifiers, stylus: contact.Stylus,
                pointer: PointerOf(contact.Id));
    }

    /// <summary>A pointer left the surface: its press ends there, its menu is asked for there, or, when Windows took it
    /// away, nothing it was doing lands.</summary>
    public void Up(PhotonHost host, in Contact contact)
    {
        if ((contact.Flags & Canceled) != 0)
        {
            Taken(host, contact.Id);
            return;
        }
        if (!_down.Remove(contact.Id, out var held)) return;
        if (held.AsksForMenu)
            host.ContextRequest(contact.X, contact.Y, contact.Kind, modifiers: contact.Modifiers,
                pointer: PointerOf(contact.Id));
        else host.PressUp(contact.X, contact.Y, contact.Kind, stylus: contact.Stylus, pointer: PointerOf(contact.Id));
    }

    /// <summary>A pointer went out of the digitizer's range, or off the window: a pen's hover ends. A finger left none, and
    /// one that touches is still followed.</summary>
    public void Leave(PhotonHost host, in Contact contact)
    {
        if (contact.Kind == PointerKind.Stylus && !_down.ContainsKey(contact.Id)) host.PointerLeave(PointerOf(contact.Id));
    }

    /// <summary>Another window took the pointer <paramref name="id"/>, or the system did: its press is a cancel.</summary>
    public void Taken(PhotonHost host, uint id)
    {
        if (_down.Remove(id, out var held) && !held.AsksForMenu) host.PointerCancel(held.Kind, pointer: PointerOf(id));
    }

    /// <summary>The system ended the mode the window was in: every press is a cancel.</summary>
    public void TakenAll(PhotonHost host)
    {
        foreach (var id in _down.Keys.ToArray()) Taken(host, id);
    }
}
