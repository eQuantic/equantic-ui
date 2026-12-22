using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The fixture's source (#989, task 1.14): <c>formulas.fixture.tsv</c> holds every function of the four tiers, every
/// operator, the coercions and each scenario's formula, and from it an unsaved workbook is written for Excel to calculate
/// once. Nothing here asks Excel: it holds that the table says what it must, that the engine reads every formula in it,
/// and that the workbook carries the inputs and the formulas and no value.
/// </summary>
public class FormulaFixtureSourceTests
{
    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    private static readonly FormulaFixtureTable Table = FormulaFixtureTable.Load();

    /// <summary>The formulas the spec's scenarios write (the grammar, the values and the catalogue requirements), each of
    /// which the fixture holds exactly, so Excel has computed what the scenarios say it computes.</summary>
    private static readonly string[] ScenarioFormulas =
    [
        // Precedence as Excel's.
        "=1+2*3", "=(1+2)*3", "=-2^2", "=2^3^2", "=0-2^2", "=2*50%", "=1+2&3",
        // Literals and anchors.
        "=\"say \"\"hi\"\"\"", "=TRUE", "=#N/A",
        // Coercion and errors.
        "=\"1\"+1", "=\"x\"+1", "=TRUE+1", "=1/0", "=SQRT(-1)", "=NA()", "=1+#DIV/0!",
        // Comparison across kinds.
        "=\"A\"=\"a\"", "=\"a\"<\"B\"", "=1<\"a\"", "=\"a\"<FALSE", "=FALSE<TRUE",
        // Dates.
        "=DATE(2024,1,31)", "=DATE(2024,1,31)+1", "=DATE(2024,3,1)-DATE(2024,1,31)",
        // Math as Excel rounds, aggregates, logic and text.
        "=ROUND(2.5,0)", "=ROUND(-2.5,0)", "=ROUND(2.675,2)", "=ROUND(1.005,2)", "=MOD(-3,2)", "=INT(-2.5)", "=TRUNC(-2.5)",
        "=SUM(C{row}:E{row})", "=COUNT(C{row}:E{row})", "=COUNTA(C{row}:E{row})", "=SUM(1,\"2\",TRUE)", "=AVERAGE(C{row}:E{row})",
        "=IF(FALSE,1)", "=IFERROR(1/0,\"none\")", "=LEN(\"héllo\")", "=MID(\"Excel\",2,3)", "=TRIM(\"  a   b \")", "=CONCAT(\"a\",1,TRUE)",
    ];

    [Fact]
    public void TheTable_HoldsEveryFunctionOfTierOne()
    {
        var called = Table.Cases.SelectMany(fixture => Calls(FormulaTestSupport.Parse(fixture.WrittenFormula))).Select(name => name.ToUpperInvariant()).ToHashSet();

        foreach (var function in FormulaCatalog.Standard.Functions)
            called.Should().Contain(function.Name, "a function of the catalogue the fixture never calls is pinned against nothing");
    }

    /// <summary>The functions of tiers 2 to 4 (design decision 7 of <c>a-sheet-calculates-its-formulas</c>), written before
    /// any of them is, so that Excel computes their rows first (task 1.1 of <c>the-catalogue-grows-and-speaks-the-culture</c>).
    /// Each tier's functions join the catalogue as they are written, and <see cref="TheTable_HoldsEveryFunctionOfTierOne"/>
    /// reads them from it; this list holds the rows in the meantime.</summary>
    internal static readonly string[] LaterTiers =
    [
        "SUMIF", "SUMIFS", "COUNTIF", "COUNTIFS", "AVERAGEIF", "AVERAGEIFS", "MAXIFS", "MINIFS", "MEDIAN", "MODE.SNGL", "STDEV.S", "STDEV.P",
        "VAR.S", "VAR.P", "LARGE", "SMALL", "RANK.EQ", "SUMPRODUCT", "IFS", "SWITCH", "XOR", "FIND", "SEARCH", "SUBSTITUTE", "REPLACE", "REPT",
        "EXACT", "VALUE", "TEXTJOIN", "PROPER", "CEILING.MATH", "FLOOR.MATH", "EXP", "LN", "LOG", "LOG10", "RAND", "RANDBETWEEN",
        "DATE", "TIME", "YEAR", "MONTH", "DAY", "HOUR", "MINUTE", "SECOND", "TODAY", "NOW", "WEEKDAY", "WEEKNUM", "EDATE", "EOMONTH", "DATEDIF",
        "DAYS", "NETWORKDAYS", "WORKDAY", "DATEVALUE", "TIMEVALUE",
        "VLOOKUP", "HLOOKUP", "XLOOKUP", "MATCH", "XMATCH", "INDEX", "CHOOSE", "ROW", "COLUMN", "ROWS", "COLUMNS", "OFFSET", "INDIRECT",
    ];

