using System.Runtime.InteropServices;
using eQuantic.UI.Native.Shell.Apple;
using static eQuantic.UI.Native.Shell.Apple.ObjC;

namespace eQuantic.UI.Native.Shell.MacOS;

/// <summary>
/// The notifications of an application and its window that add up to the app's lifecycle (#1566), observed on
/// the default notification center and read into a <see cref="MacWindowLifecycle"/>. It holds no state of its
/// own: every notification that is about a fact re-reads the four of them from AppKit, and the application's
/// termination closes the lifecycle.
/// <para>
/// The observers are BLOCKS (<see cref="ObjCBlock"/>), the form the notification center offers beside a target
/// and a selector, and the names are AppKit's own exported strings (<see cref="AppKitNotifications.Symbol"/>): a
/// name that AppKit does not export throws here, where a literal spelled wrong would observe nothing and say so
/// to nobody.
/// </para>
/// </summary>
internal sealed unsafe class MacLifecycleObserver : IDisposable
{
    private const ulong OcclusionStateVisible = 1 << 1;

    private readonly IntPtr _center = Send(AppKit.Class("NSNotificationCenter"), Sel("defaultCenter"));
    private readonly List<(IntPtr Token, ObjCBlock Block)> _observers = [];
    private readonly IntPtr _app;
    private readonly IntPtr _window;
    private readonly MacWindowLifecycle _lifecycle;

    /// <summary>Observes <paramref name="app"/> and <paramref name="window"/>, and reads the facts once, as they are.</summary>
    internal MacLifecycleObserver(MacWindowLifecycle lifecycle, IntPtr app, IntPtr window)
    {
        _lifecycle = lifecycle;
        _app = app;
        _window = window;

        // The four facts: the application active, hidden; the window miniaturized, occluded.
        foreach (var name in new[]
        {
            "NSApplicationDidBecomeActiveNotification", "NSApplicationDidResignActiveNotification",
            "NSApplicationDidHideNotification", "NSApplicationDidUnhideNotification",
        })
            Observe(name, app, Read);
        foreach (var name in new[]
        {
            "NSWindowDidMiniaturizeNotification", "NSWindowDidDeminiaturizeNotification",
            "NSWindowDidChangeOcclusionStateNotification",
        })
            Observe(name, window, Read);

        // The one that ends it where the run does not return: Command-Q exits the process from inside the run. A
        // window's close needs none, its loop ends and the run's end closes the lifecycle (Dispose): NSWindowWillClose
        // was observed too, and measured on a real window it told nothing sooner.
        Observe("NSApplicationWillTerminateNotification", app, _lifecycle.Closed);

        Read();
    }

    /// <summary>The four facts as AppKit has them at this moment, told to the lifecycle together.</summary>
    internal void Read() => _lifecycle.Read(
        active: SendBool(_app, Sel("isActive")),
        applicationHidden: SendBool(_app, Sel("isHidden")),
        miniaturized: SendBool(_window, Sel("isMiniaturized")),
        occluded: (SendULong(_window, Sel("occlusionState")) & OcclusionStateVisible) == 0);

    private void Observe(string name, IntPtr source, Action reaction)
    {
        var notification = AppKitNotifications.Symbol(name);
        if (notification == IntPtr.Zero)
            throw new InvalidOperationException($"AppKit exports no notification named {name}, so the app's lifecycle cannot follow it.");

        var block = new ObjCBlock((IntPtr)(delegate* unmanaged<IntPtr, IntPtr, void>)&Notified, reaction);
        // A nil queue: the notification runs on the thread that posted it, which is the main thread's.
        var token = Send(_center, Sel("addObserverForName:object:queue:usingBlock:"),
            notification, source, IntPtr.Zero, block.Handle);
        _observers.Add((token, block));
    }

    [UnmanagedCallersOnly]
    private static void Notified(IntPtr block, IntPtr notification)
    {
        // Inside an entry point an exception ends the process, with a native stack that names nothing: a listener
        // that throws is said so here instead.
        try { ObjCBlock.Context<Action>(block)?.Invoke(); }
        catch (Exception exception) { Console.Error.WriteLine($"[photon] a lifecycle listener threw: {exception}"); }
    }

    /// <summary>Stops observing, and closes the lifecycle if the window did not: the run is over, so is the app.</summary>
    public void Dispose()
    {
        foreach (var (token, block) in _observers)
        {
            SendVoid(_center, Sel("removeObserver:"), token);
            // The context goes and the block stays: the center released it as it was asked to, but a framework
            // reads a block's flags on its way out, so its two small allocations are never freed (ObjCBlock).
            block.ReleaseContext();
        }
        _observers.Clear();
        _lifecycle.Closed();
    }
}
