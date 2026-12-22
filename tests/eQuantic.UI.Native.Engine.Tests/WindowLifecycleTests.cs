using System.Runtime.Versioning;
using eQuantic.UI.Native.Shell.Windows;
using eQuantic.UI.Primitives;
using FluentAssertions;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a Windows window's messages add up to as the app's lifecycle (#1566): shown, minimized and activated,
/// each a message of its own, read together.
/// </summary>
[SupportedOSPlatform("windows")]
public class WindowLifecycleTests
{
    private static (WindowLifecycle Window, List<AppLifecycleState> Heard) Watched()
    {
        var relay = new AppLifecycleRelay();
        var heard = new List<AppLifecycleState>();
        relay.Subscribe(heard.Add);
        return (new WindowLifecycle(relay), heard);
    }

    [WindowsFact]
    public void Shown_ThenActivated_IsInactive_ThenResumed()
    {
        var (window, heard) = Watched();

        window.Shown(true);
        window.Activated(true);

        heard.Should().Equal(AppLifecycleState.Inactive, AppLifecycleState.Resumed);
    }

    [WindowsFact]
    public void AnActivationBeforeTheWindowShows_IsRemembered_AndNotHeard()
    {
        var (window, heard) = Watched();

        window.Activated(true);
        heard.Should().BeEmpty("the app is detached until its window shows");
        window.Shown(true);

        heard.Should().Equal(AppLifecycleState.Resumed);
    }

    [WindowsFact]
    public void HiddenBeforeItWasEverShown_TheWindowSaysNothing()
    {
        var (window, heard) = Watched();

        window.Shown(false);
        window.Minimized(true);

        heard.Should().BeEmpty("the app is detached until its window first shows");
    }

    [WindowsTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Minimized_WhileActive_IsInactive_ThenHidden_InEitherOrderOfItsMessages(bool deactivatedFirst)
    {
        var (window, heard) = Watched();
        window.Shown(true);
        window.Activated(true);
        heard.Clear();

        if (deactivatedFirst) window.Activated(false);
        window.Minimized(true);
        if (!deactivatedFirst) window.Activated(false);

        heard.Should().Equal(AppLifecycleState.Inactive, AppLifecycleState.Hidden);
    }

    [WindowsFact]
    public void Restored_IsInactive_UntilTheWindowIsActivated()
    {
        var (window, heard) = Watched();
        window.Shown(true);
        window.Minimized(true);
        heard.Clear();

        window.Minimized(false);
        window.Activated(true);

        heard.Should().Equal(AppLifecycleState.Inactive, AppLifecycleState.Resumed);
    }

    [WindowsFact]
    public void Destroyed_WhileInFront_PassesEveryStateToDetached()
    {
        var (window, heard) = Watched();
        window.Shown(true);
        window.Activated(true);
        heard.Clear();

        window.Destroyed();

        heard.Should().Equal(
            AppLifecycleState.Inactive, AppLifecycleState.Hidden, AppLifecycleState.Paused, AppLifecycleState.Detached);
    }

    /// <summary>
    /// A REAL window, minimized and restored by the system's own commands from inside its run, the way the title
    /// bar's buttons do it: what it reports is what Windows sent. Whether it is ACTIVATED at first is the system's
    /// call (a window shown by a process in the background may not take the foreground), so the start is either
    /// in-view state, and everything after it is fixed.
    /// </summary>
    [WindowsFact]
    public void ARealWindow_MinimizedAndRestored_IsHeardHiddenAndBack_ThenDetachedWhenItCloses()
    {
        var className = "EQPhoton.Test." + Guid.NewGuid().ToString("N");
        var relay = new AppLifecycleRelay();
        var heard = new List<AppLifecycleState>();
        var step = 0;
        relay.Subscribe(state =>
        {
            heard.Add(state);
            if (step == 0 && state is AppLifecycleState.Inactive or AppLifecycleState.Resumed)
            {
                step = 1;
                PostMessageW(FindWindowW(className, null), WM_SYSCOMMAND, SC_MINIMIZE, 0);
            }
            else if (step == 1 && state == AppLifecycleState.Hidden)
            {
                step = 2;
                PostMessageW(FindWindowW(className, null), WM_SYSCOMMAND, SC_RESTORE, 0);
            }
        });
        var window = new PhotonWindow(className, "eQuantic lifecycle test", 420, 320) { Lifecycle = relay };

        window.Run(new Text("Lifecycle", TypeRole.Heading, PhotonTheme.Instance.TextPrimary),
            PhotonTheme.Instance, ThemeMode.Light, maxFrames: 3);

        step.Should().Be(2, "the window was minimized and then restored");
        heard[0].Should().BeOneOf(AppLifecycleState.Inactive, AppLifecycleState.Resumed);
        var hidden = heard.IndexOf(AppLifecycleState.Hidden);
        heard.Skip(hidden + 1).First().Should().Be(AppLifecycleState.Inactive, "restored, the window is in view again");
        heard.TakeLast(3).Should().Equal(AppLifecycleState.Hidden, AppLifecycleState.Paused, AppLifecycleState.Detached);
        relay.Current.Should().Be(AppLifecycleState.Detached);
    }
}
