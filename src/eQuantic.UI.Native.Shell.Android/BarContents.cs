using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Android;

/// <summary>
/// How Android's bars draw what they hold: the clock and the icons at the top, the handle or the buttons of the
/// navigation. True is dark, false is light, and null is a bar the app does not stand behind, which is the system's
/// to draw. Nothing in Android looks at the app under a bar, so over a light screen the clock could not be seen (#881).
/// </summary>
/// <param name="Status">Whether the status bar's are dark.</param>
/// <param name="Navigation">Whether the navigation bar's are dark.</param>
internal readonly record struct BarContents(bool? Status, bool? Navigation)
{
    /// <summary>
    /// Dark over a screen drawn light, and light over one drawn dark, for each bar that covers the app. Below Android 15
    /// the view stands between the bars, on a ground of the system's own, so none does.
    /// </summary>
    /// <param name="mode">The mode the app draws in, its own choice or the system's.</param>
    /// <param name="covered">How much of the app's view the bars cover, from each side: the system's measure, in dp.</param>
    internal static BarContents Over(ThemeMode mode, EdgeInsets covered)
    {
        bool? dark = mode == ThemeMode.Light;
        return new(
            covered.Top.Value > 0 ? dark : null,
            // Turned on its side, a phone with three buttons has them at the side.
            covered.Bottom.Value > 0 || covered.Start.Value > 0 || covered.End.Value > 0 ? dark : null);
    }
}
