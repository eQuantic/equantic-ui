using System.Collections.Concurrent;
using System.Text.Json;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every project carries each of its additional files ONCE (#2403). <c>Directory.Build.targets</c> added
/// <c>PublicAPI.Shipped.txt</c> and <c>PublicAPI.Unshipped.txt</c>, and so does the PublicApiAnalyzers package's own
/// buildTransitive targets, so every project that declares its API carried both twice. A build never minds; dotnet watch
/// does: once a build wrote into a project it watches, it reloads the projects, and Roslyn's GeneratorDriver threw
/// "Cannot find the old value" on the duplicate, which ended dotnet watch and the app on a developer's first save, and
/// failed the queue's edit-to-view measurement when its runner met it.
/// <para>
/// So the test asks MSBuild, at evaluation, for the additional files of every RESTORED project of <c>src/</c> and of
/// the web samples, and fails on one a project carries twice: a package's next targets or a new <c>.targets</c> of ours
/// that adds a file the other already adds fails here, rather than on the first save of a developer's session. And it
/// fails on a <c>PublicAPI.Shipped.txt</c> beside a project that is not among its additional files, which the analyzer
/// would then not read, holding nothing.
/// </para>
/// <para>
/// Restored, because a package's targets reach an evaluation only through the files its restore wrote: an evaluation
/// of a project never restored shows neither the package's copy nor its absence. This suite's own build restores the
/// projects it reaches, the vocabulary's among them, so the test reads those at least and says so when it reads fewer.
/// </para>
/// </summary>
public class AdditionalFilesTests
{
    /// <summary>The mobile shells: their target frameworks need the iOS and Android workloads to evaluate, and they
    /// take their additional files from the same targets as every other project here.</summary>
    private static readonly string[] NeedAWorkload = ["eQuantic.UI.Native.Shell.Android", "eQuantic.UI.Native.Shell.iOS"];

    [Fact]
    public void EveryProjectCarriesEachAdditionalFileOnce()
    {
        var root = SdkProbe.RepoRoot();
        var projects = Directory.GetDirectories(Path.Combine(root, "src"))
            .Where(directory => !NeedAWorkload.Contains(Path.GetFileName(directory)))
            .SelectMany(directory => Directory.GetFiles(directory, "*.csproj"))
            .Concat(Directory.GetFiles(Path.Combine(root, "samples", "DefaultUIDashboard"), "*.csproj"))
            .Concat(Directory.GetDirectories(Path.Combine(root, "samples", "SharedLibrary"))
                .SelectMany(directory => Directory.GetFiles(directory, "*.csproj")))
            .Where(project => File.Exists(Path.Combine(Path.GetDirectoryName(project)!, "obj", "project.assets.json")))
            .Order(StringComparer.Ordinal)
            .ToArray();
        projects.Length.Should().BeGreaterThanOrEqualTo(10, "this suite's build restores the projects it reaches");
        projects.Should().Contain(project => Path.GetFileNameWithoutExtension(project) == "eQuantic.UI.Primitives",
            "the vocabulary declares its API and this suite's build restores it, so the test never reads nothing");

        var twice = new ConcurrentBag<string>();
        var unread = new ConcurrentBag<string>();
        var failed = new ConcurrentBag<string>();
        Parallel.ForEach(projects, new ParallelOptions { MaxDegreeOfParallelism = 4 }, project =>
        {
            // MSBuild's own reading, at evaluation: no target runs and nothing is built.
            var (exitCode, output, error) = ChildProcess.Dotnet(["msbuild", project, "-nologo", "-getItem:AdditionalFiles"],
                TimeSpan.FromMinutes(3), root);
            if (exitCode != 0)
            {
                failed.Add($"{Path.GetRelativePath(root, project)}: {output}{error}".Trim());
                return;
            }
            using var answer = JsonDocument.Parse(output);
            var files = answer.RootElement.GetProperty("Items").TryGetProperty("AdditionalFiles", out var items)
                ? items.EnumerateArray().Select(item => item.GetProperty("FullPath").GetString()!).ToList()
                : [];
            foreach (var group in files.GroupBy(path => path, StringComparer.Ordinal).Where(group => group.Count() > 1))
                twice.Add($"{Path.GetRelativePath(root, project)} carries {Path.GetRelativePath(root, group.Key)} {group.Count()} times");
            var shipped = Path.Combine(Path.GetDirectoryName(project)!, "PublicAPI.Shipped.txt");
            if (File.Exists(shipped) && !files.Contains(shipped, StringComparer.Ordinal))
                unread.Add(Path.GetRelativePath(root, project));
        });

        string.Join('\n', failed.Order(StringComparer.Ordinal)).Should().BeEmpty("MSBuild evaluates every project read here");
        string.Join('\n', twice.Order(StringComparer.Ordinal)).Should().BeEmpty(
            "dotnet watch ends on a project that carries an additional file twice, once it reloads the projects after a build "
            + "wrote into one (#2403): Roslyn's GeneratorDriver cannot find the duplicate's old text");
        string.Join('\n', unread.Order(StringComparer.Ordinal)).Should().BeEmpty(
            "the PublicApiAnalyzers read a project's PublicAPI.Shipped.txt only as an additional file, and declare nothing without it");
    }
}
