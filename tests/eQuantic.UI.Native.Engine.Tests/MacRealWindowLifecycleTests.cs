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
    [MacFact]
    public void ARealWindow_Miniaturized_AppHidden_AndAnotherAppInFront_IsHeardInEachState_ThenDetachedWhenItCloses()
    {
        var title = "eQuantic lifecycle test " + Guid.NewGuid().ToString("N");

        var (exitCode, output, error) = ChildProcess.Run("dotnet",
            [typeof(MacLifecycleWindowHost).Assembly.Location, MacLifecycleWindowHost.Flag, title],
            TimeSpan.FromMinutes(2));

        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var steps = lines.Where(line => line.StartsWith("step: ")).Select(line => line["step: ".Length..]).ToArray();
        var heard = lines.Where(line => line.StartsWith("heard: "))
            .Select(line => Enum.Parse<AppLifecycleState>(line["heard: ".Length..])).ToArray();
        var said = $"heard {string.Join(", ", heard)}; stderr: {error}";

        steps.Should().Equal(["miniaturize", "deminiaturize", "hide", "unhide", "activate Finder", "close"],
            $"the window was driven through every step; {said}");
        exitCode.Should().Be(0, said);
        heard[0].Should().BeOneOf(AppLifecycleState.Inactive, AppLifecycleState.Resumed);
        heard.Count(state => state == AppLifecycleState.Hidden).Should().BeGreaterThanOrEqualTo(3,
            "miniaturized, hidden and closed each took the app out of view");
        heard.TakeLast(3).Should().Equal(AppLifecycleState.Hidden, AppLifecycleState.Paused, AppLifecycleState.Detached);
    }
}