    [Fact]
    public void TheTable_HoldsEveryFunctionOfTiersTwoToFour_AndEachOneManyTimes()
    {
        LaterTiers.Should().HaveCount(38 + 20 + 13).And.OnlyHaveUniqueItems();
        var calls = Table.Cases.SelectMany(fixture => Calls(FormulaTestSupport.Parse(fixture.WrittenFormula))).Select(name => name.ToUpperInvariant())
            .GroupBy(name => name).ToDictionary(group => group.Key, group => group.Count());

        foreach (var function in LaterTiers)
            calls.GetValueOrDefault(function).Should().BeGreaterThanOrEqualTo(8, function + " is a function whose rows hold its cases and the edges Excel decides");
    }

    [Fact]
    public void ARowMark_IsTheCasesRow_OrARowBelowOrAboveIt()
    {
        var fixture = new FormulaFixtureCase("x", "=SUM(C{row}:D{row+2},C{row-1})", [FormulaFixtureInput.Read("=C{row+1}")], "", 10);

        fixture.WrittenFormula.Should().Be("=SUM(C10:D12,C9)");
        fixture.WrittenInput(0).Should().Be("=C11");
    }

    [Fact]
    public void AFormulaBetweenBraces_IsAnArrayOne_WrittenWithoutThem()
    {
        var fixture = FormulaFixtureTable.Read(["x\t{=SUM((C{row}:E{row}=\"a\")*F{row}:H{row})}\t\t"]).Cases.Single() with { Row = 10 };

        fixture.IsArray.Should().BeTrue();
        fixture.WrittenFormula.Should().Be("=SUM((C10:E10=\"a\")*F10:H10)");
        new FormulaFixtureCase("x", "=C{row}", [], "", 10).IsArray.Should().BeFalse("a row mark opens with a brace too");
        FluentActions.Invoking(() => FormulaFixtureTable.Read(["x\t{=SUM(C{row})\t\t"])).Should().Throw<FormatException>("a brace that is not closed is no array formula");
    }

    [Fact]
    public void ATableRow_IsACaseOfItsOwn_NamedAfterTheCaseThatReadsItAndFollowingItInOrder()
    {
        // A formula that names a row below its own reads the inputs of the cases after it (the fixture's header says so).
        // Those are the table's rows: `<id>.r2`, `<id>.r3`, one after the other right behind their head, and no case that
        // reads a row below it names one the file does not have.
        var cases = Table.Cases.ToList();
        var rows = new System.Text.RegularExpressions.Regex(@"^(?<head>.+)\.r(?<number>\d+)$");
        for (var index = 0; index < cases.Count; index++)
        {
            var match = rows.Match(cases[index].Id);
            if (!match.Success) continue;
            var head = match.Groups["head"].Value;
            var number = int.Parse(match.Groups["number"].Value, CultureInfo.InvariantCulture);
            cases[index - 1].Id.Should().Be(number == 2 ? head : head + ".r" + (number - 1), cases[index].Id + " follows the row it continues");
        }

        var below = new System.Text.RegularExpressions.Regex(@"\{row\+(\d+)\}");
        foreach (var (fixture, index) in cases.Select((fixture, index) => (fixture, index)))
            foreach (var reach in below.Matches(fixture.Formula + "|" + string.Join("|", fixture.Inputs.Select(input => input.Text))).Select(mark => int.Parse(mark.Groups[1].Value, CultureInfo.InvariantCulture)))
                index.Should().BeLessThan(cases.Count - reach, fixture.Id + " names a row below it that the file does not have");
    }

