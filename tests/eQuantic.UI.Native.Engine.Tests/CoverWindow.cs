using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using FluentAssertions;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A plain Windows window over another one, on top of every window that does not stay on top itself, until it is
/// disposed (#2628). It is not one of the shell's, which opens one window per process, and it answers from a thread of
/// its own, as another program's would.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe class CoverWindow : IDisposable
{
    /// <summary>What the window is called, for a failure that found it.</summary>
    public const string Title = "Over the button";

    // The class of Windows' own dialogs, which takes the pointer over its whole face.
    private const string DialogClass = "#32770";
    private const uint StaysOnTop = 0x00000008;
    private const uint TakesNoActivation = 0x08000000;
    private const uint PopupShown = 0x90000000;

    [DllImport("user32.dll")]
    private static extern int GetMessageW(MSG* message, IntPtr hwnd, uint first, uint last);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostThreadMessageW(uint thread, uint message, nuint wParam, nint lParam);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    private readonly Thread _thread;
    private uint _threadId;

    /// <summary>Opens a window over the whole of <paramref name="covered"/>'s, and returns once it is there.</summary>
    public CoverWindow(IntPtr covered)
    {
        RECT box;
        GetWindowRect(covered, &box).Should().BeTrue("the window to cover has a place");
        var place = box;
        var hwnd = IntPtr.Zero;
        using var opened = new ManualResetEventSlim();
        _thread = new Thread(() =>
        {
            _threadId = GetCurrentThreadId();
            hwnd = CreateWindowExW(StaysOnTop | TakesNoActivation, DialogClass, Title, PopupShown,
                place.Left, place.Top, place.Width, place.Height, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            opened.Set();
            if (hwnd == IntPtr.Zero) return;
            MSG message;
            while (GetMessageW(&message, IntPtr.Zero, 0, 0) > 0) DispatchMessageW(&message);
            DestroyWindow(hwnd);
        });
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        opened.Wait(TimeSpan.FromSeconds(20)).Should().BeTrue("the covering window's thread answers");
        hwnd.Should().NotBe(IntPtr.Zero, "the covering window opens");
    }

    public void Dispose()
    {
        PostThreadMessageW(_threadId, WM_QUIT, 0, 0);
        _thread.Join(TimeSpan.FromSeconds(20)).Should().BeTrue("the covering window closes");
    }
}
