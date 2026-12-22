using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.MacOS;

/// <summary>
/// What a window of this shell keeps for itself under a <see cref="WindowChrome"/>, which its host lays the app out by.
/// The window and the picture drawn with no window (<c>--Eq:Photon:ScreenshotPath</c>) both ask here, so the picture shows
/// the layout the window has: the headless path answered nothing, and drew a toolbar under the traffic lights (#2733).
/// </summary>
/// <param name="SafeArea">Whatever the system kept for itself is a safe area, exactly as a phone's notch is.</param>
/// <param name="Controls">WHERE in that strip the controls sit: the traffic lights' corner at the START, as wide as the
/// three of them and the margin the handoff leaves after them. A toolbar that is the title bar asks for
/// <see cref="SafeEdges.WindowControls"/> and keeps clear of it; on Windows the same node keeps clear of the caption
/// buttons at the END.</param>
internal readonly record struct WindowInsets(EdgeInsets SafeArea, EdgeInsets Controls)
{
    /// <summary>How tall the strip the window controls sit in is. Reported as a top safe-area inset
    /// under <see cref="WindowChrome.Unified"/>, so an app insets its own toolbar the same way it
    /// insets under a phone's notch.</summary>
    private const float TitleBarHeight = 28;

    /// <summary>How far the traffic lights reach into the strip from the start: three 12pt buttons,
    /// two 8pt gaps, the 12pt margin before and a matching one after.</summary>
    private const float TrafficLightsWidth = 74;

    /// <summary>The insets of a window drawn with <paramref name="chrome"/>: none under a bar the system draws, since the
    /// app's content starts below it.</summary>
    public static WindowInsets Of(WindowChrome chrome) => chrome == WindowChrome.Unified
        ? new(new EdgeInsets(0, TitleBarHeight, 0, 0), new EdgeInsets(TrafficLightsWidth, TitleBarHeight, 0, 0))
        : default;
}
