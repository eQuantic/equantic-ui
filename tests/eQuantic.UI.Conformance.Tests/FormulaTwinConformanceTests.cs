using System.Globalization;
using System.Text;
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

    /// <summary>What the twin holds in every culture, for every test that reads it: a twin is an app built whole.</summary>
    private static readonly Lazy<Dictionary<string, string[]>> InTheTwin = new(() =>
    {
        using var twin = Twin();
        return twin.TwinAnswers("FormulaProbe", Cultures);
    });

    private static FormulaTwin Twin() => new(Reach, ("FormulaProbe.cs", ProbeOf(FormulaFixtureTable.Load())));

    [SkippableFact]
    public void TheFixturesFormulas_HoldAndShowInTheTwin_WhatTheyHoldAndShowInDotNet()
    {
        var table = FormulaFixtureTable.Load();
        using var twin = Twin();
        var inTwin = InTheTwin.Value;
        var inDotNet = twin.DotNetAnswers("FormulaProbe", Cultures);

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
        var index = FormulaFixtureTable.Load().Cases.ToList().FindIndex(fixture => fixture.Id == id);

        foreach (var culture in Cultures)
            InTheTwin.Value[culture][index].Should().StartWith(startsWith, $"{id} in {culture}");
    }

    private static string Literal(string text) =>
        "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    private static string Number(double number) => number.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>The probe: an app's C# that loads every case's inputs into one sheet, as an app loads a workbook, and answers
    /// what each case's cell holds and shows. The cases are its data, so both targets read the same ones.</summary>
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
                    var document = new SheetDocument(Rows[Rows.Length - 1] + 20, 40);
                    document.Calculator = new FormulaCalculator();
                    for (var index = 0; index < Formulas.Length; index++) Load(document, index);
                    var answers = new List<string>();
                    for (var index = 0; index < Formulas.Length; index++) answers.Add(Answer(document, index));
                    return answers;
                }

                private static void Load(SheetDocument document, int index)
                {
                    var row = Rows[index];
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
                }

                private static string Answer(SheetDocument document, int index)
                {
                    var cell = new CellRef(Rows[index] - 1, 1);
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
}
