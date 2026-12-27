using System.Collections.Concurrent;
using System.Runtime.Versioning;
using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Native.Shell.MacOS;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Native.Shell.Apple.ObjC;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The program <see cref="MacSettingsWindowTests"/> starts (#1382): a REAL Photon window on the Mac, on this process's
/// main thread, over a component that records each build's <c>context.ReducedMotion</c> beside one that records each
/// build's <c>context.AppMode</c>, as a switch does. Once the window has drawn, it makes one change the way the system
/// would announce it, and writes what the window held before and after, a line each, for the test to read back:
/// <list type="bullet">
/// <item><see cref="Follows"/> and <see cref="Fixed"/> assign the application's appearance the other of aqua and dark
/// aqua than the one it opened in, which AppKit tells the window's content view about, as it does when the person
/// switches the system's. <see cref="Fixed"/> fixes the mode the window opened in, so the change is one the frame must
/// refuse whatever mode the Mac is in. <see cref="Chosen"/> applies that mode through the app's switch instead,
/// before the window exists, <see cref="HandedBack"/> fixes it and then applies null, and <see cref="Twice"/> turns the
/// appearance to the other and back, writing what the window held in between. The window reads the mode for
/// real.</item>
/// <item><see cref="Workspace"/> and <see cref="DefaultCentre"/> replace the window's read to answer less motion, since
/// no process can switch Reduce Motion, and post <c>NSWorkspaceAccessibilityDisplayOptionsDidChangeNotification</c>
/// with the shared workspace as its object, on the workspace's notification center, where the system posts it, or on
/// the default one. They post on the main thread, as the system does: AppKit's own observer lays the menu bar out
/// again on the thread that posts, and ends the process on another one.</item>
/// </list>
/// The Mac the test runs on is a system of its own, and announces its display options when it pleases: a runner's did
/// inside the two seconds this waits. So the contrast and the motion the window reads are this program's in every
/// scenario, and each line counts what the workspace's centre delivered, heard by an observer beside the window's.
/// <see cref="AnotherThread"/> opens no window: the observer alone, on a notification center of its own, where the
/// same notification can be posted from a thread that is not the main one.
/// </summary>
[SupportedOSPlatform("macos")]
public static class MacSettingsWindowHost
{
    /// <summary>The argument that makes this assembly open the window, then its title and the scenario.</summary>
    public const string Flag = "--mac-settings-window";

    /// <summary>The window follows the system's mode, and the app's appearance turns to the other.</summary>
    public const string Follows = "follows";

    /// <summary>The app fixed the mode the Mac is in, and the app's appearance turns to the other.</summary>
    public const string Fixed = "fixed";

    /// <summary>The app applied the mode the Mac is in through its switch, and the app's appearance turns to the other.</summary>
    public const string Chosen = "chosen";

    /// <summary>The app fixed the mode the Mac is in and then applied null, and the app's appearance turns to the other.</summary>
    public const string HandedBack = "handed-back";

    /// <summary>The window follows the system's mode, and the app's appearance turns to the other and back.</summary>
    public const string Twice = "twice";

    /// <summary>The read answers less motion, and the notification is posted on the workspace's centre.</summary>
    public const string Workspace = "workspace";

    /// <summary>The read answers less motion, and the notification is posted on the default centre.</summary>
    public const string DefaultCentre = "default-centre";

    /// <summary>The observer with no window, on a centre of its own, and the notification posted from another thread.</summary>
    public const string AnotherThread = "another-thread";

    /// <summary>What a component read on each of its builds.</summary>
    private sealed class Reads<T>
    {
        private readonly Lock _gate = new();
        private readonly List<T> _builds = [];

        public T[] Builds
        {
            get
            {
                lock (_gate) return [.. _builds];
            }
        }

        public void Add(T read)
        {
            lock (_gate) _builds.Add(read);
        }
    }

    /// <summary>A part that reads the person's request for less motion.</summary>
    private sealed class MotionReader(Reads<bool> reads) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            reads.Add(context.ReducedMotion);
            return new Box(new BoxStyle { Width = 320, Height = 120 });
        }
    }

    /// <summary>A part that shows the mode the app draws in, as a light and dark switch does.</summary>
    private sealed class ModeReader(Reads<ThemeMode> reads) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context)
        {
            reads.Add(context.AppMode);
            return new Box(new BoxStyle { Width = 320, Height = 120 });
        }
    }

    /// <summary>The window's tree: the two readers, and nothing of the frame read by the screen itself.</summary>
    private sealed class Screen(Reads<bool> motion, Reads<ThemeMode> modes) : StatelessComponent
    {
        public override VisualNode Build(ComponentContext context) =>
            new Column { new MotionReader(motion), new ModeReader(modes) };
    }

    private static IntPtr Application() => Send(objc_getClass("NSApplication"), Sel("sharedApplication"));

    private static IntPtr Appearance(string name) =>
        Send(objc_getClass("NSAppearance"), Sel("appearanceNamed:"), AppKitNotifications.Symbol(name));

    /// <summary>The shared workspace, through the class lookup that loads AppKit: asked for before anything opened a window,
    /// a plain lookup answers nil, and an observer on a nil centre hears nothing without a word.</summary>
    private static IntPtr SharedWorkspace() => Send(AppKit.Class("NSWorkspace"), Sel("sharedWorkspace"));

    private static bool OnTheMainThread() => SendBool(objc_getClass("NSThread"), Sel("isMainThread"));

    private static void PostDisplayOptions(IntPtr center) =>
        SendVoid(center, Sel("postNotificationName:object:"),
            AppKitNotifications.Symbol("NSWorkspaceAccessibilityDisplayOptionsDidChangeNotification"), SharedWorkspace());

    /// <summary>
    /// Posts the display options' notification from a thread that is not the main one, and writes which thread the
    /// post and the reaction ran on. This thread, the main one, runs its loop until the reaction is heard, five
    /// seconds at most.
    /// </summary>
    private static int HearFromAnotherThread()
    {
        var center = Send(Send(objc_getClass("NSNotificationCenter"), Sel("alloc")), Sel("init"));
        var heard = new ConcurrentQueue<string>();
        using var observer = new MacSettingsObserver(what => heard.Enqueue($"heard {what}, on the main thread: {OnTheMainThread()}"), center);
        _ = Task.Run(() =>
        {
            using var pool = AutoreleasePool.Push();
            System.Console.WriteLine($"posted on the main thread: {OnTheMainThread()}");
            PostDisplayOptions(center);
        });
        for (var turn = 0; turn < 250 && heard.IsEmpty; turn++)
        {
            SendVoid(Send(objc_getClass("NSRunLoop"), Sel("currentRunLoop")), Sel("runUntilDate:"),
                Send(objc_getClass("NSDate"), Sel("dateWithTimeIntervalSinceNow:"), 0.01));
            Thread.Sleep(10);
        }
        foreach (var line in heard) System.Console.WriteLine(line);
        System.Console.WriteLine("done");
        return 0;
    }

    public static int Run(string[] args)
    {
        if (args is not [Flag, var title, var scenario]) return 0;
        if (scenario == AnotherThread) return HearFromAnotherThread();

        // The mode the window opens in, which is the Mac's: the change turns the app's own appearance to the other.
        var start = MacSystemSettings.Read().Mode;
        const string aqua = "NSAppearanceNameAqua", darkAqua = "NSAppearanceNameDarkAqua";
        var (opened, other) = start == ThemeMode.Dark ? (darkAqua, aqua) : (aqua, darkAqua);

        var motion = new Reads<bool>();
        var modes = new Reads<ThemeMode>();
        var themeSwitch = new PhotonThemeController();
        var window = new PhotonWindow(title, 320, 240);
        var lessMotion = false;
        var reads = 0;
        window.ReadSettings = () =>
        {
            Interlocked.Increment(ref reads);
            return MacSystemSettings.Read() with { Contrast = ContrastLevel.Standard, ReducedMotion = Volatile.Read(ref lessMotion) };
        };
        var announced = 0;
        using var workspace = new MacNotificationObservers(Send(SharedWorkspace(), Sel("notificationCenter")), "the workspace's announcements");
        workspace.Observe("NSWorkspaceAccessibilityDisplayOptionsDidChangeNotification", SharedWorkspace(),
            () => Interlocked.Increment(ref announced), Send(objc_getClass("NSOperationQueue"), Sel("mainQueue")));

        void Write(string when) => System.Console.WriteLine(
            $"{when}: settings={window.Settings} | modes={string.Join(",", modes.Builds)} | frames={window.FramesPresented} | builds={string.Join(",", motion.Builds)} | reads={Volatile.Read(ref reads)} | announced={Volatile.Read(ref announced)}");

        void Change()
        {
            switch (scenario)
            {
                case Follows or Fixed or Chosen or HandedBack or Twice:
                    SendVoid(Application(), Sel("setAppearance:"), Appearance(other));
                    break;
                case Workspace or DefaultCentre:
                    Volatile.Write(ref lessMotion, true);
                    PostDisplayOptions(scenario == Workspace
                        ? Send(SharedWorkspace(), Sel("notificationCenter"))
                        : Send(objc_getClass("NSNotificationCenter"), Sel("defaultCenter")));
                    break;
                default:
                    throw new ArgumentException($"No scenario named {scenario}.");
            }
        }

        // Driven from another thread, each step on the main thread's next turn: the window's loop runs in between.
        _ = Task.Run(async () =>
        {
            for (var wait = 0; wait < 400 && window.FramesPresented == 0; wait++) await Task.Delay(50);
            // Above other applications' windows, so another one in front never occludes it (MacLifecycleWindowHost).
            MacLifecycleWindowHost.Next(() =>
            {
                var shown = MacLifecycleWindowHost.WindowTitled(title);
                SendVoid(shown, Sel("setLevel:"), MacLifecycleWindowHost.FloatingWindowLevel);
                SendVoid(shown, Sel("orderFrontRegardless"));
            });
            await Task.Delay(TimeSpan.FromSeconds(1));
            MacLifecycleWindowHost.Next(() =>
            {
                Write("before");
                Change();
            });
            await Task.Delay(TimeSpan.FromSeconds(2));
            if (scenario == Twice)
            {
                MacLifecycleWindowHost.Next(() =>
                {
                    Write("between");
                    SendVoid(Application(), Sel("setAppearance:"), Appearance(opened));
                });
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
            MacLifecycleWindowHost.Next(() =>
            {
                Write("after");
                SendVoid(MacLifecycleWindowHost.WindowTitled(title), Sel("close"));
            });
        });

        // Applied before the window exists, as an app's own startup applies it.
        if (scenario == Chosen) themeSwitch.Apply(start);
        if (scenario == HandedBack) themeSwitch.Apply(null);

        window.Run(new Screen(motion, modes), PhotonTheme.Instance, scenario is Fixed or HandedBack ? start : null,
            themeController: themeSwitch);
        System.Console.WriteLine("done");
        return 0;
    }
}
