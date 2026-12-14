using System.Runtime.CompilerServices;
using System.Text.Json;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// What the browser's twin of <see cref="AppLifecycleRelay"/> must answer (#1566): for every state an app is in
/// and every state it reports, the states its listeners hear, written from the C# relay the shells report through.
/// app-lifecycle.spec.ts holds <c>AppLifecycleRelay.stepsBetween</c> to every entry. A PIN: the file is compared
/// with what the C# answers now, and written only with <c>EQ_UPDATE_APP_LIFECYCLE_FIXTURE=1</c>, so a change of
/// the walk is read in the fixture's diff before the browser is held to it.
/// </summary>
public class AppLifecycleFixtureTests
{
    private const string UpdateVariable = "EQ_UPDATE_APP_LIFECYCLE_FIXTURE";

    private static string FixturePath([CallerFilePath] string sourcePath = "")
    {
        var repoRoot = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));
        return Path.Combine(repoRoot, "src", "eQuantic.UI.Runtime", "src", "shared", "devices", "app-lifecycle.fixture.json");
    }

    // The enum's wire string, as the runtime's generated unions spell it.
    private static string Wire(AppLifecycleState state) => JsonNamingPolicy.CamelCase.ConvertName(state.ToString());

    private static Dictionary<string, Dictionary<string, string[]>> Fixture() =>
        Enum.GetValues<AppLifecycleState>().ToDictionary(Wire, from =>
            Enum.GetValues<AppLifecycleState>().ToDictionary(Wire, to =>
                AppLifecycleRelay.StepsBetween(from, to).Select(Wire).ToArray()));

    [Fact]
    public void TheTwinsFixture_IsWhatTheRelayAnswers()
    {
        var path = FixturePath();
        var expected = FixtureJson.Write(Fixture());
        if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
        {
            File.WriteAllText(path, expected);
            return;
        }

        File.Exists(path).Should().BeTrue($"the twin replays this fixture: write it with {UpdateVariable}=1");
        File.ReadAllText(path).Should().Be(expected,
            $"the C# relay walks differently from the fixture the browser is held to: read the diff, then regenerate with {UpdateVariable}=1");
    }
}
