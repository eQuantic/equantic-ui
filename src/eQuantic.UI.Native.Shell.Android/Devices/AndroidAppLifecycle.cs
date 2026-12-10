using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Android;

/// <summary>
/// The process's one lifecycle on Android (#1566): the relay the container hands a component as
/// <see cref="IAppLifecycle"/>, which <see cref="PhotonActivity"/> reports into from its own callbacks.
/// <para>
/// ONE for the process, as the deep links' relay is: Android keeps the process when an activity is destroyed, and
/// the next activity reports into the same relay, which every container of the process was handed.
/// </para>
/// <para>
/// Read as Flutter's Android embedder reads it: started is in view without the focus (inactive), resumed is in
/// front, paused is back to inactive, stopped is the background (paused, through hidden), destroyed is detached.
/// </para>
/// </summary>
internal static class AndroidAppLifecycle
{
    internal static AppLifecycleRelay Relay { get; } = new();
}
