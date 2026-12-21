using System.Runtime.Versioning;
using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Native.Shell.MacOS;
using eQuantic.UI.Primitives;
using static eQuantic.UI.Native.Shell.Apple.ObjC;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The program <see cref="MacSettingsWindowTests"/> starts (#1382): a REAL Photon window on the Mac, on this process's
/// main thread, over a component that records each build's <c>context.ReducedMotion</c>. Once the window has drawn, it
/// makes one change the way the system would announce it, and writes what the window held before and after, a line
/// each, for the test to read back:
/// <list type="bullet">
/// <item><see cref="Follows"/> and <see cref="Fixed"/> assign the application's appearance the other of aqua and dark
/// aqua than the one it opened in, which AppKit tells the window's content view about, as it does when the person
/// switches the system's. <see cref="Fixed"/> fixes the mode the window opened in, so the change is one the frame must
/// refuse whatever mode the Mac is in. The window reads the system for real.</item>
/// <item><see cref="Workspace"/> and <see cref="DefaultCentre"/> replace the window's read to answer less motion, since
/// no process can switch Reduce Motion, and post <c>NSWorkspaceAccessibilityDisplayOptionsDidChangeNotification</c>
/// with the shared workspace as its object, on the workspace's notification center, where the system posts it, or on
/// the default one. They post from a thread that is not the main one, so a read on the main thread is the observer's
/// doing and not the post's.</item>
/// </list>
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

    /// <summary>The read answers less motion, and the notification is posted on the workspace's centre.</summary>
    public const string Workspace = "workspace";

    /// <summary>The read answers less motion, and the notification is posted on the default centre.</summary>
    public const string DefaultCentre = "default-centre";

    /// <summary>A screen that reads the person's request for less motion, and records each build's answer.</summary>
    private sealed class MotionReader : StatelessComponent
    {
        private readonly Lock _gate = new();
        private readonly List<bool> _builds = [];

        public bool[] Builds
        {
            get
            {
                lock (_gate) return [.. _builds];
            }
        }

        public override VisualNode Build(ComponentContext context)
        {
            lock (_gate) _builds.Add(context.ReducedMotion);
            return new Box(new BoxStyle { Width = 320, Height = 240 });
        }
    }

    private static IntPtr Application() => Send(objc_getClass("NSApplication"), Sel("sharedApplication"));

    private static IntPtr Appearance(string name) =>
        Send(objc_getClass("NSAppearance"), Sel("appearanceNamed:"), AppKitNotifications.Symbol(name));

    public static int Run(string[] args)
    {
        if (args is not [Flag, var title, var scenario]) return 0;

        // The mode the window opens in, which is the Mac's: the change turns the app's own appearance to the other.
        var start = MacSystemSettings.Read().Mode;
        var other = start == ThemeMode.Dark ? "NSAppearanceNameAqua" : "NSAppearanceNameDarkAqua";

        var reader = new MotionReader();
        var themeSwitch = new PhotonThemeController();
        var window = new PhotonWindow(title, 320, 240);
        var lessMotion = false;
        var reads = 0;
        var readsOffMain = 0;
        window.ReadSettings = () =>
        {
            Interlocked.Increment(ref reads);
            if (!SendBool(objc_getClass("NSThread"), Sel("isMainThread"))) Interlocked.Increment(ref readsOffMain);
            var system = MacSystemSettings.Read();
            return scenario is Workspace or DefaultCentre ? system with { ReducedMotion = Volatile.Read(ref lessMotion) } : system;
        };

        void Write(string when) => System.Console.WriteLine(
            $"{when}: settings={window.Settings} | switch={themeSwitch.Mode} | frames={window.FramesPresented} | builds={string.Join(",", reader.Builds)} | reads={Volatile.Read(ref reads)}");

        void Change()
        {
            switch (scenario)
            {
                case Follows or Fixed:
                    SendVoid(Application(), Sel("setAppearance:"), Appearance(other));
                    break;
                case Workspace or DefaultCentre:
                    Volatile.Write(ref lessMotion, true);
                    var workspace = Send(objc_getClass("NSWorkspace"), Sel("sharedWorkspace"));
                    var center = scenario == Workspace
                        ? Send(workspace, Sel("notificationCenter"))
                        : Send(objc_getClass("NSNotificationCenter"), Sel("defaultCenter"));
                    _ = Task.Run(() =>
                    {
                        using var pool = AutoreleasePool.Push();
                        SendVoid(center, Sel("postNotificationName:object:"),
                            AppKitNotifications.Symbol("NSWorkspaceAccessibilityDisplayOptionsDidChangeNotification"), workspace);
                    });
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
            MacLifecycleWindowHost.Next(() =>
            {
                Write("after");
                System.Console.WriteLine($"reads off the main thread: {Volatile.Read(ref readsOffMain)}");
                SendVoid(MacLifecycleWindowHost.WindowTitled(title), Sel("close"));
            });
        });

        window.Run(reader, PhotonTheme.Instance, scenario == Fixed ? start : null, themeController: themeSwitch);
        System.Console.WriteLine("done");
        return 0;
    }
}
