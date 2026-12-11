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
    /// <summary>The program's lines: what it asked of the system, and each state the app was told.</summary>
    private static (string[] Steps, AppLifecycleState[] Heard, int ExitCode, string Said, string Output) Drive(string ending)
    {
        var title = "eQuantic lifecycle test " + Guid.NewGuid().ToString("N");

        var (exitCode, output, error) = ChildProcess.Run("dotnet",
            [typeof(MacLifecycleWindowHost).Assembly.Location, MacLifecycleWindowHost.Flag, title, ending],
            TimeSpan.FromSeconds(60));

        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var heard = lines.Where(line => line.StartsWith("heard: "))
            .Select(line => Enum.Parse<AppLifecycleState>(line["heard: ".Length..])).ToArray();
        return (
            [.. lines.Where(line => line.StartsWith("step: ")).Select(line => line["step: ".Length..])],
            heard,
            exitCode,
            $"heard {string.Join(", ", heard)}; stderr: {error}",
            output);
    }

    [MacFact]
    public void ARealWindow_Miniaturized_AppHidden_AndAnotherAppInFront_IsHeardInEachState_ThenDetachedWhenItCloses()
    {
        var (steps, heard, exitCode, said, output) = Drive("close");

        // The system gives the app the front after the unhide, or leaves it in view behind another application, as a
        // GitHub runner's session may (#2244): either way the app was heard in view without the focus before it closed.
        string[] inFront = ["miniaturize", "deminiaturize", "hide", "unhide", "activate Finder", "close"];
        string[] behind = ["miniaturize", "deminiaturize", "hide", "unhide", MacLifecycleWindowHost.BehindAlready, "close"];
        (steps.SequenceEqual(inFront) || steps.SequenceEqual(behind)).Should().BeTrue(
            $"the window was driven through every step, given the front or left behind another app; {said}");
        exitCode.Should().Be(0, said);
        output.Should().Contain("done: 6");
        heard[0].Should().BeOneOf(AppLifecycleState.Inactive, AppLifecycleState.Resumed);
        heard.Count(state => state == AppLifecycleState.Hidden).Should().BeGreaterThanOrEqualTo(3,
            "miniaturized, hidden and closed each took the app out of view");
        heard.TakeLast(3).Should().Equal(AppLifecycleState.Hidden, AppLifecycleState.Paused, AppLifecycleState.Detached);
    }

    /// <summary>Command-Q exits the process from inside the run, so the app's end must be told before it.</summary>
    [MacFact]
    public void ARealApplication_ThatTerminates_IsHeardDetached_BeforeTheProcessEnds()
    {
        var (steps, heard, exitCode, said, output) = Drive("terminate");

        steps.Should().Match<IEnumerable<string>>(taken => taken.TakeLast(2).SequenceEqual(new[] { "activate Finder", "terminate" })
            || taken.TakeLast(2).SequenceEqual(new[] { MacLifecycleWindowHost.BehindAlready, "terminate" }), said);
        output.Should().NotContain("done:", "terminate exits the process from inside the run, which never returns");
        heard.TakeLast(3).Should().Equal([AppLifecycleState.Hidden, AppLifecycleState.Paused, AppLifecycleState.Detached], said);
        exitCode.Should().Be(0, said);
    }
}
