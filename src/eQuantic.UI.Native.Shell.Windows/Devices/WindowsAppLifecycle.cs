using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Windows;

/// <summary>
/// The process's one lifecycle on Windows (#1566): the relay the container hands a component as
/// <see cref="IAppLifecycle"/>, and the one the runner hands the window to report through. One window per process
/// on this head, so one relay.
/// </summary>
internal static class WindowsAppLifecycle
{
    internal static AppLifecycleRelay Relay { get; } = new();
}
