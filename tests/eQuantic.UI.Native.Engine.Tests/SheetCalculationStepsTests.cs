using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The seam a formula engine plugs into, as #989 widens it: the calculator is told of every write, claimed or not,
/// and the document asks it for what follows once per step instead of once per cell, so a formula is evaluated
/// only when something it reads changed, and only once however many cells the step wrote. The calculator here
/// (<see cref="SummingCalculator"/>) counts what it is asked.
/// </summary>
public class SheetCalculationStepsTests
{
    private static readonly CellRef A1 = new(0, 0);
    private static readonly CellRef B1 = new(0, 1);
    private static readonly CellRef C1 = new(0, 2);
    private static readonly CellRef D1 = new(0, 3);

    private static SheetValue Number(double number) => SheetValue.FromNumber(number);

    // ---- only what follows ------------------------------------------------------------------------

    [Fact]
    public void OnlyWhatFollows_IsEvaluated_EachOnce_InOrder()
    {
        var calculator = new SummingCalculator();
        var document = new SheetDocument { Calculator = calculator };
        document.SetCell(A1, "1");
        document.SetCell(B1, "=A1*2");
        document.SetCell(C1, "=B1+1");
        document.SetCell(D1, "=5*5");
        calculator.Evaluated.Clear();

        document.SetCell(A1, "3");

        document.GetValue(B1).Should().Be(Number(6));
        document.GetValue(C1).Should().Be(Number(7));
        calculator.Evaluated.Should().Equal(new[] { B1, C1 }, "each cell that follows A1 once, after what it reads, and D1 reads nothing that changed");
        document.GetValue(D1).Should().Be(Number(25));
    }

    [Fact]
    public void AFormulaReplacedByANumber_FollowsNothingAnymore()
    {
        var calculator = new SummingCalculator();
        var document = new SheetDocument { Calculator = calculator };
        document.SetCell(A1, "1");
        document.SetCell(B1, "=A1*2");

        document.SetCell(B1, "7");
        calculator.Evaluated.Clear();
        document.SetCell(A1, "5");

        calculator.Evaluated.Should().BeEmpty("B1 holds a number now: the calculator was told, and forgot what B1 read");
        document.GetValue(B1).Should().Be(Number(7));
        calculator.Formulas.Should().BeEmpty();
    }

    [Fact]
    public void EveryWrite_ReachesTheCalculator_ClaimedOrNot()
    {
        var calculator = new SummingCalculator();
        var document = new SheetDocument { Calculator = calculator };

        document.SetCell(A1, "text");
        document.SetCell(B1, "=A1*2");
        document.SetValue(C1, "=B1+1", Number(9));
        document.SetCell(A1, "");

        calculator.Bound.Should().Equal(
            (A1, "text"), (B1, "=A1*2"), (C1, "=B1+1"), (A1, ""));
    }

    [Fact]
    public void AnInsertAndADelete_TellTheCalculatorWhereEveryCellWent()
    {
        var calculator = new SummingCalculator();
        var sheet = new SheetController(100, 10, calculator);
        sheet.SetCell(A1, "1");
        sheet.SetCell(B1, "=A1*2");

        sheet.Insert(SheetAxis.Rows, 0);
        calculator.Formulas.Should().Equal(new[] { new CellRef(1, 1) }, "the formula moved with its row");

        sheet.Delete(SheetAxis.Rows, 1);
        calculator.Formulas.Should().BeEmpty("the row that held it is gone");

        sheet.Undo();
        calculator.Formulas.Should().Equal(new[] { new CellRef(1, 1) }, "an undo tells the calculator what it put back");
    }

    // ---- what a step tells its calculator ----------------------------------------------------------

    [Fact]
    public void AStep_SaysWhatItWrote_AndWhichCellsOweAValue()
    {
        var calculator = new SummingCalculator();
        var document = new SheetDocument { Calculator = calculator };
        calculator.Asked.Clear();
        calculator.Owed.Clear();

        using (document.BeginStep())
        {
            document.SetCell(A1, "=1+1");
            document.SetValue(B1, "=A1", Number(7));
            document.SetCell(C1, "2");
        }

        calculator.Asked.Single().Should().Equal(A1, B1, C1);
        calculator.Owed.Single().Should().Equal(new[] { A1 }, "B1 came with its value and C1 is no formula");
    }

