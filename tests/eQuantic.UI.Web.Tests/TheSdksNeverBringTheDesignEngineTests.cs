using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The design engine is a tool an editor or a server installs, and never a dependency of an app (#2587). It runs
/// the code of the project it edits, and every module it compiles carries origins that name source files by their
/// full path. Neither SDK may bring it into an app, as a package or as a project, or put it inside its own package:
/// this reads every file of both SDKs an app's build loads, and their project files, and finds no reference to it.
/// </summary>
public sealed class TheSdksNeverBringTheDesignEngineTests
{
    // `eQuantic.UI.Design`, `.Design.Host` or `.Design.Photon`, but not a longer name that starts the same way.
    private static readonly Regex Engine = new(@"eQuantic\.UI\.Design(?![A-Za-z0-9_])", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static List<string> Files()
    {
        var files = new List<string>();
        foreach (var sdk in new[] { "eQuantic.UI.Sdk", "eQuantic.UI.Sdk.Native" })
        {
            var directory = Path.Combine(SdkProbe.RepoRoot(), "src", sdk);
            files.AddRange(Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
                .Where(path => path.EndsWith(".props", StringComparison.Ordinal)
                               || path.EndsWith(".targets", StringComparison.Ordinal)
                               || path.EndsWith(".csproj", StringComparison.Ordinal))
                .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                               && !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
                .Select(path => Path.GetRelativePath(SdkProbe.RepoRoot(), path)));
        }
        return files;
    }

    public static TheoryData<string> SdkFiles()
    {
        var data = new TheoryData<string>();
        foreach (var file in Files()) data.Add(file);
        return data;
    }

    [Theory]
    [MemberData(nameof(SdkFiles))]
    public void NoFileOfEitherSdk_NamesTheDesignEngine(string file)
    {
        var text = File.ReadAllText(Path.Combine(SdkProbe.RepoRoot(), file));

        Engine.Matches(text).Select(match => match.Value).Should().BeEmpty(
            $"{file} is loaded by an app's build or packs an SDK, and the design engine is never an app's dependency");
    }

    /// <summary>
    /// What an SDK brings brings its own references: a package of this repository that referenced the engine would carry
    /// it into every app, and no file of the SDK would name it. Followed from every project the SDKs name.
    /// </summary>
    [Fact]
    public void NoProjectTheSdksBring_ReachesTheDesignEngine()
    {
        var source = Path.Combine(SdkProbe.RepoRoot(), "src");
        var projects = Directory.EnumerateFiles(source, "*.csproj", SearchOption.AllDirectories)
            .Where(path => Path.GetDirectoryName(Path.GetDirectoryName(path)) == source)
            .ToDictionary(path => Path.GetFileNameWithoutExtension(path), File.ReadAllText, StringComparer.OrdinalIgnoreCase);
        IEnumerable<string> Named(string text) =>
            XDocument.Parse(text).Descendants()
                .Where(element => element.Name.LocalName is "PackageReference" or "ProjectReference")
                .Select(element => (string?)element.Attribute("Include")).OfType<string>()
                .Select(include => Regex.Replace(include.Replace('\\', '/'), @"^.*/|\.csproj$", "")).Where(projects.ContainsKey);

        var reached = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var waiting = new Queue<string>(Files().SelectMany(file => Named(File.ReadAllText(Path.Combine(SdkProbe.RepoRoot(), file)))));
        while (waiting.TryDequeue(out var project))
            if (reached.Add(project))
                foreach (var next in Named(projects[project])) waiting.Enqueue(next);

        reached.Should().Contain(["eQuantic.UI.Server", "eQuantic.UI.Primitives", "eQuantic.UI.Native.Engine"],
            "the walk follows what the SDKs name, and what that references");
        reached.Where(project => Engine.IsMatch(project)).Should().BeEmpty("the design engine is never an app's dependency");
    }

    [Fact]
    public void TheFilesRead_IncludeTheSdksPropsAndTargets()
    {
        // A theory over nothing passes. The guard reads what an app's build loads, so those must be among its files.
        Files().Should().Contain(
        [
            Path.Combine("src", "eQuantic.UI.Sdk", "Sdk", "Sdk.props"),
            Path.Combine("src", "eQuantic.UI.Sdk", "Sdk", "Sdk.targets"),
            Path.Combine("src", "eQuantic.UI.Sdk.Native", "Sdk", "Sdk.props"),
            Path.Combine("src", "eQuantic.UI.Sdk.Native", "Sdk", "Sdk.targets"),
        ]);
    }
}
