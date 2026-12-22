using System.Diagnostics;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The formula engine's recalculation (#989), over a real sheet: what a step recalculates is what follows the cells it
/// changed, each once and after what it reads, whatever the depth of the chain, a cycle holds 0 and is named until it is
/// broken, a range listens as an area, and a volatile function is calculated in every step. A function the tests add
/// (<c>PROBE</c>) records each time it is evaluated, which is how a test counts what the sheet computed.
/// </summary>
public class FormulaCalculatorTests(ITestOutputHelper output)
{
    private static CellRef At(string a1) => CellRef.ParseA1(a1)!.Value;

    private static SheetValue Number(double number) => SheetValue.FromNumber(number);

    /// <summary>A sheet with a formula calculator whose catalog holds the few functions the tests call, <c>PROBE(label,
    /// value)</c> that records its label and answers its value, and <c>TICK()</c>, which is volatile.</summary>
    private sealed class Sheet
    {
        public Sheet(int rows = 200, int cols = 26)
        {
            var catalog = new FormulaTestSupport().Catalog
                .With(new FormulaFunction("PROBE", [new FormulaParameter("label"), new FormulaParameter("value")], args =>
                {
                    Probes.Add(args.Text(0));
                    return args.Value(1);
                }))
                .With(new FormulaFunction("TICK", [], _ => Number(++Ticks), Volatile: true));
            Calculator = new FormulaCalculator(catalog);
            Document = new SheetDocument(rows, cols) { Calculator = Calculator };
        }

        public SheetDocument Document { get; }

        public FormulaCalculator Calculator { get; }

        public List<string> Probes { get; } = new();

        public int Ticks { get; private set; }

        public SheetValue this[string a1] => Document.GetValue(At(a1));

        public void Set(string a1, string input) => Document.SetCell(At(a1), input);
    }

    // ---- only what follows, once, in order --------------------------------------------------------

    [Fact]
    public void OnlyWhatFollows_IsEvaluated_EachOnce_AfterWhatItReads()
    {
        var sheet = new Sheet();
        sheet.Set("A1", "1");
        sheet.Set("C1", "=PROBE(\"C1\",B1+1)");
        sheet.Set("B1", "=PROBE(\"B1\",A1*2)");
        sheet.Set("D1", "=PROBE(\"D1\",5*5)");
        sheet.Probes.Clear();

        sheet.Set("A1", "3");

        sheet["B1"].Should().Be(Number(6));
        sheet["C1"].Should().Be(Number(7));
        sheet["D1"].Should().Be(Number(25));
        sheet.Probes.Should().Equal("B1", "C1");
    }

    [Fact]
    public void ACellThatReadsTheSameCellTwice_IsEvaluatedOnce()
    {
        var sheet = new Sheet();
        sheet.Set("A1", "1");
        sheet.Set("B1", "=PROBE(\"B1\",A1+A1+SUM(A1:A2))");
        sheet.Set("C1", "=PROBE(\"C1\",B1+B1)");
        sheet.Probes.Clear();

        sheet.Set("A1", "2");

        sheet.Probes.Should().Equal("B1", "C1");
        sheet["B1"].Should().Be(Number(6));
        sheet["C1"].Should().Be(Number(12));
    }

    [Fact]
    public void AStepThatWroteAThousandCells_EvaluatesWhatFollowsOnce()
    {
        var sheet = new Sheet(rows: 1000);
        sheet.Set("C1", "=PROBE(\"C1\",SUM(A1:A1000))");
        sheet.Probes.Clear();

        using (sheet.Document.BeginStep())
        {
            for (var row = 0; row < 1000; row++) sheet.Document.SetCell(new CellRef(row, 0), (row + 1).ToString());
        }

        sheet.Probes.Should().Equal("C1");
        sheet["C1"].Should().Be(Number(500_500));
    }