    [Fact]
    public void AStep_ReadsTheDocumentsClockOnce_HoweverOftenItIsAsked()
    {
        var calculator = new SummingCalculator();
        var reads = 0;
        var document = new SheetDocument { Calculator = calculator, Now = () => new DateTime(2024, 1, 31).AddDays(reads++) };
        var moments = new List<DateTime>();
        calculator.Stepping = step =>
        {
            moments.Add(step.Now);
            moments.Add(step.Now);
        };

        document.SetCell(A1, "=1");
        document.SetCell(B1, "=2");

        moments.Should().Equal(new DateTime(2024, 1, 31), new DateTime(2024, 1, 31), new DateTime(2024, 2, 1), new DateTime(2024, 2, 1));
    }

    [Fact]
    public void AValueHeldForACellWithNoInput_IsNoValue()
    {
        var calculator = new SummingCalculator { Stepping = step => step.Hold(D1, Number(5)) };
        var document = new SheetDocument { Calculator = calculator };

        document.SetCell(A1, "=1");

        document.GetValue(D1).Should().Be(SheetValue.Empty);
        document.Values.Should().ContainSingle();
    }

    // ---- one step, one recalculation --------------------------------------------------------------

    [Fact]
    public void AStep_RecalculatesOnce_WhateverItWrote()
    {
        var calculator = new SummingCalculator();
        var document = new SheetDocument { Calculator = calculator };
        document.SetCell(C1, "=SUM(A1:A1000)");
        calculator.Evaluated.Clear();
        calculator.Asked.Clear();

        using (document.BeginStep())
        {
            for (var row = 0; row < 1000; row++) document.SetCell(new CellRef(row, 0), (row + 1).ToString());
        }

        calculator.Asked.Should().HaveCount(1, "the walk is asked for once, for every cell the step wrote");
        calculator.Asked[0].Should().HaveCount(1000);
        calculator.Evaluated.Should().Equal(C1);
        document.GetValue(C1).Should().Be(Number(500_500));
    }

    [Fact]
    public void AWriteOutsideAStep_IsAStepOfItsOwn()
    {
        var calculator = new SummingCalculator();
        var document = new SheetDocument { Calculator = calculator };
        document.SetCell(C1, "=SUM(A1:A10)");
        calculator.Evaluated.Clear();

        for (var row = 0; row < 10; row++) document.SetCell(new CellRef(row, 0), "1");

        calculator.Evaluated.Should().HaveCount(10);
        document.GetValue(C1).Should().Be(Number(10));
    }

    [Fact]
    public void StepsNest_AndOnlyTheOutermostRecalculates()
    {
        var calculator = new SummingCalculator();
        var document = new SheetDocument { Calculator = calculator };
        document.SetCell(C1, "=SUM(A1:A3)");
        calculator.Evaluated.Clear();

        using (document.BeginStep())
        {
            document.SetCell(A1, "1");
            using (document.BeginStep())
            {
                document.SetCell(new CellRef(1, 0), "2");
            }
            calculator.Evaluated.Should().BeEmpty("the inner step ended inside the outer one");
            document.SetCell(new CellRef(2, 0), "3");
        }

        calculator.Evaluated.Should().Equal(C1);
        document.GetValue(C1).Should().Be(Number(6));
    }

    [Fact]
    public void ThePasteOfAThousandCells_EvaluatesTheSumOnce_AndItsUndoOnceToo()
    {
        var calculator = new SummingCalculator();
        var sheet = new SheetController(1100, 10, calculator);
        sheet.SetCell(C1, "=SUM(A1:A1000)");
        calculator.Evaluated.Clear();
        calculator.Asked.Clear();

        sheet.Paste(string.Join("\n", Enumerable.Range(1, 1000)));

        calculator.Asked.Should().HaveCount(1);
        calculator.Evaluated.Should().Equal(C1);
        sheet.Document.GetValue(C1).Should().Be(Number(500_500));

        calculator.Evaluated.Clear();
        sheet.Undo().Should().BeTrue();
        calculator.Evaluated.Should().Equal(new[] { C1 }, "an undo is a step too");
        sheet.Document.GetValue(C1).Should().Be(Number(0));

        calculator.Evaluated.Clear();
        sheet.Redo().Should().BeTrue();
        calculator.Evaluated.Should().Equal(C1);
        sheet.Document.GetValue(C1).Should().Be(Number(500_500));
    }

