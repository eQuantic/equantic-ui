using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.MacOS;

/// <summary>
/// What an NSWindow and its application add up to, as the app's lifecycle (#1566). AppKit says four things
/// apart, each in a notification of its own: the application became active or resigned, it was hidden
/// (Command-H) or unhidden, the window was miniaturized or restored, the window's occlusion changed (another
/// window covers it, or its space is not the one on screen). The state is read from the four together, the
/// way <c>WindowLifecycle</c> reads a Windows window's three: out of view while the window is miniaturized, the
/// application hidden or the window occluded; resumed while the application is active and the window in view;
/// inactive in view without the activation (another application in front, the window beside it).
/// <para>
/// ONE call carries all four, read from AppKit as they are at that moment, never one fact patched into what an
/// earlier notification said: a notification that arrives late, or twice, or in the other order, still reads the
/// truth, and the relay walks the states between, so an app hidden while active is heard as inactive and then
/// hidden whatever order AppKit posted its notifications in.
/// </para>
/// <para>
/// Nothing is said before the window first appears, as on Windows: the app is detached until then. AppKit answers
/// an occlusion of "not visible" for a window it has not yet determined, so a window just ordered front would
/// otherwise open the app as <see cref="AppLifecycleState.Hidden"/> and take it into view a moment later, and a
/// component that starts its work in view would start it twice. The first reading that finds the window in view is
/// the one that opens the app.
/// </para>
/// <para>
/// Detached is the end: once the window closed or the application terminates, nothing is said any more. A
/// notification that arrives after it (the application resigning as it quits) must not walk the app back up
/// from detached, which the relay would do by entering the state it was told directly.
/// </para>
/// </summary>
internal sealed class MacWindowLifecycle(AppLifecycleRelay relay)
{
    private bool _appeared;
    private bool _closed;

    /// <summary>The state the four facts add up to.</summary>
    internal static AppLifecycleState StateOf(bool active, bool applicationHidden, bool miniaturized, bool occluded) =>
        miniaturized || applicationHidden || occluded ? AppLifecycleState.Hidden
        : active ? AppLifecycleState.Resumed
        : AppLifecycleState.Inactive;

    /// <summary>The four facts, as AppKit has them now.</summary>
    internal void Read(bool active, bool applicationHidden, bool miniaturized, bool occluded)
    {
        if (_closed) return;
        if (!_appeared)
        {
            if (miniaturized || occluded) return;
            _appeared = true;
        }
        relay.Report(StateOf(active, applicationHidden, miniaturized, occluded));
    }

    /// <summary>The window is gone, or the application is: the app passes every state left on its way to detached.</summary>
    internal void Closed()
    {
        if (_closed) return;
        _closed = true;
        relay.Report(AppLifecycleState.Detached);
    }
}