    [Fact]
    public void TheTable_HoldsEveryOperator_AndSignAndPercent()
    {
        var seen = new HashSet<FormulaOperator>();
        var percent = false;
        foreach (var fixture in Table.Cases)
            Walk(FormulaTestSupport.Parse(fixture.WrittenFormula), node =>
            {
                if (node is FormulaBinary binary) seen.Add(binary.Operator);
                if (node is FormulaUnary unary) seen.Add(unary.Sign);
                if (node is FormulaPercent) percent = true;
            });

        foreach (var op in Enum.GetValues<FormulaOperator>()) seen.Should().Contain(op, op + " is an operator no case uses");
        percent.Should().BeTrue();
    }

    [Fact]
    public void TheTable_HoldsEachScenarioFormula_AsTheSpecWritesIt()
    {
        var held = Table.Cases.Select(fixture => fixture.Formula).ToHashSet();

        foreach (var formula in ScenarioFormulas) held.Should().Contain(formula);
    }

    [Fact]
    public void TheTable_IsWellFormed_EveryFormulaReadByTheEngine_EveryIdOnce()
    {
        Table.Cases.Select(fixture => fixture.Id).Should().OnlyHaveUniqueItems();
        Table.Cases.Should().HaveCountGreaterThan(300);
        Table.Cases.Max(fixture => fixture.Row).Should().BeLessThan(10_000, "the sheet the engine's tests write them into holds each case on its row");
        foreach (var fixture in Table.Cases)
        {
            var read = new FormulaParser(fixture.WrittenFormula, FormulaDialect.Excel).Parse();
            read.Problem.Should().Be(SheetEntryProblem.None, fixture.Id + ": " + fixture.WrittenFormula);
            fixture.Inputs.Count.Should().BeLessThan(10, fixture.Id);
            foreach (var input in fixture.Inputs.Select((input, index) => (input, index)).Where(pair => pair.input.Kind == FormulaFixtureInputKind.Formula).Select(pair => fixture.WrittenInput(pair.index)))
                new FormulaParser(input, FormulaDialect.Excel).Parse().Problem.Should().Be(SheetEntryProblem.None, fixture.Id + ": " + input);
        }
    }

    [Fact]
    public void ALineThatIsNoCase_IsRefusedWithItsNumber()
    {
        var short_ = () => FormulaFixtureTable.Read(["# a comment", "", "id\t=1+1\t"]);
        var noEquals = () => FormulaFixtureTable.Read(["id\t1+1\t\t"]);

        short_.Should().Throw<FormatException>().WithMessage("Line 3*four columns*");
        noEquals.Should().Throw<FormatException>().WithMessage("Line 1*starts with =*");
    }

    [Fact]
    public void AnInput_IsReadAsItsHeaderSays()
    {
        FormulaFixtureInput.Read("").Kind.Should().Be(FormulaFixtureInputKind.Empty);
        FormulaFixtureInput.Read("1E+30").Should().Be(new FormulaFixtureInput(FormulaFixtureInputKind.Number, "1E+30", 1e30));
        FormulaFixtureInput.Read("TRUE").Number.Should().Be(1);
        FormulaFixtureInput.Read("#N/A").Kind.Should().Be(FormulaFixtureInputKind.Error);
        FormulaFixtureInput.Read("t:1").Should().Be(new FormulaFixtureInput(FormulaFixtureInputKind.Text, "1", 0));
        FormulaFixtureInput.Read("word").Kind.Should().Be(FormulaFixtureInputKind.Text);
        FormulaFixtureInput.Read("=C{row}").Kind.Should().Be(FormulaFixtureInputKind.Formula);
        FormulaFixtureInput.Read("d:2024-01-31").Number.Should().Be(45322);
        FormulaFixtureInput.Read("d:2024-01-31T12:00").Number.Should().Be(45322.5);
        FormulaFixtureInput.Read("d:2024-01-31T12:00").HasTime.Should().BeTrue();
    }