    public static IEnumerable<object[]> Commands() =>
    [
        ["Paste"], ["Clear"], ["Ctrl+Enter"], ["Fill down"], ["Insert rows"], ["Delete rows"], ["Undo"], ["Redo"],
    ];

    [Theory]
    [MemberData(nameof(Commands))]
    public void EveryCommand_IsOneStep(string command)
    {
        var calculator = new SummingCalculator();
        var sheet = new SheetController(100, 10, calculator);
        sheet.SetCell(C1, "=SUM(A1:A5)");
        sheet.Selection = new SheetRange(A1, new CellRef(4, 0));
        sheet.Paste("1\n2\n3\n4\n5");
        sheet.Selection = new SheetRange(A1, new CellRef(4, 0));
        if (command is "Redo") sheet.Undo();
        calculator.Evaluated.Clear();
        calculator.Asked.Clear();

        switch (command)
        {
            case "Paste": sheet.Paste("9\n9\n9\n9\n9"); break;
            case "Clear": sheet.ClearSelection(); break;
            case "Ctrl+Enter": sheet.FillSelection("7"); break;
            case "Fill down": sheet.FillDown(); break;
            case "Insert rows": sheet.Insert(SheetAxis.Rows, 1, 2); break;
            case "Delete rows": sheet.Delete(SheetAxis.Rows, 1, 2); break;
            case "Undo": sheet.Undo(); break;
            case "Redo": sheet.Redo(); break;
        }

        calculator.Asked.Should().HaveCount(1, $"{command} is one step: the walk is asked for once");
        calculator.Evaluated.Should().Equal(new[] { C1 }, $"{command} recalculates the sum that follows its cells once");
    }

    // ---- a loaded value is followed ---------------------------------------------------------------

    [Fact]
    public void ALoadedValue_IsFollowed_AsOneThatWasComputed()
    {
        var calculator = new SummingCalculator();
        var document = new SheetDocument { Calculator = calculator };
        document.SetValue(A1, "5", Number(5));
        document.SetValue(B1, "=A1*2", Number(99));

        document.GetValue(B1).Should().Be(Number(99), "an import's cached result is kept, not computed");
        calculator.Evaluated.Should().BeEmpty();

        document.SetCell(A1, "6");

        document.GetValue(B1).Should().Be(Number(12), "the calculator was told of B1's formula when it was loaded");
        calculator.Evaluated.Should().Equal(B1);
    }

    [Fact]
    public void ALoadedPrecedent_ReachesWhatWasLoadedBeforeIt()
    {
        var calculator = new SummingCalculator();
        var document = new SheetDocument { Calculator = calculator };
        document.SetValue(B1, "=A1*2", Number(10));

        document.SetValue(A1, "5", Number(5));

        calculator.Evaluated.Should().Equal(B1);
        document.GetValue(B1).Should().Be(Number(10));
    }

    [Fact]
    public void AnUndoneFormula_IsFollowed_AsOneThatWasTyped()
    {
        var calculator = new SummingCalculator();
        var sheet = new SheetController(100, 10, calculator);
        sheet.SetCell(A1, "2");
        sheet.SetCell(B1, "=A1*2");
        sheet.SetCell(B1, "7");
        sheet.Undo();
        sheet.Document.GetCell(B1).Should().Be("=A1*2");
        sheet.Document.GetValue(B1).Should().Be(Number(4), "undo gives back the value as it was");
        calculator.Evaluated.Clear();

        sheet.SetCell(A1, "9");

        sheet.Document.GetValue(B1).Should().Be(Number(18), "the undo told the calculator the formula is back");
    }

    [Fact]
    public void ARedo_GivesBackTheComputedValue_WithoutComputingItAgain()
    {
        var calculator = new SummingCalculator();
        var sheet = new SheetController(100, 10, calculator);
        sheet.SetCell(A1, "2");
        sheet.SetCell(B1, "=A1*2");
        sheet.Undo();
        calculator.Evaluated.Clear();

        sheet.Redo();

        sheet.Document.GetValue(B1).Should().Be(Number(4));
        calculator.Evaluated.Should().BeEmpty("redo restores the value the step computed");
    }

