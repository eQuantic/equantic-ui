using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Shell.Apple;

/// <summary>
/// What a scene's callbacks add up to, as an app's lifecycle (#1566). UIKit says where the scene is as it moves:
/// it connects (in the state it is then in), becomes active, is about to resign, enters the background, is about
/// to come to the foreground, disconnects. Each callback reports the state it names and the relay walks the ones
/// between, as Flutter's iOS embedder reads them: resigning is inactive, the background is paused (through
/// hidden), the return is inactive until the scene is active again, a disconnect is detached.
/// <para>
/// ONE scene reports at a time, the one that connected last. The system may disconnect a scene in the background
/// to reclaim its memory and connect another when the person comes back, and a disconnect that arrives after the
/// next scene's connection must not take the app down to detached under a screen that is in front: the Android
/// activity's <c>onDestroy</c> arriving after the next one's <c>onResume</c> was exactly that defect.
/// </para>
/// </summary>
public sealed class AppleSceneLifecycle(AppLifecycleRelay relay)
{
    private readonly Lock _gate = new();
    private object? _front;

    /// <summary>
    /// A scene connected, in the state <paramref name="activation"/> says: a scene connected in the foreground is
    /// followed by its own callbacks, and one connected in the background is never told it entered it, so it is
    /// reported here. A scene not yet attached says nothing: the app stays detached until it does.
    /// </summary>
    public void Connected(object scene, AppleSceneActivation activation)
    {
        ArgumentNullException.ThrowIfNull(scene);
        lock (_gate) _front = scene;
        switch (activation)
        {
            case AppleSceneActivation.ForegroundActive: relay.Report(AppLifecycleState.Resumed); break;
            case AppleSceneActivation.ForegroundInactive: relay.Report(AppLifecycleState.Inactive); break;
            case AppleSceneActivation.Background: relay.Report(AppLifecycleState.Paused); break;
        }
    }

    /// <summary>The scene is in front and receives events.</summary>
    public void BecameActive(object scene) => Report(scene, AppLifecycleState.Resumed);

    /// <summary>The scene is about to lose the focus: a call, an alert, the app switcher, the way to the background.</summary>
    public void WillResignActive(object scene) => Report(scene, AppLifecycleState.Inactive);

    /// <summary>The scene left the screen.</summary>
    public void EnteredBackground(object scene) => Report(scene, AppLifecycleState.Paused);

    /// <summary>The scene is coming back to the screen, and is not active yet.</summary>
    public void WillEnterForeground(object scene) => Report(scene, AppLifecycleState.Inactive);

    /// <summary>The scene is gone. A scene that is no longer the front one says nothing.</summary>
    public void Disconnected(object scene)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(_front, scene)) return;
            _front = null;
        }
        relay.Report(AppLifecycleState.Detached);
    }

    private void Report(object scene, AppLifecycleState state)
    {
        lock (_gate)
        {
            if (!ReferenceEquals(_front, scene)) return;
        }
        relay.Report(state);
    }
}
