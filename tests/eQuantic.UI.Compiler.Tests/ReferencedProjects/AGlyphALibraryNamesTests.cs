using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A glyph of an icon pack a referenced project names is inlined from its initializer, as the app's own pages inline
/// it (#2594). The pack's sources joined the app's compilation alone, so a library's compilation read the pack from
/// its assembly, which holds no initializer: the module wrote <c>LucideIcons.hand</c>, a name no module declares, and
/// the page that placed the library's component failed in the browser with <c>ReferenceError: LucideIcons is not
/// defined</c>, with nothing in the build to say so.
/// </summary>
public sealed class AGlyphALibraryNamesTests
{
    private static readonly string Lucide = Path.Combine(RepoRoot(), "src", "eQuantic.UI.Lucide");

    private static string RepoRoot()
    {
        var here = new DirectoryInfo(AppContext.BaseDirectory);
        while (here is not null && !Directory.Exists(Path.Combine(here.FullName, "src", "eQuantic.UI.Lucide"))) here = here.Parent;
        return here?.FullName ?? throw new InvalidOperationException("the repository's root was not found");
    }

    private const string Seal = """
        using eQuantic.UI.Primitives;

        namespace Common;

        public sealed class Seal : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => Icon(eQuantic.UI.Lucide.LucideIcons.Hand);
        }
        """;

    private static string Home(string glyph) => $$"""
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        public sealed class Home : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Column(children: [new Common.Seal(), {{glyph}}]);
        }
        """;

    /// <summary>The library's glyph is inlined whether the app names a glyph of the pack itself or names none.</summary>
    [Theory]
    [InlineData("the app names a glyph of the pack too", "Icon(eQuantic.UI.Lucide.LucideIcons.Camera)")]
    [InlineData("only the library names one", "Text(\"x\")")]
    public void ALibrarysGlyph_IsInlinedAsTheAppsAre(string what, string glyph)
    {
        using var solution = Solution(Home(glyph));
        var built = solution.Build(iconPacks: [Lucide]);

        built.Failed.Should().BeFalse(built.Errors);
        var seal = built.Module("Seal");
        seal.Should().NotBeNull(what);
        seal.Should().NotContain("LucideIcons", $"{what}: a glyph is its data, never a name no module declares");
        seal.Should().Contain("'hand'", $"{what}: the glyph is inlined from its initializer");
        built.Modules.Should().NotContain("LucideIcons", $"{what}: the pack is read for its glyphs and is no module of the bundle");
    }

    /// <summary>
    /// A save of the page keeps the compilation the build before it loaded, with an icon pack among what a library's
    /// compilation holds: the pack's file is none of the library's own, and read as one it had every save load cold.
    /// </summary>
    [Fact]
    public void ASaveOfThePage_StaysWarm_WhenALibrarysCompilationHoldsAPack()
    {
        using var solution = Solution(Home("Text(\"x\")"));
        var cold = solution.Build(iconPacks: [Lucide]);
        cold.Failed.Should().BeFalse(cold.Errors);

        solution.Write("App", "Screens/Home.cs", Home("Text(\"y\")"));
        var (saved, warm) = solution.Rebuild(cold);

        warm.Should().BeTrue("only the text of the page changed");
        saved.Failed.Should().BeFalse(saved.Errors);
        saved.Module("Home").Should().Contain("'y'");
        saved.AppBuild.ReferencedTypesCompiled.Should().Be(0, "no file of the library changed");
        saved.Module("Seal").Should().Contain("'hand'");
    }

    /// <summary>A pack edited between two builds is read again by the library that names its glyph, as by the app.</summary>
    [Fact]
    public void AnEditToAPack_ReachesTheLibraryThatNamesItsGlyph()
    {
        using var solution = Solution(Home("Text(\"x\")"));
        var pack = Directory.CreateDirectory(Path.Combine(solution.Root, "pack")).FullName;
        var catalog = File.ReadAllText(Path.Combine(Lucide, "LucideIcons.cs"));
        File.WriteAllText(Path.Combine(pack, "LucideIcons.cs"), catalog);
        var before = solution.Build(iconPacks: [pack]);
        before.Module("Seal").Should().Contain("'hand'");

        catalog.Should().Contain("new(\"hand\",");
        File.WriteAllText(Path.Combine(pack, "LucideIcons.cs"), catalog.Replace("new(\"hand\",", "new(\"palm\","));
        var (after, warm) = solution.Rebuild(before);

        warm.Should().BeFalse("the library's compilation holds the pack as it was");
        after.Failed.Should().BeFalse(after.Errors);
        after.Module("Seal").Should().Contain("'palm'").And.NotContain("'hand'");
    }

    private static Solution Solution(string home) => new Solution()
        .Library("Common", globalUsings: SharedLibrary.Factories, files: [("Seal.cs", Seal)])
        .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", home)]);
}
