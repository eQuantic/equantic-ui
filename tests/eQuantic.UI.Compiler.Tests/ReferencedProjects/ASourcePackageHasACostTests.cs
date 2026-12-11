using System.Text.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Xunit.Abstractions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// What a package of write-once C# costs the build of an app that references it, held to a record (#2207).
/// <para>
/// The route has a price the design says it does not know: every build of an app transpiles what its pages reach of
/// the package, the catalogue included when a registry reaches every function. The package here is catalogue-shaped,
/// <see cref="Types"/> classes and a registry that calls each, and the app has one page. Two kinds of number are held:
/// the WORK, counted by eqc and moved by no machine's load (the modules a build wrote, the files it compiled), which
/// is exact, and the TIME, the fastest of a few builds of the same tree, which is held to an order of magnitude above
/// what was recorded (<see cref="BuildCostMeasurement.Alarm"/>), since a loaded machine slows a build and never makes one
/// faster. The save of the page after a cold build writes ONE
/// module and compiles ONE file whatever the package holds: that is what keeps a hot reload at the speed it has with no
/// package (<c>scripts/edit-to-view.budget.json</c> holds the dashboard's to the same).
/// </para>
/// <para>
/// The record is <c>source-library-cost.json</c>, next to this file, regenerated with
/// <c>EQ_UPDATE_SOURCE_LIBRARY_COST=1</c> by a change that says why, and read for what it is: measured over a
/// synthetic catalogue. The formula engine's own package is measured the day it exists (tasks.md, 1.5).
/// </para>
/// </summary>
[Collection(BuildCostCollection.Name)]
public class ASourcePackageHasACostTests
{
    private readonly ITestOutputHelper _output;

    public ASourcePackageHasACostTests(ITestOutputHelper output) => _output = output;

    /// <summary>The functions of the catalogue, each a class of its own as the engine's catalogue declares them.</summary>
    private const int Types = 300;

    private const string Home =
        """
        using eQuantic.UI.Primitives;
        {0}
        namespace App.Screens;

        public sealed class Home : StatelessComponent
        {{
            public override VisualNode Build(ComponentContext context) =>
                Text({1}, TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
        }}
        """;

    private static string Page(bool withPackage, string text) =>
        string.Format(Home, withPackage ? "using Vendor;" : "",
            withPackage ? $"Registry.Total(2).ToString() + \"{text}\"" : $"\"{text}\"");

    private static IEnumerable<(string Path, string Text)> Catalogue()
    {
        for (var at = 0; at < Types; at++)
            yield return ($"Functions/Fn{at}.cs",
                $$"""
                namespace Vendor;

                public static class Fn{{at}}
                {
                    public static double Apply(double a, double b) => a * {{at}} + b / ({{at}} + 1);
                }
                """);
        yield return ("Registry.cs",
            "namespace Vendor;\n\npublic static class Registry\n{\n    public static double Total(double a)\n    {\n        var total = 0.0;\n"
            + string.Concat(Enumerable.Range(0, Types).Select(at => $"        total += Fn{at}.Apply(a, 1);\n"))
            + "        return total;\n    }\n}\n");
    }

    private static Solution App(bool withPackage)
    {
        var solution = new Solution();
        if (withPackage) solution.SourcePackage("Vendor", files: [.. Catalogue()]);
        return solution.App("App", references: withPackage ? ["Vendor"] : [], globalUsings: SharedLibrary.Factories,
            files: [("Screens/Home.cs", Page(withPackage, "one"))]);
    }

    private static BuildCostMeasurement.Cost Measure(bool withPackage)
    {
        using var solution = App(withPackage);
        return BuildCostMeasurement.Measure(solution, "App", "Screens/Home.cs", sample => Page(withPackage, "saved " + sample));
    }

    private static string RecordPath([System.Runtime.CompilerServices.CallerFilePath] string source = "") =>
        Path.Combine(Path.GetDirectoryName(source)!, "source-library-cost.json");

    [Fact]
    public void APackageOfACatalogue_CostsABuildWhatItsRecordSays()
    {
        var with = Measure(withPackage: true);
        var without = Measure(withPackage: false);

        // The work, which no machine moves.
        var modules = with.Modules;
        modules.Should().Be(Types + 2, "the page, the registry and every function it reaches");
        with.ModulesWrittenCold.Should().Be(modules, "a cold build writes every module it compiled");
        with.ModulesWrittenSaved.Should().Be(1, "a save of the page writes the page's module and the package's not at all");
        with.CompiledSaved.Should().ContainSingle().Which.Should().EndWith("Home.cs",
            "the save compiled the page alone, and not one of the package's files");
        without.ModulesWrittenSaved.Should().Be(1);

        _output.WriteLine($"{Types} functions: cold {with.Cold:F0} ms with the package and {without.Cold:F0} ms without it, "
            + $"a save {with.Warm:F0} ms with it and {without.Warm:F0} ms without it; {modules} modules");

        var measured = new JsonObject
        {
            ["types"] = Types,
            ["measuredWith"] = $"the fastest of {BuildCostMeasurement.Samples} builds of one tree, eqc's own build only, over a synthetic catalogue of {Types} classes and a registry that reaches them",
            ["modulesWithThePackage"] = modules,
            ["savedModules"] = 1,
            ["coldMilliseconds"] = Math.Round(with.Cold),
            ["coldMillisecondsWithoutIt"] = Math.Round(without.Cold),
            ["saveMilliseconds"] = Math.Round(with.Warm),
            ["saveMillisecondsWithoutIt"] = Math.Round(without.Warm),
        };
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_SOURCE_LIBRARY_COST") == "1")
        {
            File.WriteAllText(RecordPath(), measured.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
            return;
        }

        File.Exists(RecordPath()).Should().BeTrue("the cost is recorded at " + RecordPath());
        var record = JsonNode.Parse(File.ReadAllText(RecordPath()))!;
        ((int)record["types"]!).Should().Be(Types, "the record was measured over another catalogue");
        ((int)record["modulesWithThePackage"]!).Should().Be(modules);
        ((int)record["savedModules"]!).Should().Be(1);
        // The time: an order of magnitude above what was recorded, of the fastest build, for a catalogue of this size.
        with.Cold.Should().BeLessThanOrEqualTo(BuildCostMeasurement.Alarm * (double)record["coldMilliseconds"]!,
            "a cold build with the package costs an order of magnitude above its record at most, on any machine");
        with.Warm.Should().BeLessThanOrEqualTo(BuildCostMeasurement.Alarm * (double)record["saveMilliseconds"]!,
            "a save with the package costs an order of magnitude above its record at most, on any machine");
    }
}
