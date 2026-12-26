using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Hosting;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A shell follows what the system changed and keeps what the app chose (#499): each fresh read of the
/// system reaches the host only in the members the SYSTEM changed since the read before, so a mode the
/// app switched to or fixed survives a change of another setting.
/// </summary>
public class SystemSettingsFollowerTests
{
    private static PhotonHost Drawn(SystemSettings settings)
    {
        var host = new PhotonHost(new Column { new Text("page", TypeRole.BodyM) }, PhotonTheme.Instance, settings, 300, 200);
        host.RenderFrame(new DisplayListBuilder());
        return host;
    }

    [Fact]
    public void TheAppSwitchedTheMode_ThenThePersonChangedTheirTextSize_TheHostKeepsTheAppsMode()
    {
        var system = TestSettings.Light;
        var host = Drawn(system);
        var follower = new SystemSettingsFollower(host, system, chosen: null);
        // What the app's theme controller does.
        follower.Choose(ThemeMode.Dark);

        follower.Follow(system with { TypeScale = TypeScale.Proportional(1.3f) });

        host.Settings.Should().Be(TestSettings.Dark with { TypeScale = TypeScale.Proportional(1.3f) },
            "the system's mode did not change, so the app's stays; its text size did, so it reaches the host");
    }

    [Fact]
    public void TheSystemsModeChanges_UnderAnAppThatFixedOne_TheHostKeepsItsMode_AndFollowsTheContrast()
    {
        var system = TestSettings.Light;
        var host = Drawn(system);
        var follower = new SystemSettingsFollower(host, system, chosen: ThemeMode.Light);

        follower.Follow(system with { Mode = ThemeMode.Dark });
        host.Settings.Mode.Should().Be(ThemeMode.Light, "the app fixed light");

        follower.Follow(system with { Mode = ThemeMode.Dark, Contrast = ContrastLevel.More });
        host.Settings.Should().Be(TestSettings.Light with { Contrast = ContrastLevel.More });
    }

    [Fact]
    public void TheSystemsModeChanges_UnderAnAppThatFollowsIt_TheHostTakesIt()
    {
        var system = TestSettings.Light;
        var host = Drawn(system);
        var follower = new SystemSettingsFollower(host, system, chosen: null);

        follower.Follow(system with { Mode = ThemeMode.Dark });

        host.Settings.Should().Be(TestSettings.Dark);
        host.NeedsRender.Should().BeTrue();
    }

    /// <summary>With no choice from the app the window goes on following (#2613): a system change taken for a choice
    /// would hold the first one, so the second is the change that tells.</summary>
    [Fact]
    public void TheSystemsModeChangesTwice_UnderAnAppThatChoseNothing_TheHostTakesItBothTimes()
    {
        var system = TestSettings.Light;
        var host = Drawn(system);
        var controller = new PhotonThemeController();
        var follower = new SystemSettingsFollower(host, system, chosen: null);
        controller.Attach(follower.Choose);

        follower.Follow(system with { Mode = ThemeMode.Dark });
        host.Settings.Mode.Should().Be(ThemeMode.Dark);

        follower.Follow(system);
        host.Settings.Mode.Should().Be(ThemeMode.Light);
    }

    /// <summary>The app's choice stands until the app changes it (#2613): the system's next change is not one.</summary>
    [Fact]
    public void TheAppChoseAMode_ThenTheSystemsChanges_TheHostKeepsTheAppsMode()
    {
        var system = TestSettings.Light;
        var host = Drawn(system);
        var follower = new SystemSettingsFollower(host, system, chosen: null);
        follower.Choose(ThemeMode.Light);

        follower.Follow(system with { Mode = ThemeMode.Dark });

        host.Settings.Mode.Should().Be(ThemeMode.Light);
    }

    [Fact]
    public void TheAppHandsTheModeBack_TheHostTakesTheSystemsAtOnce_AndFollowsItAgain()
    {
        var system = TestSettings.Light;
        var host = Drawn(system);
        var follower = new SystemSettingsFollower(host, system, chosen: ThemeMode.Light);
        follower.Follow(system with { Mode = ThemeMode.Dark });

        follower.Choose(null);
        host.Settings.Mode.Should().Be(ThemeMode.Dark, "the system went dark while the app held light");

        follower.Follow(system);
        host.Settings.Mode.Should().Be(ThemeMode.Light);
    }

    [Fact]
    public void AReadThatChangedNothing_WantsNoFrame()
    {
        var system = TestSettings.Light with { TypeScale = TypeScale.Proportional(1.15f) };
        var host = Drawn(system);
        var follower = new SystemSettingsFollower(host, system, chosen: null);

        follower.Follow(new SystemSettings
        {
            Mode = ThemeMode.Light, Contrast = ContrastLevel.Standard, ReducedMotion = false, TypeScale = TypeScale.Proportional(1.15f),
        });

        host.NeedsRender.Should().BeFalse("every member read what it read before");
    }
}
