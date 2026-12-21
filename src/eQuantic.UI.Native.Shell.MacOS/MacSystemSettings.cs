using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.MacOS;

/// <summary>
/// The macOS shell's one read of what the person told their system (#499): the mode, Increase
/// Contrast and Reduce Motion, as <see cref="AppleAppearance"/> reads them, and the type scale.
/// The window builds its host from it, and so does the screenshot path, so neither can state a
/// setting the Mac was never asked about.
/// <para>
/// Following a change while the window is open is #1382: it will hand a fresh read of this to a
/// <c>SystemSettingsFollower</c> on <c>NSWorkspace</c>'s accessibility notification.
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
        // The platform's own factor: macOS has no text size setting for an app's type ("macOS doesn't
        // support Dynamic Type"), so its body text is drawn at the size the app gave it.
        TypeScale = TypeScale.Proportional(1),
    };
}
