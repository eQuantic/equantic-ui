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
/// holds, a frame presented after the change, and whether the component that reads <c>context.ReducedMotion</c> and the
/// one that reads <c>context.AppMode</c> built again, with which answer.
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
    private sealed record Moment(string Settings, string[] Modes, int Frames, bool[] Builds, int Reads, int Announced);

    /// <summary>The mode the host's settings read at <paramref name="moment"/>.</summary>
    private static string Mode(Moment moment) =>
        moment.Settings.Contains("Mode = Dark", StringComparison.Ordinal) ? "Dark"
        : moment.Settings.Contains("Mode = Light", StringComparison.Ordinal) ? "Light" : moment.Settings;

    private static (string Output, string Said) Start(string scenario)
    {
        var title = "eQuantic settings test " + Guid.NewGuid().ToString("N");
        var (exitCode, output, error) = ChildProcess.Run("dotnet",
            [typeof(MacSettingsWindowHost).Assembly.Location, MacSettingsWindowHost.Flag, title, scenario],
            TimeSpan.FromSeconds(60));
        var said = $"exit code {exitCode}; output: {output}; stderr: {error}";
        exitCode.Should().Be(0, said);
        output.Should().Contain("done", "the program ran to its end; " + said);
        return (output, said);
    }

    private static (Moment Before, Moment After, string Output, string Said) Drive(string scenario)
    {
        var (read, output, said) = Run(scenario);
        return (read("before"), read("after"), output, said);
    }

    private static (Func<string, Moment> Read, string Output, string Said) Run(string scenario)
    {
        var (output, said) = Start(scenario);
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        Moment Read(string when)
        {
            var line = lines.FirstOrDefault(candidate => candidate.StartsWith(when + ": "));
            line.Should().NotBeNull($"the window drew and was changed; {said}");
            var parts = line![(when.Length + 2)..].Split(" | ").Select(part => part.Split('=', 2)).ToDictionary(kv => kv[0], kv => kv[1]);
            return new Moment(parts["settings"], parts["modes"].Split(','), int.Parse(parts["frames"]),
                parts["builds"].Length == 0 ? [] : [.. parts["builds"].Split(',').Select(bool.Parse)], int.Parse(parts["reads"]),
                int.Parse(parts["announced"]));
        }

        return (Read, output, said);
    }

    [MacFact]
    public void TheAppsAppearanceTurns_AWindowThatFollowsTheMode_DrawsTheOther_AndBuildsWhatShowsTheMode()
    {
        var (before, after, output, said) = Drive(MacSettingsWindowHost.Follows);

        Mode(after).Should().NotBe(Mode(before), "the view was told its appearance changed, and the read reached the host; " + said);
        before.Modes.Should().Equal([Mode(before)], "the switch's first build reads the mode the window opened in; " + said);
        after.Modes.Should().Equal([Mode(before), Mode(after)], "the switch builds once more, and says what the frame draws; " + said);
        after.Frames.Should().BeGreaterThan(before.Frames, "the new mode asked for a frame; " + said);
        after.Builds.Should().Equal(before.Builds, "a color is a token the frame resolves, and only what shows the mode builds; " + said);
        output.Should().Contain("[photon] the system's settings reached the host (appearance):", said);
    }

    [MacFact]
    public void TheAppsAppearanceTurns_AWindowWhoseAppFixedItsMode_KeepsIt()
    {
        var (before, after, output, said) = Drive(MacSettingsWindowHost.Fixed);

        after.Reads.Should().BeGreaterThan(before.Reads, "the window heard the change and read the system again; " + said);
        Mode(after).Should().Be(Mode(before), "the app fixed the mode, and the system's does not replace it; " + said);
        after.Modes.Should().Equal(before.Modes, said);
        output.Should().NotContain("the system's settings reached the host", said);
    }

    [MacFact]
    public void TheAppsAppearanceTurns_AWindowWhoseAppChoseItsMode_KeepsIt()
    {
        var (before, after, output, said) = Drive(MacSettingsWindowHost.Chosen);

        after.Reads.Should().BeGreaterThan(before.Reads, "the window heard the change and read the system again; " + said);
        Mode(after).Should().Be(Mode(before), "what the app applied is its choice until it applies another; " + said);
        after.Modes.Should().Equal(before.Modes, said);
        output.Should().NotContain("the system's settings reached the host", said);
    }

    [MacFact]
    public void TheAppsAppearanceTurns_AWindowWhoseAppHandedItsModeBack_FollowsIt()
    {
        var (before, after, _, said) = Drive(MacSettingsWindowHost.HandedBack);

        Mode(after).Should().NotBe(Mode(before), "null ends the choice the app started with; " + said);
        after.Modes.Should().Equal([Mode(before), Mode(after)], said);
    }

    [MacFact]
    public void TheAppsAppearanceTurnsTwice_AWindowThatFollowsTheMode_FollowsItBothTimes()
    {
        var (read, _, said) = Run(MacSettingsWindowHost.Twice);
        var (before, between, after) = (read("before"), read("between"), read("after"));

        Mode(between).Should().NotBe(Mode(before), said);
        Mode(after).Should().Be(Mode(before), "following the first change is no choice of the app's; " + said);
        after.Modes.Should().Equal([Mode(before), Mode(between), Mode(before)], said);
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
    }

    [MacFact]
    public void TheOptionsChange_PostedFromAnotherThread_IsHeardOnTheMainOne()
    {
        var (output, said) = Start(MacSettingsWindowHost.AnotherThread);

        output.Should().Contain("posted on the main thread: False", said);
        output.Should().Contain("heard display options, on the main thread: True",
            "the reaction assigns the host's settings, on the thread that draws whichever thread posts; " + said);
    }

    [MacFact]
    public void TheSameNotification_OnTheDefaultCentre_ReadsNothing_AndBuildsNothing()
    {
        var (before, after, _, said) = Drive(MacSettingsWindowHost.DefaultCentre);

        // The Mac may announce its own display options meanwhile, and the window reads for each: never for the default
        // centre's.
        var announced = after.Announced - before.Announced;
        after.Reads.Should().Be(before.Reads + announced, "the workspace's notification is delivered on the workspace's centre alone; " + said);
        after.Settings.Should().Contain($"ReducedMotion = {announced > 0}", said);
        after.Builds[before.Builds.Length..].Should().Equal(announced > 0 ? [true] : [], said);
    }
}
