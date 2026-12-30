using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Android;

/// <summary>
/// Where the app's view is in its window, in pixels. Android measures what covers the screen (the bars, a
/// cutout, the keyboard) from the WINDOW's edges, and the view is the window only when the app is drawn edge
/// to edge. Drawn between the bars, the view already stands clear of them, and a bar read as its own would
/// be padded twice (#3304).
/// </summary>
internal readonly record struct ViewInWindow(int X, int Y, int Width, int Height, int WindowWidth, int WindowHeight)
{
    /// <summary>
    /// How much of THIS view is covered from each side, in dp, by what covers that much of the window from
    /// the same side, in pixels. None of a side the view does not reach.
    /// </summary>
    internal EdgeInsets Covered(int left, int top, int right, int bottom, float scale) => new(
        Reached(left, X) / scale,
        Reached(top, Y) / scale,
        Reached(right, WindowWidth - (X + Width)) / scale,
        Reached(bottom, WindowHeight - (Y + Height)) / scale);

    /// <summary>What is left of a cover once the room between the view and the window's edge is taken off it.</summary>
    private static int Reached(int cover, int room) => cover <= 0 ? 0 : Math.Max(0, cover - Math.Max(0, room));
}
