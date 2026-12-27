using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// eqc's own build loop never stamps an origin (#2587). An origin is the design engine's identity for a node: the C#
/// span that built it, naming the source file by its full path. In a published app it would be a leak, and the
/// wrapper it adds would be a design tool's code in every user's bundle. <c>DesignModeIsOffByDefault</c> holds the
/// compiler's default; this holds the loop that ships, over an app and a project the app references.
/// </summary>
public sealed class AnAppsModulesCarryNoOriginTests
{
    private const string Badge =
        """
        using eQuantic.UI.Primitives;

        namespace Common;

        public sealed class Badge : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                new Box(new BoxStyle { Padding = EdgeInsets.All(Space.S2) }, new Text("New", TypeRole.BodyM));
        }
        """;

    private const string Home =
        """
        using eQuantic.UI.Primitives;
        using Common;

        namespace App.Screens;

        public sealed class Home : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context)
            {
                var page = new Column(gap: Space.S3);
                page.Add(new Text("Home", TypeRole.Heading));
                page.Add(new Badge());
                return page;
            }
        }
        """;

    [Fact]
    public void NoModuleOfTheAppOrOfItsLibrary_CarriesAnOrigin()
    {
        using var solution = new Solution()
            .Library("Common", files: [("Badge.cs", Badge)])
            .App("App", references: ["Common"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", Home)]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        built.Modules.Should().Contain(["Home", "Badge"], "the page and the library's component it places are both written");
        foreach (var module in built.Modules)
            built.Module(module).Should().NotContain("$eq.origin", $"{module} is a module an app ships");
    }
}
