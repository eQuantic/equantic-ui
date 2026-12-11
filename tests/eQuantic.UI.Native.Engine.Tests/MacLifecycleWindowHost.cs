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

    [SupportedOSPlatform("macos")]
    public static int Main(string[] args)
    {
        if (args is not [Flag, var title]) return 0;

        var relay = new AppLifecycleRelay();
        var step = 0;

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
                // In view: miniaturize the window, as the yellow button does.
                case 0 when inView:
                    step = 1;
                    Do("miniaturize", () => SendVoid(WindowTitled(title), Sel("miniaturize:"), IntPtr.Zero));
                    break;
                // Out of view: restore it.
                case 1 when state == Hidden:
                    step = 2;
                    Do("deminiaturize", () => SendVoid(WindowTitled(title), Sel("deminiaturize:"), IntPtr.Zero));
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
                    step = 5;
                    Do("activate Finder", () => ChildProcess.Run("/usr/bin/open", ["-b", "com.apple.finder"], TimeSpan.FromSeconds(30)));
                    break;
                // Behind it, the window is in view without the focus: close it.
                case 5 when state == Inactive:
                    step = 6;
                    Do("close", () => SendVoid(WindowTitled(title), Sel("close")));
                    break;
            }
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