    // ---- the calculator arriving, and leaving ---------------------------------------------------------

    [Fact]
    public void ACalculatorSetLater_ComputesWhatTheSheetAlreadyHolds()
    {
        var document = new SheetDocument();
        document.SetCell(A1, "2");
        document.SetCell(B1, "=A1*2");
        document.SetCell(C1, "=B1+1");
        document.GetValue(C1).Should().Be(SheetValue.FromText("=B1+1"), "without a calculator a formula is text");
        var calculator = new SummingCalculator();

        document.Calculator = calculator;

        document.GetValue(B1).Should().Be(Number(4));
        document.GetValue(C1).Should().Be(Number(5));
        calculator.Bound.Select(bound => bound.Cell).Should().BeEquivalentTo(new[] { A1, B1, C1 }, "it was told every input, claimed or not");
        calculator.Evaluated.Should().Equal(new[] { B1, C1 }, "each formula once, after what it reads");
        calculator.Holder.Should().BeSameAs(document);
    }

    [Fact]
    public void ACalculatorTakenAway_LetsGo_AndTheInputsItClaimedAreReadAsText()
    {
        var calculator = new SummingCalculator();
        var document = new SheetDocument { Calculator = calculator };
        document.SetCell(A1, "2");
        document.SetCell(B1, "=A1*2");

        document.Calculator = null;

        calculator.Holder.Should().BeNull();
        calculator.Formulas.Should().BeEmpty("it forgot the sheet");
        document.GetValue(B1).Should().Be(SheetValue.FromText("=A1*2"));
        document.GetValue(A1).Should().Be(Number(2));
    }

    [Fact]
    public void ACalculator_ServesOneDocument()
    {
        var calculator = new SummingCalculator();
        var first = new SheetDocument { Calculator = calculator };
        var second = new SheetDocument();

        var refused = () => second.Calculator = calculator;

        refused.Should().Throw<InvalidOperationException>("its graph is the first sheet's");
        second.Calculator.Should().BeNull();
        new SheetController(calculator: new SummingCalculator()).Document.Calculator.Should().NotBeNull();

        var sameAgain = () => first.Calculator = calculator;
        sameAgain.Should().NotThrow("a document may hold its own calculator again");

        first.Calculator = null;
        second.Calculator = calculator;
        calculator.Holder.Should().BeSameAs(second, "once the first let it go, the second may hold it");
    }

    [Fact]
    public void AControllerGivenACalculator_ComputesWhatItsEntryCommits()
    {
        var calculator = new SummingCalculator();
        var sheet = new SheetController(calculator: calculator);
        sheet.Document.Calculator.Should().BeSameAs(calculator);
        sheet.SetCell(A1, "4");
        sheet.Selection = new SheetRange(B1);

        sheet.BeginEdit("=A1*2", SheetEditMode.Enter);
        sheet.CommitEdit().Should().BeTrue();

        sheet.Document.GetCell(B1).Should().Be("=A1*2");
        sheet.Document.GetValue(B1).Should().Be(Number(8));
        sheet.Document.Shown(B1).Should().Be("8");
    }

    [Fact]
    public void ASheetWithNoCalculator_ReadsAFormulaAsText_AsBefore()
    {
        var sheet = new SheetController();

        sheet.SetCell(B1, "=1+1");

        sheet.Document.Calculator.Should().BeNull();
        sheet.Document.GetValue(B1).Should().Be(SheetValue.FromText("=1+1"));
        sheet.Document.Shown(B1).Should().Be("=1+1");
    }

    // ---- a cycle ------------------------------------------------------------------------------------

    [Fact]
    public void ACycle_HoldsZero_UntilItIsBroken()
    {
        var calculator = new SummingCalculator();
        var document = new SheetDocument { Calculator = calculator };
        document.SetCell(A1, "=B1+1");

        document.SetCell(B1, "=A1+1");

        document.GetValue(A1).Should().Be(Number(0));
        document.GetValue(B1).Should().Be(Number(0));
        calculator.Circular.Should().Equal(A1, B1);

        document.SetCell(B1, "5");

        document.GetValue(A1).Should().Be(Number(6), "breaking the cycle recalculates its cells");
        calculator.Circular.Should().BeEmpty();
    }
}
