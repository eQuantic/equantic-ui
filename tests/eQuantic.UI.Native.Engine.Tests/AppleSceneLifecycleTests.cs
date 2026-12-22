using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Primitives.AppLifecycleState;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What an iOS scene's callbacks add up to as the app's lifecycle (#1566). The shell only forwards what UIKit
/// calls; which state each callback is, and which scene may speak, is decided here and held away from UIKit,
/// which the suite cannot load. The simulator run is the other half: what UIKit really calls, in what order.
/// </summary>
public class AppleSceneLifecycleTests
{
    private static (AppleSceneLifecycle Scenes, List<AppLifecycleState> Heard, object Scene) Watched()
    {
        var relay = new AppLifecycleRelay();
        var heard = new List<AppLifecycleState>();
        relay.Subscribe(heard.Add);
        return (new AppleSceneLifecycle(relay), heard, new object());
    }

    [Fact]
    public void ALaunchInTheForeground_IsInactive_ThenResumed_WhenTheSceneBecomesActive()
    {
        var (scenes, heard, scene) = Watched();

        scenes.Connected(scene, AppleSceneActivation.Unattached);
        scenes.WillEnterForeground(scene);
        scenes.BecameActive(scene);

        heard.Should().Equal(Inactive, Resumed);
    }

    [Theory]
    [InlineData(AppleSceneActivation.ForegroundActive, Resumed)]
    [InlineData(AppleSceneActivation.ForegroundInactive, Inactive)]
    [InlineData(AppleSceneActivation.Background, Paused)]
    public void ASceneConnectsInTheStateItIsIn(AppleSceneActivation activation, AppLifecycleState expected)
    {
        var (scenes, heard, scene) = Watched();

        scenes.Connected(scene, activation);

        heard.Should().Equal(expected);
    }

    [Fact]
    public void ASceneNotYetAttached_SaysNothing()
    {
        var (scenes, heard, scene) = Watched();

        scenes.Connected(scene, AppleSceneActivation.Unattached);

        heard.Should().BeEmpty("the app is detached until the scene says where it is");
    }

    [Fact]
    public void GoingHome_IsInactive_ThenHidden_ThenPaused()
    {
        var (scenes, heard, scene) = Watched();
        scenes.Connected(scene, AppleSceneActivation.ForegroundActive);
        heard.Clear();

        scenes.WillResignActive(scene);
        scenes.EnteredBackground(scene);

        heard.Should().Equal(Inactive, Hidden, Paused);
    }

    [Fact]
    public void ComingBack_IsHidden_ThenInactive_ThenResumed()
    {
        var (scenes, heard, scene) = Watched();
        scenes.Connected(scene, AppleSceneActivation.ForegroundActive);
        scenes.WillResignActive(scene);
        scenes.EnteredBackground(scene);
        heard.Clear();

        scenes.WillEnterForeground(scene);
        scenes.BecameActive(scene);

        heard.Should().Equal(Hidden, Inactive, Resumed);
    }

    [Fact]
    public void ADisconnect_InTheBackground_IsDetached()
    {
        var (scenes, heard, scene) = Watched();
        scenes.Connected(scene, AppleSceneActivation.ForegroundActive);
        scenes.WillResignActive(scene);
        scenes.EnteredBackground(scene);
        heard.Clear();

        scenes.Disconnected(scene);

        heard.Should().Equal(Detached);
    }

    [Fact]
    public void ASceneReplacedInTheBackground_ReportsFromTheNewOne_AndTheOldOnesDisconnectIsNotHeard()
    {
        var (scenes, heard, old) = Watched();
        scenes.Connected(old, AppleSceneActivation.ForegroundActive);
        scenes.WillResignActive(old);
        scenes.EnteredBackground(old);
        heard.Clear();

        var next = new object();
        scenes.Connected(next, AppleSceneActivation.ForegroundInactive);
        scenes.BecameActive(next);
        // The system disconnects the old scene only now, after the new one is in front.
        scenes.Disconnected(old);
        scenes.WillResignActive(old);

        heard.Should().Equal(Hidden, Inactive, Resumed);
    }

    [Fact]
    public void ASceneThatIsNotTheFrontOne_ReportsNothing()
    {
        var (scenes, heard, front) = Watched();
        scenes.Connected(front, AppleSceneActivation.ForegroundActive);
        heard.Clear();

        scenes.WillResignActive(new object());
        scenes.EnteredBackground(new object());

        heard.Should().BeEmpty();
    }

    [Fact]
    public void AReconnect_AfterADisconnect_EntersItsStateDirectly()
    {
        var (scenes, heard, scene) = Watched();
        scenes.Connected(scene, AppleSceneActivation.ForegroundActive);
        scenes.Disconnected(scene);
        heard.Clear();

        scenes.Connected(new object(), AppleSceneActivation.ForegroundInactive);

        heard.Should().Equal(Inactive);
    }
}
