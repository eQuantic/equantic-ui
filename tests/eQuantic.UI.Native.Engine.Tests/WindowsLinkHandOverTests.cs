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
/// A link opened while the app runs is handed to its window with a limit (#2734), and that window comes to the front
/// (#2742). The windows here are real: one of the test's own, which takes no message until it is let, and the shell's.
/// </summary>
[SupportedOSPlatform("windows")]
public partial class WindowsLinkHandOverTests
{
    private const uint WM_NULL = 0;
    private const uint GW_OWNER = 4;

    private static readonly Uri Link = new("acme://activate?code=secret");

    /// <summary>What a call may take past the limit on a loaded machine.</summary>
    private static readonly TimeSpan Slack = TimeSpan.FromSeconds(3);

    /// <summary>What reached <see cref="PlainProcedure"/>, and what it answers a link with. The assembly's tests run one at
    /// a time.</summary>
    private static int _links;
    private static nint _answer;

    [UnmanagedCallersOnly]
    private static nint PlainProcedure(nint hwnd, uint message, nuint wParam, nint lParam)
    {
        if (message != WM_COPYDATA) return DefWindowProcW(hwnd, message, wParam, lParam);
        Interlocked.Increment(ref _links);
        return _answer;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsHungAppWindow(IntPtr hwnd);

    [LibraryImport("user32.dll")]
    private static partial IntPtr GetWindow(IntPtr hwnd, uint which);

    /// <summary>
    /// The window's thread is held by a wait that takes no message, as an app busy with something long is. The process
    /// that has the link gives up within the limit and starts with it, and the window never gets it, however late its
    /// thread takes messages again: the link is opened once.
    /// </summary>
    [WindowsFact]
    public void ALinkForAWindowThatDoesNotAnswer_OpensInAWindowOfItsOwn()
    {
        var relay = new DeepLinkRelay();
        (bool Ended, bool Answer, string Said) starting;
        using (var silent = new PlainWindow(answer: 1))
        {
            starting = HandOver(silent, () => WindowsDeepLinks.Start(relay, Link,
                url => WindowsDeepLinks.ForwardToRunningInstance(silent.ClassName, url)), WindowsDeepLinks.HandOverLimit + Slack);
        }

        starting.Ended.Should().BeTrue("nobody answers, and the process that has the link gives up at the limit");
        starting.Answer.Should().BeTrue("it opens a window of its own");
        relay.Launch.Should().Be(Link, "with the link it was started with");
        starting.Said.Should().Contain("does not answer", "the log says why").And.NotContain("secret");
        _links.Should().Be(0, "a link given up on is taken back, so no window opens it a second time");
    }

    /// <summary>
    /// A window whose thread has taken no message for five seconds is one Windows calls hung, and the process that has a
    /// link does not wait for it at all.
    /// </summary>
    [WindowsFact]
    public void ALinkForAWindowWindowsCallsHung_IsNotWaitedFor()
    {
        using var silent = new PlainWindow(answer: 1);
        Until(() => IsHungAppWindow(silent.Handle), "Windows calls the silent window hung");

        var handing = HandOver(silent, () => WindowsDeepLinks.ForwardToRunningInstance(silent.ClassName, Link),
            WindowsDeepLinks.HandOverLimit / 2);

        handing.Ended.Should().BeTrue("a hung window is given up on at once, not at the limit");
        handing.Answer.Should().BeFalse("nobody took the link");
        handing.Said.Should().Contain("does not answer").And.NotContain("secret");
    }

    /// <summary>A window that answers that it did not take the link leaves it to the process that has it, which says so.</summary>
    [WindowsFact]
    public void ALinkAWindowRefuses_IsSaidSoInTheLog()
    {
        using var refusing = new PlainWindow(answer: 0);
        refusing.Release();

        var handing = HandOver(refusing, () => WindowsDeepLinks.ForwardToRunningInstance(refusing.ClassName, Link),
            WindowsDeepLinks.HandOverLimit + Slack);

        handing.Ended.Should().BeTrue();
        handing.Answer.Should().BeFalse("nobody took the link");
        handing.Said.Should().Contain("refused the link", "the log says why").And.NotContain("secret");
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
        var took = false;
        var window = new PhotonWindow(className, "Taking", 240, 160)
        {
            OnCopyData = text =>
            {
                taken = text;
                answeredFirst = answered.Wait(WindowsDeepLinks.HandOverLimit + Slack);
            },
        };

        Drive(window, className, _ =>
        {
            took = WindowsDeepLinks.ForwardToRunningInstance(className, Link);
            answered.Set();
        });

        took.Should().BeTrue("the running window took the link");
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
        var took = false;
        var window = new PhotonWindow(className, "Forward", 240, 160)
        {
            OnCopyData = _ =>
            {
                var own = FindWindowW(className, null);
                restored = !IsIconic(own);
                inFront = GetForegroundWindow() == own;
            },
        };

        Drive(window, className, own =>
        {
            ShowWindow(own, SW_MINIMIZE);
            minimized = IsIconic(own);
            took = WindowsDeepLinks.ForwardToRunningInstance(className, Link);
        });

        took.Should().BeTrue("the running window took the link");
        minimized.Should().BeTrue("the window was in the taskbar when the link came");
        restored.Should().BeTrue("a link brings the window out of the taskbar");
        inFront.Should().BeTrue("and in front of the window the link was clicked in");
    }

    /// <summary>
    /// A window that is not minimized, under the one the person is in, comes in front of it when it takes a link: there is
    /// nothing to restore, so the window has to ask for the front itself (#2742).
    /// </summary>
    [WindowsFact]
    public void AWindowUnderAnotherThatTakesALink_ComesToTheFront()
    {
        var className = "EQPhoton.Behind." + Guid.NewGuid().ToString("N");
        var inFront = IntPtr.Zero;
        var target = IntPtr.Zero;
        var took = false;
        var window = new PhotonWindow(className, "Behind", 240, 160)
        {
            OnCopyData = _ => inFront = GetForegroundWindow(),
        };

        Drive(window, className, own =>
        {
            target = own;
            using var cover = new CoverWindow(own, takesFront: true);
            Until(() => GetForegroundWindow() == cover.Handle, "the other window is in front");
            took = WindowsDeepLinks.ForwardToRunningInstance(className, Link);
            Handled(own);
        });

        took.Should().BeTrue("the running window took the link");
        inFront.Should().Be(target, "the window that took the link is in front when its app hears it");
    }

    /// <summary>
    /// Any program may send a window <c>WM_COPYDATA</c>. One that is not the shell's own hand-over is refused: it brings no
    /// window forward and reaches no handler.
    /// </summary>
    [WindowsFact]
    public void AMessageThatIsNotTheShellsHandOver_IsRefused()
    {
        var className = "EQPhoton.Other." + Guid.NewGuid().ToString("N");
        nint sent = 0;
        nuint answer = 1;
        var stayedMinimized = false;
        var heard = 0;
        var window = new PhotonWindow(className, "Other", 240, 160)
        {
            OnCopyData = _ => heard++,
        };

        Drive(window, className, own =>
        {
            ShowWindow(own, SW_MINIMIZE);
            sent = Send(own, data: 0, Link.OriginalString, out answer);
            Handled(own);
            stayedMinimized = IsIconic(own);
        });

        sent.Should().NotBe(0, "the window answers");
        answer.Should().Be(0u, "it refuses what it did not ask for");
        stayedMinimized.Should().BeTrue("nothing raises the window");
        heard.Should().Be(0, "and no handler hears it");
    }

    /// <summary>
    /// A file dialog the app has open is owned by its window, so a link clicked elsewhere meanwhile brings the app forward
    /// with the dialog in front, where the keyboard is.
    /// </summary>
    [WindowsFact]
    public void ALinkWhileAFileDialogIsOpen_BringsTheDialogToTheFront()
    {
        var className = "EQPhoton.Dialog." + Guid.NewGuid().ToString("N");
        var title = "Pick " + Guid.NewGuid().ToString("N");
        var links = 0;
        var inFront = IntPtr.Zero;
        var dialog = IntPtr.Zero;
        var owner = IntPtr.Zero;
        var target = IntPtr.Zero;
        Task<string?>? picking = null;
        Exception? failure = null;
        // A file dialog opens on a single-threaded apartment, which an app's window thread is.
        var windows = new Thread(() =>
        {
            try
            {
                var window = new PhotonWindow(className, "Dialog", 240, 160)
                {
                    OnCopyData = _ =>
                    {
                        // The first link's handler stays inside the dialog's loop until the dialog closes.
                        if (++links == 1) picking = new WindowsFileDialogs().PickFile(title, null, null);
                        else inFront = GetForegroundWindow();
                    },
                };
                Drive(window, className, own =>
                {
                    target = own;
                    // Restored by the first link, which puts this process in front for the dialog to open there.
                    ShowWindow(own, SW_MINIMIZE);
                    WindowsDeepLinks.ForwardToRunningInstance(className, Link).Should().BeTrue();
                    Until(() => (dialog = FindWindowW(null, title)) != IntPtr.Zero && IsWindowVisible(dialog),
                        "the dialog opens");
                    try
                    {
                        owner = GetWindow(dialog, GW_OWNER);
                        // Waited for before the other window takes the front, so the dialog cannot take it back later.
                        Until(() => GetForegroundWindow() == dialog, "the dialog opens in front");
                        using var browser = new CoverWindow(own, takesFront: true);
                        Until(() => GetForegroundWindow() == browser.Handle, "the other window is in front");
                        WindowsDeepLinks.ForwardToRunningInstance(className, Link).Should().BeTrue();
                        Handled(own);
                    }
                    finally
                    {
                        PostMessageW(dialog, WM_CLOSE, 0, 0);
                        Until(() => picking?.IsCompleted == true, "the dialog closes");
                    }
                });
            }
            catch (Exception error)
            {
                failure = error;
            }
        });
        windows.SetApartmentState(ApartmentState.STA);
        windows.Start();
        windows.Join(TimeSpan.FromMinutes(2)).Should().BeTrue("the window closes");

        failure.Should().BeNull();
        owner.Should().Be(target, "the app's window owns its dialog");
        links.Should().Be(2);
        inFront.Should().Be(dialog, "the dialog is what comes forward, since the window under it takes no input");
    }

    /// <summary>
    /// Runs <paramref name="window"/> on this thread and, once it draws, <paramref name="client"/> on another, as the
    /// process that brings a link is another, and closes the window when the client is done.
    /// </summary>
    private static void Drive(PhotonWindow window, string className, Action<IntPtr> client)
    {
        var driving = Task.Run(() =>
        {
            try
            {
                Until(() => window.FramesPresented >= 3, "the window draws a frame");
                client(FindWindowW(className, null));
            }
            finally
            {
                // Closed from here, since a minimized window draws no more frames to count.
                PostMessageW(FindWindowW(className, null), WM_CLOSE, 0, 0);
            }
        });

        window.Run(new Box(new BoxStyle()), PhotonTheme.Instance, ThemeMode.Light, maxFrames: 100_000);

        driving.GetAwaiter().GetResult();
    }

    private static void Until(Func<bool> met, string what)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (!met())
        {
            if (DateTime.UtcNow > deadline) throw new TimeoutException($"Not within 30 s: {what}.");
            Thread.Sleep(10);
        }
    }

