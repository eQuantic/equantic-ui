namespace eQuantic.UI.Primitives;

/// <summary>
/// Whether the app is in front, in view, out of view or stopped, and every change of it: what a
/// component reads to stop a clock nobody sees, to save a draft before a phone ends the process, or
/// to refresh what went stale while the app was away (#1566). Flutter's <c>WidgetsBindingObserver</c>
/// and <c>AppLifecycleListener</c>.
/// <para>
/// Each target says it from its own facts. The web reads the page's visibility, the window's focus,
/// and the page being frozen, put in the back-forward cache or unloaded. Windows reads the window
/// being shown, minimized, activated and destroyed, and Android the activity being started, resumed,
/// paused, stopped and destroyed. Server rendering answers <see cref="AppLifecycleState.Resumed"/>,
/// the state the page is rendered to be seen in, and hears nothing.
/// </para>
/// <para>
/// A change passes through every state between where the app was and where it is
/// (<see cref="AppLifecycleRelay.StepsBetween"/>): a window minimized while it had the focus is heard
/// as <see cref="AppLifecycleState.Inactive"/>, then <see cref="AppLifecycleState.Hidden"/>. A
/// component therefore acts on the one state it cares about and never on the pair it came from.
/// </para>
/// <para>
/// Subscribe in <c>OnMount</c> and dispose in <c>OnUnmount</c>, as every capability with a stream is:
/// the subscription is an <see cref="IDisposable"/> so that it ends where the component does. The
/// callback arrives on the thread the platform reports on, and a component's <c>SetState</c> already
/// marshals through <see cref="IUiDispatcher"/>.
/// </para>
/// </summary>
public interface IAppLifecycle
{
    /// <summary>Where the app stands now. Never blocks, so it is safe to read inside a Build.
    /// <see cref="AppLifecycleState.Detached"/> until the app's view first shows.</summary>
    AppLifecycleState Current { get; }

    /// <summary>
    /// Starts listening: the callback hears each state the app passes through from now on, in order,
    /// and not the current one, which <see cref="Current"/> answers. Disposing stops it; disposing
    /// twice is fine.
    /// </summary>
    IDisposable Subscribe(Action<AppLifecycleState> onChanged);
}
