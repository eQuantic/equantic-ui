using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A glyph of an icon pack a referenced project names is inlined from its initializer, as the app's own pages inline
/// it (#2594). The pack's sources are in the app's compilation alone, so a library's compilation reads the pack from
/// its assembly, which holds no initializer: the module wrote <c>LucideIcons.hand</c>, a name no module declares, and
/// the page that placed the library's component failed in the browser with <c>ReferenceError: LucideIcons is not
/// defined</c>, with nothing in the build to say so. The initializer is read from the app's compilation now, and the
/// pack stays an assembly to the library: what is no glyph of it is refused there as any package's member is.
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

    /// <summary>A glyph is inlined wherever the library's code names it, a static class of functions as a component.</summary>
    [Fact]
    public void AGlyphNamedByALibrarysFunction_IsInlined()
    {
        using var solution = new Solution()
            .Library("Common", globalUsings: SharedLibrary.Factories, files: [("Marks.cs", """
                using eQuantic.UI.Lucide;
                using eQuantic.UI.Primitives;

                namespace Common;

                public static class Marks
                {
                    public static IconGlyph Of(bool raised) => raised ? LucideIcons.Hand : LucideIcons.Camera;
                }
                """)])
            .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories,
                files: [("Screens/Home.cs", Home("Icon(Common.Marks.Of(true))").Replace("new Common.Seal(), ", ""))]);
        var built = solution.Build(iconPacks: [Lucide]);

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Marks$of").Should().Contain("'hand'").And.Contain("'camera'").And.NotContain("LucideIcons");
    }

    /// <summary>
    /// A pack of somebody else's, whose class holds more than glyphs. The SDK's own packs hold nothing else, and theirs is
    /// an assembly the fences know as the SDK's.
    /// </summary>
    private const string Acme = """
        using eQuantic.UI.Primitives;

        namespace Acme.Icons;

        public static class AcmeIcons
        {
            public static IconGlyph Wave => new("wave", "M1 2h3", IconGlyphStyle.Stroke);
            public static readonly IconGlyph Fist = new("fist", "M5 6h7");
            public const string Family = "acme";
            public static string Label => Family + "!";
            public static IconGlyph ByName(string name) => name == "wave" ? Wave : Fist;

            private const string NodPath = "M7 8h9";
            private const IconGlyphStyle Line = IconGlyphStyle.Stroke;
            private static string Turned(string path) => path + "z";
            public static IconGlyph Nod => new("nod", NodPath + Paths.Tail, Line) { EvenOdd = Even };
            public static IconGlyph Turn => new("turn", Turned(NodPath));
            private const bool Even = true;
        }

        internal static class Paths
        {
            public const string Tail = "v2";
        }
        """;

    /// <summary>A library's component that draws <paramref name="node"/>, over that pack.</summary>
    private static Solution WithAcme(string node) =>
        new Solution()
            .Package("Acme.Icons", ("AcmeIcons.cs", Acme))
            .Library("Common", references: ["Acme.Icons"], globalUsings: SharedLibrary.Factories, files: [("Seal.cs", $$"""
                using Acme.Icons;
                using eQuantic.UI.Primitives;
                using static Acme.Icons.AcmeIcons;

                namespace Common;

                public sealed class Seal : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => {{node}};
                }
                """)])
            .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", Home("Text(\"x\")"))]);

    /// <summary>The build, with that pack's directory among the reference sources, as the SDK lists it.</summary>
    private static Built BuildWithAcme(Solution solution) => solution.Build(iconPacks: [solution.DirectoryOf("Acme.Icons")]);

    /// <summary>What a pack that is not the SDK's holds is written as data where it is a glyph or a constant, in a property
    /// or in a field: a glyph was refused in a library, as a static of a package. A constant its value names is written as
    /// its value too, since the class that holds it has no module.</summary>
    [Theory]
    [InlineData("Icon(AcmeIcons.Wave)", "'wave', 'M1 2h3'")]
    [InlineData("Icon(AcmeIcons.Fist)", "'fist', 'M5 6h7'")]
    [InlineData("Icon(AcmeIcons.Nod)", "'nod', 'M7 8h9' + 'v2', 'stroke'")]
    [InlineData("Text(AcmeIcons.Family)", "'acme'")]
    [InlineData("Text(Family)", "'acme'")]
    public void AGlyphOrAConstantOfAnotherPack_IsItsData(string node, string data)
    {
        using var solution = WithAcme(node);
        var built = BuildWithAcme(solution);

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Seal").Should().Contain(data).And.NotContain("AcmeIcons").And.NotContain("Paths");
    }

    /// <summary>
    /// What a pack declares besides is refused in a library, as every package's static is, and so is a glyph a method of the
    /// pack computes. With the pack's sources in the
    /// library's own compilation, its class was one declared in source, which the fences pass because eqc writes its
    /// module, and none is written for a pack: the build said nothing and the page failed in the browser.
    /// </summary>
    [Theory]
    [InlineData("Icon(AcmeIcons.ByName(\"wave\"))", "ByName")]
    [InlineData("Icon(ByName(\"wave\"))", "ByName")]
    [InlineData("Icon(AcmeIcons.Turn)", "Turn")]
    [InlineData("Text(AcmeIcons.Label)", "Label")]
    [InlineData("Text(Label)", "Label")]
    public void AnotherMemberOfAPack_IsRefused(string node, string member)
    {
        using var solution = WithAcme(node);
        var built = BuildWithAcme(solution);

        built.Failed.Should().BeTrue("the browser has no name for the pack's class");
        built.Errors.Should().Contain("EQ2004").And.Contain($"'Acme.Icons.AcmeIcons.{member}'");
    }

    /// <summary>
    /// A save of the page keeps the compilation the build before it loaded, and compiles nothing of the library, with a
    /// component of it that draws a pack's glyph.
    /// </summary>
    [Fact]
    public void ASaveOfThePage_StaysWarm_WhenALibraryNamesAGlyph()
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

    /// <summary>A pack edited between two builds is read again by the library's component that names its glyph: its module
    /// is written from the pack's file as from its own, and the warm build compiles again what read a changed file.</summary>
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

        warm.Should().BeTrue("the edit is the body of one property");
        after.Failed.Should().BeFalse(after.Errors);
        after.Module("Seal").Should().Contain("'palm'").And.NotContain("'hand'");
    }

    private static Solution Solution(string home) => new Solution()
        .Library("Common", globalUsings: SharedLibrary.Factories, files: [("Seal.cs", Seal)])
        .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", home)]);
}
