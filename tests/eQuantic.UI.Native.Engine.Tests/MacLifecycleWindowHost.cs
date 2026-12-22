using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using eQuantic.UI.Native.Shell.Apple;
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

    /// <summary>
    /// The variable that makes the run hear Hidden EARLY, when the application is about to hide and has hidden nothing
    /// yet, as a window's occlusion can tell it before AppKit is done. The order a GitHub runner went silent in (#2410),
    /// made on purpose, so a run that moved on the first Hidden it heard is seen to lose its unhide.
    /// </summary>
    public const string EarlyHidden = "EQ_LIFECYCLE_EARLY_HIDDEN";

    /// <summary>The step a run takes when the system leaves the app in view behind another application after the
    /// unhide, where putting Finder in front would prove nothing more.</summary>
    public const string BehindAlready = "behind another application already";

    private static IntPtr Application() => Send(objc_getClass("NSApplication"), Sel("sharedApplication"));

    /// <summary>AppKit's <c>NSFloatingWindowLevel</c>: above every application's normal windows. The window's level is
    /// written, read back from AppKit, before the first step, and the cases assert it.</summary>
    public const ulong FloatingWindowLevel = 3;

    /// <summary>Core Graphics' <c>kCGMainMenuWindowLevel</c>: the menu bar's layer. Its windows and its items' (the layers
    /// above) are above every application's, so the windows that can cover this one are on the layers under it.</summary>
    private const long MainMenuWindowLevel = 24;

    /// <summary>The blocks handed to AppKit, kept for the run: a block it holds must outlive the call that gave it. Added
    /// to from the main thread and from the silence watcher's thread-pool thread, so the collection is one any thread
    /// may add to (#2440): a <see cref="List{T}"/> grown from two threads at once can throw, and inside an
    /// <c>[UnmanagedCallersOnly]</c> callback an exception ends the process.</summary>
    private static readonly ConcurrentQueue<ObjCBlock> Blocks = [];

    /// <summary>
    /// Runs <paramref name="act"/> on the main thread's NEXT turn, from the main queue: outside the notification that
    /// asked for it, which may be telling a state AppKit has not finished, and with no clock to wait on.
    /// </summary>
    private static unsafe void Next(Action act)
    {
        var block = new ObjCBlock((IntPtr)(delegate* unmanaged<IntPtr, void>)&RunBlock, act);
        Blocks.Enqueue(block);
        SendVoid(Send(objc_getClass("NSOperationQueue"), Sel("mainQueue")), Sel("addOperationWithBlock:"), block.Handle);
    }

    [UnmanagedCallersOnly]
    private static void RunBlock(IntPtr block) => ObjCBlock.Context<Action>(block)?.Invoke();

    /// <summary>Calls <paramref name="act"/> on the main thread each time the application posts <paramref name="name"/>.</summary>
    private static unsafe void Observe(string name, Action act)
    {
        var block = new ObjCBlock((IntPtr)(delegate* unmanaged<IntPtr, IntPtr, void>)&Notified, act);
        Blocks.Enqueue(block);
        var center = Send(objc_getClass("NSNotificationCenter"), Sel("defaultCenter"));
        Send(center, Sel("addObserverForName:object:queue:usingBlock:"), NSString(name), Application(), IntPtr.Zero, block.Handle);
    }

    [UnmanagedCallersOnly]
    private static void Notified(IntPtr block, IntPtr notification) => ObjCBlock.Context<Action>(block)?.Invoke();

    [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    private static extern IntPtr CGWindowListCopyWindowInfo(uint option, uint relativeToWindow);

    [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    private static extern IntPtr CGSessionCopyCurrentDictionary();

    [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    private static extern uint CGMainDisplayID();

    /// <summary>Core Graphics' <c>boolean_t</c>, an <c>int</c>: nonzero while the display sleeps.</summary>
    [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    private static extern int CGDisplayIsAsleep(uint display);

    /// <summary>The display <paramref name="window"/> is on, by its screen's number; the main display before the window
    /// is found or while it is on no screen.</summary>
    private static uint DisplayOf(IntPtr window)
    {
        var screen = window == IntPtr.Zero ? IntPtr.Zero : Send(window, Sel("screen"));
        if (screen == IntPtr.Zero) return CGMainDisplayID();
        var number = Send(Send(screen, Sel("deviceDescription")), Sel("objectForKey:"), NSString("NSScreenNumber"));
        return number == IntPtr.Zero ? CGMainDisplayID() : (uint)SendULong(number, Sel("unsignedIntValue"));
    }

    /// <summary>
    /// Whether the session's screen is locked. The lock screen covers every window and is not one the window list
    /// names, so a run on a locked Mac read "occlusion=8192 above: none" (#2440). The session's dictionary carries
    /// <c>CGSSessionScreenIsLocked</c> only while the screen is locked.
    /// </summary>
    private static bool ScreenLocked()
    {
        var session = CGSessionCopyCurrentDictionary();
        if (session == IntPtr.Zero) return false;
        var locked = Send(session, Sel("objectForKey:"), NSString("CGSSessionScreenIsLocked"));
        var answer = locked != IntPtr.Zero && SendBool(locked, Sel("boolValue"));
        SendVoid(session, Sel("release"));
        return answer;
    }

    /// <summary>
    /// Whether the screen is locked and the window's display asleep, the four facts the shell reads, as AppKit has
    /// them, and the windows on screen above this one: what a run that heard nothing more was left in, written once it
    /// has waited, so the test's failure names it (#2410, #2440).
    /// </summary>
    private static string Facts(IntPtr window)
    {
        var app = Application();
        // A locked screen and a display gone to sleep each occlude every window, and neither is a window the list
        // names, so each is said apart from a window that covers this one.
        var facts = $"locked={ScreenLocked()} asleep={CGDisplayIsAsleep(DisplayOf(window)) != 0}"
            + $" active={SendBool(app, Sel("isActive"))} hidden={SendBool(app, Sel("isHidden"))}";
        if (window == IntPtr.Zero) return facts;
        facts += $" miniaturized={SendBool(window, Sel("isMiniaturized"))} visible={SendBool(window, Sel("isVisible"))}"
            + $" occlusion={SendULong(window, Sel("occlusionState"))}";
        var above = CGWindowListCopyWindowInfo(2 /* on screen, above */, (uint)SendLong(window, Sel("windowNumber")));
        if (above == IntPtr.Zero) return facts + " above: none";
        var covering = Covering(above);
        SendVoid(above, Sel("release"));
        return facts + " above: " + covering;
    }

    /// <summary>
    /// The windows of <paramref name="windows"/>, Core Graphics' descriptions of the windows above this one, that can
    /// cover it, each with its owner, its layer and its bounds; "none" when no window can.
    /// </summary>
    public static string Covering(IntPtr windows)
    {
        var names = new List<string>();
        var count = SendULong(windows, Sel("count"));
        for (nuint i = 0; i < count; i++)
        {
            var info = Send(windows, Sel("objectAtIndex:"), i);
            // Every layer under the menu bar's, whose windows are always above. This window floats on layer 3, so what
            // covers it is on a layer of its own, another application's floating panel or a system alert, and a run
            // that kept the normal layer alone was told "above: none" while it was covered (#2440).
            var layer = Send(info, Sel("objectForKey:"), NSString("kCGWindowLayer"));
            if (layer == IntPtr.Zero) continue;
            var level = SendLong(layer, Sel("longValue"));
            if (level >= MainMenuWindowLevel) continue;
            var owner = FromNSString(Send(info, Sel("objectForKey:"), NSString("kCGWindowOwnerName")));
            var bounds = FromNSString(Send(Send(info, Sel("objectForKey:"), NSString("kCGWindowBounds")), Sel("description")));
            names.Add($"{owner} layer {level} {string.Join(' ', (bounds ?? "").Split((char[])['\n', ' '], StringSplitOptions.RemoveEmptyEntries))}".TrimEnd());
        }
        return names.Count == 0 ? "none" : string.Join("; ", names);
    }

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
        if (args is [MacKeyPressHost.Flag, .. var press]) return MacKeyPressHost.Run(press);
        if (args is not [Flag, var title, var ending]) return 0;
        var terminate = ending == "terminate";

        var relay = new AppLifecycleRelay();
        var step = 0;
        var shown = IntPtr.Zero;
        var said = 0;

        void Do(string what, Action act)
        {
            System.Console.WriteLine($"step: {what}");
            Interlocked.Increment(ref said);
            act();
        }

        // A run that hears nothing for ten seconds after its last line says what AppKit holds, once per silence.
        _ = Task.Run(async () =>
        {
            var seen = -1;
            while (true)
            {
                var before = Volatile.Read(ref said);
                await Task.Delay(TimeSpan.FromSeconds(10));
                var now = Volatile.Read(ref said);
                if (now != before || now == seen) continue;
                seen = now;
                // Read on the main thread, whose window and application these are: the loop is idle in a silence, not
                // stuck, so the main queue still runs.
                Next(() => System.Console.WriteLine($"silent: {Facts(shown)}"));
            }
        });

        void Advance(AppLifecycleState state)
        {
            var inView = state is Inactive or Resumed;
            switch (step)
            {
                // In view: miniaturize the window, as the yellow button does. The window is found here, on the main thread,
                // and kept: the step that ends the run may be taken from another thread.
                case 0 when inView:
                    step = 1;
                    Float();
                    System.Console.WriteLine($"level: {SendLong(shown, Sel("level"))}");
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
                // Out of view again: show it, and ask for the front, once the APPLICATION is hidden. The Hidden heard may
                // be the window's occlusion, told while AppKit is still hiding the app: an unhide asked then finds
                // nothing hidden and is lost, and nothing is heard again, measured with Hidden told early on purpose
                // (#2410). So the step waits for the application's own NSApplicationDidHideNotification, and runs on the
                // main thread's next turn, outside the notification that told the state. The runner's silence after
                // this step was the other cause, the window occluded under another application's (the floating level).
                case 3 when state == Hidden:
                    step = 31;
                    if (SendBool(Application(), Sel("isHidden"))) Next(Unhide);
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

        // The unhide, taken once: from the state heard when the application was hidden by then, or from its hide.
        void Unhide()
        {
            if (Interlocked.CompareExchange(ref step, 4, 31) != 31) return;
            Do("unhide", () =>
            {
                SendVoid(Application(), Sel("unhide:"), IntPtr.Zero);
                SendVoid(Application(), Sel("activateIgnoringOtherApps:"), true);
            });
        }

        Observe("NSApplicationDidHideNotification", () => { if (Volatile.Read(ref step) == 31) Next(Unhide); });
        if (Environment.GetEnvironmentVariable(EarlyHidden) == "1")
            Observe("NSApplicationWillHideNotification", () =>
            {
                System.Console.WriteLine("early: Hidden");
                Advance(Hidden);
            });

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
            Interlocked.Increment(ref said);
            Advance(state);
        });

        // Above every other application's normal windows from the run's first turn. A window in view behind another
        // application's is occluded, which the shell rightly reads as out of view, and a run waiting to hear it back in
        // view hears nothing: measured here, the run went silent after "step: unhide" with the app unhidden, not active,
        // and its window under another application's, as a GitHub runner's went silent at the same step twice (#2410).
        // Floating, it stays in view behind the application put in front, which is what the run asserts of it.
        void Float()
        {
            if (shown == IntPtr.Zero) shown = WindowTitled(title);
            if (shown == IntPtr.Zero || (ulong)SendLong(shown, Sel("level")) == FloatingWindowLevel) return;
            SendVoid(shown, Sel("setLevel:"), FloatingWindowLevel);
            SendVoid(shown, Sel("orderFrontRegardless"));
        }
        Next(Float);

        var window = new PhotonWindow(title, 420, 320) { Lifecycle = relay };
        window.Run(new Text("Lifecycle", TypeRole.Heading, PhotonTheme.Instance.TextPrimary),
            PhotonTheme.Instance, ThemeMode.Light);

        System.Console.WriteLine($"done: {step}");
        return step == 6 ? 0 : 1;
    }
}