    [Fact]
    public void WhatFollows_IsEvaluatedAfterWhatItReads_InWhateverOrderItWasWritten()
    {
        var sheet = new Sheet();
        sheet.Set("A1", "1");
        sheet.Set("D1", "=PROBE(\"D1\",C1+B1)");
        sheet.Set("C1", "=PROBE(\"C1\",B1+1)");
        sheet.Set("B1", "=PROBE(\"B1\",A1*2)");
        sheet.Set("E1", "=PROBE(\"E1\",5)");
        sheet.Probes.Clear();

        sheet.Set("A1", "3");

        sheet.Probes.Should().Equal("B1", "C1", "D1");
        sheet["D1"].Should().Be(Number(13));
        sheet.Calculator.Circular.Should().BeEmpty();
    }

    [Fact]
    public void CellsOneStepWrote_AreEachEvaluatedOnce_AfterWhatTheyRead()
    {
        var sheet = new Sheet();
        sheet.Set("A1", "1");
        sheet.Probes.Clear();

        using (sheet.Document.BeginStep())
        {
            // The reader is written before what it reads, and one that reads nothing beside them.
            sheet.Set("C1", "=PROBE(\"C1\",B1+1)");
            sheet.Set("D1", "=PROBE(\"D1\",5)");
            sheet.Set("B1", "=PROBE(\"B1\",A1*2)");
        }

        sheet.Probes.Should().BeEquivalentTo(new[] { "D1", "B1", "C1" });
        sheet.Probes.IndexOf("B1").Should().BeLessThan(sheet.Probes.IndexOf("C1"));
        sheet["C1"].Should().Be(Number(3));
        sheet["D1"].Should().Be(Number(5));
    }

    [Fact]
    public void AFormulaReplacedByANumber_FollowsNothingAnymore()
    {
        var sheet = new Sheet();
        sheet.Set("A1", "1");
        sheet.Set("B1", "=PROBE(\"B1\",A1*2)");

        sheet.Set("B1", "7");
        sheet.Probes.Clear();
        sheet.Set("A1", "5");

        sheet.Probes.Should().BeEmpty("B1 holds a number: the calculator was told, and forgot what B1 read");
        sheet["B1"].Should().Be(Number(7));
    }

    [Fact]
    public void AFormulaRebound_FollowsWhatItReadsNow()
    {
        var sheet = new Sheet();
        sheet.Set("B1", "=PROBE(\"B1\",A1*2)");
        sheet.Set("B1", "=PROBE(\"B1\",C1*2)");
        sheet.Probes.Clear();

        sheet.Set("A1", "5");
        sheet.Probes.Should().BeEmpty();
        sheet.Set("C1", "5");

        sheet.Probes.Should().Equal("B1");
        sheet["B1"].Should().Be(Number(10));
    }

    [Fact]
    public void ALoadedValue_IsFollowed_AsOneThatWasComputed()
    {
        var sheet = new Sheet();
        sheet.Document.SetValue(At("B1"), "=A1*2", Number(10));
        sheet.Document.SetValue(At("A1"), "5", Number(5));
        sheet["B1"].Should().Be(Number(10), "an import's cached value is kept as it is");

        sheet.Set("A1", "6");

        sheet["B1"].Should().Be(Number(12));
    }

    [Fact]
    public void AnUndoneFormula_IsFollowedAgain()
    {
        var sheet = new SheetController(100, 10, new FormulaCalculator(new FormulaTestSupport().Catalog));
        sheet.SetCell(At("A1"), "1");
        sheet.SetCell(At("B1"), "=A1*2");
        sheet.SetCell(At("B1"), "7");
        sheet.Undo();
        sheet.Document.GetValue(At("B1")).Should().Be(Number(2));

        sheet.SetCell(At("A1"), "4");

        sheet.Document.GetValue(At("B1")).Should().Be(Number(8));
    }

    // ---- ranges listen as areas -------------------------------------------------------------------

    [Fact]
    public void ARange_ListensToEveryCellInsideIt_AndToNoneOutside()
    {
        var sheet = new Sheet();
        sheet.Set("C1", "=PROBE(\"C1\",SUM(A1:B3))");
        sheet.Probes.Clear();

        sheet.Set("B3", "4");
        sheet.Set("A4", "9");
        sheet.Set("C3", "9");

        sheet.Probes.Should().Equal("C1");
        sheet["C1"].Should().Be(Number(4));
    }