    [Theory]
    [InlineData(1, "A")]
    [InlineData(3, "C")]
    [InlineData(26, "Z")]
    [InlineData(27, "AA")]
    [InlineData(702, "ZZ")]
    [InlineData(703, "AAA")]
    public void AColumn_IsNamedByLetters(int column, string name) => FormulaFixtureSource.ColumnName(column).Should().Be(name);

    [Theory]
    [InlineData("=SUM(1,2)", "SUM(1,2)")]
    [InlineData("=CONCAT(\"a\",1)", "_xlfn.CONCAT(\"a\",1)")]
    [InlineData("=IFNA(NA(),\"x\")", "_xlfn.IFNA(NA(),\"x\")")]
    [InlineData("=IFERROR(CONCAT(C2),\"CONCAT(\")", "IFERROR(_xlfn.CONCAT(C2),\"CONCAT(\")")]
    [InlineData("=1+IFNA(C2,0)", "1+_xlfn.IFNA(C2,0)")]
    [InlineData("=CONCATENATE(C2)", "CONCATENATE(C2)")]
    [InlineData("=RANK.EQ(C2,C2:E2,1)", "_xlfn.RANK.EQ(C2,C2:E2,1)")]
    [InlineData("=STDEV.S(C2:E2)+VAR.P(C2:E2)", "_xlfn.STDEV.S(C2:E2)+_xlfn.VAR.P(C2:E2)")]
    [InlineData("=CEILING.MATH(-6.3,2,1)", "_xlfn.CEILING.MATH(-6.3,2,1)")]
    [InlineData("=IFS(C2>1,\"a\",TRUE,\"b\")", "_xlfn.IFS(C2>1,\"a\",TRUE,\"b\")")]
    [InlineData("=XLOOKUP(\"b\",C2:E2,F2:H2,\"none\",0,-1)", "_xlfn.XLOOKUP(\"b\",C2:E2,F2:H2,\"none\",0,-1)")]
    [InlineData("=DAYS(C2,D2)+DATEDIF(C2,D2,\"D\")", "_xlfn.DAYS(C2,D2)+DATEDIF(C2,D2,\"D\")")]
    [InlineData("=SUMIFS(C2:E2,C2:E2,\">1\")+COUNTIFS(C2:E2,1)+AVERAGEIFS(C2:E2,C2:E2,1)+RANDBETWEEN(1,2)", "SUMIFS(C2:E2,C2:E2,\">1\")+COUNTIFS(C2:E2,1)+AVERAGEIFS(C2:E2,C2:E2,1)+RANDBETWEEN(1,2)")]
    [InlineData("=INDEX(C2:E2,1,1)&TEXTJOIN(\"STDEV.S(\",TRUE,C2)", "INDEX(C2:E2,1,1)&_xlfn.TEXTJOIN(\"STDEV.S(\",TRUE,C2)")]
    [InlineData("=#N/A", "#N/A")]
    [InlineData("=C$2+$C2", "C$2+$C2")]
    public void AFutureFunction_IsStoredUnderItsPrefix_AndNothingElseIs(string formula, string stored) =>
        FormulaFixtureSource.Stored(formula).Should().Be(stored);

