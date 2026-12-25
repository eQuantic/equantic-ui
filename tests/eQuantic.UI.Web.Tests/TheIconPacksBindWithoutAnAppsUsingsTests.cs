using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;
using static eQuantic.UI.Web.Tests.SdkProbe;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The icon packs bind with no usings but their own (#2520). A pack's catalog joins the app's compilation for its glyphs
/// to be inlined, and that compilation's global usings are the app's, so an app with implicit usings off would leave a
/// name the pack's own project took from its implicit usings bound to nothing, and its build would fail on code that is
/// not the app's.
/// <para>
/// The packs are found by the marker each one declares itself with, so one added later is held here too. They are
/// compiled as eqc compiles them: every source in one compilation, parsed as eqc parses, with no global using at all.
/// Their projects turn implicit usings off as well, so their own build fails first on a file that forgets one.
/// </para>
/// </summary>
public class TheIconPacksBindWithoutAnAppsUsingsTests
{
    [Fact]
    public void EverySourceTheSdkPutsInAnAppsCompilation_BindsWithNoGlobalUsing()
    {
        var packs = IconPacks();
        packs.Should().Contain("eQuantic.UI.Lucide", "an icon pack's catalog joins the compilation for its glyphs to be inlined");

        var trees = packs.SelectMany(Sources)
            .Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file), ParseDefaults.Options, file))
            .ToList();
        var compilation = CSharpCompilation.Create("AppWithNoImplicitUsings", trees, References(packs),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var errors = compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToList();
        errors.Should().BeEmpty("a pack's source binds the same in an app whatever usings the app has, since eqc compiles "
            + "it there: each file states the usings it reads\n" + string.Join("\n", errors.Take(20)));
    }

    /// <summary>The icon packs, each by the marker that tells the SDK its source joins an app's compilation.</summary>
    private static List<string> IconPacks() =>
        Directory.EnumerateDirectories(Path.Combine(RepoRoot(), "src"))
            .Where(project => File.Exists(Path.Combine(project, "EqIconPack.marker")))
            .Select(project => Path.GetFileName(project))
            .ToList();

    /// <summary>What the package of <paramref name="pack"/> ships at tools/source: its C# outside obj and bin.</summary>
    private static IEnumerable<string> Sources(string pack)
    {
        var folder = Path.Combine(RepoRoot(), "src", pack);
        return Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(file =>
            {
                var relative = Path.GetRelativePath(folder, file).Replace('\\', '/');
                return !relative.StartsWith("obj/", StringComparison.Ordinal) && !relative.StartsWith("bin/", StringComparison.Ordinal);
            });
    }

    /// <summary>
    /// The framework, and every assembly beside this test but the packs compiled from source, whose types would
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
