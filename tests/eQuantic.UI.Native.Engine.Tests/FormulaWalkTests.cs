using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What a step does with a cell no written edge orders (#2212): one that reads through a reference it computes waits for
/// the cells the step still owes a value, a cycle through such a reference is found and broken like any other, and a
/// formula whose value depends on where it stands is computed again when a step moves it. The functions are the tests' own:
/// <c>AT(text)</c> answers the cells a text names, <c>BESIDE(reference, rows, cols, height)</c> the cells beside a
/// reference, <c>HERE()</c> its own row, and <c>PROBE</c> records each evaluation.
/// </summary>
public class FormulaWalkTests
{
    private static CellRef At(string a1) => CellRef.ParseA1(a1)!.Value;

    private static SheetValue Number(double number) => SheetValue.FromNumber(number);

    private sealed class Sheet
    {
        public Sheet()
        {
            var catalog = FormulaCatalog.Standard
                .With(new FormulaFunction("PROBE", [new FormulaParameter("label"), new FormulaParameter("value")], args =>
                {
                    Probes.Add(args.Text(0));
                    return args.Argument(1);
                }))
                .With(new FormulaFunction("AT", [new FormulaParameter("text")], args =>
                {
                    var ends = args.Text(0).Split(':');
                    return CellRef.ParseA1(ends[0]) is { } first && CellRef.ParseA1(ends[^1]) is { } last
                        ? FormulaOperand.FromReference(new SheetRange(first, last))
                        : SheetValue.FromError(SheetError.Reference);
                }, Volatile: true))
                .With(new FormulaFunction("BESIDE",
                [
                    new FormulaParameter("reference", Reading: FormulaReading.Reference), new FormulaParameter("rows"),
                    new FormulaParameter("cols"), new FormulaParameter("height", Optional: true),
                ], args =>
                {
                    var from = args.Reference(0)!.Value.TopLeft;
                    var first = new CellRef(from.Row + args.Integer(1), from.Col + args.Integer(2));
                    var height = args.IsMissing(3) ? 1 : args.Integer(3);
                    return FormulaOperand.FromReference(new SheetRange(first, new CellRef(first.Row + height - 1, first.Col)));
                }, Volatile: true))
                .With(new FormulaFunction("HERE", [], args => Number(args.Cell.Row + 1)) { Placed = true });
            Controller = new SheetController(200, 26, new FormulaCalculator(catalog));
        }

        public SheetController Controller { get; }

        public SheetDocument Document => Controller.Document;

        public List<string> Probes { get; } = new();

        public IReadOnlyList<CellRef> Circular => Document.Calculator!.Circular;

        public SheetValue this[string a1] => Document.GetValue(At(a1));

        public void Set(string a1, string input) => Document.SetCell(At(a1), input);
    }

    // ---- waiting ----------------------------------------------------------------------------------

    [Fact]
    public void AComputedReference_ToACellTheStepRecalculates_WaitsForIt()
    {
        var sheet = new Sheet();
        sheet.Set("Z1", "1");
        sheet.Set("A3", "=Z1");
        sheet.Set("A2", "=A3*10");
        sheet.Set("A1", "=A2*10");
        sheet.Set("C1", "=PROBE(\"C1\",AT(\"A1\"))");
        sheet.Set("D1", "=PROBE(\"D1\",C1+1)");
        sheet.Probes.Clear();

        sheet.Set("Z1", "2");

        sheet["C1"].Should().Be(Number(200), "C1 waits for A1, which no edge puts before it");
        sheet["D1"].Should().Be(Number(201));
        sheet.Probes.Should().ContainSingle(label => label == "D1", "what follows a cell that waited is computed once");
        sheet.Circular.Should().BeEmpty();
    }

    [Fact]
    public void AComputedRange_WaitsForAllItsOwedCells_AndIsEvaluatedOnceMore()
    {
        var sheet = new Sheet();
        sheet.Set("Z1", "1");
        for (var row = 1; row <= 20; row++) sheet.Set("A" + row, row == 1 ? "=Z1" : "=A" + (row - 1) + "+1");
        sheet.Set("C1", "=SUM(PROBE(\"C1\",BESIDE(A1,0,0,20)))");
        sheet.Probes.Clear();

        sheet.Set("Z1", "2");

        sheet["C1"].Should().Be(Number(230), "2 to 21");
        sheet.Probes.Should().HaveCount(2, "it is put behind the twenty cells at once, and evaluated again when they are done");
    }

    [Fact]
    public void AChainWithManyWaitingCells_IsWalkedOnce()
    {
        var sheet = new Sheet();
        sheet.Set("A1", "1");
        using (sheet.Document.BeginStep())
        {
            for (var row = 2; row <= 200; row++)
            {
                var above = "A" + (row - 1);
                var read = row % 10 == 0 ? $"AT(\"{above}\")" : above;
                sheet.Set("A" + row, $"=PROBE(\"A{row}\",{read})+1");
            }
        }
        sheet.Probes.Clear();

        sheet.Set("A1", "2");

        sheet["A200"].Should().Be(Number(201), "the change went through the twenty cells that wait");
        foreach (var evaluated in sheet.Probes.GroupBy(label => label))
            evaluated.Should().HaveCount(evaluated.Key.EndsWith('0') ? 2 : 1,
                "a cell that waits is evaluated again when its turn comes, and no other is for its sake");
    }

    [Fact]
    public void AComputedReference_ToACellTheStepDoesNotTouch_WaitsForNothing()
    {
        var sheet = new Sheet();
        sheet.Set("Z1", "1");
        sheet.Set("A1", "=Z1");
        sheet.Set("B1", "7");
        sheet.Set("C1", "=PROBE(\"C1\",AT(\"B1\"))");
        sheet.Probes.Clear();

        sheet.Set("Z1", "2");

        sheet["C1"].Should().Be(Number(7));
        sheet.Probes.Should().Equal("C1");
    }

    [Fact]
    public void ACellThatWaits_MayBeWaitedForInItsTurn()
    {
        var sheet = new Sheet();
        sheet.Set("Z1", "1");
        sheet.Set("A1", "=AT(\"B1\")+1");
        sheet.Set("B1", "=AT(\"C1\")+1");
        sheet.Set("C1", "=AT(\"D1\")+1");
        sheet.Set("D1", "=Z1*10");

        sheet.Set("Z1", "2");

        sheet["A1"].Should().Be(Number(23));
        sheet.Circular.Should().BeEmpty();
    }

    [Fact]
    public void AComputedWholeColumn_WaitsForTheCellsOfItTheStepOwes()
    {
        var sheet = new Sheet();
        sheet.Set("Z1", "1");
        sheet.Set("A5", "=Z1");
        sheet.Set("A9", "=A5*2");
        sheet.Set("C1", "=SUM(AT(\"A1:A200\"))");

        sheet.Set("Z1", "10");

        sheet["C1"].Should().Be(Number(30));
    }

    [Fact]
    public void ARangeWithAComputedEnd_FollowsTheCellsBetween()
    {
        var sheet = new Sheet();
        sheet.Set("Z1", "1");
        sheet.Set("A1", "1");
        sheet.Set("A2", "=Z1*10");
        sheet.Set("A3", "1");
        sheet.Set("C1", "=SUM(A1:AT(\"A3\"))");
        sheet["C1"].Should().Be(Number(12));

        sheet.Set("Z1", "2");

        sheet["C1"].Should().Be(Number(22), "A2 lies between the ends, and neither names it");
    }

    [Fact]
    public void TheReferenceThatChangesWithTheStep_IsTheNewOne_AndNoCycle()
    {
        var sheet = new Sheet();
        sheet.Set("D1", "4");
        sheet.Set("B1", "C1");
        sheet.Set("A2", "=AT(B1)");

        using (sheet.Document.BeginStep())
        {
            sheet.Set("C1", "=A2");
            sheet.Set("B1", "D1");
        }

        sheet["A2"].Should().Be(Number(4));
        sheet["C1"].Should().Be(Number(4));
        sheet.Circular.Should().BeEmpty("A2 read C1 before the step, and reads D1 now");
    }

    [Fact]
    public void WhatIsReadAfterAnOwedCell_IsNotWaitedFor_SinceNothingChoseIt()
    {
        var sheet = new Sheet();
        sheet.Set("C1", "5");
        sheet.Set("A1", "=IF(AT(\"B1\")>0,AT(\"C1\"),AT(\"D1\"))");
        sheet.Set("D1", "=A1+1");
        sheet.Set("B1", "=Y1");
        sheet.Set("Y1", "=Z1");

        sheet.Set("Z1", "1");

        sheet["A1"].Should().Be(Number(5));
        sheet["D1"].Should().Be(Number(6));
        sheet.Circular.Should().BeEmpty("an owed B1 reads as empty, and D1 is the branch A1 never takes");
    }

    // ---- cycles through a reference that is computed ----------------------------------------------

    [Fact]
    public void ACellThatReachesItselfThroughAComputedReference_IsCircular_UntilItDoesNot()
    {
        var sheet = new Sheet();
        sheet.Set("B1", "5");

        sheet.Set("A1", "=BESIDE(A1,0,0)");
        sheet["A1"].Should().Be(Number(0));
        sheet.Circular.Should().Equal(At("A1"));

        sheet.Set("E5", "unrelated");
        sheet.Circular.Should().Equal(new[] { At("A1") }, "it is in every step's walk, and found again in each");

        sheet.Set("A1", "=BESIDE(A1,0,1)");
        sheet["A1"].Should().Be(Number(5));
        sheet.Circular.Should().BeEmpty();
    }

    [Fact]
    public void ACycleThroughAWrittenAndAComputedReference_HoldsZero_AndWhatFollowsItIsComputed()
    {
        var sheet = new Sheet();
        sheet.Set("E1", "B1");
        sheet.Set("A1", "=AT(E1)+1");
        sheet.Set("C1", "=B1+1");
        sheet.Set("B1", "=A1+1");

        sheet["A1"].Should().Be(Number(0));
        sheet["B1"].Should().Be(Number(0));
        sheet["C1"].Should().Be(Number(1), "C1 follows the cycle and is on none");
        sheet.Circular.Should().Equal(At("A1"), At("B1"));

        sheet.Set("E1", "D1");

        sheet["A1"].Should().Be(Number(1));
        sheet["B1"].Should().Be(Number(2));
        sheet["C1"].Should().Be(Number(3));
        sheet.Circular.Should().BeEmpty();
    }

    [Fact]
    public void ACycleFoundOnlyBehindAnother_IsFoundToo()
    {
        var sheet = new Sheet();
        sheet.Set("A1", "=AT(\"A1\")");
        sheet.Set("B1", "=A1+AT(\"B1\")");
        sheet.Set("C1", "=B1+AT(\"C1\")");

        sheet.Set("D1", "=C1+1");

        sheet.Circular.Should().Equal(At("A1"), At("B1"), At("C1"));
        sheet["D1"].Should().Be(Number(1), "each is settled in turn, and the walk ends");
    }

    /// <summary>B1 names C1 only when it is evaluated, which it is once A1's cycle is broken, so C1's cycle holds B1 too:
    /// what a sheet holds does not depend on the order it was written in.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ACycleAComputedReferenceMakesLarger_IsTheSame_TypedOrLoaded(bool loaded)
    {
        var sheet = new Sheet();
        using (loaded ? sheet.Document.BeginStep() : null)
        {
            sheet.Set("A1", "=A1");
            sheet.Set("C1", "=C1+B1");
            sheet.Set("B1", "=AT(\"C1\")+A1+7");
        }

        sheet["B1"].Should().Be(Number(0), "B1 reads C1, which reads B1");
        sheet["C1"].Should().Be(Number(0));
        sheet.Circular.Should().BeEquivalentTo([At("A1"), At("B1"), At("C1")]);
    }

    /// <summary>D1 follows C1's cycle and is on it as well, since B1 reads it through a reference it computes.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ACellBetweenACycleAndAComputedReferenceToIt_IsOnTheCycle_TypedOrLoaded(bool loaded)
    {
        var sheet = new Sheet();
        using (loaded ? sheet.Document.BeginStep() : null)
        {
            sheet.Set("A1", "=A1");
            sheet.Set("C1", "=C1+B1");
            sheet.Set("D1", "=C1+5");
            sheet.Set("B1", "=AT(\"D1\")+A1");
            sheet.Set("E1", "=D1+1");
        }

        sheet["D1"].Should().Be(Number(0));
        sheet["E1"].Should().Be(Number(1), "E1 follows the cycle and is on none");
        sheet.Circular.Should().BeEquivalentTo([At("A1"), At("B1"), At("C1"), At("D1")]);
    }

    /// <summary>Each cell finds that it reads itself as it is evaluated, so none waits for a search of the whole sheet's
    /// cycles: ten thousand searches of ten thousand cells took minutes.</summary>
    [Fact]
    public void AColumnOfCellsThatReadThemselvesThroughAComputedReference_IsSettledInOneWalk()
    {
        const int Rows = 10_000;
        var document = new SheetDocument(Rows + 1, 2) { Calculator = new FormulaCalculator() };
        var clock = System.Diagnostics.Stopwatch.StartNew();
        using (document.BeginStep())
            for (var row = 0; row < Rows; row++)
                document.SetCell(new CellRef(row, 0), $"=INDIRECT(\"A{row + 1}\")+A{row + 2}");

        document.Calculator.Circular.Should().HaveCount(Rows);
        clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(10));
    }

    // ---- where a formula stands -------------------------------------------------------------------

    [Fact]
    public void AFormulaThatDependsOnItsPlace_IsComputedAgain_WhenAStepMovesIt()
    {
        var sheet = new Sheet();
        sheet.Set("B5", "=HERE()");
        sheet.Set("C2", "=B5*10");
        sheet.Set("D5", "=PROBE(\"D5\",5)");
        sheet["B5"].Should().Be(Number(5));
        sheet.Probes.Clear();

        sheet.Controller.Insert(SheetAxis.Rows, 3);

        sheet["B6"].Should().Be(Number(6));
        sheet["C2"].Should().Be(Number(60), "what follows it is computed after it");
        sheet.Probes.Should().BeEmpty("a formula that reads nothing of its place only moves");

        sheet.Controller.Undo();
        sheet["B5"].Should().Be(Number(5));
        sheet["C2"].Should().Be(Number(50));
    }

    [Fact]
    public void ARangeReadAsOneCell_MeetsTheSameCell_WhereverAnInsertPutsBoth()
    {
        var sheet = new Sheet();
        for (var row = 1; row <= 3; row++) sheet.Set("A" + row, (row * 10).ToString());
        sheet.Set("C2", "=A1:A3+1");
        sheet["C2"].Should().Be(Number(21));

        // Inside the range and above the formula, above both, then inside the range again.
        foreach (var at in new[] { 1, 0, 3 }) sheet.Controller.Insert(SheetAxis.Rows, at);

        sheet["C5"].Should().Be(Number(21), "the cell the formula's row met moved with it");
        sheet.Document.GetCell(At("C5")).Should().Be("=A2:A6+1");
    }
}