    [Fact]
    public void TheWorkbook_HoldsTheInputsAndTheFormulas_AndNoValueOfAFormula()
    {
        using var file = new MemoryStream();
        new FormulaFixtureSource(Table).Write(file);

        using var archive = new ZipArchive(new MemoryStream(file.ToArray()), ZipArchiveMode.Read);
        archive.Entries.Select(entry => entry.FullName).Should().BeEquivalentTo(
            ["[Content_Types].xml", "_rels/.rels", "xl/workbook.xml", "xl/_rels/workbook.xml.rels", "xl/styles.xml", "xl/worksheets/sheet1.xml", "xl/worksheets/sheet2.xml"]);
        foreach (var entry in archive.Entries) XDocument.Load(entry.Open()).Root.Should().NotBeNull(entry.FullName + " is well formed");

        var workbook = XDocument.Load(archive.GetEntry("xl/workbook.xml")!.Open());
        workbook.Descendants(Main + "sheet").Select(sheet => (string?)sheet.Attribute("name")).Should().Equal("Cases", "Read me");
        ((string?)workbook.Descendants(Main + "calcPr").Single().Attribute("fullCalcOnLoad")).Should().Be("1");

        var cells = XDocument.Load(archive.GetEntry("xl/worksheets/sheet1.xml")!.Open()).Descendants(Main + "c").ToDictionary(cell => (string)cell.Attribute("r")!);
        var formulas = cells.Values.Where(cell => cell.Element(Main + "f") is not null).ToList();
        formulas.Should().NotBeEmpty();
        formulas.Should().OnlyContain(cell => cell.Element(Main + "v") == null, "an unsaved workbook holds no cached value");

        foreach (var fixture in Table.Cases)
        {
            ((string?)cells["A" + fixture.Row]?.Descendants(Main + "t").Single()).Should().Be(fixture.Id);
            cells["B" + fixture.Row].Element(Main + "f")!.Value.Should().Be(FormulaFixtureSource.Stored(fixture.WrittenFormula));
            (cells["B" + fixture.Row].Element(Main + "f")!.Attribute("t")?.Value == "array").Should().Be(fixture.IsArray, fixture.Id);
            for (var i = 0; i < fixture.Inputs.Count; i++)
            {
                var input = fixture.Inputs[i];
                var reference = FormulaFixtureSource.ColumnName(3 + i) + fixture.Row;
                if (input.Kind == FormulaFixtureInputKind.Empty) cells.Should().NotContainKey(reference);
                else cells.Should().ContainKey(reference, fixture.Id);
            }
        }
    }

    [Fact]
    public void TheWorkbooksInputs_AreTypedAsExcelTypesACell()
    {
        var table = FormulaFixtureTable.Read(["typed\t=SUM(C{row}:J{row})\t1.5|TRUE|#N/A|t:7|word|d:2024-01-31|d:2024-01-31T12:00|=1/0\t"]);
        using var file = new MemoryStream();
        new FormulaFixtureSource(table).Write(file);

        using var archive = new ZipArchive(new MemoryStream(file.ToArray()), ZipArchiveMode.Read);
        var cells = XDocument.Load(archive.GetEntry("xl/worksheets/sheet1.xml")!.Open()).Descendants(Main + "c").ToDictionary(cell => (string)cell.Attribute("r")!);

        cells["C2"].Element(Main + "v")!.Value.Should().Be("1.5");
        cells["C2"].Attribute("t").Should().BeNull();
        cells["D2"].Attribute("t")!.Value.Should().Be("b");
        cells["D2"].Element(Main + "v")!.Value.Should().Be("1");
        cells["E2"].Attribute("t")!.Value.Should().Be("e");
        cells["E2"].Element(Main + "v")!.Value.Should().Be("#N/A");
        cells["F2"].Attribute("t")!.Value.Should().Be("inlineStr");
        cells["F2"].Descendants(Main + "t").Single().Value.Should().Be("7");
        cells["G2"].Descendants(Main + "t").Single().Value.Should().Be("word");
        cells["H2"].Attribute("s")!.Value.Should().Be("1");
        cells["H2"].Element(Main + "v")!.Value.Should().Be("45322");
        cells["I2"].Attribute("s")!.Value.Should().Be("2");
        cells["I2"].Element(Main + "v")!.Value.Should().Be("45322.5");
        cells["J2"].Element(Main + "f")!.Value.Should().Be("1/0");
        cells["J2"].Element(Main + "v").Should().BeNull();
    }

    [Fact]
    public void TheSameTable_WritesTheSameBytes()
    {
        byte[] Written()
        {
            using var file = new MemoryStream();
            new FormulaFixtureSource(Table).Write(file);
            return file.ToArray();
        }

        Written().Should().Equal(Written());
    }

