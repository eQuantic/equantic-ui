using System.IO.Compression;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Web.Tests.SdkProbe;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The first real package of write-once C# packs its sources (#2207). <see cref="ASourceLibraryPackTests"/> imports the
/// repository's <c>Directory.Build.targets</c> by hand from the body of a project in a temporary folder, where MSBuild has
/// not set <c>CustomAfterMicrosoftCommonTargets</c> yet. A project of the repository gets that file from MSBuild's own
/// import, after the SDK has set the property to its default, so only a project of the tree meets the condition as it
/// is: this packs <c>src/eQuantic.UI.Sheet.Formulas</c> itself.
/// </summary>
public class TheFormulasPackageCarriesItsSourcesTests
{
    private const string Marker = "EqSourceLibrary.marker";

    [Fact]
    public void PackingTheRealProject_WritesItsMarkerAndTheSourcesTheMarkerNames()
    {
        var output = Directory.CreateTempSubdirectory("eq-pack-formulas-").FullName;
        try
        {
            var project = Path.Combine(RepoRoot(), "src", "eQuantic.UI.Sheet.Formulas", "eQuantic.UI.Sheet.Formulas.csproj");
            // The project is the checkout's own, so its obj and bin go to a folder of this test's (#2011).
            Dotnet(Path.GetDirectoryName(project), null, "pack", project, "-c", "Release", "-o", output,
                "-p:ArtifactsPath=" + Path.Combine(output, "artifacts"), "-nologo", "-v:q");

            using var zip = ZipFile.OpenRead(Directory.GetFiles(output, "*.nupkg").Single());
            var marker = zip.GetEntry("tools/source/" + Marker);
            marker.Should().NotBeNull("the package carries the marker an app's build reads");
            using var reader = new StreamReader(marker!.Open());
            var lines = reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);

            lines[0].Should().StartWith("symbols: ").And.Contain("NET10_0_OR_GREATER");
            var named = lines.Skip(1).Select(line => line.StartsWith("compiled: ") ? line["compiled: ".Length..] : line).ToList();
            named.Should().NotBeEmpty().And.Contain(path => path.EndsWith(".cs", StringComparison.Ordinal));
            foreach (var path in named)
                zip.GetEntry("tools/source/" + path).Should().NotBeNull($"the package carries '{path}', which the marker names");

            // What the project holds is what the package holds: every C# file of its folder outside obj and bin.
            var folder = Path.GetDirectoryName(project)!;
            var held = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(folder, file).Replace('\\', '/'))
                .Where(file => !file.StartsWith("obj/") && !file.StartsWith("bin/"));
            named.Should().Contain(held, "the marker lists each source the project compiles");
        }
        finally
        {
            Directory.Delete(output, recursive: true);
        }
    }
}
