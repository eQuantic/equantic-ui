using System.Text.RegularExpressions;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;
using static eQuantic.UI.Web.Tests.SdkProbe;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The libraries whose sources the web SDK hands eqc beside an app's own bind with no usings but their own (#2520). eqc
/// compiles them in the app's compilation, whose global usings are the app's, so an app with implicit usings off left
/// <c>Math</c> and <c>CultureInfo</c> unbound in the spreadsheet library, and its build failed on EQ2004 in code that was
/// not the app's. 101 files of the three libraries leaned on their own project's implicit usings.
/// <para>
/// The libraries are read from the SDK's targets, and the icon packs, whose catalogs join the compilation to be inlined,
/// by the marker each one declares itself with, so a library or a pack added later is held here too. They are compiled
/// as eqc compiles them: every source in one compilation, parsed as eqc parses, with no global using at all. Their
/// projects turn implicit usings off as well, so their own build fails first on a file that forgets one.
/// </para>
/// </summary>
public class TheSharedLibrariesBindWithoutAnAppsUsingsTests
{
    [Fact]
    public void EverySourceTheSdkPutsInAnAppsCompilation_BindsWithNoGlobalUsing()
    {
        var libraries = SharedLibraries();
        libraries.Should().Contain(["eQuantic.UI.Components", "eQuantic.UI.Charts", "eQuantic.UI.Spreadsheets"],
            "the SDK hands eqc the shared components, the charts and the spreadsheets beside an app's sources");
        var packs = IconPacks();
        packs.Should().Contain("eQuantic.UI.Lucide", "an icon pack's catalog joins the compilation for its glyphs to be inlined");
        libraries.AddRange(packs);

        var trees = libraries.SelectMany(Sources)
            .Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file), ParseDefaults.Options, file))
            .ToList();
        var compilation = CSharpCompilation.Create("AppWithNoImplicitUsings", trees, References(libraries),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var errors = compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToList();
        errors.Should().BeEmpty("a library's source binds the same in an app whatever usings the app has, since eqc compiles "
            + "it there: each file states the usings it reads\n" + string.Join("\n", errors.Take(20)));
    }

    /// <summary>The project of each library the web SDK hands eqc from the source tree, as its targets name them.</summary>
    private static List<string> SharedLibraries() =>
        Regex.Matches(File.ReadAllText(Path.Combine(RepoRoot(), "src", "eQuantic.UI.Sdk", "Sdk", "Sdk.targets")),
                @"<_Dev\w+Dir>\$\(MSBuildThisFileDirectory\)\.\./\.\./(eQuantic\.UI\.[\w.]+)</_Dev\w+Dir>")
            .Select(match => match.Groups[1].Value)
            .Distinct()
            .ToList();

    /// <summary>The icon packs, each by the marker that tells the SDK its source joins an app's compilation.</summary>
    private static List<string> IconPacks() =>
        Directory.EnumerateDirectories(Path.Combine(RepoRoot(), "src"))
            .Where(project => File.Exists(Path.Combine(project, "EQuanticIconPack.marker")))
            .Select(project => Path.GetFileName(project))
            .ToList();

    /// <summary>What the package of <paramref name="library"/> ships at tools/source: its C# outside obj and bin.</summary>
    private static IEnumerable<string> Sources(string library)
    {
        var folder = Path.Combine(RepoRoot(), "src", library);
        return Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(file =>
            {
                var relative = Path.GetRelativePath(folder, file).Replace('\\', '/');
                return !relative.StartsWith("obj/", StringComparison.Ordinal) && !relative.StartsWith("bin/", StringComparison.Ordinal);
            });
    }

    /// <summary>
    /// The framework, and every assembly beside this test but the libraries compiled from source, whose types would
    /// otherwise be declared twice. Each read once for the process, through the tests' one owner of references.
    /// </summary>
    private static List<MetadataReference> References(IReadOnlyCollection<string> fromSource)
    {
        var framework = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        var beside = Directory.EnumerateFiles(AppContext.BaseDirectory, "*.dll");
        return framework.Concat(beside)
            .Where(path => !fromSource.Contains(Path.GetFileNameWithoutExtension(path)) && IsManaged(path))
            .GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .Select(same => TestReferences.Of(same.First()))
            .ToList();
    }

    /// <summary>Whether <paramref name="path"/> is an assembly, and not a native library that shares its extension.</summary>
    private static bool IsManaged(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            using var image = new System.Reflection.PortableExecutable.PEReader(stream);
            return image.HasMetadata;
        }
        catch (BadImageFormatException)
        {
            return false;
        }
    }
}
