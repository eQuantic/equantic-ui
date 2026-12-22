using System.Globalization;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The engine's answers held to Excel's own (#989, "The results agree with Excel's"): every case of the fixture, computed
/// in .NET over the same inputs, holds the value Excel computed for it and cached in the workbook it saved
/// (<see cref="FormulaExcelWorkbook"/>). The twin is held to .NET by <c>FormulaTwinConformanceTests</c>, so Excel's answer
/// reaches both targets.
/// <para>
/// What does not agree yet is listed in <c>tests/Fixtures/formulas.differences.txt</c>, a case's id and the reason, and the
/// list may only shrink: a case that differs and is not listed fails, and so does a listed case that agrees now. The
/// regenerator (<c>EQ_UPDATE_FORMULA_DIFFERENCES=1</c>) exists for a removal: it drops the cases that agree and keeps every
/// reason, and never writes the line that would excuse a new difference.
/// </para>
/// </summary>
public class FormulaExcelAgreementTests(ITestOutputHelper output)
{
    private const string Variable = "EQ_UPDATE_FORMULA_DIFFERENCES";

    private static string DifferencesPath => Path.Combine(Path.GetDirectoryName(FormulaExcelWorkbook.Path)!, "formulas.differences.txt");

    [Fact]
    public void TheWorkbook_WasSavedByExcel_AndHoldsTheFixturesCases()
    {
        var table = FormulaFixtureTable.Load();
        var workbook = FormulaExcelWorkbook.Load();

        workbook.Application.Should().StartWith("Microsoft Excel", "the fixture holds the values Excel computed, and only Excel writes them");
        foreach (var fixture in table.Cases)
        {
            workbook.Rows.Should().ContainKey(fixture.Row,
                $"case {fixture.Id} has a row in the saved workbook: a case added to the table is saved by Excel again");
            workbook.Rows[fixture.Row].Id.Should().Be(fixture.Id,
                "the saved workbook holds the table's cases on the table's rows: write the source again and have Excel save it");
        }
    }

    [Fact]
    public void EveryFormula_IsStoredAsExcelStoredIt()
    {
        // The workbook keeps each formula as Excel wrote it back: its own form of every number, a unary plus dropped. What
        // our calculator stores for the case's formula is that text, so a case edited in the table without Excel saving the
        // workbook again fails here, before its answer is compared with one Excel computed for another formula.
        var table = FormulaFixtureTable.Load();
        var workbook = FormulaExcelWorkbook.Load();
        var before = CultureInfo.CurrentCulture;
        var otherwise = new List<string>();
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            var calculator = new FormulaCalculator();
            foreach (var fixture in table.Cases)
            {
                var stored = WholeLines(calculator.Store(fixture.WrittenFormula).Input);
                // A function newer than Excel 2007 carries _xlfn. in the file (=_xlfn.IFNA), which no one types or sees.
                var excels = "=" + workbook.Rows[fixture.Row].Formula.Replace("_xlfn.", "");
                if (stored != excels) otherwise.Add($"{fixture.Id}: ours {stored}, Excel's {excels}");
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }

        otherwise.Should().BeEmpty("the calculator stores a formula as Excel stores it; a case changed in the table is saved by Excel again");
    }

    /// <summary>A range of every row or of every column of Excel's sheet, which Excel writes <c>C:C</c> and <c>1:1</c>
    /// whichever way it was typed: a sheet of the engine's has the rows its document gives it, so a range typed with Excel's
    /// last row stays as it was typed.</summary>
    private static string WholeLines(string formula) => formula.Replace("C1:C1048576", "C:C").Replace("A1:XFD1", "1:1");

    [Fact]
    public void EveryCase_HoldsWhatExcelComputed_ButTheKnownDifferences()
    {
        var table = FormulaFixtureTable.Load();
        var workbook = FormulaExcelWorkbook.Load();
        var known = Known();

        var differences = new Dictionary<string, string>();
        var before = CultureInfo.CurrentCulture;
        try
        {
            // The culture Excel computed in.
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            var document = Loaded(table);
            foreach (var fixture in table.Cases)
            {
                var ours = Answer(document, fixture);
                var excel = workbook.Rows[fixture.Row].Value;
                if (!Agree(ours, excel))
                    differences[fixture.Id] = $"{fixture.WrittenFormula}: ours {Describe(ours)}, Excel's {Describe(excel)}";
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }

        output.WriteLine($"{table.Cases.Count} cases: {table.Cases.Count - differences.Count} agree with Excel, {differences.Count} differ");
        foreach (var (id, difference) in differences) output.WriteLine($"  {id}  {difference}");

        var agreeing = known.Keys.Where(id => !differences.ContainsKey(id)).ToList();
        if (Environment.GetEnvironmentVariable(Variable) == "1" && agreeing.Count > 0)
        {
            foreach (var id in agreeing) known.Remove(id);
            File.WriteAllLines(DifferencesPath, Header.Concat(known.Select(entry => entry.Key + "\t" + entry.Value)));
            agreeing.Clear();
        }

        differences.Keys.Where(id => !known.ContainsKey(id)).Select(id => id + "  " + differences[id]).Should().BeEmpty(
            "every case holds what Excel computed, or is listed with its reason in formulas.differences.txt");
        agreeing.Should().BeEmpty($"a listed case that agrees with Excel now leaves the list: run this test with {Variable}=1");
    }

    private static readonly string[] Header =
    [
        "# The fixture's cases whose value is not yet Excel's (#989), each with its id and the reason, one to a line.",
        "# This list may only shrink: FormulaExcelAgreementTests fails on a difference that is not here and on a line",
        "# whose case agrees now. EQ_UPDATE_FORMULA_DIFFERENCES=1 removes those; a new line is written by hand, with its reason.",
    ];

    private static Dictionary<string, string> Known()
    {
        var known = new Dictionary<string, string>();
        if (!File.Exists(DifferencesPath)) return known;
        foreach (var line in File.ReadAllLines(DifferencesPath))
        {
            if (line.Length == 0 || line.StartsWith('#')) continue;
            var tab = line.IndexOf('\t');
            known[tab < 0 ? line : line[..tab]] = tab < 0 ? "" : line[(tab + 1)..];
        }
        return known;
    }

    /// <summary>The workbook's inputs, loaded once into one sheet: each case's from column C on, on the case's own row. A case
    /// reads its own row, and a table's formula reads the rows after it, which are the inputs of the cases that follow.</summary>
    private static SheetDocument Loaded(FormulaFixtureTable table)
    {
        var document = new SheetDocument(table.Cases.Max(fixture => fixture.Row) + 20, 40) { Calculator = new FormulaCalculator() };
        foreach (var fixture in table.Cases)
        {
            for (var index = 0; index < fixture.Inputs.Count; index++)
            {
                var input = fixture.Inputs[index];
                var at = new CellRef(fixture.Row - 1, 2 + index);
                var written = fixture.WrittenInput(index);
                switch (input.Kind)
                {
                    case FormulaFixtureInputKind.Number: document.SetValue(at, written, SheetValue.FromNumber(input.Number)); break;
                    case FormulaFixtureInputKind.Boolean: document.SetValue(at, written, SheetValue.FromBoolean(input.Number != 0)); break;
                    case FormulaFixtureInputKind.Error: document.SetValue(at, written, SheetValue.FromError(SheetValue.ErrorOf(written))); break;
                    case FormulaFixtureInputKind.Date: document.SetValue(at, written, SheetValue.FromSerial(input.Number)); break;
                    case FormulaFixtureInputKind.Text: document.SetValue(at, written, SheetValue.FromText(written)); break;
                    case FormulaFixtureInputKind.Formula: document.SetCell(at, written); break;
                }
            }
        }
        return document;
    }

    /// <summary>The case computed as the workbook holds it: its formula in column B, on the case's own row of the loaded sheet.</summary>
    private static SheetValue Answer(SheetDocument document, FormulaFixtureCase fixture)
    {
        var cell = new CellRef(fixture.Row - 1, 1);
        document.SetCell(cell, fixture.WrittenFormula);
        return document.GetValue(cell);
    }

    /// <summary>Whether a value is the one Excel cached. A date is a number to Excel, which keeps no kind for it.</summary>
    private static bool Agree(SheetValue ours, SheetValue excel)
    {
        var number = ours.Kind is SheetValueKind.Number or SheetValueKind.Date;
        return excel.Kind switch
        {
            SheetValueKind.Number => number && ours.Number.Equals(excel.Number),
            SheetValueKind.Text => ours.Kind == SheetValueKind.Text && ours.Text == excel.Text,
            SheetValueKind.Boolean => ours.Kind == SheetValueKind.Boolean && ours.Number.Equals(excel.Number),
            SheetValueKind.Error => ours.Kind == SheetValueKind.Error && ours.Error == excel.Error,
            _ => ours.Kind == SheetValueKind.Empty,
        };
    }

    private static string Describe(SheetValue value) => value.Kind switch
    {
        SheetValueKind.Number or SheetValueKind.Date => value.Number.ToString("R", CultureInfo.InvariantCulture),
        SheetValueKind.Text => "\"" + value.Text + "\"",
        SheetValueKind.Boolean => value.Number != 0 ? "TRUE" : "FALSE",
        SheetValueKind.Error => value.Error.ToString(),
        _ => value.Kind.ToString(),
    };
}
