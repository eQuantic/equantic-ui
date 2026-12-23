using System.Reflection;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The SDK hands eqc the sources of its component libraries beside the app's, and the libraries' assemblies are
/// among the app's references. eqc keeps such an assembly out of a name's sight, so that a call to an extension
/// method is not found twice and bound to neither (#2729), and it does so when the sources it was handed declare
/// every public type of the assembly: a library with one it does not hand would have the others found twice again,
/// and nothing would say so. What makes it hold is that a package packs the whole folder its assembly is built
/// from, which is what this reads.
/// </summary>
public partial class HandedLibrarySourcesTests
{
    /// <summary>The libraries <c>Sdk.targets</c> hands with their sources, each by the folder it has beside the tree.</summary>
    [GeneratedRegex(@"<_Dev\w+Dir>\$\(MSBuildThisFileDirectory\)\.\./\.\./(?<library>eQuantic\.UI\.\w+)</_Dev\w+Dir>")]
    private static partial Regex HandedFolder();

    [Fact]
    public void EveryPublicTypeOfALibraryTheSdkHands_IsDeclaredInTheSourcesItHands()
    {
        var targets = File.ReadAllText(Path.Combine(SdkProbe.RepoRoot(), "src", "eQuantic.UI.Sdk", "Sdk", "Sdk.targets"));
        var libraries = HandedFolder().Matches(targets).Select(match => match.Groups["library"].Value).ToList();
        libraries.Should().Contain(["eQuantic.UI.Components", "eQuantic.UI.Charts", "eQuantic.UI.Spreadsheets"],
            "the test reads the folders the SDK's targets name");

        var missing = libraries.SelectMany(library => Undeclared(Assembly.Load(library), Sources(library)));

        string.Join(Environment.NewLine, missing).Should().BeEmpty(
            "eqc hides a library's assembly behind its sources only when they declare all of it: keep the public type "
            + "in the library's own folder, which is what its package packs");
    }

    /// <summary>The instrument, on a library handed without one of its files.</summary>
    [Fact]
    public void AFileThatIsNotHanded_IsNamedByTheTypeItDeclares()
    {
        const string library = "eQuantic.UI.Charts";
        var type = Assembly.Load(library).GetExportedTypes().First(type => !type.IsNested);
        var sources = Sources(library).Where(path => Path.GetFileNameWithoutExtension(path) != type.Name);

        Undeclared(Assembly.Load(library), sources).Should().Contain($"{library}: {type.FullName}");
    }

    /// <summary>What a library's package packs at <c>tools/source</c>: every C# file of its folder but what a build wrote.</summary>
    private static IEnumerable<string> Sources(string library)
    {
        var folder = Path.Combine(SdkProbe.RepoRoot(), "src", library);
        return Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(path => Path.GetRelativePath(folder, path).Split(Path.DirectorySeparatorChar)[0] is not ("obj" or "bin"));
    }

    private static IEnumerable<string> Undeclared(Assembly library, IEnumerable<string> sources)
    {
        var options = new CSharpParseOptions(LanguageVersion.Preview);
        var declared = CSharpCompilation.Create("handed",
            sources.Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), options, path))).Assembly;
        return library.GetExportedTypes()
            .Where(type => declared.GetTypeByMetadataName(type.FullName!) is null)
            .Select(type => $"{library.GetName().Name}: {type.FullName}");
    }
}