    /// <summary>Returns once the window's thread is out of whatever it was doing with the last link: it takes this message
    /// only then.</summary>
    private static void Handled(IntPtr window) =>
        SendMessageTimeoutW(window, WM_NULL, 0, 0, 0, 10_000, out _).Should().NotBe(0, "the window takes messages again");

    /// <summary>Sends <paramref name="window"/> a <c>WM_COPYDATA</c> marked <paramref name="data"/>, as another program
    /// would.</summary>
    private static unsafe nint Send(IntPtr window, nuint data, string text, out nuint answer)
    {
        fixed (char* characters = text)
        {
            var copied = new COPYDATASTRUCT
            {
                Data = data,
                Size = (uint)((text.Length + 1) * sizeof(char)),
                Bytes = (IntPtr)characters,
            };
            return SendMessageTimeoutW(window, WM_COPYDATA, 0, (nint)(&copied), 0, 10_000, out answer);
        }
    }

    /// <summary>
    /// What the process that has a link does with it: whether <paramref name="hand"/> ended within
    /// <paramref name="within"/>, what it answered and what it said. The window is released whatever happened, so a
    /// process still waiting on it is let go.
    /// </summary>
    private static (bool Ended, bool Answer, string Said) HandOver(PlainWindow window, Func<bool> hand, TimeSpan within)
    {
        var said = new StringWriter();
        var console = System.Console.Out;
        Task<bool> handing;
        bool ended;
        try
        {
            System.Console.SetOut(said);
            handing = Task.Run(hand);
            ended = Task.WhenAny(handing, Task.Delay(within)).GetAwaiter().GetResult() == handing;
        }
        finally
        {
            System.Console.SetOut(console);
            window.Release();
        }
        return (ended, handing.GetAwaiter().GetResult(), said.ToString());
    }

