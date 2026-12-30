using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// The type of a value a page inherits is a module the page imports, whatever file and project hold the base (#3346). The
/// page's hydration map names what every value it carries is made of, the ones of its bases among them, and a screen a
/// library keeps for several apps names its records in the library alone: the app's page wrote <c>{ _shown: Entry }</c>,
/// imported no <c>Entry</c>, and hydrated into "Entry is not defined", with the build saying nothing.
/// </summary>
public class AStateAPageInheritsImportsItsTypeTests
{
    private const string Entry =
        """
        namespace Models;

        public sealed record Entry(string Title, decimal Price);
        """;

    /// <summary>A screen that loads <paramref name="held"/>, in a field no class over it can name.</summary>
    private static string ScreenHolding(string held, string loaded) =>
        $$"""
        using System.Threading;
        using eQuantic.UI.Primitives;
        using Models;

        namespace Common;

        public abstract class Screen : StatelessComponent, IServerPrefetch
        {
            private {{held}} _shown;

            [ServerOnly]
            public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
            {
                _shown = {{loaded}};
                return Task.CompletedTask;
            }

            public override VisualNode Build(ComponentContext context) => new Text(_shown is null ? "" : "shown", TypeRole.BodyM);
        }
        """;

    private const string Home =
        """
        namespace App;

        public sealed class Home : Common.Screen;
        """;

    [Theory]
    [InlineData("Entry?", "new Entry(\"tea\", 1.5m)")]
    [InlineData("List<Entry>?", "[new Entry(\"tea\", 1.5m)]")]
    [InlineData("Dictionary<string, Entry[]>?", "new() { [\"tea\"] = [new Entry(\"tea\", 1.5m)] }")]
    public void TheModuleOfTheType_IsImportedByThePage(string held, string loaded)
    {
        using var solution = new Solution().Library("Common", files: [("Entry.cs", Entry), ("Screen.cs", ScreenHolding(held, loaded))])
            .App("App", ["Common"], files: ("Screens/Home.cs", Home));

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain("Entry", "the page's map says what its inherited value is made of");
        built.SiblingImportsOf("Home").Should().Equal("Entry", "Screen");
        built.Module("Entry").Should().Contain("export class Entry");
    }

    [Theory]
    [InlineData("a project the library references")]
    [InlineData("a package that ships its sources")]
    public void WhereverTheTypeIs(string declared)
    {
        using var solution = new Solution();
        if (declared.StartsWith("a package", StringComparison.Ordinal)) solution.SourcePackage("Models", files: ("Entry.cs", Entry));
        else solution.Library("Models", files: ("Entry.cs", Entry));
        solution.Library("Common", ["Models"], files: ("Screen.cs", ScreenHolding("Entry?", "new Entry(\"tea\", 1.5m)")))
            .App("App", ["Common"], files: ("Screens/Home.cs", Home));

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.SiblingImportsOf("Home").Should().Equal("Entry", "Screen");
        built.Module("Entry").Should().Contain("export class Entry");
    }

    /// <summary>What the page writes itself is still what decides: a type of the library that only the base's method names is
    /// no import of the page's.</summary>
    [Fact]
    public void ATypeOnlyTheBaseUses_IsNoImportOfThePage()
    {
        const string label =
            """
            namespace Common;

            public sealed record Label(string Words);
            """;
        var screen = ScreenHolding("Entry?", "new Entry(\"tea\", 1.5m)")
            .Replace("\"shown\"", "new Label(\"shown\").Words", StringComparison.Ordinal);
        using var solution = new Solution().Library("Common", files: [("Entry.cs", Entry), ("Label.cs", label), ("Screen.cs", screen)])
            .App("App", ["Common"], files: ("Screens/Home.cs", Home));

        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.SiblingImportsOf("Screen").Should().Contain("Label");
        built.SiblingImportsOf("Home").Should().Equal("Entry", "Screen");
    }
}
