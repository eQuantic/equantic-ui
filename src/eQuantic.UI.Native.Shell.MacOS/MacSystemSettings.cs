using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.MacOS;

/// <summary>
/// The macOS shell's one read of what the person told their system (#499): the mode, Increase
/// Contrast and Reduce Motion, as <see cref="AppleAppearance"/> reads them, and the type scale.
/// The window builds its host from it, and so does the screenshot path, so neither can state a
/// setting the Mac was never asked about. While the window is open it reads this again whenever macOS
/// announces a change, and hands the read to a <c>SystemSettingsFollower</c> (#1382,
/// <see cref="MacSettingsObserver"/>).
/// <para>
/// The type scale is 1, and not because macOS has no text size: it has one, System Settings,
/// Accessibility, Display, Text size, which applies to the apps that pane lists (all Apple's) and to
/// the system's own surfaces. Apple offers any other app no public read of it and no announcement of
/// its change: AppKit keeps its content size category and the notification of its change out of the
/// SDK's headers, and App Review accepts only public API. So a Photon app draws its text at the size
/// the theme gives it, as every third-party AppKit app's content is, and reads no private preference
/// in its place. The day Apple declares the read, this asks it as the iOS shell asks <c>UIFont</c>,
/// and nothing else in the SDK moves (#1382, its design's D4).
/// </para>
/// </summary>
internal static class MacSystemSettings
{
    /// <summary>The system's settings, the mode included: an app that fixed one lays it over this.</summary>
    internal static SystemSettings Read() => new()
    {
        Mode = AppleAppearance.Resolve() ?? ThemeMode.Light,
        Contrast = AppleAppearance.Contrast(),
        ReducedMotion = AppleAppearance.ReducedMotion(),
        // No public read of the person's text size exists on macOS (the summary says why), so the
        // body text is drawn at the size the app gave it.
        TypeScale = TypeScale.Proportional(1),
    };
}
