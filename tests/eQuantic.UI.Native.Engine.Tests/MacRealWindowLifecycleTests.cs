using System.Runtime.Versioning;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;
using eQuantic.UI.Tests;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A REAL window and the real application (#1566), driven by the system's own calls, the way the title bar's yellow
/// button, Command-H and a click on another application do it: what the app is told is what AppKit posted. The pure
/// reading is <see cref="MacWindowLifecycleTests"/>; this is the half that proves the notifications exist, name what
/// they are read for, and reach the relay.
/// <para>
/// The window runs in a process of its own, <see cref="MacLifecycleWindowHost"/>, because AppKit takes a window on a
/// process's main thread and the test host's main thread is not a run loop. Whether the application is ACTIVE at
/// first is the system's call (a process started from a terminal may not be given the front), so the start is
/// either in-view state, and everything after it is fixed.
/// </para>
/// </summary>
[SupportedOSPlatform("macos")]
public class MacRealWindowLifecycleTests
{
    /// <summary>
    /// The program's lines: what it asked of the system, each state the app was told, and the level its window was
    /// given, none when the run ended before it. <c>Said</c> is what every assertion carries, the exit code and stderr
    /// among it, so a child that crashed or timed out fails on its own step with what it wrote (#2440).
    /// </summary>
    private static (string[] Steps, AppLifecycleState[] Heard, int ExitCode, string Said, string Output, string? Level)
        Drive(string ending, bool earlyHidden = false)
    {
        var title = "eQuantic lifecycle test " + Guid.NewGuid().ToString("N");

        var (exitCode, output, error) = ChildProcess.Run("dotnet",
            [typeof(MacLifecycleWindowHost).Assembly.Location, MacLifecycleWindowHost.Flag, title, ending],
            TimeSpan.FromSeconds(60),
            environment: earlyHidden ? [new(MacLifecycleWindowHost.EarlyHidden, "1")] : null);

        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var heard = lines.Where(line => line.StartsWith("heard: "))
            .Select(line => Enum.Parse<AppLifecycleState>(line["heard: ".Length..])).ToArray();
        return (
            [.. lines.Where(line => line.StartsWith("step: ")).Select(line => line["step: ".Length..])],
            heard,
            exitCode,
            $"exit code {exitCode}; heard {string.Join(", ", heard)}; stderr: {error}",
            output,
            lines.FirstOrDefault(line => line.StartsWith("level: "))?["level: ".Length..]);
    }

    /// <summary>
    /// In view behind another application's window, the window would be occluded, which the shell reads as out of view,
    /// and the run would wait for a state it is never told (#2410): every run drives a floating window. Asserted after a
    /// case's own checks, which say why a run that never reached its first step ended.
    /// </summary>
    private static void FloatedAboveOtherApplications(string? level, string said) =>
        level.Should().Be($"{MacLifecycleWindowHost.FloatingWindowLevel}",
            "the window floats above other applications' windows, so another application in front leaves it in view; "
            + said);

    [MacFact]
    public void ARealWindow_Miniaturized_AppHidden_AndAnotherAppInFront_IsHeardInEachState_ThenDetachedWhenItCloses()
    {
        var (steps, heard, exitCode, said, output, level) = Drive("close");

        // The system gives the app the front after the unhide, or leaves it in view behind another application, as a
        // GitHub runner's session may (#2244): either way the app was heard in view without the focus before it closed.
        string[] inFront = ["miniaturize", "deminiaturize", "hide", "unhide", "activate Finder", "close"];
        string[] behind = ["miniaturize", "deminiaturize", "hide", "unhide", MacLifecycleWindowHost.BehindAlready, "close"];
        (steps.SequenceEqual(inFront) || steps.SequenceEqual(behind)).Should().BeTrue(
            $"the window was driven through every step, given the front or left behind another app; {said}");
        exitCode.Should().Be(0, said);
        output.Should().Contain("done: 6", said);
        heard[0].Should().BeOneOf(AppLifecycleState.Inactive, AppLifecycleState.Resumed);
        heard.Count(state => state == AppLifecycleState.Hidden).Should().BeGreaterThanOrEqualTo(3,
            "miniaturized, hidden and closed each took the app out of view; " + said);
        heard.TakeLast(3).Should().Equal([AppLifecycleState.Hidden, AppLifecycleState.Paused, AppLifecycleState.Detached], said);
        FloatedAboveOtherApplications(level, said);
    }

    /// <summary>
    /// Hidden heard while the application is still hiding, as a window's occlusion can tell it before AppKit is done: the
    /// unhide waits for the application's own hide, and the app comes back in view. Asked of an app not hidden yet, an
    /// unhide is lost: the old program, told Hidden early, left the app hidden and never ended (#2410).
    /// </summary>
    [MacFact]
    public void HiddenHeardBeforeTheHideIsDone_StillComesBackInView()
    {
        var (steps, _, exitCode, said, output, level) = Drive("close", earlyHidden: true);

        output.Should().Contain("early: Hidden", "the run was told Hidden before the application had hidden; " + said);
        steps.Should().Contain("unhide", said);
        steps.SkipWhile(taken => taken != "unhide").Skip(1).Should().NotBeEmpty(
            "the app came back in view after its unhide, and the run went on to its end; " + said);
        exitCode.Should().Be(0, said);
        FloatedAboveOtherApplications(level, said);
    }

    /// <summary>Command-Q exits the process from inside the run, so the app's end must be told before it.</summary>
    [MacFact]
    public void ARealApplication_ThatTerminates_IsHeardDetached_BeforeTheProcessEnds()
    {
        var (steps, heard, exitCode, said, output, level) = Drive("terminate");

        steps.Should().Match<IEnumerable<string>>(taken => taken.TakeLast(2).SequenceEqual(new[] { "activate Finder", "terminate" })
            || taken.TakeLast(2).SequenceEqual(new[] { MacLifecycleWindowHost.BehindAlready, "terminate" }), said);
        output.Should().NotContain("done:", "terminate exits the process from inside the run, which never returns; " + said);
        heard.TakeLast(3).Should().Equal([AppLifecycleState.Hidden, AppLifecycleState.Paused, AppLifecycleState.Detached], said);
        exitCode.Should().Be(0, said);
        FloatedAboveOtherApplications(level, said);
    }
}
