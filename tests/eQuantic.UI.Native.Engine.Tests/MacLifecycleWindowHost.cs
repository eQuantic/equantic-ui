using System.Runtime.Versioning;
using eQuantic.UI.Native.Shell.MacOS;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Native.Shell.Apple.ObjC;
using static eQuantic.UI.Primitives.AppLifecycleState;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The program <see cref="MacRealWindowLifecycleTests"/> starts: a REAL Photon window on the Mac, on this process's
/// main thread (AppKit takes a window on no other), driven through every state by the system's own calls from
/// inside its run, the way the title bar's yellow button, Command-H and a click on another application do it. It
/// writes what happened a line at a time, <c>step: …</c> for what it asked of the system and <c>heard: …</c> for
/// each state the app was told, and the test reads them back. The test SDK's generated entry point is off for it
/// (<c>GenerateProgramFile</c>); started with anything else than its flag it does nothing.
/// <para>
/// A step is taken when the state before it is HEARD, so the program moves only as fast as AppKit's notifications
/// arrive, and a notification that never arrives leaves it waiting until the test's deadline ends it.
/// </para>
/// </summary>
public static class MacLifecycleWindowHost
{
    /// <summary>The argument that makes this assembly open the window, and the title it is given.</summary>
    public const string Flag = "--mac-lifecycle-window";

    /// <summary>The step a run takes when the system leaves the app in view behind another application after the
    /// unhide, where putting Finder in front would prove nothing more.</summary>
    public const string BehindAlready = "behind another application already";

    private static IntPtr Application() => Send(objc_getClass("NSApplication"), Sel("sharedApplication"));

    /// <summary>The window of this run, by the title it was given: the application's windows are all it has.</summary>
    private static IntPtr WindowTitled(string title)
    {
        var windows = Send(Application(), Sel("windows"));
        var count = SendULong(windows, Sel("count"));
        for (nuint index = 0; index < count; index++)
        {
            var window = Send(windows, Sel("objectAtIndex:"), index);
            if (FromNSString(Send(window, Sel("title"))) == title) return window;
        }
        return IntPtr.Zero;
    }

    /// <summary>
    /// Sends <paramref name="selector"/> to <paramref name="target"/> on the main thread after
    /// <paramref name="seconds"/>, from another thread, so the window's loop takes turns before it: a restore made in
    /// the very notification that told of the miniaturizing finds the window as it was, and never lets the loop see it
    /// out of sight. A timer on the run loop is not that: the loop's timers wait while a window is out of sight.
    /// </summary>
    private static void After(double seconds, IntPtr target, string selector) =>
        Task.Run(async () =>
        {
            await Task.Delay(TimeSpan.FromSeconds(seconds));
            Send(target, Sel("performSelector:onThread:withObject:waitUntilDone:"),
                Sel(selector), Send(objc_getClass("NSThread"), Sel("mainThread")), IntPtr.Zero, IntPtr.Zero);
        });

    [SupportedOSPlatform("macos")]
    public static int Main(string[] args)
    {
        if (args is not [Flag, var title, var ending]) return 0;
        var terminate = ending == "terminate";

        var relay = new AppLifecycleRelay();
        var step = 0;
        var shown = IntPtr.Zero;

        void Do(string what, Action act)
        {
            System.Console.WriteLine($"step: {what}");
            act();
        }

        void Advance(AppLifecycleState state)
        {
            var inView = state is Inactive or Resumed;
            switch (step)
            {
                // In view: miniaturize the window, as the yellow button does. The window is found here, on the main thread,
                // and kept: the step that ends the run may be taken from another thread.
                case 0 when inView:
                    step = 1;
                    shown = WindowTitled(title);
                    Do("miniaturize", () => SendVoid(shown, Sel("miniaturize:"), IntPtr.Zero));
                    break;
                // Out of view: restore it.
                case 1 when state == Hidden:
                    step = 2;
                    Do("deminiaturize", () => After(0.7, shown, "deminiaturize:"));
                    break;
                // Back in view: hide the application, as Command-H does.
                case 2 when inView:
                    step = 3;
                    Do("hide", () => SendVoid(Application(), Sel("hide:"), IntPtr.Zero));
                    break;
                // Out of view again: show it, and ask for the front.
                case 3 when state == Hidden:
                    step = 4;
                    Do("unhide", () =>
                    {
                        SendVoid(Application(), Sel("unhide:"), IntPtr.Zero);
                        SendVoid(Application(), Sel("activateIgnoringOtherApps:"), true);
                    });
                    break;
                // In front: put another application there, as a click on it does.
                case 4 when state == Resumed:
                    if (Interlocked.CompareExchange(ref step, 5, 4) != 4) break;
                    // Asked off the main thread: the listener runs ON it, and a Finder that has to start first (a fresh
                    // runner's) kept `open` waiting while the window's loop stood still, past the test's deadline (#2234).
                    Do("activate Finder", () => Task.Run(() => ChildProcess.Run("/usr/bin/open", ["-b", "com.apple.finder"], TimeSpan.FromSeconds(30))));
                    break;
                // In view and NOT in front. The walk to Resumed passes Inactive, so this may be on the way to the front;
                // or the system did not give it, as a GitHub runner's session may refuse a background process the
                // activation, and Inactive is where the app stays, measured on one (#2244). Two seconds tell them apart:
                // when no Resumed came, the app is in view behind another application, which is what putting Finder in
                // front proves, and the run ends from here.
                case 4 when state == Inactive:
                    Task.Run(async () =>
                    {
                        await Task.Delay(TimeSpan.FromSeconds(2));
                        if (Interlocked.CompareExchange(ref step, 6, 4) != 4) return;
                        System.Console.WriteLine($"step: {BehindAlready}");
                        End();
                    });
                    break;
                // Behind it, the window is in view without the focus: end the app.
                case 5 when state == Inactive:
                    step = 6;
                    End();
                    break;
            }
        }

        // The end of the run, by closing the window or as Command-Q does, which exits the process from inside the run
        // and returns to nobody. Both are asked from outside the listener and on the main thread: a quit made inside
        // the walk that tells a state exits before the walk can tell the next, and AppKit takes a window's close on
        // the main thread alone.
        void End()
        {
            if (terminate) Do("terminate", () => After(0.2, Application(), "terminate:"));
            else Do("close", () => After(0, shown, "close"));
        }

        relay.Subscribe(state =>
        {
            System.Console.WriteLine($"heard: {state}");
            Advance(state);
        });

        var window = new PhotonWindow(title, 420, 320) { Lifecycle = relay };
        window.Run(new Text("Lifecycle", TypeRole.Heading, PhotonTheme.Instance.TextPrimary),
            PhotonTheme.Instance, ThemeMode.Light);

        System.Console.WriteLine($"done: {step}");
        return step == 6 ? 0 : 1;
    }
}
