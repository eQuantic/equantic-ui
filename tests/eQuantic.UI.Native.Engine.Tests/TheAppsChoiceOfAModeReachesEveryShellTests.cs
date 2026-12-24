using System.Text.RegularExpressions;
using eQuantic.UI.Native.Hosting;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Every shell gives its window to the app's hand on the light and dark switch, and none of them moves that hand
/// itself. The iOS and Android shells never attached it, so a switch in an app did nothing there, and nothing failed
/// (#2614); the Windows shell applied the system's mode through it, which now would be the app's choice (#2613). The
/// mobile shells build only for their own targets, so what a suite can read on any machine is their source.
/// </summary>
public partial class TheAppsChoiceOfAModeReachesEveryShellTests
{
    [GeneratedRegex(@"\bnew PhotonHost\(")]
    private static partial Regex BuildsAHost();

    /// <summary>The controller by any name a shell gives it, or cast on the spot.</summary>
    [GeneratedRegex(@"([tT]hemeController|as PhotonThemeController\))\s*\??\s*\.Attach\(")]
    private static partial Regex AttachesTheController();

    [GeneratedRegex(@"[tT]hemeController\)?\s*[?!]?\s*\.Apply\(")]
    private static partial Regex MovesTheAppsHand();

    [Fact]
    public void AShellThatBuildsAHost_AttachesTheAppsController()
    {
        var shells = ShellSources().Where(file => BuildsAHost().IsMatch(file.Code)).ToArray();
        shells.Select(file => file.Path.Split(Path.DirectorySeparatorChar)[0]).Distinct().Should().BeEquivalentTo(
            ["eQuantic.UI.Native.Shell.Android", "eQuantic.UI.Native.Shell.MacOS", "eQuantic.UI.Native.Shell.Windows",
                "eQuantic.UI.Native.Shell.iOS"], "each shell with a window builds its host, and a new one belongs in this list");

        shells.Where(file => !AttachesTheController().IsMatch(file.Code)).Select(file => file.Path).Should().BeEmpty(
            "a host no controller is attached to ignores the switch the app draws; hand PhotonThemeController.Attach the follower's Choose");
    }

    [Fact]
    public void NoShellAppliesAMode()
    {
        ShellSources().Where(file => MovesTheAppsHand().IsMatch(file.Code)).Select(file => file.Path).Should().BeEmpty(
            "what is applied is the app's choice: a system's change goes through SystemSettingsFollower.Follow, or the window stops following");
    }

    /// <summary>Every <c>.cs</c> of every shell project, by its path under <c>src/</c>.</summary>
    private static (string Path, string Code)[] ShellSources()
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !Directory.Exists(Path.Combine(here.FullName, "src", typeof(PhotonThemeController).Assembly.GetName().Name!)))
            here = here.Parent;
        here.Should().NotBeNull("the guard reads the shells' source, so it has to find the tree");

        var src = Path.Combine(here!.FullName, "src");
        var separator = Path.DirectorySeparatorChar;
        return Directory.EnumerateDirectories(src, "eQuantic.UI.Native.Shell.*")
            .SelectMany(shell => Directory.EnumerateFiles(shell, "*.cs", SearchOption.AllDirectories))
            .Where(path => !path.Contains($"{separator}obj{separator}") && !path.Contains($"{separator}bin{separator}"))
            .Select(path => (Path.GetRelativePath(src, path), File.ReadAllText(path)))
            .ToArray();
    }
}
