using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A library that adds an object to a text is compiled beside the app whose class may be that object (#2894): the class the app derives from
/// the library's may answer a null for its text, which the library's own compilation does not hold.
/// </summary>
public sealed class AClassOfTheAppsMayAnswerNoTextTests
{
    private const string Shapes =
        """
        namespace Drawing;

        public class Shape { public override string? ToString() => "shape"; }

        public static class Labels
        {
            public static string Of(object held) => held is Shape shape ? shape + "!" : "";
        }
        """;

    private static string Home(string answered) =>
        $$"""
        using Drawing;
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        public sealed class Quiet : Shape { public override string? ToString() => {{answered}}; }

        public sealed class Home : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Text(Labels.Of(new Quiet()), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
        }
        """;

    private static Solution App(string answered) => new Solution()
        .Library("Drawing", files: [("Shapes.cs", Shapes)])
        .App("App", references: ["Drawing"], globalUsings: SharedLibrary.Factories, files: [("Screens/Home.cs", Home(answered))]);

    [Theory]
    [InlineData("null", true)]
    [InlineData("\"quiet\"", false)]
    public void TheLibrarysText_AsksTheClassTheAppDerives(string answered, bool isGuarded)
    {
        using var solution = App(answered);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        LabelsOf(built).Contains("$eq.text.plain(").Should().Be(isGuarded);
    }

    /// <summary>The body the library's module asked is a file of the app's, so a save that changes it alone writes the module again.</summary>
    [Fact]
    public void ASaveOfTheClass_WritesTheLibrarysModuleAgain()
    {
        using var solution = App("\"quiet\"");
        var cold = solution.Build();
        LabelsOf(cold).Should().NotContain("$eq.text.plain(");

        solution.Write("App", "Screens/Home.cs", Home("null"));
        var (warm, wasWarm) = solution.Rebuild(cold);

        wasWarm.Should().BeTrue("only the text of a body changed");
        LabelsOf(warm).Should().Contain("$eq.text.plain(");
    }

    private static string LabelsOf(Built built) => built.Module(built.Modules.Single(name => name.StartsWith("Labels", StringComparison.Ordinal)))!;
}
