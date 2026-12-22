using System.Runtime.InteropServices;
using eQuantic.UI.Native.Shell.Apple;
using static eQuantic.UI.Native.Shell.Apple.ObjC;

namespace eQuantic.UI.Native.Shell.MacOS;

/// <summary>
/// The notifications one observer of the shell follows on ONE notification center, each a block that runs a reaction,
/// all of them removed together. The app's lifecycle holds one on the default centre (<see cref="MacLifecycleObserver"/>,
/// #1566) and the person's settings one on the workspace's (<see cref="MacSettingsObserver"/>, #1382): a notification
/// is delivered by the centre it is posted on, and an observer of the same name on another centre hears nothing.
/// <para>
/// The observers are BLOCKS (<see cref="ObjCBlock"/>), the form the notification center offers beside a target and a
/// selector, and the names are AppKit's own exported strings (<see cref="AppKitNotifications.Symbol"/>): a name that
/// AppKit does not export throws here, where a literal spelled wrong would observe nothing and say so to nobody.
/// </para>
/// </summary>
internal sealed unsafe class MacNotificationObservers : IDisposable
{
    private readonly IntPtr _center;
    private readonly string _follower;
    private readonly List<(IntPtr Token, ObjCBlock Block)> _observers = [];

    /// <param name="center">The notification center observed: a notification reaches only the observers of the centre
    /// it is posted on.</param>
    /// <param name="follower">What follows the notifications, as an error names it: "the app's lifecycle".</param>
    internal MacNotificationObservers(IntPtr center, string follower)
    {
        _center = center;
        _follower = follower;
    }

    /// <summary>
    /// Runs <paramref name="reaction"/> each time <paramref name="source"/> posts AppKit's notification
    /// <paramref name="name"/> (any source when zero), on <paramref name="queue"/>: a nil queue runs it on the thread
    /// that posted it.
    /// </summary>
    internal void Observe(string name, IntPtr source, Action reaction, IntPtr queue = default)
    {
        var notification = AppKitNotifications.Symbol(name);
        if (notification == IntPtr.Zero)
            throw new InvalidOperationException($"AppKit exports no notification named {name}, so {_follower} cannot follow it.");

        var block = new ObjCBlock((IntPtr)(delegate* unmanaged<IntPtr, IntPtr, void>)&Notified, new Reaction(_follower, reaction));
        var token = Send(_center, Sel("addObserverForName:object:queue:usingBlock:"),
            notification, source, queue, block.Handle);
        _observers.Add((token, block));
    }

    /// <summary>What a block runs, and what follows it, as a listener that throws is named.</summary>
    private sealed record Reaction(string Follower, Action Run);

    [UnmanagedCallersOnly]
    private static void Notified(IntPtr block, IntPtr notification)
    {
        // Inside an entry point an exception ends the process, with a native stack that names nothing: a listener
        // that throws is said so here instead.
        var reaction = ObjCBlock.Context<Reaction>(block);
        try { reaction?.Run(); }
        catch (Exception exception) { Console.Error.WriteLine($"[photon] a listener of {reaction?.Follower} threw: {exception}"); }
    }

    /// <summary>Stops observing every notification.</summary>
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
    }
}
