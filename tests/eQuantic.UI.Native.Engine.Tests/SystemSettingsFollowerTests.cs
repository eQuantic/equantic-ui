using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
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
        var follower = new SystemSettingsFollower(host, system, followsMode: true);
        // What the app's theme controller does.
        host.Settings = host.Settings with { Mode = ThemeMode.Dark };

        follower.Follow(system with { TypeScale = TypeScale.Proportional(1.3f) });

        host.Settings.Should().Be(TestSettings.Dark with { TypeScale = TypeScale.Proportional(1.3f) },
            "the system's mode did not change, so the app's stays; its text size did, so it reaches the host");
    }

    [Fact]
    public void TheSystemsModeChanges_UnderAnAppThatFixedOne_TheHostKeepsItsMode_AndFollowsTheContrast()
    {
        var system = TestSettings.Light;
        var host = Drawn(system);
        var follower = new SystemSettingsFollower(host, system, followsMode: false);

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
        var follower = new SystemSettingsFollower(host, system, followsMode: true);

        follower.Follow(system with { Mode = ThemeMode.Dark });

        host.Settings.Should().Be(TestSettings.Dark);
        host.NeedsRender.Should().BeTrue();
    }

    [Fact]
    public void AReadThatChangedNothing_WantsNoFrame()
    {
        var system = TestSettings.Light with { TypeScale = TypeScale.Proportional(1.15f) };
        var host = Drawn(system);
        var follower = new SystemSettingsFollower(host, system, followsMode: true);

        follower.Follow(new SystemSettings
        {
            Mode = ThemeMode.Light, Contrast = ContrastLevel.Standard, ReducedMotion = false, TypeScale = TypeScale.Proportional(1.15f),
        });

        host.NeedsRender.Should().BeFalse("every member read what it read before");
    }
}
