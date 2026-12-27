using eQuantic.UI.Primitives;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// The system-drawn title bar in the app's mode. The system's own choice of mode is read with the other settings
/// the person told Windows (<see cref="WindowsSettings"/>, #499).
/// </summary>
public static class WindowsTheme
{
    /// <summary>The system-drawn title bar follows the app's mode: without this a dark app opens
    /// under a white caption, which reads as two apps in one frame.</summary>
    public static unsafe void ApplyToTitleBar(IntPtr hwnd, ThemeMode mode)
    {
        int dark = mode == ThemeMode.Dark ? 1 : 0;
        DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, &dark, sizeof(int));
    }
}
