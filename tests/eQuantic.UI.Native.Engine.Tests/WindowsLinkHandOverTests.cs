using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Native.Shell.Windows;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A link opened while the app runs is handed to its window with a limit (#2734). The windows here are real: one whose
/// thread takes no message, which held the process Windows had just started for good, and the shell's own, whose app is
/// slow with the link it took.
/// </summary>
[SupportedOSPlatform("windows")]
public class WindowsLinkHandOverTests
{
    private static readonly Uri Link = new("acme://activate?code=secret");

    /// <summary>What a call may take past the limit on a loaded machine.</summary>
    private static readonly TimeSpan Slack = TimeSpan.FromSeconds(3);

    /// <summary>What reached <see cref="SilentProcedure"/>. One test uses it, and the assembly's run one at a time.</summary>
    private static int _links;

    [UnmanagedCallersOnly]
    private static nint SilentProcedure(nint hwnd, uint message, nuint wParam, nint lParam)
    {
        if (message != WM_COPYDATA) return DefWindowProcW(hwnd, message, wParam, lParam);
        Interlocked.Increment(ref _links);
        return 1;
    }

    /// <summary>
    /// The window's thread is held by a wait that takes no message, as an app busy with something long is. The process
    /// that has the link gives up within the limit and starts with it, and the window never gets it, however late its
    /// thread takes messages again: the link is opened once.
    /// </summary>
    [WindowsFact]
    public void ALinkForAWindowThatDoesNotAnswer_OpensInAWindowOfItsOwn()
    {
        _links = 0;
        var className = "EQPhoton.Silent." + Guid.NewGuid().ToString("N");
        using var open = new ManualResetEventSlim();
        using var held = new ManualResetEvent(initialState: false);
        Exception? failure = null;
        var silent = new Thread(() =>
        {
            try { HoldAWindow(className, open, held); }
            catch (Exception error) { failure = error; open.Set(); }
        });
        silent.Start();
        open.Wait(TimeSpan.FromSeconds(30)).Should().BeTrue("the silent window opens");
        failure.Should().BeNull();

        var relay = new DeepLinkRelay();
        var said = new StringWriter();
        var console = System.Console.Out;
        var clock = Stopwatch.StartNew();
        Task<bool> starting;
        bool ended;
        try
        {
            System.Console.SetOut(said);
            starting = Task.Run(() => WindowsDeepLinks.Start(relay, Link,
                url => WindowsDeepLinks.ForwardToRunningInstance(className, url)));
            ended = Task.WhenAny(starting, Task.Delay(WindowsDeepLinks.HandOverLimit + Slack)).GetAwaiter().GetResult() == starting;
        }
        finally
        {
            clock.Stop();
            System.Console.SetOut(console);
            held.Set();
            silent.Join();
        }

        ended.Should().BeTrue($"nobody answers, and the process that has the link waited {clock.Elapsed.TotalSeconds:F1} s");
        starting.GetAwaiter().GetResult().Should().BeTrue("it opens a window of its own");
        relay.Launch.Should().Be(Link, "with the link it was started with");
        said.ToString().Should().Contain("does not answer", "the log says why").And.NotContain("secret");
        _links.Should().Be(0, "a link given up on is taken back, so no window opens it a second time");
    }

    /// <summary>
    /// The window answers when it takes the link, and its app hears it afterwards. An app that needs longer than the limit
    /// for a link it took would otherwise be opened a second time, with the same link.
    /// </summary>
    [WindowsFact]
    public void AWindowThatTakesALink_AnswersBeforeItsAppIsDoneWithIt()
    {
        var className = "EQPhoton.Taking." + Guid.NewGuid().ToString("N");
        using var answered = new ManualResetEventSlim();
        string? taken = null;
        var answeredFirst = false;
        var window = new PhotonWindow(className, "Taking", 240, 160)
        {
            OnCopyData = text =>
            {
                taken = text;
                answeredFirst = answered.Wait(WindowsDeepLinks.HandOverLimit + Slack);
            },
        };
        var sending = Task.Run(async () =>
        {
            var deadline = DateTime.UtcNow.AddSeconds(30);
            while (window.FramesPresented < 3)
            {
                if (DateTime.UtcNow > deadline) throw new TimeoutException("The window drew no frame in 30 s.");
                await Task.Delay(10);
            }
            var took = WindowsDeepLinks.ForwardToRunningInstance(className, Link);
            answered.Set();
            return took;
        });

        window.Run(new Box(new BoxStyle()), PhotonTheme.Instance, ThemeMode.Light, maxFrames: 90);

        sending.GetAwaiter().GetResult().Should().BeTrue("the running window took the link");
        taken.Should().Be(Link.OriginalString);
        answeredFirst.Should().BeTrue("the process that sent the link is let go while the app still handles it");
    }

    /// <summary>
    /// A link opened while the app is minimized is a link the person wants to see: the window leaves the taskbar and is in
    /// front of every other when its app hears the link (#2742). Read inside the callback, so the app that draws its answer
    /// to the link draws it where the person looks.
    /// </summary>
    [WindowsFact]
    public void AMinimizedWindowThatTakesALink_IsRestoredInFront()
    {
        var className = "EQPhoton.Forward." + Guid.NewGuid().ToString("N");
        var minimized = false;
        var restored = false;
        var inFront = false;
        var window = new PhotonWindow(className, "Forward", 240, 160)
        {
            OnCopyData = _ =>
            {
                var own = FindWindowW(className, null);
                restored = !IsIconic(own);
                inFront = GetForegroundWindow() == own;
            },
        };
        var sending = Task.Run(async () =>
        {
            var deadline = DateTime.UtcNow.AddSeconds(30);
            while (window.FramesPresented < 3)
            {
                if (DateTime.UtcNow > deadline) throw new TimeoutException("The window drew no frame in 30 s.");
                await Task.Delay(10);
            }
            var own = FindWindowW(className, null);
            ShowWindow(own, SW_MINIMIZE);
            minimized = IsIconic(own);
            var took = WindowsDeepLinks.ForwardToRunningInstance(className, Link);
            // Closed from here, since a window that stayed minimized draws no more frames to count.
            PostMessageW(own, WM_CLOSE, 0, 0);
            return took;
        });

        window.Run(new Box(new BoxStyle()), PhotonTheme.Instance, ThemeMode.Light, maxFrames: 100_000);

        sending.GetAwaiter().GetResult().Should().BeTrue("the running window took the link");
        minimized.Should().BeTrue("the window was in the taskbar when the link came");
        restored.Should().BeTrue("a link brings the window out of the taskbar");
        inFront.Should().BeTrue("and in front of the window the link was clicked in");
    }

    /// <summary>Opens a window, takes no message until <paramref name="held"/> is set, and then takes them all.</summary>
    private static unsafe void HoldAWindow(string className, ManualResetEventSlim open, ManualResetEvent held)
    {
        fixed (char* name = className)
        {
            var wndClass = new WNDCLASSEXW
            {
                Size = (uint)sizeof(WNDCLASSEXW),
                WndProc = (IntPtr)(delegate* unmanaged<nint, uint, nuint, nint, nint>)&SilentProcedure,
                Instance = GetModuleHandleW(null),
                ClassName = (IntPtr)name,
            };
            RegisterClassExW(&wndClass).Should().NotBe((ushort)0, "the silent window's class registers");
        }
        var hwnd = CreateWindowExW(0, className, "Silent", 0, 0, 0, 10, 10, IntPtr.Zero, IntPtr.Zero,
            GetModuleHandleW(null), IntPtr.Zero);
        hwnd.Should().NotBe(IntPtr.Zero, "the silent window is a window of this thread");
        open.Set();

        held.WaitOne();
        MSG message;
        while (PeekMessageW(&message, IntPtr.Zero, 0, 0, PM_REMOVE)) DispatchMessageW(&message);
        DestroyWindow(hwnd);
    }
}
