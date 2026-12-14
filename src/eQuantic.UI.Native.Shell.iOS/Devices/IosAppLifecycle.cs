using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.iOS;

/// <summary>
/// The process's one lifecycle on iOS (#1566): the relay the container hands a component as
/// <see cref="IAppLifecycle"/>, and the scene lifecycle the scene delegate reports into.
/// <para>
/// ONE for the process, as the deep links' relay is and for the same reason: the system may disconnect a scene
/// in the background and connect another when the person returns, and every container of the process was handed
/// this relay, which the next scene reports into.
/// </para>
/// </summary>
internal static class IosAppLifecycle
{
    internal static AppLifecycleRelay Relay { get; } = new();

    internal static AppleSceneLifecycle Scenes { get; } = new(Relay);
}
