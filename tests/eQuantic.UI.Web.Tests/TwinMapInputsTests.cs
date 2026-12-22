using System.Text.Json;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The sources the runtime's project watches before it writes the twins' maps are the sources eqc writes them from
/// (#2164). The project names them as MSBuild globs, the inputs of its <c>WriteTwinMaps</c>, and eqc reads them from
/// <see cref="RuntimeTwins"/>. A library or a folder added to RuntimeTwins alone is a source whose edit writes no map:
/// an edit inside a method leaves every reference assembly as it was, so nothing else the target watches moves, and
/// the overlay goes on leading a frame through the map of the code before the edit.
/// </summary>
public class TwinMapInputsTests
{
    [Fact]
    public void TheRuntimeProjectWatchesEverySourceTheTwinsMapsAreWrittenFrom()
    {
        var root = SdkProbe.RepoRoot();
        var project = Path.Combine(root, "src", "eQuantic.UI.Runtime", "eQuantic.UI.Runtime.csproj");

        // MSBuild's own reading of the globs, at evaluation: no target runs and nothing is built.
        var (exitCode, output, error) = ChildProcess.Dotnet(["msbuild", project, "-nologo", "-getItem:_EqTwinSource"],
            TimeSpan.FromMinutes(2), root);
        exitCode.Should().Be(0, output + error);
        using var answer = JsonDocument.Parse(output);
        var watched = answer.RootElement.GetProperty("Items").GetProperty("_EqTwinSource").EnumerateArray()
            .Select(item => item.GetProperty("FullPath").GetString()!)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var read = RuntimeTwins.Sources(Path.Combine(root, "src"))
            .Select(Path.GetFullPath)
            .Order(StringComparer.Ordinal)
            .ToArray();

        read.Should().NotBeEmpty("eqc writes the maps from the libraries' and the engines' sources");
        watched.Except(read).Should().BeEmpty("the runtime's project watches only what eqc reads");
        read.Except(watched).Should().BeEmpty(
            "every source eqc writes a map from is an input of WriteTwinMaps, or an edit to it writes no map");
    }
}
