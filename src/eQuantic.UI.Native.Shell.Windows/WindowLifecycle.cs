using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// What a window's messages add up to, as an app's lifecycle (#1566). Windows says three things apart, each in a
/// message of its own: the window was shown or hidden (<c>WM_SHOWWINDOW</c>), minimized or restored
/// (<c>WM_SIZE</c>), activated or deactivated (<c>WM_ACTIVATE</c>). The state is read from the three together,
/// as Flutter's Windows embedder reads it: out of view while hidden or minimized, resumed while active, inactive
/// in view without the activation (another window in front, a dialog of the app's own over it).
/// <para>
/// Nothing is said before the window first shows: the app is detached until then, and an activation that
/// arrives first is only remembered. The relay walks the states between, so a window minimized while active is
/// heard as inactive and then hidden whichever of its two messages arrives first.
/// </para>
/// </summary>
internal sealed class WindowLifecycle(AppLifecycleRelay relay)
{
    private bool _shown;
    private bool _minimized;
    private bool _active;

    /// <summary>The state the three facts add up to.</summary>
    internal AppLifecycleState State =>
        !_shown || _minimized ? AppLifecycleState.Hidden
        : _active ? AppLifecycleState.Resumed
        : AppLifecycleState.Inactive;

    internal void Shown(bool shown)
    {
        // Hidden before it was ever shown is no change: the app is still detached, and says nothing.
        if (shown == _shown) return;
        _shown = shown;
        relay.Report(State);
    }

    internal void Minimized(bool minimized)
    {
        _minimized = minimized;
        if (_shown) relay.Report(State);
    }

    internal void Activated(bool active)
    {
        _active = active;
        if (_shown) relay.Report(State);
    }

    /// <summary>The window is gone: the app passes every state left on its way to detached.</summary>
    internal void Destroyed() => relay.Report(AppLifecycleState.Detached);
}
