using eQuantic.UI.Native.Shell.Apple;
using static eQuantic.UI.Native.Shell.Apple.ObjC;

namespace eQuantic.UI.Native.Shell.MacOS;

/// <summary>
/// The notifications of an application and its window that add up to the app's lifecycle (#1566), observed on
/// the default notification center and read into a <see cref="MacWindowLifecycle"/>. It holds no state of its
/// own: every notification that is about a fact re-reads the four of them from AppKit, and the application's
/// termination closes the lifecycle. The observation itself, blocks on AppKit's exported names, is a
/// <see cref="MacNotificationObservers"/> on the default centre.
/// </summary>
internal sealed class MacLifecycleObserver : IDisposable
{
    private const ulong OcclusionStateVisible = 1 << 1;

    private readonly MacNotificationObservers _observers = new(
        Send(AppKit.Class("NSNotificationCenter"), Sel("defaultCenter")), "the app's lifecycle");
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
            _observers.Observe(name, app, Read);
        foreach (var name in new[]
        {
            "NSWindowDidMiniaturizeNotification", "NSWindowDidDeminiaturizeNotification",
            "NSWindowDidChangeOcclusionStateNotification",
        })
            _observers.Observe(name, window, Read);

        // The one that ends it where the run does not return: Command-Q exits the process from inside the run. A
        // window's close needs none, its loop ends and the run's end closes the lifecycle (Dispose): NSWindowWillClose
        // was observed too, and measured on a real window it told nothing sooner.
        _observers.Observe("NSApplicationWillTerminateNotification", app, _lifecycle.Closed);

        Read();
    }

    /// <summary>The four facts as AppKit has them at this moment, told to the lifecycle together.</summary>
    internal void Read() => _lifecycle.Read(
        active: SendBool(_app, Sel("isActive")),
        applicationHidden: SendBool(_app, Sel("isHidden")),
        miniaturized: SendBool(_window, Sel("isMiniaturized")),
        occluded: (SendULong(_window, Sel("occlusionState")) & OcclusionStateVisible) == 0);

    /// <summary>Stops observing, and closes the lifecycle if the window did not: the run is over, so is the app.</summary>
    public void Dispose()
    {
        _observers.Dispose();
        _lifecycle.Closed();
    }
}
