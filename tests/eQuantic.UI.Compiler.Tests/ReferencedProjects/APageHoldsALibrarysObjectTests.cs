using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// An object a page that prefetches holds, of a class of a referenced project (#2922). The library's source says what the
/// class keeps, so it follows the rule a class of the app's own does: built by its constructor where it shows all it
/// keeps, and EQ2021 in the page where it does not.
/// </summary>
public sealed class APageHoldsALibrarysObjectTests
{
    private const string Basket =
        """
        namespace Domain;

        public sealed class Basket
        {
            private readonly List<string> _lines = new();
            private int _seen;

            public string Owner { get; set; } = "nobody";

            public IReadOnlyList<string> Lines => _lines;

            public void Add(string line) { _lines.Add(line); _seen++; }

            public string Said() => $"{Owner} {string.Join("+", _lines)}";

            public string Counted() => $"{_seen}";
        }
        """;

    private static Solution PageThatShows(string read) => new Solution()
        .Library("Domain", files: [("Basket.cs", Basket)])
        .App("App", references: ["Domain"], globalUsings: SharedLibrary.Factories, files:
        [
            ("Screens/Home.cs",
                $$"""
                using Domain;
                using eQuantic.UI.Primitives;

                namespace App.Screens;

                public sealed class Home : StatelessComponent, IServerPrefetch
                {
                    private Basket? _basket;

                    [ServerOnly]
                    public Task PrefetchAsync(IServiceProvider services, System.Threading.CancellationToken cancellationToken)
                    {
                        _basket = new Basket();
                        _basket.Add("tea");
                        return Task.CompletedTask;
                    }

                    public override VisualNode Build(ComponentContext context) =>
                        Text(_basket?.{{read}} ?? "none", TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
                }
                """),
        ]);

    [Fact]
    public void OneThatShowsWhatTheBrowserReads_IsBuiltByItsConstructor()
    {
        using var solution = PageThatShows("Said()");
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Module("Home").Should().Contain("_basket: { of: Basket, own: true, with: [], members: {}, stores: { lines: '_lines' } }");
        built.SiblingImportsOf("Home").Should().Contain("Basket");
    }

    [Fact]
    public void OneThatKeepsWhatTheBrowserReads_IsRefusedInThePage()
    {
        using var solution = PageThatShows("Counted()");
        var built = solution.Build();

        built.Failed.Should().BeTrue();
        built.ErrorsIn("App").Should().ContainSingle(line => line.Contains("error EQ2021"))
            .Which.Should().Contain("a Basket keeps '_seen' to itself, and 'Counted' reads it in the browser");
        built.ErrorsIn("Domain").Should().BeEmpty("the prefetch that works on it is the page's");
    }
}
