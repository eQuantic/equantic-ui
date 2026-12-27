using System.Runtime.Versioning;
using FluentAssertions;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>What a test does to its window before it asks for a point of the screen (#2628).</summary>
[SupportedOSPlatform("windows")]
public class ScreenPointTests
{
    private const uint Popup = 0x80000000;

    /// <summary>
    /// The shell creates its window hidden and shows it once it can draw, so a test that found the window by its class may
    /// hold one that is not on the screen yet. Put on top, it is.
    /// </summary>
    [WindowsFact]
    public void AWindowStillHidden_IsShownWhenItIsPutOnTop()
    {
        var hwnd = CreateWindowExW(0, "#32770", "Not shown yet", Popup, 0, 0, 40, 40, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero,
            IntPtr.Zero);
        hwnd.Should().NotBe(IntPtr.Zero, "the window opens");
        try
        {
            IsWindowVisible(hwnd).Should().BeFalse("nothing has shown it");

            ScreenPoint.PutOnTop(hwnd);

            IsWindowVisible(hwnd).Should().BeTrue("a window on top of the others is on the screen");
        }
        finally
        {
            DestroyWindow(hwnd);
        }
    }
}
