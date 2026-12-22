using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// Where the window's client area stands on the screen and at what scale: what turns a node's bounds,
/// in client dp, into the physical screen pixels UI Automation speaks (the process is per-monitor-v2
/// aware), and a point UI Automation asks about back into client dp. Read at each query: the window
/// moves between two.
/// </summary>
/// <param name="X">The client area's left edge on the screen, in physical pixels.</param>
/// <param name="Y">The client area's top edge on the screen, in physical pixels.</param>
/// <param name="Scale">Physical pixels per dp, the window's DPI over 96.</param>
internal readonly record struct UiaScreen(double X, double Y, double Scale)
{
    /// <summary>A node's bounds on the screen: left, top, width and height, in physical pixels.</summary>
    public (double Left, double Top, double Width, double Height) ToScreen(Rect bounds) =>
        (X + bounds.X * Scale, Y + bounds.Y * Scale, bounds.Width * Scale, bounds.Height * Scale);

    /// <summary>A point on the screen, in physical pixels, in the client area's dp.</summary>
    public (float X, float Y) ToClient(double x, double y) =>
        ((float)((x - X) / Scale), (float)((y - Y) / Scale));
}
