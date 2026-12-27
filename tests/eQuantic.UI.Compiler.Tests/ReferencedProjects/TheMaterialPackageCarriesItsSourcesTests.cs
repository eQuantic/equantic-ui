using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// <c>eQuantic.UI.Material</c> reaches an app as a package of write-once C# (#2464, <c>design.md</c> decision 10): its
/// own files, read from <c>src/eQuantic.UI.Material</c> and never copied, packed as the pack writes a package that
/// carries its sources (<see cref="Solution.SourcePackage"/>). An app's build writes a module for each type of it a
/// page reaches and none for the rest, so an app that references the package and reads nothing of it pays nothing,
/// and one that reads a role pays for that record alone.
/// </summary>
public class TheMaterialPackageCarriesItsSourcesTests
{
    private const string Package = "eQuantic.UI.Material";

    private const string Plain =
        """
        using eQuantic.UI.Primitives;

        namespace Shop;

        public sealed class Plain : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => Text("plain", TypeRole.BodyM);
        }
        """;

    private const string Snack =
        """
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Material;

        namespace Shop;

        public sealed class Snack : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Text("snack", TypeRole.BodyM, context.Theme.Value<MaterialColorRoles>().InverseSurface);
        }
        """;

    [Fact]
    public void AnAppThatReadsNothingOfTheMaterialPackage_WritesNoModuleOfIt()
    {
        using var solution = Material(new Solution())
            .App("Shop", references: [Package], globalUsings: SharedLibrary.Factories, files: [("Components/Plain.cs", Plain)]);

        var built = solution.Build();

        built.Errors.Should().BeEmpty();
        built.Output.Should().Contain("from source: " + Package, "the build reads the package as the sources it carries");
        built.Modules.Should().Equal(["Plain"], "a type of the package no page reaches is no module of the bundle");
    }

    [Fact]
    public void AnAppThatReadsOneRole_WritesOneModuleOfTheMaterialPackage()
    {
        using var solution = Material(new Solution())
            .App("Shop", references: [Package], globalUsings: SharedLibrary.Factories, files: [("Components/Snack.cs", Snack)]);

        var built = solution.Build();

        built.Errors.Should().BeEmpty();
        built.Modules.Should().Equal(["MaterialColorRoles", "Snack"], "the record the page reads is the one module of Material it pays for");
        built.Module("Snack").Should().Contain("AppThemeExtensions.value(context.theme, 'eQuantic.UI.Material.MaterialColorRoles', MaterialColorRoles)");
    }

    [Fact]
    public void TheMaterialPackageWithNoSources_IsRefusedWhereARoleIsRead()
    {
        using var solution = new Solution()
            .Package(Package, MaterialSources())
            .App("Shop", references: [Package], globalUsings: SharedLibrary.Factories, files: [("Components/Snack.cs", Snack)]);

        solution.Build().Errors.Split('\n').Should().Contain(line => line.Contains("error EQ2020")
            && line.Contains("'eQuantic.UI.Material.MaterialColorRoles' cannot be read from the theme"),
            "as an assembly, the package's record has no twin in the browser");
    }

    /// <summary>
    /// The package as its project declares it: a package that carries its sources when it holds
    /// <c>EqSourceLibrary.marker</c> beside its project file, which is what its pack reads, and an assembly when it does
    /// not.
    /// </summary>
    private static Solution Material(Solution solution) =>
        File.Exists(Path.Combine(RepoRoot(), "src", Package, "EqSourceLibrary.marker"))
            ? solution.SourcePackage(Package, files: MaterialSources())
            : solution.Package(Package, MaterialSources());

    /// <summary>The package's own C# files, each by its path in the project, as its pack lists them.</summary>
    internal static (string Path, string Text)[] MaterialSources()
    {
        var project = Path.Combine(RepoRoot(), "src", Package);
        return [.. Directory.EnumerateFiles(project, "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(project, file).Replace('\\', '/'))
            .Where(file => !file.StartsWith("obj/", StringComparison.Ordinal) && !file.StartsWith("bin/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(file => (file, File.ReadAllText(Path.Combine(project, file))))];
    }

    private static string RepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "eQuantic.UI.sln")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }
}
