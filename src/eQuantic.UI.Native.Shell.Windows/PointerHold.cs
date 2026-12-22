namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// The pointer a drag holds on Windows (#1664), while the host says so (<c>PhotonHost.HoldsPointer</c>): the cursor
/// hides and waits at the window's centre, the place farthest from every edge, and is warped back there after every
/// move, so each move's distance from it is the pointer's travel, with the system's own acceleration, and the travel
/// never meets the screen's edge. The press's capture brings every move to the window wherever the cursor is. When the
/// hold ends, the cursor goes back to where it began.
/// <para>
/// The arithmetic is here and the system's calls behind <see cref="ISystem"/>, so a test reads the travel a fake
/// system's moves add up to; <c>PhotonWindow</c> is the system, over <c>SetCursorPos</c> and <c>SetCursor</c>.
/// </para>
/// </summary>
internal sealed class PointerHold(PointerHold.ISystem system)
{
    /// <summary>What holding asks of Windows, in the window's client pixels.</summary>
    internal interface ISystem
    {
        /// <summary>Where the hidden cursor waits: the centre of the part of the client area on the screen.</summary>
        (int X, int Y) Park();

        /// <summary>Puts the cursor at a point of the client area, and answers where it landed: the system keeps the
        /// cursor on the screen.</summary>
        (int X, int Y) PlaceCursor(int x, int y);

        /// <summary>Hides the cursor until a shape is set again.</summary>
        void HideCursor();
    }

    private (int X, int Y) _park;

    /// <summary>Whether the pointer is held now.</summary>
    public bool Holding { get; private set; }

    /// <summary>Where the hold began, in client pixels: where the cursor shows again when it ends.</summary>
    public (int X, int Y) Began { get; private set; }

    /// <summary>Where the pointer would be had the screen no edge, in client pixels: where the hold began, plus every
    /// move since.</summary>
    public (int X, int Y) At { get; private set; }

    /// <summary>Holds the pointer from client point (<paramref name="x"/>, <paramref name="y"/>), where it is now.</summary>
    public void Begin(int x, int y)
    {
        Holding = true;
        Began = (x, y);
        At = (x, y);
        system.HideCursor();
        // Where the cursor landed is the park: a park the system moved onto the screen would otherwise read as a move
        // at every echo, and the travel would run by itself.
        var park = system.Park();
        _park = system.PlaceCursor(park.X, park.Y);
    }

    /// <summary>
    /// A move reached the window with the cursor at client point (<paramref name="x"/>, <paramref name="y"/>): its
    /// distance from the park is the pointer's travel, which <see cref="At"/> now carries, and the cursor goes back to
    /// the park. False for a move that went nowhere: the echo of the cursor's own return to the park.
    /// </summary>
    public bool Moved(int x, int y)
    {
        if (!Holding || (x == _park.X && y == _park.Y)) return false;
        At = (At.X + x - _park.X, At.Y + y - _park.Y);
        system.PlaceCursor(_park.X, _park.Y);
        return true;
    }

    /// <summary>Ends the hold: the cursor goes back to where it began, still hidden until the window sets its shape.</summary>
    public void End()
    {
        if (!Holding) return;
        Holding = false;
        system.PlaceCursor(Began.X, Began.Y);
    }
}
