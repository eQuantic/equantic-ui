using System.Globalization;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;
using eQuantic.UI.Native.Engine.Tests;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The formula engine's twin holds the value .NET holds and shows the text .NET shows (#989, "The same on both
/// targets"). The package is built as an app's build builds it (<see cref="FormulaTwin"/>): its SOURCES, which the pack
/// carries, are compiled by eqc through <c>AppBuild</c> over an app that references it, the modules that build wrote are
/// bundled with the bun the SDK ships, and each formula of <c>tests/Fixtures/formulas.fixture.tsv</c> is run there in
/// <c>en-US</c>, <c>pt-BR</c>, <c>de-DE</c> and <c>fr-FR</c>.
/// <para>
/// The same probe, an app's own C#, is compiled by Roslyn and run in .NET over the assembly the same sources made, in each
/// culture: one program, two targets. This compares .NET with the twin and not with Excel, whose saved workbook the
/// tests that read it (tasks 1.15 and 1.16) wait for. And agreement is not correctness (PROVING 9): a few answers are
/// pinned to what they must be, so a probe that read both sides wrong in the same way would still fail.
/// </para>
/// </summary>
public class FormulaTwinConformanceTests
{
    private static readonly string[] Cultures = ["en-US", "pt-BR", "de-DE", "fr-FR"];

    private const string Reach = "FormulaProbe.Run().Count.ToString()";

    [SkippableFact]
    public void TheFixturesFormulas_HoldAndShowInTheTwin_WhatTheyHoldAndShowInDotNet()
    {
        var table = FormulaFixtureTable.Load();
        using var twin = new FormulaTwin(Reach, ("FormulaProbe.cs", ProbeOf(table)));
        var inTwin = TwinAnswers(twin);
        var inDotNet = DotNetAnswers(twin);

        foreach (var culture in Cultures)
        {
            inTwin[culture].Should().HaveCount(table.Cases.Count, $"the twin answers every case in {culture}");
            inDotNet[culture].Should().HaveCount(table.Cases.Count, $".NET answers every case in {culture}");
            var diverging = table.Cases
                .Select((fixture, index) => (fixture, Expected: inDotNet[culture][index], Actual: inTwin[culture][index]))
                .Where(answer => answer.Expected != answer.Actual)
                .Select(answer => $"{culture} {answer.fixture.Id} {answer.fixture.WrittenFormula}: .NET {answer.Expected}, twin {answer.Actual}")
                .ToList();
            string.Join("\n", diverging).Should().BeEmpty($"every fixture formula holds and shows the same in {culture}, in the twin and in .NET");
        }
    }

    /// <summary>Agreement is not correctness: the answers the two sides share are pinned to what Excel computes for
    /// them, so a probe that read both sides wrong in the same way fails here.</summary>
    [SkippableTheory]
    [InlineData("op.precedence.mul", "Number|7|")]
    [InlineData("op.precedence.pow", "Number|64|")]
    [InlineData("op.div.zero", "Error|0||DivideByZero|")]
    [InlineData("op.concat.number", "Text|0|12|")]
    public void WhatTheTwinHolds_IsWhatExcelComputes(string id, string startsWith)
    {
        var table = FormulaFixtureTable.Load();
        using var twin = new FormulaTwin(Reach, ("FormulaProbe.cs", ProbeOf(table)));
        var index = table.Cases.ToList().FindIndex(fixture => fixture.Id == id);

        var answers = TwinAnswers(twin);

        foreach (var culture in Cultures)
            answers[culture][index].Should().StartWith(startsWith, $"{id} in {culture}");
    }

