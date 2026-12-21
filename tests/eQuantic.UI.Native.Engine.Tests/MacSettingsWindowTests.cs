using System.Runtime.Versioning;
using eQuantic.UI.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A REAL Mac window follows what the person tells the system while it is open (#1382): AppKit telling the window's
/// content view its effective appearance changed, and the workspace posting that its accessibility display options
/// changed, on the workspace's own notification center. What each case asserts is what the change ASKED for, since
/// Photon draws every frame and a frame's pixels would come whether or not the window followed: the settings the host
/// holds, a frame presented after the change, and whether the component that reads <c>context.ReducedMotion</c>
/// built again, with which answer.
/// <para>
/// The window runs in a process of its own, <see cref="MacSettingsWindowHost"/>, because AppKit takes a window on a
/// process's main thread. No process can switch the system's appearance, Increase Contrast or Reduce Motion, so the
/// appearance is the app's own, assigned as AppKit lets an app, and less motion is the window's read replaced; the
/// person's check at System Settings is the change's task 4.
/// </para>
/// </summary>
[SupportedOSPlatform("macos")]
public class MacSettingsWindowTests
{
    /// <summary>What the window held just before the change and two seconds after it.</summary>
    private sealed record Moment(string Settings, string Switch, int Frames, bool[] Builds, int Reads);

    /// <summary>The mode the host's settings read at <paramref name="moment"/>.</summary>
    private static string Mode(Moment moment) =>
        moment.Settings.Contains("Mode = Dark", StringComparison.Ordinal) ? "Dark"
        : moment.Settings.Contains("Mode = Light", StringComparison.Ordinal) ? "Light" : moment.Settings;

    private static (Moment Before, Moment After, string Output, string Said) Drive(string scenario)
    {
        var title = "eQuantic settings test " + Guid.NewGuid().ToString("N");
        var (exitCode, output, error) = ChildProcess.Run("dotnet",
            [typeof(MacSettingsWindowHost).Assembly.Location, MacSettingsWindowHost.Flag, title, scenario],
            TimeSpan.FromSeconds(60));
        var said = $"exit code {exitCode}; output: {output}; stderr: {error}";
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        Moment Read(string when)
        {
            var line = lines.FirstOrDefault(candidate => candidate.StartsWith(when + ": "));
            line.Should().NotBeNull($"the window drew and was changed; {said}");
            var parts = line![(when.Length + 2)..].Split(" | ").Select(part => part.Split('=', 2)).ToDictionary(kv => kv[0], kv => kv[1]);
            return new Moment(parts["settings"], parts["switch"], int.Parse(parts["frames"]),
                parts["builds"].Length == 0 ? [] : [.. parts["builds"].Split(',').Select(bool.Parse)], int.Parse(parts["reads"]));
        }

        exitCode.Should().Be(0, said);
        output.Should().Contain("done", "the window closed and its run returned; " + said);
        return (Read("before"), Read("after"), output, said);
    }

    [MacFact]
    public void TheAppsAppearanceTurns_AWindowThatFollowsTheMode_DrawsTheOther_WithNoBuild()
    {
        var (before, after, output, said) = Drive(MacSettingsWindowHost.Follows);

        Mode(after).Should().NotBe(Mode(before), "the view was told its appearance changed, and the read reached the host; " + said);
        after.Switch.Should().Be(Mode(after), "the app's switch says what the frame draws; " + said);
        after.Frames.Should().BeGreaterThan(before.Frames, "the new mode asked for a frame; " + said);
        after.Builds.Should().Equal(before.Builds, "a mode is a token the frame resolves, and no build reads it; " + said);
        output.Should().Contain("[photon] the system's settings reached the host (appearance):", said);
    }

    [MacFact]
    public void TheAppsAppearanceTurns_AWindowWhoseAppFixedItsMode_KeepsIt()
    {
        var (before, after, output, said) = Drive(MacSettingsWindowHost.Fixed);

        after.Reads.Should().BeGreaterThan(before.Reads, "the window heard the change and read the system again; " + said);
        Mode(after).Should().Be(Mode(before), "the app fixed the mode, and the system's does not replace it; " + said);
        after.Switch.Should().Be(before.Switch, said);
        output.Should().NotContain("the system's settings reached the host", said);
    }

    [MacFact]
    public void TheWorkspaceAnnouncesLessMotion_OnItsOwnCentre_TheReaderBuildsAgain_AndReadsTrue()
    {
        var (before, after, output, said) = Drive(MacSettingsWindowHost.Workspace);

        before.Builds.Should().NotBeEmpty(said).And.OnlyContain(answer => !answer, said);
        after.Builds.Should().HaveCountGreaterThan(before.Builds.Length, "less motion builds again what reads it; " + said);
        after.Builds[^1].Should().BeTrue(said);
        after.Settings.Should().Contain("ReducedMotion = True", said);
        output.Should().Contain("[photon] the system's settings reached the host (display options):", said);
        output.Should().Contain("reads off the main thread: 0", "the post came from another thread, and the observer brings it to the main queue; " + said);
    }

    [MacFact]
    public void TheSameNotification_OnTheDefaultCentre_ReadsNothing_AndBuildsNothing()
    {
        var (before, after, output, said) = Drive(MacSettingsWindowHost.DefaultCentre);

        after.Reads.Should().Be(before.Reads, "the workspace's notification is delivered on the workspace's centre alone; " + said);
        after.Builds.Should().Equal(before.Builds, said);
        after.Settings.Should().Contain("ReducedMotion = False", said);
        output.Should().NotContain("the system's settings reached the host", said);
    }
}