    /// <summary>
    /// A window of the test's own, on a thread of its own, that takes no message until it is released, and then answers a
    /// link with what it was given. Disposing it releases it, takes what is waiting and closes it.
    /// </summary>
    private sealed class PlainWindow : IDisposable
    {
        private readonly ManualResetEvent _released = new(initialState: false);
        private readonly ManualResetEventSlim _opened = new();
        private readonly Thread _thread;
        private volatile bool _closing;
        private Exception? _failure;

        public PlainWindow(nint answer)
        {
            _links = 0;
            _answer = answer;
            _thread = new Thread(() =>
            {
                try { Run(); }
                catch (Exception error) { _failure = error; _opened.Set(); }
            });
            _thread.Start();
            _opened.Wait(TimeSpan.FromSeconds(30)).Should().BeTrue("the test's window opens");
            _failure.Should().BeNull();
        }

        public string ClassName { get; } = "EQPhoton.Plain." + Guid.NewGuid().ToString("N");

        public IntPtr Handle { get; private set; }

        public void Release() => _released.Set();

        public void Dispose()
        {
            _closing = true;
            Release();
            _thread.Join(TimeSpan.FromSeconds(30)).Should().BeTrue("the test's window closes");
            _released.Dispose();
            _opened.Dispose();
        }