    [Fact]
    public void AFormulaInsideARange_IsEvaluatedBeforeTheFormulaThatReadsTheRange()
    {
        var sheet = new Sheet();
        sheet.Set("A1", "1");
        sheet.Set("B1", "=PROBE(\"B1\",SUM(A1:A3))");
        sheet.Set("A2", "=PROBE(\"A2\",A1*2)");
        sheet.Probes.Clear();

        sheet.Set("A1", "2");

        sheet.Probes.Should().Equal("A2", "B1");
        sheet["B1"].Should().Be(Number(6));
    }

    [Fact]
    public void AWholeColumn_AndAWideRange_Listen()
    {
        var sheet = new Sheet(rows: 100, cols: 200);
        sheet.Set("A1", "=PROBE(\"column\",SUM(B:B))");
        sheet.Set("A2", "=PROBE(\"wide\",SUM(C5:GA5))");
        sheet.Probes.Clear();

        sheet.Set("B90", "3");
        sheet.Set("FZ5", "4");
        sheet.Set("FZ6", "4");

        sheet.Probes.Should().Equal("column", "wide");
        sheet["A1"].Should().Be(Number(3));
        sheet["A2"].Should().Be(Number(4));
    }

    [Fact]
    public void ARangeLeft_StopsListening()
    {
        var sheet = new Sheet();
        sheet.Set("C1", "=PROBE(\"C1\",SUM(A1:B3))");
        sheet.Set("C1", "5");
        sheet.Probes.Clear();

        sheet.Set("A1", "1");

        sheet.Probes.Should().BeEmpty();
    }

    // ---- a chain of 100 000 cells -----------------------------------------------------------------