    private static string Literal(string text) =>
        "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    private static string Number(double number) => number.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>The probe: an app's C# that loads each case into a sheet of its own, as an app loads a workbook, and answers
    /// what the cell holds and shows. The cases are its data, so both targets read the same ones.</summary>
    private static string ProbeOf(FormulaFixtureTable table)
    {
        var cases = table.Cases;
        var text = new StringBuilder();
        text.Append("using System.Collections.Generic;\nusing System.Globalization;\nusing eQuantic.UI.Sheet;\nusing eQuantic.UI.Sheet.Formulas;\n\n");
        text.Append("namespace Probe;\n\npublic static class FormulaProbe\n{\n");
        text.Append("    private static readonly int[] Rows = [" + string.Join(", ", cases.Select(fixture => fixture.Row)) + "];\n");
        text.Append("    private static readonly string[] Formulas = [" + string.Join(", ", cases.Select(fixture => Literal(fixture.WrittenFormula))) + "];\n");
        text.Append("    private static readonly string[][] Kinds = [" + string.Join(", ", cases.Select(fixture =>
            "[" + string.Join(", ", fixture.Inputs.Select(input => Literal(input.Kind.ToString()))) + "]")) + "];\n");
        text.Append("    private static readonly string[][] Texts = [" + string.Join(", ", cases.Select(fixture =>
            "[" + string.Join(", ", fixture.Inputs.Select((_, index) => Literal(fixture.WrittenInput(index)))) + "]")) + "];\n");
        text.Append("    private static readonly double[][] Numbers = [" + string.Join(", ", cases.Select(fixture =>
            "[" + string.Join(", ", fixture.Inputs.Select(input => Number(input.Number))) + "]")) + "];\n\n");
        text.Append(
            """
                public static List<string> Run()
                {
                    var answers = new List<string>();
                    for (var index = 0; index < Formulas.Length; index++) answers.Add(Answer(index));
                    return answers;
                }

                private static string Answer(int index)
                {
                    var row = Rows[index];
                    var document = new SheetDocument(row + 1, 40);
                    document.Calculator = new FormulaCalculator();
                    for (var input = 0; input < Kinds[index].Length; input++)
                    {
                        var at = new CellRef(row - 1, 2 + input);
                        var kind = Kinds[index][input];
                        var written = Texts[index][input];
                        var number = Numbers[index][input];
                        if (kind == "Number") document.SetValue(at, written, SheetValue.FromNumber(number));
                        else if (kind == "Boolean") document.SetValue(at, written, SheetValue.FromBoolean(number != 0));
                        else if (kind == "Error") document.SetValue(at, written, SheetValue.FromError(SheetValue.ErrorOf(written)));
                        else if (kind == "Date") document.SetValue(at, written, SheetValue.FromSerial(number));
                        else if (kind == "Text") document.SetValue(at, written, SheetValue.FromText(written));
                        else if (kind == "Formula") document.SetCell(at, written);
                    }

                    var cell = new CellRef(row - 1, 1);
                    document.SetCell(cell, Formulas[index]);
                    var value = document.GetValue(cell);
                    return value.Kind + "|" + value.Number.ToString("G17", CultureInfo.InvariantCulture) + "|" + value.Text
                        + "|" + value.Error + "|" + document.Shown(cell) + "|" + document.Entered(cell);
                }
            }
            """);
        text.Append("\n");
        return text.ToString();
    }

    /// <summary>The probe run in .NET, in each culture: the assembly the solution made of the same sources.</summary>
    private static Dictionary<string, string[]> DotNetAnswers(FormulaTwin twin)
    {
        var context = new AssemblyLoadContext("FormulaProbe", isCollectible: true);
        var package = twin.Solution.AssemblyOf(FormulaTwin.Package);
        context.Resolving += (_, name) => name.Name == FormulaTwin.Package ? context.LoadFromAssemblyPath(package) : null;
        var before = CultureInfo.CurrentCulture;
        try
        {
            var probe = context.LoadFromAssemblyPath(twin.Solution.AssemblyOf("Probe")).GetType("Probe.FormulaProbe")!;
            var answers = new Dictionary<string, string[]>();
            foreach (var culture in Cultures)
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                answers[culture] = ((List<string>)probe.GetMethod("Run")!.Invoke(null, null)!).ToArray();
            }
            return answers;
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
            context.Unload();
        }
    }

    /// <summary>The probe run under Bun, in each culture, over the modules the app's build wrote.</summary>
    private static Dictionary<string, string[]> TwinAnswers(FormulaTwin twin) =>
        Cultures.ToDictionary(culture => culture, culture => JsonSerializer.Deserialize<string[]>(
            twin.Run("run-" + culture, "import { FormulaProbe } from './out/FormulaProbe.js';\n",
                "console.log(JSON.stringify(FormulaProbe.run()));\n", culture))!);
}
