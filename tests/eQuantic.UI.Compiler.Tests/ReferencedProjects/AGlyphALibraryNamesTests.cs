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
        using var solution = new Solution()
            .Library("Common", globalUsings: SharedLibrary.Factories, files: [("Seal.cs", Seal)])
            .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", Home(glyph))]);
        var built = solution.Build(iconPacks: [Lucide]);

        built.Failed.Should().BeFalse(built.Errors);
        var seal = built.Module("Seal");
        seal.Should().NotBeNull(what);
        seal.Should().NotContain("LucideIcons", $"{what}: a glyph is its data, never a name no module declares");
        seal.Should().Contain("'hand'", $"{what}: the glyph is inlined from its initializer");
    }
}