        private unsafe void Run()
        {
            fixed (char* name = ClassName)
            {
                var wndClass = new WNDCLASSEXW
                {
                    Size = (uint)sizeof(WNDCLASSEXW),
                    WndProc = (IntPtr)(delegate* unmanaged<nint, uint, nuint, nint, nint>)&PlainProcedure,
                    Instance = GetModuleHandleW(null),
                    ClassName = (IntPtr)name,
                };
                RegisterClassExW(&wndClass).Should().NotBe((ushort)0, "the window's class registers");
            }
            Handle = CreateWindowExW(0, ClassName, "Plain", 0, 0, 0, 10, 10, IntPtr.Zero, IntPtr.Zero,
                GetModuleHandleW(null), IntPtr.Zero);
            Handle.Should().NotBe(IntPtr.Zero, "the window is a window of this thread");
            _opened.Set();

            // A wait that takes no message.
            _released.WaitOne();
            MSG message;
            bool closing;
            do
            {
                // Read before the messages are taken, so the last round takes what arrived before the close.
                closing = _closing;
                MsgWaitForMultipleObjectsEx(0, null, closing ? 0u : 20u, QS_ALLINPUT, MWMO_INPUTAVAILABLE);
                while (PeekMessageW(&message, IntPtr.Zero, 0, 0, PM_REMOVE)) DispatchMessageW(&message);
            }
            while (!closing);
            DestroyWindow(Handle);
        }
    }
}
