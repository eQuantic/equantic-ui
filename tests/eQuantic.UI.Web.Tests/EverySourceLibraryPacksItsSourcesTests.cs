using System.IO.Compression;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Web.Tests.SdkProbe;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every package of write-once C# in the tree packs its sources (#2207, #2464): each project under <c>src</c> that holds
/// an <c>EqSourceLibrary.marker</c> beside its project file, found by walking the tree, so the next one is packed and read
/// with no new test. The formulas were the first and Material, a design language, the second.
/// <see cref="ASourceLibraryPackTests"/> imports the repository's <c>Directory.Build.targets</c> by hand from the body of
/// a project in a temporary folder, where MSBuild has not set <c>CustomAfterMicrosoftCommonTargets</c> yet. A project of
/// the repository gets that file from MSBuild's own import, after the SDK has set the property to its default, so only a
/// project of the tree meets the condition as it is: this packs each of them itself.
/// </summary>
public class EverySourceLibraryPacksItsSourcesTests
{
    private const string Marker = "EqSourceLibrary.marker";

    /// <summary>The projects under <c>src</c> that declare themselves a package of write-once C#.</summary>
    public static TheoryData<string> SourceLibraries()
    {
        var libraries = new TheoryData<string>();
        foreach (var marker in Directory.EnumerateFiles(Path.Combine(RepoRoot(), "src"), Marker, SearchOption.AllDirectories)
                     .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                                    && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
                     .Order(StringComparer.Ordinal))
        {
            var folder = Path.GetDirectoryName(marker)!;
            if (Directory.EnumerateFiles(folder, "*.csproj").Any()) libraries.Add(Path.GetFileName(folder));
        }
        return libraries;
    }

    [Fact]
    public void TheTreesSourceLibraries_AreFoundByTheirMarker() =>
        SourceLibraries().Cast<object[]>().Select(row => (string)row[0]).Should().Contain(["eQuantic.UI.Sheet.Formulas", "eQuantic.UI.Material"],
            "the formula engine and the Material design language each hold the marker beside their project file");

    [Theory]
    [MemberData(nameof(SourceLibraries))]
    public void PackingTheRealProject_WritesItsMarkerAndTheSourcesTheMarkerNames(string library)
    {
        var output = Directory.CreateTempSubdirectory("eq-pack-source-library-").FullName;
        try
        {
            var project = Path.Combine(RepoRoot(), "src", library, library + ".csproj");
            // The project is the checkout's own, so its obj and bin go to a folder of this test's (#2011).
            Dotnet(Path.GetDirectoryName(project), null, "pack", project, "-c", "Release", "-o", output,
                "-p:ArtifactsPath=" + Path.Combine(output, "artifacts"), "-nologo", "-v:q");

            using var zip = ZipFile.OpenRead(Directory.GetFiles(output, "*.nupkg").Single());
            var marker = zip.GetEntry("tools/source/" + Marker);
            marker.Should().NotBeNull("the package carries the marker an app's build reads");
            using var reader = new StreamReader(marker!.Open());
            var lines = reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);

            lines[0].Should().StartWith("symbols: ").And.Contain("NET10_0_OR_GREATER");
            lines[1].Should().Be("nullable: enable", "every project of the SDK turns annotations on, and an app's build reads them so");
            var named = lines.Skip(2).Select(line => line.StartsWith("compiled: ") ? line["compiled: ".Length..] : line).ToList();
            named.Should().NotBeEmpty().And.Contain(path => path.EndsWith(".cs", StringComparison.Ordinal));
            foreach (var path in named)
                zip.GetEntry("tools/source/" + path).Should().NotBeNull($"the package carries '{path}', which the marker names");

            // What the project holds is what the package holds: every C# file of its folder outside obj and bin.
            var folder = Path.GetDirectoryName(project)!;
            var held = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(folder, file).Replace('\\', '/'))
                .Where(file => !file.StartsWith("obj/") && !file.StartsWith("bin/"));
            named.Should().Contain(held, "the marker lists each source the project compiles");

            // A string file travels beside the class that reads it, where eqc looks for it, and is no line of the marker:
            // without it the app's catalogues hold none of the library's strings (#2213).
            var strings = Directory.EnumerateFiles(folder, "*.resx", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(folder, file).Replace('\\', '/'))
                .Where(file => !file.StartsWith("obj/") && !file.StartsWith("bin/"));
            foreach (var file in strings)
                zip.GetEntry("tools/source/" + file).Should().NotBeNull($"the package carries the strings of '{file}'");
            named.Should().NotContain(path => path.EndsWith(".resx", StringComparison.Ordinal), "the marker names what is compiled");
        }
        finally
        {
            Directory.Delete(output, recursive: true);
        }
    }
}
