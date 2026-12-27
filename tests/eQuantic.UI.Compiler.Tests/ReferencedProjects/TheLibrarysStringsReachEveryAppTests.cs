using System.Text.Json;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// The text the SDK's own components speak reaches every app's catalogues whole, in every culture it is written in, from
/// the resx files the SDK hands eqc and from nothing else of the library (#2758). What reads that text is in the runtime,
/// which another build made, so an app's build sees none of the reads, and it compiled the whole library, 129 files, to
/// find the one class that names the text.
/// </summary>
public class TheLibrarysStringsReachEveryAppTests
{
    private const string Id = "SdkResources";

    /// <summary>The component library's own folder, which the SDK hands beside a source tree.</summary>
    private static string Library()
    {
        var folder = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(folder, "eQuantic.UI.sln"))) folder = Path.GetDirectoryName(folder)!;
        return Path.Combine(folder, "src", "eQuantic.UI.Components");
    }

    /// <summary>What the library says in <paramref name="culture"/>, read from its files as .NET would: the culture's, then
    /// each parent's, then the neutral one.</summary>
    private static Dictionary<string, string> Spoken(string culture)
    {
        var said = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var name in new[] { culture }.Concat(ResxFiles.FallbackChain(culture)))
        {
            var file = Path.Combine(Library(), name.Length == 0 ? "SdkResources.resx" : $"SdkResources.{name}.resx");
            if (!File.Exists(file)) continue;
            foreach (var (key, value) in ResxFiles.Read(file)!) said.TryAdd($"{Id}/{key}", value);
        }
        return said;
    }

    private static Solution Shop(params (string Path, string Text)[] files) => new Solution()
        .App("Shop", globalUsings: SharedLibrary.Factories, files:
        [
            ("Screens/Home.cs",
                """
                using eQuantic.UI.Components;
                using eQuantic.UI.Primitives;

                namespace Shop.Screens;

                public sealed class Home : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => new Badge(3);
                }
                """),
            .. files,
        ]);

    [Fact]
    public void AnAppWithNoTextOfItsOwn_IsWrittenTheLibrarysInEveryCulture()
    {
        using var solution = Shop();

        var built = solution.Build(libraryStrings: Library());

        built.Failed.Should().BeFalse(built.Errors);
        Spoken("").Should().NotBeEmpty();
        Spoken("pt-BR").Should().NotBeEquivalentTo(Spoken(""), "the library is written in Portuguese too");
        built.Catalog("neutral").Should().BeEquivalentTo(Spoken(""));
        built.Catalog("es").Should().BeEquivalentTo(Spoken("es"));
        built.Catalog("pt").Should().BeEquivalentTo(Spoken("pt"));
        built.Catalog("pt-BR").Should().BeEquivalentTo(Spoken("pt-BR"));
        built.AppBuild.CompiledFiles.Select(Path.GetFileName).Should().Equal(["Home.cs"], "the library is read as an assembly, and no file of it is compiled");
        built.AppBuild.FilesWalked.Should().Be(1);
    }

    [Fact]
    public void AnAppWithTextOfItsOwn_KeepsTheLibrarysWhole_InACultureTheLibraryIsNotWrittenInToo()
    {
        using var solution = Shop(
            ("Components/Title.cs",
                """
                using eQuantic.UI.Components;
                using eQuantic.UI.Primitives;
                using Shop.Resources;

                namespace Shop;

                public sealed class Title : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => new Text(Strings.Cakes, TypeRole.BodyM);
                }
                """),
            ("Resources/Strings.Designer.cs", SharedLibrary.Designer("Shop.Resources", "Cakes", "Unread")),
            ("Resources/Strings.resx", SharedLibrary.Resx(("Cakes", "Cakes"), ("Unread", "Nobody reads this"))),
            ("Resources/Strings.fr.resx", SharedLibrary.Resx(("Cakes", "Gâteaux"))),
            ("Resources/Strings.pt-BR.resx", SharedLibrary.Resx(("Cakes", "Bolos"))));

        var built = solution.Build(libraryStrings: Library());

        built.Failed.Should().BeFalse(built.Errors);
        built.Catalog("neutral").Should().BeEquivalentTo(With(Spoken(""), "Cakes"));
        built.Catalog("fr").Should().BeEquivalentTo(With(Spoken(""), "Gâteaux"), "the library falls back to its neutral text");
        built.Catalog("pt-BR").Should().BeEquivalentTo(With(Spoken("pt-BR"), "Bolos"));
        built.Catalog("es").Should().BeEquivalentTo(With(Spoken("es"), "Cakes"), "and the app to its own");
        using var index = JsonDocument.Parse(File.ReadAllText(Path.Combine(built.OutputDirectory, "page-strings.json")));
        index.RootElement.GetProperty("whole").EnumerateArray().Select(id => id.GetString()).Should()
            .Equal([Id], "the server ships the library's text with every page, since no page's modules say they read it");

        static Dictionary<string, string> With(Dictionary<string, string> library, string cakes)
        {
            library["Strings/Cakes"] = cakes;
            return library;
        }
    }

    /// <summary>The SDK hands one library's text. Another that gained a resx of its own would show its keys in every app. A
    /// library that ships its sources is no such one: its text is packed beside them, and eqc compiles both with the app that
    /// references it, so what a page reads of it is in the app's own catalogues (the formulas' names are, #2213).</summary>
    [Fact]
    public void NoOtherLibraryOfTheSdk_HasTextOfItsOwn() =>
        Directory.EnumerateDirectories(Path.GetDirectoryName(Library())!)
            .Where(project => Path.GetFileName(project) != "eQuantic.UI.Templates")
            .Where(project => !File.Exists(Path.Combine(project, "EqSourceLibrary.marker")))
            .Where(project => Directory.EnumerateFiles(project, "*.resx", SearchOption.AllDirectories).Any())
            .Select(Path.GetFileName)
            .Should().Equal(["eQuantic.UI.Components"], "a library with text of its own must be handed with the components' (Sdk.targets, _EqcLibraryStringsDir)");

    /// <summary>An SDK whose package lost the files would ship every app the keys in place of the words, and say nothing.</summary>
    [Fact]
    public void AFolderThatHoldsNoText_FailsTheBuildAndNamesIt()
    {
        using var solution = Shop();
        var empty = Path.Combine(solution.Root, "strings");
        Directory.CreateDirectory(empty);

        var built = solution.Build(libraryStrings: empty);

        built.Failed.Should().BeTrue();
        built.Errors.Should().Contain(empty).And.Contain("the component library's strings are not there");
    }

    /// <summary>A culture is told from a family of its own by the neutral file it belongs to, and never by its name.</summary>
    [Fact]
    public void EachFamilyOfTheFolder_KeepsItsOwnNameAndItsOwnCultures()
    {
        using var solution = Shop();
        var folder = Path.Combine(solution.Root, "strings");
        Directory.CreateDirectory(folder);
        foreach (var name in new[] { "Words", "Words.pt", "Words.pt-BR", "Other.Words", "Other.Words.es" })
            File.WriteAllText(Path.Combine(folder, name + ".resx"), SharedLibrary.Resx(("Key", name)));

        var built = solution.Build(libraryStrings: folder);

        built.Failed.Should().BeFalse(built.Errors);
        built.Catalog("neutral").Should().BeEquivalentTo(Said("Words", "Other.Words"));
        built.Catalog("pt").Should().BeEquivalentTo(Said("Words.pt", "Other.Words"));
        built.Catalog("pt-BR").Should().BeEquivalentTo(Said("Words.pt-BR", "Other.Words"));
        built.Catalog("es").Should().BeEquivalentTo(Said("Words", "Other.Words.es"));

        static Dictionary<string, string> Said(string words, string others) =>
            new() { ["Words/Key"] = words, ["Other.Words/Key"] = others };
    }

    /// <summary>
    /// A component of the app's own may carry a library component's name. The library's files were compiled beside the
    /// app's, so the build failed with EQ1005: two types of one name, the other one inside a package.
    /// </summary>
    [Fact]
    public void AComponentOfTheAppsNamedLikeOneOfTheLibrarys_IsTheAppsOwn()
    {
        using var solution = new Solution()
            .App("Shop", globalUsings: SharedLibrary.Factories, files:
            [
                ("Components/Badge.cs",
                    """
                    using eQuantic.UI.Components;
                    using eQuantic.UI.Primitives;

                    namespace Shop;

                    public sealed class Badge : StatelessComponent
                    {
                        public override VisualNode Build(ComponentContext context) => new Text("Ours", TypeRole.BodyM);
                    }
                    """),
                ("Screens/Home.cs",
                    """
                    using eQuantic.UI.Primitives;

                    namespace Shop.Screens;

                    public sealed class Home : StatelessComponent
                    {
                        public override VisualNode Build(ComponentContext context) => new Shop.Badge();
                    }
                    """),
            ]);

        var built = solution.Build(libraryStrings: Library());

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain("import { Badge } from \"./Badge\"");
    }

    /// <summary>
    /// The library has a component named <c>List</c>. Its files were scanned with the app's, by simple name, so the module of
    /// a class of the app that names .NET's <c>List&lt;T&gt;</c> imported a file no build of the app writes, and only the
    /// bundler, which drops an import nothing reads, kept it out of the browser.
    /// </summary>
    [Fact]
    public void AListOfDotNets_ImportsNothingOfTheLibrarys()
    {
        using var solution = Shop(
            ("Components/Shelf.cs",
                """
                using System.Collections.Generic;
                using eQuantic.UI.Primitives;

                namespace Shop;

                public sealed class Shelf(int count)
                {
                    public VisualNode Drawn()
                    {
                        var rows = new List<VisualNode>();
                        for (var row = 0; row < count; row++) rows.Add(new Text("row", TypeRole.BodyM));
                        return Column(children: [.. rows]);
                    }
                }
                """),
            ("Screens/Shelves.cs",
                """
                using eQuantic.UI.Primitives;

                namespace Shop.Screens;

                public sealed class Shelves : StatelessComponent
                {
                    public override VisualNode Build(ComponentContext context) => new Shelf(3).Drawn();
                }
                """));

        var built = solution.Build(libraryStrings: Library());

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Shelf").Should().Contain("rows").And.NotContain("import { List }");
    }
}
