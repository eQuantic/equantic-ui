using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// What a window of this shell keeps for itself under a <see cref="WindowChrome"/>, which its host lays the app out by.
/// The window and the picture drawn with no window (<c>--Eq:Photon:ScreenshotPath</c>) both ask here, so the picture shows
/// the layout the window has: the headless path answered nothing, and ran a toolbar under the caption buttons (#2733).
/// </summary>
/// <param name="SafeArea">Whatever the system kept for itself is a safe area, exactly as a phone's notch is.</param>
/// <param name="Controls">WHERE in that strip the controls sit: the three caption buttons at the END. A toolbar that is
/// the title bar asks for <see cref="SafeEdges.WindowControls"/> and keeps clear of them; on a Mac the same node keeps
/// clear of the traffic lights at the start.</param>
internal readonly record struct WindowInsets(EdgeInsets SafeArea, EdgeInsets Controls)
{
    /// <summary>How tall the strip the window controls sit in is, under <see cref="WindowChrome.Unified"/>
    /// — Windows 11's own caption height. Reported as a top safe-area inset, so an app insets its own
    /// toolbar the same way it insets under a phone's notch.</summary>
    internal const float TitleBarHeight = 32;

    /// <summary>Windows 11 draws its caption buttons 46 wide; ours match, so muscle memory does.</summary>
    internal const float CaptionButtonWidth = 46;

    /// <summary>The insets of a window drawn with <paramref name="chrome"/>: none under a bar the system draws, since the
    /// app's content starts below it.</summary>
    public static WindowInsets Of(WindowChrome chrome) => chrome == WindowChrome.Unified
        ? new(new EdgeInsets(0, TitleBarHeight, 0, 0), new EdgeInsets(0, TitleBarHeight, 3 * CaptionButtonWidth, 0))
        : default;
}
