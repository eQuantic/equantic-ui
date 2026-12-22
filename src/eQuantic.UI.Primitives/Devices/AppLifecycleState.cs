namespace eQuantic.UI.Primitives;

/// <summary>
/// Where the app stands with the person using it: in front and taking input, in view without it,
/// out of view, stopped, or without a view at all. Flutter's <c>AppLifecycleState</c>, with its five
/// states in its order, which is the order a change walks through (<see cref="AppLifecycleRelay"/>).
/// <para>
/// Ordered from the most present to the least, after <see cref="Detached"/>: an app that leaves the
/// screen passes <see cref="Inactive"/> and <see cref="Hidden"/> on its way to <see cref="Paused"/>,
/// and comes back the same way, so a component that stops its work at <see cref="Hidden"/> hears it
/// whichever way the app left.
/// </para>
/// </summary>
public enum AppLifecycleState
{
    /// <summary>The app has no view: before its window or screen first shows, and after the last one
    /// closed. Nothing is drawn and nothing is heard.</summary>
    Detached,

    /// <summary>In view, in front, and taking the person's input: the state a running app is in
    /// almost all the time.</summary>
    Resumed,

    /// <summary>In view, at least in part, but not taking input: another window has the focus, a
    /// system prompt or the app switcher is over it, a call is coming in. The screen still shows
    /// what the app draws, so an animation or a clock goes on.</summary>
    Inactive,

    /// <summary>Out of view: the window minimized, the tab in the background, the app on its way to
    /// or back from the background. Nothing the app draws is seen, so a timer that only redraws can
    /// stop here.</summary>
    Hidden,

    /// <summary>Stopped in the background: a phone may end the process from here without another word,
    /// so what must survive is saved on the way in. A desktop window passes through it only on its
    /// way to <see cref="Detached"/>.</summary>
    Paused,
}