    [Fact]
    public void AChainOfAHundredThousandCells_IsRecalculatedWithNoRecursion()
    {
        const int Length = 100_000;
        var sheet = new Sheet(rows: Length + 1);
        var load = Stopwatch.StartNew();
        using (sheet.Document.BeginStep())
        {
            sheet.Set("A1", "1");
            for (var row = 2; row <= Length; row++) sheet.Document.SetCell(new CellRef(row - 1, 0), "=A" + (row - 1) + "+1");
        }
        load.Stop();
        sheet.Document.GetValue(new CellRef(Length - 1, 0)).Should().Be(Number(Length));

        var recalculation = Stopwatch.StartNew();
        sheet.Set("A1", "2");
        recalculation.Stop();

        sheet.Document.GetValue(new CellRef(Length - 1, 0)).Should().Be(Number(Length + 1));
        output.WriteLine($"100 000 cells: bound and computed {load.ElapsedMilliseconds} ms, head changed and recalculated {recalculation.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void AChainThroughCalls_FollowsItsHead()
    {
        var sheet = new Sheet(rows: 2000);
        sheet.Set("A1", "1");
        for (var row = 2; row <= 1000; row++) sheet.Document.SetCell(new CellRef(row - 1, 0), "=SUM(A" + (row - 1) + ")+1");

        sheet.Set("A1", "5");

        sheet.Document.GetValue(new CellRef(999, 0)).Should().Be(Number(1004));
    }

    // ---- cycles -----------------------------------------------------------------------------------

    [Fact]
    public void TwoCellsThatReadEachOther_HoldZero_AndAreNamed()
    {
        var sheet = new Sheet();
        sheet.Set("A1", "=B1+1");

        sheet.Set("B1", "=A1+1");

        sheet["A1"].Should().Be(Number(0));
        sheet["B1"].Should().Be(Number(0));
        sheet.Calculator.Circular.Should().Equal(At("A1"), At("B1"));
    }

    [Fact]
    public void ACellThatReadsItself_HoldsZero()
    {
        var sheet = new Sheet();

        sheet.Set("A1", "=A1+1");

        sheet["A1"].Should().Be(Number(0));
        sheet.Calculator.Circular.Should().Equal(At("A1"));
    }

    [Fact]
    public void TheCycleBroken_RecalculatesItsCells_AndClearsTheReport()
    {
        var sheet = new Sheet();
        sheet.Set("A1", "=B1+1");
        sheet.Set("B1", "=A1+1");

        sheet.Set("B1", "5");

        sheet["A1"].Should().Be(Number(6));
        sheet["B1"].Should().Be(Number(5));
        sheet.Calculator.Circular.Should().BeEmpty();
    }

    [Fact]
    public void ACycleBrokenByAnotherFormula_IsRecalculatedToo()
    {
        var sheet = new Sheet();
        sheet.Set("A1", "=B1+1");
        sheet.Set("B1", "=C1+1");
        sheet.Set("C1", "=A1+1");
        sheet.Calculator.Circular.Should().Equal(At("A1"), At("B1"), At("C1"));

        sheet.Set("C1", "=10+1");

        sheet["C1"].Should().Be(Number(11));
        sheet["B1"].Should().Be(Number(12));
        sheet["A1"].Should().Be(Number(13));
        sheet.Calculator.Circular.Should().BeEmpty();
    }

    [Fact]
    public void WhatFollowsACycle_IsCalculatedFromTheZeroItHolds_AndIsNotOnTheCycle()
    {
        var sheet = new Sheet();
        sheet.Set("D1", "=C1*10");
        sheet.Set("C1", "=A1+1");
        sheet.Set("A1", "=B1+1");

        sheet.Set("B1", "=A1+1");

        sheet["C1"].Should().Be(Number(1), "C1 reads the 0 that A1 holds");
        sheet["D1"].Should().Be(Number(10));
        sheet.Calculator.Circular.Should().Equal(At("A1"), At("B1"));
    }

    [Fact]
    public void TheReport_StaysWhileTheCycleDoes_ThroughStepsThatTouchOtherCells()
    {
        var sheet = new Sheet();
        sheet.Set("A1", "=B1+1");
        sheet.Set("B1", "=A1+1");

        sheet.Set("E5", "1");
        sheet.Set("F5", "=E5+1");

        sheet.Calculator.Circular.Should().Equal(At("A1"), At("B1"));
        sheet["A1"].Should().Be(Number(0));
    }

    [Fact]
    public void TwoCycles_AreBothNamed_AndOneBrokenLeavesTheOther()
    {
        var sheet = new Sheet();
        sheet.Set("A1", "=B1");
        sheet.Set("B1", "=A1");
        sheet.Set("D1", "=E1");
        sheet.Set("E1", "=D1");
        sheet.Calculator.Circular.Should().Equal(At("A1"), At("B1"), At("D1"), At("E1"));

        sheet.Set("E1", "2");

        sheet.Calculator.Circular.Should().Equal(At("A1"), At("B1"));
        sheet["D1"].Should().Be(Number(2));
    }

    [Fact]
    public void ARingOfFiftyThousandCells_IsFound_WithNoRecursion()
    {
        const int Length = 50_000;
        var sheet = new Sheet(rows: Length);
        using (sheet.Document.BeginStep())
        {
            for (var row = 0; row < Length; row++)
                sheet.Document.SetCell(new CellRef(row, 0), "=A" + (row + 2 > Length ? 1 : row + 2) + "+1");
        }

        sheet.Calculator.Circular.Should().HaveCount(Length);
        sheet.Document.GetValue(new CellRef(Length - 1, 0)).Should().Be(Number(0));
        sheet.Document.GetValue(new CellRef(0, 0)).Should().Be(Number(0));
    }

    // ---- volatile functions -----------------------------------------------------------------------

    [Fact]
    public void AVolatileFunction_IsCalculatedInEveryStep_WithWhatFollowsIt()
    {
        var sheet = new Sheet();
        sheet.Set("B1", "=TICK()");
        sheet.Set("C1", "=B1*100");
        sheet.Set("D1", "=PROBE(\"D1\",7)");
        var ticks = sheet.Ticks;
        sheet.Probes.Clear();

        sheet.Set("Z9", "unrelated");

        sheet.Ticks.Should().Be(ticks + 1, "the step calculated the volatile cell once");
        sheet["B1"].Should().Be(Number(sheet.Ticks));
        sheet["C1"].Should().Be(Number(sheet.Ticks * 100), "what reads a volatile cell follows it");
        sheet.Probes.Should().BeEmpty("a cell that is no volatile's and follows nothing changed is left alone");
    }

    [Fact]
    public void AVolatileFormulaReplaced_IsVolatileNoMore()
    {
        var sheet = new Sheet();
        sheet.Set("B1", "=TICK()");
        sheet.Set("B1", "=1+1");
        var ticks = sheet.Ticks;

        sheet.Set("Z9", "unrelated");

        sheet.Ticks.Should().Be(ticks);
    }

    // ---- what cannot be read ----------------------------------------------------------------------

    [Theory]
    [InlineData("=1+(2")]
    [InlineData("=XFE1")]
    [InlineData("=A1048577")]
    [InlineData("=NOSUCH(1)")]
    public void AnInputThatDoesNotCalculate_LoadedByAnApp_HoldsNameError(string input)
    {
        var sheet = new Sheet();

        sheet.Set("A1", input);

        sheet["A1"].Should().Be(SheetValue.FromError(SheetError.Name));
    }

    [Fact]
    public void AnInputThatIsNoFormula_IsReadAsAlways()
    {
        var sheet = new Sheet();

        sheet.Set("A1", "text");
        sheet.Set("A2", "12");

        sheet["A1"].Should().Be(SheetValue.FromText("text"));
        sheet["A2"].Should().Be(Number(12));
    }

    [Fact]
    public void ASheetWithoutACalculator_HoldsTheFormulaAsText_BesideOneThatCalculates()
    {
        var calculating = new Sheet();
        var plain = new SheetDocument();

        calculating.Set("A1", "=1+1");
        plain.SetCell(At("A1"), "=1+1");

        calculating["A1"].Should().Be(Number(2));
        plain.GetValue(At("A1")).Should().Be(SheetValue.FromText("=1+1"));
    }

    [Fact]
    public void ACalculatorServesOneSheet()
    {
        var sheet = new Sheet();

        var another = () => new SheetDocument { Calculator = sheet.Calculator };

        another.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ACalculatorSetLate_CalculatesWhatTheSheetHeld()
    {
        var document = new SheetDocument();
        document.SetCell(At("A1"), "1");
        document.SetCell(At("B1"), "=A1+1");
        document.GetValue(At("B1")).Should().Be(SheetValue.FromText("=A1+1"));

        document.Calculator = new FormulaCalculator(FormulaCatalog.Empty);

        document.GetValue(At("B1")).Should().Be(Number(2));
        document.SetCell(At("A1"), "5");
        document.GetValue(At("B1")).Should().Be(Number(6));
    }

    [Fact]
    public void TheDefaultCatalog_IsTheStandardOne()
    {
        var calculator = new FormulaCalculator();
        var document = new SheetDocument { Calculator = calculator };

        document.SetCell(At("A1"), "=1+1");

        document.GetValue(At("A1")).Should().Be(Number(2));
    }

    [Fact]
    public void TheFillHandleOverFormulas_CopiesThem_NeverASeriesOfTheirResults()
    {
        // A formula is copied, never continued as a series: continuing the line's results, 2 and 4, as a series would
        // replace the formulas with 6 and 8. These read no cell, so the copy is the same text (FormulaStructureTests
        // holds the ones whose references move).
        var sheet = new SheetController(100, 10, new FormulaCalculator(new FormulaTestSupport().Catalog));
        sheet.Document.SetCell(At("B2"), "=1+1");
        sheet.Document.SetCell(At("B3"), "=2+2");
        sheet.Selection = new SheetRange(At("B2"), At("B3"));
        sheet.BeginFill();
        sheet.UpdateFill(At("B5"));
        sheet.CommitFill().Should().BeTrue();

        sheet.Document.GetCell(At("B4")).Should().Be("=1+1");
        sheet.Document.GetCell(At("B5")).Should().Be("=2+2");
        sheet.Document.GetValue(At("B5")).Should().Be(Number(4));
    }

    // ---- what a review of the first pull request found ------------------------------------------------

    [Fact]
    public void ACycleReachedAgain_IsNamedOnce()
    {
        var sheet = new Sheet();
        sheet.Set("A1", "=B1+1");
        sheet.Set("B1", "=A1+1");

        // Each of these steps reaches the cycle it already knows: the same two cells, never twice each.
        sheet.Set("B1", "=A1+2");
        sheet.Set("A1", "=B1+3");
        sheet.Set("C1", "=A1");

        sheet.Calculator.Circular.Should().Equal(At("A1"), At("B1"));
    }

    [Fact]
    public void AnAppsFunctionThatThrows_AnswersValue_AndTheStepGoesOn()
    {
        var catalog = new FormulaTestSupport().Catalog
            .With(new FormulaFunction("BOOM", [new FormulaParameter("text")], args => SheetValue.FromNumber(int.Parse(args.Text(0)))));
        var controller = new SheetController(rows: 20, cols: 5, calculator: new FormulaCalculator(catalog));
        controller.SetCell(At("A1"), "2");
        controller.SetCell(At("B1"), "=A1*10");

        // An app's function that fails answers #VALUE!, as Excel's own functions and a failing user-defined one do, and
        // what follows the cell is still computed in the same step.
        controller.SetCell(At("A1"), "=BOOM(\"a\")");

        controller.Document.GetValue(At("A1")).Should().Be(SheetValue.FromError(SheetError.Value));
        controller.Document.GetValue(At("B1")).Should().Be(SheetValue.FromError(SheetError.Value));
        controller.Undo().Should().BeTrue("the edit was recorded, so it can be undone");
        controller.Document.GetValue(At("A1")).Should().Be(Number(2));
        controller.Document.GetValue(At("B1")).Should().Be(Number(20));
    }

    [Fact]
    public void AFunctionNamedLikeACell_IsCalled_WhenAParenthesisFollowsIt()
    {
        var catalog = new FormulaTestSupport().Catalog
            .With(new FormulaFunction("TAX2026", [new FormulaParameter("amount")], args => SheetValue.FromNumber(args.Number(0) * 0.23)));
        var document = new SheetDocument(rows: 20, cols: 5) { Calculator = new FormulaCalculator(catalog) };
        document.SetCell(At("A1"), "100");

        // TAX2026 and LOG10 are cells of Excel's grid too; directly before a parenthesis they are names, as Excel reads them.
        document.SetCell(At("B1"), "=TAX2026(A1)");
        document.SetCell(At("C1"), "=LOG10(100)");
        document.SetCell(At("D1"), "=A1+TAX2026(A1)");

        document.GetValue(At("B1")).Should().Be(Number(23));
        document.GetValue(At("C1")).Should().Be(SheetValue.FromError(SheetError.Name), "LOG10 is not in tier 1 yet");
        document.GetValue(At("D1")).Should().Be(Number(123));
    }

    [Fact]
    public void TheReadersWordsChanged_RecalculateTheFormulasThatUseThem()
    {
        // A sheet seeded before its component built is computed with the default words; the component then hands the
        // app's, and a formula whose result is written in those words follows them, as Excel's does on a change of locale.
        var sheet = new Sheet();
        sheet.Set("A1", "=TRUE&\"\"");
        sheet.Set("B1", "=AND(\"VERDADEIRO\")");
        sheet.Set("C1", "=LEN(A1)");
        sheet["A1"].Should().Be(SheetValue.FromText("TRUE"));

        sheet.Document.Reader = new SheetValueReader("VERDADEIRO", "FALSO");

        sheet["A1"].Should().Be(SheetValue.FromText("VERDADEIRO"));
        sheet["B1"].Should().Be(SheetValue.FromBoolean(true));
        sheet["C1"].Should().Be(Number(10));
    }
}
