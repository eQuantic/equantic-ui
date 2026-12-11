using System.Text.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Xunit.Abstractions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// What the formula engine's package costs the build of an app that gives its sheet a <c>FormulaCalculator</c>, held to a
/// record (#2207, #989). <see cref="ASourcePackageHasACostTests"/> measured the route over a synthetic catalogue; this is
/// the real package, its own C# sources as its pack writes them under <c>tools/source</c>, built as an app's build builds it
/// through <see cref="eQuantic.UI.Compiler.Services.AppBuild"/>, over a page that is the dashboard's <c>/sheet</c> in little:
/// a controller, a calculator and the formulas a person reads at a glance.
/// <para>
/// Two kinds of number are held, as there. The WORK, counted by eqc and moved by no machine's load: the modules a cold
/// build writes (every type of the package the page reaches, which is all the catalogue, since the calculator's registry
/// names every function) and the one a save of the page writes. The TIME, the fastest of a few builds of the same tree, held
/// to an order of magnitude above what was recorded (<see cref="BuildCostMeasurement.Alarm"/>), since a loaded machine
/// slows a build and never makes one faster, and a shared runner is three times slower than the machine that recorded it. What is measured is eqc's own
/// build: the C# compiler's work on the package, which a hot reload does not repeat, is left out.
/// </para>
/// <para>
/// The record is <c>formulas-package-cost.json</c>, regenerated with <c>EQ_UPDATE_FORMULA_PACKAGE_COST=1</c> by a change that
/// says why. A save of the page costs what the save of an app without the package costs and a little more, for the package's
/// files are checked and the modules of its types taken as the build before wrote them: it was every referenced type the
/// page reaches transpiled again, a second of eqc a save, until #2224. A page that reaches none of the package costs the
/// same, which is the property (<see cref="BuildCostMeasurement.UnrelatedSaveMultiple"/>), and the dashboard's own saves are
/// read against its budget (<c>scripts/edit-to-view.budget.json</c>, 1.5 s) by the measurement of the sample itself.
/// </para>
/// </summary>
[Collection(BuildCostCollection.Name)]
public class TheFormulaPackageHasACostTests
{
    private const string Package = "eQuantic.UI.Sheet.Formulas";

    private readonly ITestOutputHelper _output;

    public TheFormulaPackageHasACostTests(ITestOutputHelper output) => _output = output;

    private static string Here([System.Runtime.CompilerServices.CallerFilePath] string source = "") => source;

