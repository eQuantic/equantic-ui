using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.MacOS;

/// <summary>
/// The process's one lifecycle on the Mac (#1566): the relay the container hands a component as
/// <see cref="IAppLifecycle"/>, and the one the runner hands the window to report through. One window per
/// process on this head, so one relay, and it exists before the window does: a component built before the
/// window opens asks the container for it and must be answered by the one the window will report into.
/// </summary>
internal static class MacOSAppLifecycle
{
    internal static AppLifecycleRelay Relay { get; } = new();
}