    [Fact]
    public void EveryCase_IsEvaluatedByTheEngine_WithoutAnException()
    {
        // The engine reads each formula and answers a value: a case it throws on is a defect before it is a difference.
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        try
        {
            var document = new SheetDocument(rows: Table.Cases.Max(fixture => fixture.Row) + 20, cols: 26);
            var evaluator = new FormulaEvaluator(document, FormulaCatalog.Standard);
            var report = new List<string>();
            // Every input first: a table's rows are the cases after the one that reads them.
            foreach (var fixture in Table.Cases)
            {
                for (var i = 0; i < fixture.Inputs.Count; i++)
                {
                    var input = fixture.Inputs[i];
                    var cell = new CellRef(fixture.Row - 1, 2 + i);
                    switch (input.Kind)
                    {
                        case FormulaFixtureInputKind.Number: document.SetValue(cell, fixture.WrittenInput(i), SheetValue.FromNumber(input.Number)); break;
                        case FormulaFixtureInputKind.Text: document.SetValue(cell, fixture.WrittenInput(i), SheetValue.FromText(input.Text)); break;
                        case FormulaFixtureInputKind.Boolean: document.SetValue(cell, fixture.WrittenInput(i), SheetValue.FromBoolean(input.Number != 0)); break;
                        case FormulaFixtureInputKind.Error: document.SetValue(cell, fixture.WrittenInput(i), SheetValue.FromError(SheetValue.ErrorOf(input.Text))); break;
                        case FormulaFixtureInputKind.Date: document.SetValue(cell, fixture.WrittenInput(i), SheetValue.FromSerial(input.Number)); break;
                        case FormulaFixtureInputKind.Formula:
                            document.SetValue(cell, fixture.WrittenInput(i), evaluator.Evaluate(FormulaTestSupport.Parse(fixture.WrittenInput(i)), cell, FormulaTestSupport.Step()));
                            break;
                    }
                }
            }
            foreach (var fixture in Table.Cases)
            {
                var value = evaluator.Evaluate(FormulaTestSupport.Parse(fixture.WrittenFormula), new CellRef(fixture.Row - 1, 1), FormulaTestSupport.Step());
                report.Add(fixture.Id + "\t" + fixture.WrittenFormula + "\t" + value.Kind + "\t" + (value.Kind == SheetValueKind.Error ? SheetValue.CodeOf(value.Error) : value.Kind == SheetValueKind.Text ? value.Text : value.Number.ToString("R", CultureInfo.InvariantCulture)));
            }

            report.Should().HaveCount(Table.Cases.Count);
            var dump = Environment.GetEnvironmentVariable("EQ_DUMP_FORMULAS_FIXTURE");
            if (!string.IsNullOrEmpty(dump)) File.WriteAllLines(dump, report);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [SkippableFact]
    public void TheSourceWorkbook_IsWrittenWhereAskedFor()
    {
        // The unsaved source is generated, never committed: EQ_WRITE_FORMULAS_SOURCE names where it goes, and the file is
        // opened in Excel for the web and saved (task 1.15).
        var path = Environment.GetEnvironmentVariable("EQ_WRITE_FORMULAS_SOURCE");
        Skip.If(string.IsNullOrEmpty(path), "EQ_WRITE_FORMULAS_SOURCE names where formulas.source.xlsx is written.");

        using (var file = File.Create(path!)) new FormulaFixtureSource(Table).Write(file);

        new FileInfo(path!).Length.Should().BeGreaterThan(5_000);
    }

    private static IEnumerable<string> Calls(FormulaNode root)
    {
        var names = new List<string>();
        Walk(root, node =>
        {
            if (node is FormulaCall call) names.Add(call.Name);
        });
        return names;
    }

    /// <summary>Every node of a tree, each once, with no recursion: a tree can be thousands of terms deep.</summary>
    private static void Walk(FormulaNode root, Action<FormulaNode> visit)
    {
        var pending = new Stack<FormulaNode>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            var node = pending.Pop();
            visit(node);
            foreach (var child in node.Children) pending.Push(child);
        }
    }
}
