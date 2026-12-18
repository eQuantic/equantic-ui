using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using eQuantic.UI.Native.Shell.Windows;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A press on Windows ends, whatever takes the mouse from it (#2428). The window captures the mouse when a press goes
/// down, so a drag that leaves it still reports its release. When something else takes the capture before the button
/// is released (Alt+Tab, a system dialog, another window), the release goes to that window, and Win32 tells the one that
/// lost it with <c>WM_CAPTURECHANGED</c>, or cancels the mode with <c>WM_CANCELMODE</c>. The press then ends with a
/// cancel, as a touch the system takes away does on iOS and Android, and as AppKit's tracking loop guarantees the Mac.
/// <para>
/// These cases run the real window and its real window procedure: a press goes down in it, and another window of the
/// same thread takes the capture, which is what Win32 answers with <c>WM_CAPTURECHANGED</c>.
/// </para>
/// </summary>
[SupportedOSPlatform("windows")]
public class WindowsPressCaptureTests
{
    /// <summary>The message that asks the other window to take the mouse (<c>WM_APP</c> + 1).</summary>
    private const uint TakeTheCapture = 0x8000 + 1;

    [UnmanagedCallersOnly]
    private static nint TakerProcedure(nint hwnd, uint message, nuint wParam, nint lParam)
    {
        if (message != TakeTheCapture) return DefWindowProcW(hwnd, message, wParam, lParam);
        SetCapture(hwnd);
        return 0;
    }

    private static nint At(int x, int y) => (y << 16) | (x & 0xFFFF);

    /// <summary>
    /// Runs a window whose whole client area is a listener, and a second window of the same thread that takes the mouse
    /// when asked. Once the window has drawn, <paramref name="drive"/> posts its messages to the two windows from another
    /// thread, which reach their procedures in order on this one. Answers what the listener heard.
    /// </summary>
    private static List<PointerPhase> Heard(Action<IntPtr, IntPtr> drive)
    {
        var heard = new List<PointerPhase>();
        var root = new Listener(new Box(new BoxStyle { Width = SizeValue.Fill, Height = SizeValue.Fill }))
        {
            Behavior = HitTestBehavior.Opaque,
            OnPointerDown = e => heard.Add(e.Phase),
            OnPointerUp = e => heard.Add(e.Phase),
            OnPointerCancel = e => heard.Add(e.Phase),
        };
        var suffix = Guid.NewGuid().ToString("N");
        var className = "eq-press-capture-" + suffix;
        var takerName = "eq-capture-taker-" + suffix;
        var taker = CreateTaker(takerName);
        try
        {
            var window = new PhotonWindow(className, "Press capture", 320, 240, smoothScroll: false);
            var driving = Task.Run(async () =>
            {
                var deadline = DateTime.UtcNow.AddSeconds(30);
                while (window.FramesPresented < 3)
                {
                    if (DateTime.UtcNow > deadline) throw new TimeoutException("The window drew no frame in 30 s.");
                    await Task.Delay(10);
                }
                var photon = FindWindowW(className, null);
                photon.Should().NotBe(IntPtr.Zero, "the window is open");
                drive(photon, taker);
            });
            window.Run(root, PhotonTheme.Instance, ThemeMode.Light, maxFrames: 90);
            driving.GetAwaiter().GetResult();
        }
        finally
        {
            DestroyWindow(taker);
        }
        return heard;
    }

    private static unsafe IntPtr CreateTaker(string className)
    {
        fixed (char* name = className)
        {
            var wndClass = new WNDCLASSEXW
            {
                Size = (uint)sizeof(WNDCLASSEXW),
                WndProc = (IntPtr)(delegate* unmanaged<nint, uint, nuint, nint, nint>)&TakerProcedure,
                Instance = GetModuleHandleW(null),
                ClassName = (IntPtr)name,
            };
            RegisterClassExW(&wndClass).Should().NotBe((ushort)0, "the taker's class registers");
        }
        var taker = CreateWindowExW(0, className, "Taker", 0, 0, 0, 10, 10, IntPtr.Zero, IntPtr.Zero,
            GetModuleHandleW(null), IntPtr.Zero);
        taker.Should().NotBe(IntPtr.Zero, "the taker is a window of this thread");
        return taker;
    }

    [WindowsFact]
    public void APressWhoseCaptureAnotherWindowTakes_EndsWithACancel()
    {
        var heard = Heard((photon, taker) =>
        {
            PostMessageW(photon, WM_LBUTTONDOWN, 1, At(40, 40));
            PostMessageW(taker, TakeTheCapture, 0, 0);
        });

        heard.Should().Equal([PointerPhase.Down, PointerPhase.Cancel],
            "the release went to the window that took the mouse, so the press ends with a cancel");
    }

    [WindowsFact]
    public void APressTheSystemCancelsTheModeOf_EndsWithACancel()
    {
        var heard = Heard((photon, _) =>
        {
            PostMessageW(photon, WM_LBUTTONDOWN, 1, At(40, 40));
            PostMessageW(photon, WM_CANCELMODE, 0, 0);
        });

        heard.Should().Equal([PointerPhase.Down, PointerPhase.Cancel]);
    }

    [WindowsFact]
    public void APressReleasedInTheWindow_EndsWithAnUp_ThoughItsOwnReleaseOfTheCaptureChangesIt()
    {
        var heard = Heard((photon, _) =>
        {
            PostMessageW(photon, WM_LBUTTONDOWN, 1, At(40, 40));
            PostMessageW(photon, WM_LBUTTONUP, 0, At(40, 40));
        });

        heard.Should().Equal([PointerPhase.Down, PointerPhase.Up],
            "the window's own ReleaseCapture sends WM_CAPTURECHANGED too, and a release is never a cancel");
    }
}
