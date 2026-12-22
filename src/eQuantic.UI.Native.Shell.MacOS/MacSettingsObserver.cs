using static eQuantic.UI.Native.Shell.Apple.ObjC;

namespace eQuantic.UI.Native.Shell.MacOS;

/// <summary>
/// The two places macOS announces a change of what the person told it (#1382), observed for as long as a window
/// follows them, the sibling of <see cref="MacLifecycleObserver"/>:
/// <list type="bullet">
/// <item>the appearance, light or dark, when AppKit tells the window's content view its effective appearance changed
/// (<see cref="PhotonContentView.OnAppearanceChanged"/>);</item>
/// <item>Increase Contrast and Reduce Motion, when the workspace posts
/// <c>NSWorkspaceAccessibilityDisplayOptionsDidChangeNotification</c>. Apple delivers it on the workspace's OWN
/// notification center, and an observer on another centre does not receive it, the default one included, where the
/// lifecycle observes. It is delivered on the main queue, so the reaction assigns the host's settings on the thread
/// that draws, whichever thread the system posted from.</item>
/// </list>
/// It holds no state: the reaction reads the system again, and what changed is the follower's question. The text size
/// has no announcement to observe: macOS offers an app no public read of it (<see cref="MacSystemSettings"/>).
/// </summary>
internal sealed class MacSettingsObserver : IDisposable
{
    /// <summary>What the reaction is told when the appearance changed.</summary>
    internal const string Appearance = "appearance";

    /// <summary>What the reaction is told when the accessibility display options changed.</summary>
    internal const string DisplayOptions = "display options";

    private readonly MacNotificationObservers _workspace;

    /// <summary>The workspace, the object the display options' notification is posted with.</summary>
    private static IntPtr SharedWorkspace => Send(AppKit.Class("NSWorkspace"), Sel("sharedWorkspace"));

    /// <summary>Observes both, and runs <paramref name="changed"/> with what announced the change.</summary>
    internal MacSettingsObserver(Action<string> changed)
        : this(changed, Send(SharedWorkspace, Sel("notificationCenter")))
    {
    }

    /// <summary>
    /// The same over <paramref name="center"/>, a notification center where nothing else observes. On the workspace's,
    /// AppKit's own observer lays the menu bar out again on the thread that posts, and ends the process on any but
    /// the main one, so a post from another thread can be told apart from the reaction's only on a centre apart.
    /// </summary>
    internal MacSettingsObserver(Action<string> changed, IntPtr center)
    {
        _workspace = new MacNotificationObservers(center, "the person's settings");
        _workspace.Observe("NSWorkspaceAccessibilityDisplayOptionsDidChangeNotification", SharedWorkspace,
            () => changed(DisplayOptions),
            Send(AppKit.Class("NSOperationQueue"), Sel("mainQueue")));
        PhotonContentView.OnAppearanceChanged = () => changed(Appearance);
    }

    /// <summary>Stops observing both: a window that is closed follows nothing.</summary>
    public void Dispose()
    {
        PhotonContentView.OnAppearanceChanged = null;
        _workspace.Dispose();
    }
}