    /// <summary>The package's own C# files, as its pack writes them under <c>tools/source</c>.</summary>
    private static (string Path, string Text)[] PackageSources()
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, "..", "..", ".."));
        var directory = Path.Combine(root, "src", Package);
        var separator = Path.DirectorySeparatorChar;
        return Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.StartsWith(Path.Combine(directory, "obj") + separator, StringComparison.Ordinal)
                && !file.StartsWith(Path.Combine(directory, "bin") + separator, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(file => (Path.GetRelativePath(directory, file).Replace('\\', '/'), File.ReadAllText(file)))
            .ToArray();
    }

    private const string Home =
        """
        using System.Globalization;
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Sheet;
        {0}
        namespace App.Screens;

        public sealed class Home : StatefulComponent
        {{
            private readonly SheetController _sheet = Seed();

            private static SheetController Seed()
            {{
        {1}
                for (var r = 1; r <= 40; r++)
                {{
                    sheet.Document.SetCell(new CellRef(r, 1), (r * 7 + r % 100 / 100.0).ToString("F2", CultureInfo.CurrentCulture));
                    sheet.Document.SetCell(new CellRef(r, 2), r % 3 == 0 ? "pending" : "settled");
        {2}
                }}
        {3}
                return sheet;
            }}

            public override VisualNode Build(ComponentContext context) =>
                Text("{4}" + _sheet.Document.Shown(new CellRef(41, 1)), TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
        }}
        """;

    private static string Page(bool withPackage, string text) => string.Format(Home,
        withPackage ? "using eQuantic.UI.Sheet.Formulas;" : "",
        withPackage
            ? "        var calculator = new FormulaCalculator();\n        var sheet = new SheetController(rows: 200, cols: 8, calculator: calculator);\n        var separator = CultureInfo.CurrentCulture.TextInfo.ListSeparator;"
            : "        var sheet = new SheetController(rows: 200, cols: 8);",
        withPackage
            ? "            sheet.Document.SetCell(new CellRef(r, 6), calculator.Store($\"=IF(C{r + 1}=\\\"pending\\\"{separator}\\\"Chase\\\"{separator}\\\"Ok\\\")\").Input);\n            sheet.Document.SetCell(new CellRef(r, 7), calculator.Store($\"=SUM($B$2:B{r + 1})\").Input);"
            : "            sheet.Document.SetCell(new CellRef(r, 6), \"Ok\");",
        withPackage
            ? "        sheet.Document.SetCell(new CellRef(41, 1), calculator.Store(\"=SUM(B2:B41)\").Input);\n        sheet.Document.SetCell(new CellRef(42, 1), calculator.Store(\"=AVERAGE(B2:B41)\").Input);"
            : "        sheet.Document.SetCell(new CellRef(41, 1), \"5748.2\");",
        text);

    /// <summary>A page that names nothing of the package, beside the one that does: the save of a screen that is not the one
    /// the calculator is in.</summary>
    private const string Note =
        """
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        public sealed class Note : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                Text("NOTE", TypeRole.BodyM, context.Theme.TextPrimary, maxLines: 1);
        }
        """;

    private static Solution App(bool withPackage)
    {
        var solution = new Solution();
        if (withPackage) solution.SourcePackage(Package, files: PackageSources());
        return solution.App("App", references: withPackage ? [Package] : [], globalUsings: SharedLibrary.Factories,
            files: [("Screens/Home.cs", Page(withPackage, "one")), ("Screens/Note.cs", Note.Replace("NOTE", "one"))]);
    }

    private static BuildCostMeasurement.Cost Measure(bool withPackage)
    {
        using var solution = App(withPackage);
        return BuildCostMeasurement.Measure(solution, "App", "Screens/Home.cs", sample => Page(withPackage, "saved " + sample));
    }

    /// <summary>The save of <c>Note</c>, a page that reaches none of the package, in an app whose <c>Home</c> reaches all of it.</summary>
    private static BuildCostMeasurement.Cost MeasureNote(bool withPackage)
    {
        using var solution = App(withPackage);
        return BuildCostMeasurement.Measure(solution, "App", "Screens/Note.cs", sample => Note.Replace("NOTE", "saved " + sample));
    }

    private static string RecordPath() => Path.Combine(Path.GetDirectoryName(Here())!, "formulas-package-cost.json");

    [Fact]
    public void TheFormulaPackage_CostsABuildWhatItsRecordSays()
    {
        var with = Measure(withPackage: true);
        var without = Measure(withPackage: false);
        var noteWith = MeasureNote(withPackage: true);
        var noteWithout = MeasureNote(withPackage: false);

        _output.WriteLine($"{with.Modules} modules: cold {with.Cold:F0} ms with the package and {without.Cold:F0} ms without it, "
            + $"a save of the page {with.Warm:F0} ms with it and {without.Warm:F0} ms without it, "
            + $"a save of a page that reaches none of it {noteWith.Warm:F0} ms with the package and {noteWithout.Warm:F0} ms without it");

        // The work, which no machine moves. The page and the note, the package's modules apart, are what an app that does
        // not calculate writes.
        without.Modules.Should().Be(2, "the page and the note are the modules of an app that does not reference the package");
        with.Modules.Should().BeGreaterThan(without.Modules, "the package's types the page reaches are modules of the app");
        with.ModulesWrittenCold.Should().Be(with.Modules, "a cold build writes every module it compiled");
        with.ModulesWrittenSaved.Should().Be(1, "a save of the page writes the page's module and the package's not at all");
        with.CompiledSaved.Should().ContainSingle().Which.Should().EndWith("Home.cs",
            "the save compiled the page alone, and not one of the package's files");
        with.ReferencedTypesCompiledSaved.Should().Be(0, "the package's files are as they were, so none of its types is compiled again");

        // A page that reaches none of the package, saved in an app that references it, writes and compiles itself alone, and
        // costs what the same save costs with no package to check (#2224).
        noteWith.ModulesWrittenSaved.Should().Be(1);
        noteWith.CompiledSaved.Should().ContainSingle().Which.Should().EndWith("Note.cs");
        noteWith.ReferencedTypesCompiledSaved.Should().Be(0);
        noteWithout.ModulesWrittenSaved.Should().Be(1);

        var measured = new JsonObject
        {
            ["measuredWith"] = $"the fastest of {BuildCostMeasurement.Samples} builds of one tree, eqc's own build only, over the package's own sources and a page that gives its sheet a FormulaCalculator and seeds forty rows of formulas",
            ["modulesWithThePackage"] = with.Modules,
            ["savedModules"] = 1,
            ["coldMilliseconds"] = Math.Round(with.Cold),
            ["coldMillisecondsWithoutIt"] = Math.Round(without.Cold),
            ["saveMilliseconds"] = Math.Round(with.Warm),
            ["saveMillisecondsWithoutIt"] = Math.Round(without.Warm),
            ["unrelatedSaveMilliseconds"] = Math.Round(noteWith.Warm),
            ["unrelatedSaveMillisecondsWithoutIt"] = Math.Round(noteWithout.Warm),
        };
        if (Environment.GetEnvironmentVariable("EQ_UPDATE_FORMULA_PACKAGE_COST") == "1")
        {
            // What was measured on the dashboard itself is written by hand (scripts/measure-edit-to-view.cs, with and without
            // the package) and kept across a regeneration of what this test measures.
            if (File.Exists(RecordPath()) && JsonNode.Parse(File.ReadAllText(RecordPath()))?["dashboard"] is { } dashboard)
                measured["dashboard"] = dashboard.DeepClone();
            File.WriteAllText(RecordPath(), measured.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
            return;
        }

        // The property, held on this run's own two numbers and not on a record: what a save of a page that reaches none of
        // the package costs with it is a few times what it costs without it, whatever the machine is.
        noteWith.Warm.Should().BeLessThanOrEqualTo(
            BuildCostMeasurement.UnrelatedSaveMultiple * noteWithout.Warm + BuildCostMeasurement.UnrelatedSaveSlack,
            "a save of a page that reaches none of the package costs what it does without the package, give or take what checking the package's files costs");

        File.Exists(RecordPath()).Should().BeTrue("the cost is recorded at " + RecordPath());
        var record = JsonNode.Parse(File.ReadAllText(RecordPath()))!;
        ((int)record["modulesWithThePackage"]!).Should().Be(with.Modules,
            "the package's types the page reaches changed: record what a build writes now, and say why");
        ((int)record["savedModules"]!).Should().Be(1);
        // The time: an order of magnitude above what was recorded, of the fastest build.
        with.Cold.Should().BeLessThanOrEqualTo(BuildCostMeasurement.Alarm * (double)record["coldMilliseconds"]!,
            "a cold build with the package costs an order of magnitude above its record at most, on any machine");
        with.Warm.Should().BeLessThanOrEqualTo(BuildCostMeasurement.Alarm * (double)record["saveMilliseconds"]!,
            "a save of the page with the package costs an order of magnitude above its record at most, on any machine");
        noteWith.Warm.Should().BeLessThanOrEqualTo(BuildCostMeasurement.Alarm * (double)record["unrelatedSaveMilliseconds"]!,
            "a save of a page that reaches none of the package costs an order of magnitude above its record at most, on any machine");
    }
}
