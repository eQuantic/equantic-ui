namespace eQuantic.UI.Native.Shell.MacOS;

/// <summary>
/// The pointer a drag holds on macOS (#1664), while the host says so (<c>PhotonHost.HoldsPointer</c>): the cursor is
/// detached from the mouse and hidden, so it stays where the hold began however far the mouse goes, and each event's
/// own delta (<c>NSEvent.deltaX</c>/<c>deltaY</c>, in points, down being positive as the UI's coordinates are) is the
/// pointer's travel. When the hold ends, the cursor is attached again and shows where it was: where the hold began.
/// <para>
/// The arithmetic is here and the system's calls behind <see cref="ISystem"/>, so a test reads the travel a fake
/// system's deltas add up to; <c>PhotonWindow</c> is the system, over
/// <c>CGAssociateMouseAndMouseCursorPosition</c> and <c>NSCursor</c>.
/// </para>
/// </summary>
internal sealed class MacPointerHold(MacPointerHold.ISystem system)
{
    /// <summary>What holding asks of macOS.</summary>
    internal interface ISystem
    {
        /// <summary>Detaches the cursor from the mouse and hides it: the mouse's events still carry their deltas.</summary>
        void Detach();

        /// <summary>Attaches the cursor to the mouse again and shows it, where it was detached.</summary>
        void Attach();
    }

    /// <summary>Whether the pointer is held now.</summary>
    public bool Holding { get; private set; }

    /// <summary>Where the pointer would be had the screen no edge, in points: where the hold began, plus every delta
    /// since.</summary>
    public (float X, float Y) At { get; private set; }

    /// <summary>Holds the pointer from (<paramref name="x"/>, <paramref name="y"/>), where it is now.</summary>
    public void Begin(float x, float y)
    {
        Holding = true;
        At = (x, y);
        system.Detach();
    }

    /// <summary>An event moved the mouse by (<paramref name="deltaX"/>, <paramref name="deltaY"/>) points, which
    /// <see cref="At"/> now carries.</summary>
    public void Moved(double deltaX, double deltaY)
    {
        if (!Holding) return;
        At = (At.X + (float)deltaX, At.Y + (float)deltaY);
    }

    /// <summary>Ends the hold: the cursor shows again where it began.</summary>
    public void End()
    {
        if (!Holding) return;
        Holding = false;
        system.Attach();
    }
}
