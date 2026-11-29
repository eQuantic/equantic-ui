using System.Text.RegularExpressions;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A type a page builds with a target-typed <c>new(...)</c> is imported as one built with <c>new T(...)</c> is,
/// inside a collection expression and outside one (#1989). The module wrote the type's name and imported nothing,
/// and the page hydrated into <c>ReferenceError: MaskStop is not defined</c>, where the server's HTML was right.
/// </summary>
public sealed class ATargetTypedConstructionImportsItsTypeTests
{
    private const string Stop = "namespace App.Model;\n\npublic sealed record Stop(float At, float Alpha);\n";

    /// <summary>The app's own record of a point and its stops, as an opacity gradient takes them.</summary>
    private const string Mask =
        "using System.Collections.Generic;\nusing eQuantic.UI.Primitives;\n\nnamespace App.Model;\n\npublic sealed record Mask(Point Center, IReadOnlyList<Stop> Stops);\n";

    /// <summary>What the page hands each value to, in a file of its own, so the page's syntax never names the type.</summary>
    private const string Take =
        """
        using System.Collections.Generic;
        using eQuantic.UI.Primitives;

        namespace App.Model;

        public static class Take
        {
            public static string Point(Point at) => at.X.ToString();
            public static string Points(IReadOnlyList<Point> at) => at.Count.ToString();
            public static string Run(TextRun run) => run.Content;
            public static string Runs(IReadOnlyList<TextRun> runs) => runs.Count.ToString();
            public static string Stop(Stop stop) => stop.At.ToString();
            public static string Stops(IReadOnlyList<Stop> stops) => stops.Count.ToString();
        }
        """;

    /// <summary>
    /// Each target-typed <c>new(...)</c> is an argument whose type only the callee's signature names, so the page's
    /// syntax never spells it: a vocabulary record and the app's own, inside a collection expression and outside one.
    /// The four of the vocabulary fail on main. The app's own record was imported there already, by the scan of the
    /// symbols the declaration names, and its two cases hold that import.
    /// </summary>
    [Theory]
    [InlineData("a vocabulary record struct", "Take.Point(new(0.7f, 0.35f))", "Point", true)]
    [InlineData("a vocabulary record struct in a collection expression", "Take.Points([new(0.7f, 0.35f), new(1f, 0f)])", "Point", true)]
    [InlineData("a vocabulary record", "Take.Run(new(\"a\"))", "TextRun", true)]
    [InlineData("a vocabulary record in a collection expression", "Take.Runs([new(\"a\"), new(\"b\", Mono: true)])", "TextRun", true)]
    [InlineData("the app's own record", "Take.Stop(new(0.35f, 1))", "Stop", false)]
    [InlineData("the app's own record in a collection expression", "Take.Stops([new(0.35f, 1), new(0.76f, 0)])", "Stop", false)]
    public void ATargetTypedNew_ImportsTheTypeItBuilds(string what, string call, string type, bool fromTheRuntime)
    {
        using var solution = new Solution()
            .App("App", globalUsings: SharedLibrary.Factories, files:
            [
                ("Model/Stop.cs", Stop),
                ("Model/Take.cs", Take),
                ("Screens/Home.cs",
                    $$"""
                    using eQuantic.UI.Primitives;
                    using App.Model;

                    namespace App.Screens;

                    public sealed class Home : StatelessComponent
                    {
                        public override VisualNode Build(ComponentContext context) =>
                            Text({{call}}, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
                    }
                    """),
            ]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        var home = built.Module("Home")!;
        Regex.IsMatch(home, $@"\bnew {type}\(").Should().BeTrue($"{what} is built by its twin's name:\n{home}");
        var from = fromTheRuntime ? "@equantic/runtime" : $"./{type}";
        Regex.IsMatch(home, $@"import \{{[^}}]*\b{type}\b[^}}]*\}} from ""{Regex.Escape(from)}""")
            .Should().BeTrue($"{what} is imported from {from}, or the page's hydration throws that {type} is not defined:\n{home}");
    }

    /// <summary>
    /// The issue's own shape: each target-typed <c>new(...)</c> is an argument, of a constructor or of a member an
    /// initializer sets, built in the page's tree, and one of them is an element of a collection expression.
    /// </summary>
    [Theory]
    [InlineData("the arguments of the app's record",
        "Text(new Mask(new(0.7f, 0.35f), [new(0.35f, 1), new(0.76f, 0)]).Stops.Count.ToString(), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1)",
        new[] { "Point", "@equantic/runtime", "Stop", "./Stop", "Mask", "./Mask" })]
    [InlineData("a vocabulary node's spans",
        "new Text(\"x\") { Spans = [new(\"a\"), new(\"b\", Mono: true)] }",
        new[] { "TextRun", "@equantic/runtime" })]
    public void ATargetTypedNewInThePagesTree_ImportsEveryTypeItBuilds(string what, string build, string[] expected)
    {
        using var solution = new Solution()
            .App("App", globalUsings: SharedLibrary.Factories, files:
            [
                ("Model/Stop.cs", Stop),
                ("Model/Mask.cs", Mask),
                ("Screens/Home.cs",
                    $$"""
                    using eQuantic.UI.Primitives;
                    using App.Model;

                    namespace App.Screens;

                    public sealed class Home : StatelessComponent
                    {
                        public override VisualNode Build(ComponentContext context) => {{build}};
                    }
                    """),
            ]);
        var built = solution.Build();

        built.Failed.Should().BeFalse(built.Errors);
        var home = built.Module("Home")!;
        for (var i = 0; i < expected.Length; i += 2)
        {
            var (type, from) = (expected[i], expected[i + 1]);
            Regex.IsMatch(home, $@"\bnew {type}\(").Should().BeTrue($"{what} builds {type} by its twin's name:\n{home}");
            Regex.IsMatch(home, $@"import \{{[^}}]*\b{type}\b[^}}]*\}} from ""{Regex.Escape(from)}""")
                .Should().BeTrue($"{what} imports {type} from {from}, or the page's hydration throws that it is not defined:\n{home}");
        }
    }
}
