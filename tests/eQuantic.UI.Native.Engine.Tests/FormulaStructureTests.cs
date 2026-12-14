using System.Diagnostics;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// References follow the grid (#989, 7c), over a real sheet and the real calculator: an insert or a delete moves every
/// reference past the band, widens and shrinks ranges and writes <c>#REF!</c> into a formula that read a deleted cell, and
/// an undo gives back each formula's text and value exactly; a fill, Ctrl+Enter and a paste of what the sheet copied
/// shift the relative references by the distance from the source; a copy puts on the clipboard what the cells show; and a
/// moved range takes the references to it along. Each scenario of the <c>spreadsheet-formulas</c> requirements is a test
/// here, and the twin runs the same operations in <c>FormulaStructureTwinTests</c>.
/// </summary>
public class FormulaStructureTests
{
    private static CellRef At(string a1) => CellRef.ParseA1(a1)!.Value;

    private static SheetValue Number(double number) => SheetValue.FromNumber(number);

    private static SheetValue Error(SheetError error) => SheetValue.FromError(error);

    /// <summary>A sheet with the formula calculator an app gets, and what a test asks of it.</summary>
    private sealed class Grid
    {
        public Grid(bool calculates = true) => Sheet = new SheetController(100, 26, calculates ? new FormulaCalculator() : null);

        public SheetController Sheet { get; }

        public string this[string a1] => Sheet.Document.GetCell(At(a1));

        public SheetValue Value(string a1) => Sheet.Document.GetValue(At(a1));

        public Grid Has(params (string Cell, string Input)[] cells)
        {
            foreach (var (cell, input) in cells) Sheet.SetCell(At(cell), input);
            return this;
        }

        public Grid Selects(string from, string? to = null)
        {
            Sheet.Selection = new SheetRange(At(from), At(to ?? from));
            return this;
        }

        /// <summary>The handle dragged from the selection to <paramref name="to"/>: a fill the way a person does it.</summary>
        public bool Drags(string to)
        {
            Sheet.BeginFill();
            Sheet.UpdateFill(At(to));
            return Sheet.CommitFill();
        }

        /// <summary>Every cell the sheet holds, as its input, what it shows and its value: what an undo must give back.</summary>
        public List<string> Everything() =>
            Sheet.Document.Cells.Keys.Order()
                .Select(key => CellRef.FromKey(key))
                .Select(cell => $"{cell.ToA1()}|{Sheet.Document.GetCell(cell)}|{Sheet.Document.Shown(cell)}|{Sheet.Document.GetValue(cell)}")
                .ToList();
    }

    // ---- References follow inserted and deleted rows and columns ------------------------------------

    [Fact]
    public void AnInsert_MovesReferences_AnchoredOrNot()
    {
        var grid = new Grid().Has(("B1", "=A5"), ("C1", "=$A$5"), ("D1", "=SUM(A2:A10)"));

        grid.Sheet.Insert(SheetAxis.Rows, 2, 2);

        grid["B1"].Should().Be("=A7");
        grid["C1"].Should().Be("=$A$7");
        grid["D1"].Should().Be("=SUM(A2:A12)", "the band fell inside the range, which widens");
    }

    [Fact]
    public void AnInsertAtARangesEdges_MovesItOrLeavesIt()
    {
        var grid = new Grid().Has(("D1", "=SUM(A2:A10)"));

        grid.Sheet.Insert(SheetAxis.Rows, 1);
        grid["D1"].Should().Be("=SUM(A3:A11)", "a band at the range's first row moves the range");

        grid.Sheet.Undo();
        grid["D1"].Should().Be("=SUM(A2:A10)");

        grid.Sheet.Insert(SheetAxis.Rows, 10);
        grid["D1"].Should().Be("=SUM(A2:A10)", "a band just after the range's last row leaves it");
    }

    [Fact]
    public void ADeletedCell_IsRef()
    {
        var grid = new Grid().Has(("B1", "=A5+1"));

        grid.Sheet.Delete(SheetAxis.Rows, 4);

        grid["B1"].Should().Be("=#REF!+1");
        grid.Value("B1").Should().Be(Error(SheetError.Reference));
        grid.Sheet.Document.Shown(At("B1")).Should().Be("#REF!");
    }

    [Fact]
    public void ARangeAcrossADelete_Shrinks_AndOneWhollyDeletedIsRef()
    {
        var grid = new Grid().Has(("D1", "=SUM(A2:A10)"), ("E1", "=SUM(B2:B3)"));

        grid.Sheet.Delete(SheetAxis.Rows, 3, 2);
        grid["D1"].Should().Be("=SUM(A2:A8)");
        grid["E1"].Should().Be("=SUM(B2:B3)");

        grid.Sheet.Delete(SheetAxis.Rows, 1, 2);
        grid["E1"].Should().Be("=SUM(#REF!)");
        grid.Value("E1").Should().Be(Error(SheetError.Reference));
        grid["D1"].Should().Be("=SUM(A2:A6)", "the second delete took two more rows out of what is left of the range");
    }

    [Fact]
    public void AFormula_MovesWithItsRow_AndReadsTheCellsMoved()
    {
        var grid = new Grid().Has(("A5", "4"), ("C5", "=A5*2"));

        grid.Sheet.Insert(SheetAxis.Rows, 2);

        grid["C6"].Should().Be("=A6*2");
        grid.Value("C6").Should().Be(Number(8), "the value moved with the cell it reads");
        grid["C5"].Should().BeEmpty();
    }

    [Fact]
    public void TheDeleteUndone_GivesBackTheFormulaAndItsValue()
    {
        var grid = new Grid().Has(("A5", "4"), ("B1", "=A5+1"));
        var before = grid.Everything();

        grid.Sheet.Delete(SheetAxis.Rows, 4);
        grid["B1"].Should().Be("=#REF!+1");
        var after = grid.Everything();
        grid.Sheet.Undo();

        grid["A5"].Should().Be("4");
        grid["B1"].Should().Be("=A5+1", "undo gives back the formula, never one derived from the #REF! it was left with");
        grid.Value("B1").Should().Be(Number(5));
        grid.Everything().Should().Equal(before);

        grid.Sheet.Redo();
        grid.Everything().Should().Equal(after);
        grid.Sheet.Undo();
        grid.Everything().Should().Equal(before, "and again, which the snapshots make the same");
    }

    [Fact]
    public void TheInsertUndoneAndDoneAgain_GivesBackEachFormulaAndItsValue()
    {
        var grid = new Grid().Has(("A1", "3"), ("A5", "4"), ("B1", "=A5*A1"), ("C1", "=SUM(A1:A10)"), ("D7", "=B1+1"));
        var before = grid.Everything();

        grid.Sheet.Insert(SheetAxis.Rows, 2, 3);
        var after = grid.Everything();
        grid["B1"].Should().Be("=A8*A1");
        grid["C1"].Should().Be("=SUM(A1:A13)");
        grid["D10"].Should().Be("=B1+1");

        grid.Sheet.Undo();
        grid.Everything().Should().Equal(before);
        grid.Sheet.Redo();
        grid.Everything().Should().Equal(after);
        grid.Value("B1").Should().Be(Number(12));
    }

    [Fact]
    public void ColumnsFollowToo_AndWholeColumnsAndRowsStandUnderTheOtherAxis()
    {
        var grid = new Grid().Has(("A1", "=C2"), ("A2", "=SUM(B:C)"), ("A3", "=SUM(2:3)"), ("A4", "=$C$2:D3"));

        grid.Sheet.Insert(SheetAxis.Cols, 1);

        grid["A1"].Should().Be("=D2");
        grid["A2"].Should().Be("=SUM(C:D)", "the column inserted at B moves both ends of the columns B:C");
        grid["A3"].Should().Be("=SUM(2:3)", "whole rows do not move under a change of columns");
        grid["A4"].Should().Be("=$D$2:E3");

        grid.Sheet.Delete(SheetAxis.Cols, 3);
        grid["A1"].Should().Be("=#REF!");
        grid["A2"].Should().Be("=SUM(C:C)");
        grid["A4"].Should().Be("=$D$2:D3");
    }

    [Fact]
    public void ADeleteMovesWhatReadsPastIt_AndLeavesWhatReadsBefore()
    {
        var grid = new Grid().Has(("B1", "=A2"), ("B2", "=A9"), ("B3", "=A4+A12"), ("B5", "=A1"), ("B8", "=A1"));

        grid.Sheet.Delete(SheetAxis.Rows, 3, 3);

        grid["B1"].Should().Be("=A2");
        grid["B2"].Should().Be("=A6");
        grid["B3"].Should().Be("=#REF!+A9");
        grid["B5"].Should().Be("=A1", "the formula that was in the eighth row moved up, and reads what it read");
        grid["B8"].Should().BeEmpty();
    }

    [Fact]
    public void AFormulaTheShiftDoesNotChange_IsNotRewritten()
    {
        var grid = new Grid().Has(("B1", "=a1 + 1"), ("B2", "=A1"));

        grid.Sheet.Insert(SheetAxis.Rows, 20);

        grid["B1"].Should().Be("=a1 + 1", "only a formula whose references moved is written again, normalised");
    }

    [Fact]
    public void AnInsertAndItsUndo_AreOneStepEach_AndWriteWhatChangedOnce()
    {
        var grid = new Grid().Has(("A1", "1"), ("B1", "=A1+1"), ("C1", "=B1+1"));

        grid.Sheet.Insert(SheetAxis.Rows, 0);

        grid["B2"].Should().Be("=A2+1");
        grid["C2"].Should().Be("=B2+1");
        grid.Value("C2").Should().Be(Number(3));
        grid.Sheet.History.CanUndo.Should().BeTrue();
        grid.Sheet.Undo();
        grid["C1"].Should().Be("=B1+1");
        grid.Value("C1").Should().Be(Number(3));
        grid.Sheet.Document.GetCell(At("C2")).Should().BeEmpty();
    }

    // ---- References follow fills, copies and moves ----------------------------------------------------

    [Fact]
    public void AFilledFormula_ShiftsItsRelativeReferences_DownAndAcross()
    {
        var grid = new Grid().Has(("A1", "1"), ("B1", "=A1*2"), ("C1", "=$A$1*A1+A$1+$A1"));

        grid.Selects("B1").Drags("B3").Should().BeTrue();
        grid["B2"].Should().Be("=A2*2");
        grid["B3"].Should().Be("=A3*2");

        grid.Selects("C1").Drags("D1").Should().BeTrue();
        grid["D1"].Should().Be("=$A$1*B1+B$1+$A1");
    }

    [Fact]
    public void TheFillHandle_CopiesAFormula_NeverASeriesOfItsResults()
    {
        var grid = new Grid().Has(("A1", "1"), ("A2", "2"), ("B1", "=A1+10"), ("B2", "=A2+10"));

        grid.Selects("B1", "B2").Drags("B5").Should().BeTrue();

        grid["B3"].Should().Be("=A3+10");
        grid["B4"].Should().Be("=A4+10");
        grid["B5"].Should().Be("=A5+10", "the block is tiled and each formula reads as it does where it lands");
    }

    [Fact]
    public void TheFillChords_RelocateToo()
    {
        var grid = new Grid().Has(("B1", "=A1*2"), ("C1", "=B1+1"));

        grid.Selects("B1", "B3").Sheet.FillDown().Should().BeTrue();
        grid["B3"].Should().Be("=A3*2");

        grid.Selects("B1", "D1").Sheet.FillRight().Should().BeTrue();
        grid["D1"].Should().Be("=C1*2", "the first column of the selection pours right: B1's formula, one cell on");
    }

    [Fact]
    public void AFillUp_ShiftsTheOtherWay()
    {
        var grid = new Grid().Has(("B5", "=A5*2"));

        grid.Selects("B5").Drags("B3").Should().BeTrue();

        grid["B4"].Should().Be("=A4*2");
        grid["B3"].Should().Be("=A3*2");
    }

    [Fact]
    public void ACtrlEnter_WritesTheFormulaAsIfCopiedToEachCell()
    {
        var grid = new Grid().Selects("B1", "B3");
        grid.Sheet.BeginEdit("=A1", SheetEditMode.Enter);

        grid.Sheet.FillSelectionWithEntry().Should().BeTrue();

        grid["B1"].Should().Be("=A1");
        grid["B2"].Should().Be("=A2");
        grid["B3"].Should().Be("=A3");
    }

    [Fact]
    public void AFilledFormulaOffTheGrid_IsRef()
    {
        var grid = new Grid().Has(("B2", "=A1"));

        var copied = grid.Selects("B2").Sheet.CopyText();
        grid.Selects("A1").Sheet.Paste(copied);

        grid["A1"].Should().Be("=#REF!");
        grid.Value("A1").Should().Be(Error(SheetError.Reference));
    }

    [Fact]
    public void ACopyPutsOnTheClipboardWhatTheCellsShow()
    {
        var grid = new Grid().Has(("A1", "7"), ("C1", "=A1"), ("D1", "=\"a\"&A1"));

        grid.Selects("C1", "D1").Sheet.CopyText().Should().Be("7\ta7");
    }

    [Fact]
    public void ACopyOfTheSheetsOwn_PastesAsTheFormulasMoved_AndAnyOtherTextAsTyped()
    {
        var grid = new Grid().Has(("A1", "7"), ("C1", "=A1"));
        var copied = grid.Selects("C1").Sheet.CopyText();
        copied.Should().Be("7");

        grid.Selects("C5").Sheet.Paste(copied).Should().BeTrue();
        grid["C5"].Should().Be("=A5", "the text is the one the sheet copied, so it writes the formula, moved");

        grid.Selects("C6").Sheet.Paste("=A1").Should().BeTrue();
        grid["C6"].Should().Be("=A1", "text from elsewhere is written as typed");
        grid.Value("C6").Should().Be(Number(7));
    }

    [Fact]
    public void ACopiedBlock_PastesEachFormulaFromItsOwnCell()
    {
        var grid = new Grid().Has(("A1", "1"), ("A2", "2"), ("B1", "=A1+1"), ("B2", "=A2*SUM($A$1:A1)"));
        var copied = grid.Selects("B1", "B2").Sheet.CopyText();

        grid.Selects("D4").Sheet.Paste(copied);

        grid["D4"].Should().Be("=C4+1");
        grid["D5"].Should().Be("=C5*SUM($A$1:C4)");
        grid.Sheet.Selection.Should().Be(new SheetRange(At("D4"), At("D5")));
        grid.Sheet.Undo();
        grid["D4"].Should().BeEmpty();
        grid["D5"].Should().BeEmpty();
    }

    [Fact]
    public void ACutAndItsPaste_KeepTheFormulaAsItIs()
    {
        var grid = new Grid().Has(("A1", "7"), ("C1", "=A1"));
        var cut = grid.Selects("C1").Sheet.Cut();
        cut.Should().Be("7");
        grid["C1"].Should().BeEmpty();

        grid.Selects("C5").Sheet.Paste(cut);

        grid["C5"].Should().Be("=A1", "a cut moves a formula and leaves its text");
        grid.Value("C5").Should().Be(Number(7));
    }

    [Fact]
    public void ASheetWithNoCalculator_CopiesAndPastesAsBefore()
    {
        var grid = new Grid(calculates: false).Has(("A1", "=A2+1"), ("B1", "x\ty"), ("C1", "5"));

        var copied = grid.Selects("A1", "C1").Sheet.CopyText();
        copied.Should().Be("=A2+1\t\"x\ty\"\t5", "an input no calculator claims shows as it is");
        grid.Selects("A4").Sheet.Paste(copied);

        grid["A4"].Should().Be("=A2+1", "no calculator, so nothing to move");
        grid["B4"].Should().Be("x\ty");
        grid["C4"].Should().Be("5");
        grid.Sheet.Fill(new SheetRange(At("A1")), new SheetRange(At("A2"), At("A3")));
        grid["A3"].Should().Be("=A2+1");
    }

    // ---- A moved range -------------------------------------------------------------------------------

    [Fact]
    public void AMovedRange_TakesItsReferencesAlong()
    {
        var grid = new Grid().Has(("A1", "5"), ("B1", "=A1"), ("C1", "=A1*2"));

        grid.Sheet.MoveRange(new SheetRange(At("A1")), At("D4")).Should().BeTrue();
        grid["B1"].Should().Be("=D4");
        grid.Value("B1").Should().Be(Number(5));
        grid["D4"].Should().Be("5");
        grid["A1"].Should().BeEmpty();

        grid.Sheet.MoveRange(new SheetRange(At("C1")), At("C5")).Should().BeTrue();
        grid["C5"].Should().Be("=D4*2", "a moved formula keeps its text");
        grid.Value("C5").Should().Be(Number(10));
        grid["C1"].Should().BeEmpty();
    }

    [Fact]
    public void AMove_IsOneUndoStep_ThatGivesBackEveryTextAndValue()
    {
        var grid = new Grid().Has(("A1", "5"), ("A2", "6"), ("B1", "=A1+A2"), ("C1", "=SUM(A1:A2)"), ("C2", "=A2"));
        var before = grid.Everything();

        grid.Sheet.MoveRange(new SheetRange(At("A1"), At("A2")), At("E3")).Should().BeTrue();
        var after = grid.Everything();
        grid["B1"].Should().Be("=E3+E4");
        grid["C1"].Should().Be("=SUM(E3:E4)");
        grid["C2"].Should().Be("=E4");

        grid.Sheet.Undo();
        grid.Everything().Should().Equal(before);
        grid.Sheet.Redo();
        grid.Everything().Should().Equal(after);
        grid.Value("B1").Should().Be(Number(11));
        grid.Sheet.History.CanUndo.Should().BeTrue();
    }

    [Fact]
    public void AMovedBlock_MovesItsOwnReferencesIntoItself_AndOverwritesWhatItLandsOn()
    {
        var grid = new Grid().Has(("A1", "2"), ("B1", "=A1*10"), ("D1", "old"), ("E1", "=B1"));

        grid.Sheet.MoveRange(new SheetRange(At("A1"), At("B1")), At("C1")).Should().BeTrue();

        grid["C1"].Should().Be("2");
        grid["D1"].Should().Be("=C1*10", "the block's own reference follows the block, over what D1 held");
        grid["E1"].Should().Be("=D1");
        grid.Value("E1").Should().Be(Number(20));
        grid["A1"].Should().BeEmpty();
        grid["B1"].Should().BeEmpty();
    }

    [Fact]
    public void ARangeReference_FollowsOnlyWhenItIsWhollyInsideTheMovedCells()
    {
        var grid = new Grid().Has(("A1", "1"), ("A2", "2"), ("A3", "3"), ("C1", "=SUM(A1:A2)"), ("C2", "=SUM(A1:A3)"));

        grid.Sheet.MoveRange(new SheetRange(At("A1"), At("A2")), At("F1"));

        grid["C1"].Should().Be("=SUM(F1:F2)");
        grid["C2"].Should().Be("=SUM(A1:A3)", "a range only partly moved stays where it was");
    }

    [Fact]
    public void AMoveThatGoesNowhereOrOffTheSheet_ChangesNothing()
    {
        var grid = new Grid().Has(("A1", "5"), ("B1", "=A1"));
        var before = grid.Everything();

        grid.Sheet.MoveRange(new SheetRange(At("A1")), At("A1")).Should().BeFalse();
        grid.Sheet.MoveRange(new SheetRange(At("A1"), At("A2")), At("Z100")).Should().BeFalse();

        grid.Everything().Should().Equal(before);
        grid.Sheet.History.CanUndo.Should().BeTrue("only the two cells the test typed are in the history");
        grid.Sheet.Undo();
        grid.Sheet.Undo();
        grid.Sheet.History.CanUndo.Should().BeFalse();
    }

    // ---- Review: a copy ends as Excel's copy mode does ------------------------------------------------

    /// <summary>The ways Excel ends its copy mode, each as a person does it in the sheet.</summary>
    public static IEnumerable<object[]> TheCopyEnders() =>
    [
        ["Escape"], ["a committed entry"], ["an insert"], ["a delete"], ["a move"], ["a new copy"], ["a clear"], ["a fill"],
        ["Ctrl+Enter"], ["an undo"], ["a redo"],
    ];

    [Theory]
    [MemberData(nameof(TheCopyEnders))]
    public void AfterTheCopyEnds_APasteOfTheSameTextIsTextAsTyped(string ender)
    {
        // C1 reads an empty A1 and shows 0, so the text another application could hold, "0", is what the sheet copied.
        var grid = new Grid().Has(("C1", "=A1"), ("H8", "plain"));
        if (ender == "a redo") grid.Sheet.Undo();
        var copied = grid.Selects("C1").Sheet.CopyText();
        copied.Should().Be("0");

        switch (ender)
        {
            case "Escape": SheetKeymap.Handle(grid.Sheet, "Escape", KeyModifiers.None, KeyboardConvention.Standard); break;
            case "a committed entry":
                grid.Selects("E2").Sheet.BeginEdit("x", SheetEditMode.Enter);
                grid.Sheet.CommitEdit();
                break;
            case "an insert": grid.Sheet.Insert(SheetAxis.Rows, 20); break;
            case "a delete": grid.Sheet.Delete(SheetAxis.Rows, 20); break;
            case "a move": grid.Sheet.MoveRange(new SheetRange(At("H8")), At("H9")); break;
            case "a new copy": grid.Selects("H8").Sheet.CopyText(); break;
            case "a clear": grid.Selects("C1").Sheet.ClearSelection(); break;
            case "a fill": grid.Selects("H8", "H9").Sheet.FillDown(); break;
            case "Ctrl+Enter":
                grid.Selects("E2", "E3").Sheet.FillSelection("x");
                break;
            case "an undo": grid.Sheet.Undo(); break;
            case "a redo": grid.Sheet.Redo(); break;
        }
        grid.Selects("C5").Sheet.Paste(copied).Should().BeTrue();

        grid["C5"].Should().Be("0", $"after {ender} the copy is over, and text that happens to match is text from elsewhere");
    }

    [Fact]
    public void WhileTheCopyLives_APasteOfItsTextIsTheSheetsOwn()
    {
        var grid = new Grid().Has(("C1", "=A1"));
        var copied = grid.Selects("C1").Sheet.CopyText();

        grid.Selects("C5").Sheet.Paste(copied);
        grid.Selects("C6").Sheet.Paste(copied);

        grid["C5"].Should().Be("=A5");
        grid["C6"].Should().Be("=A6", "as in Excel, the copy serves more than one paste until something ends it");
    }

    [Fact]
    public void ACutIsConsumedByItsFirstPaste_ASecondPasteOfItsTextDoesNothing()
    {
        var grid = new Grid().Has(("A1", "7"), ("C1", "=A1"));
        var cut = grid.Selects("C1").Sheet.Cut();
        cut.Should().Be("7");

        grid.Selects("C5").Sheet.Paste(cut).Should().BeTrue();
        var undoable = grid.Sheet.History.CanUndo;
        grid.Selects("C9").Sheet.Paste(cut).Should().BeFalse("Excel empties its clipboard with the first paste of a cut");

        grid["C5"].Should().Be("=A1", "the first paste of a cut writes what it took, its formula as it was");
        grid["C9"].Should().BeEmpty();
        undoable.Should().BeTrue();
        grid.Sheet.Undo();
        grid["C5"].Should().BeEmpty("the undo stack holds one paste, and one undo takes it back");
        grid["C1"].Should().BeEmpty("and the second undo is the cut's own clear");
        grid.Sheet.Undo();
        grid["C1"].Should().Be("=A1");
    }

    [Fact]
    public void AConsumedCuts_TextPastesAgainOnceAnotherEditOrCopyReplacedIt()
    {
        var grid = new Grid().Has(("A1", "7"), ("C1", "=A1"));
        var cut = grid.Selects("C1").Sheet.Cut();
        grid.Selects("C5").Sheet.Paste(cut);

        grid.Selects("E1").Sheet.SetCell(At("E1"), "x");
        grid.Selects("C9").Sheet.Paste(cut).Should().BeTrue("an edit of the sheet replaced the memory, so the text is text");
        grid["C9"].Should().Be("7");
    }

    [Fact]
    public void ACopyPastedTwice_RelocatesBothTimes_AndAPasteOfOtherTextEndsIt()
    {
        var grid = new Grid().Has(("C1", "=A1"));
        var copied = grid.Selects("C1").Sheet.CopyText();

        grid.Selects("C5").Sheet.Paste(copied);
        grid.Selects("C6").Sheet.Paste(copied);
        grid.Selects("C7").Sheet.Paste("x");
        grid.Selects("C8").Sheet.Paste(copied);

        grid["C5"].Should().Be("=A5");
        grid["C6"].Should().Be("=A6");
        grid["C8"].Should().Be("0", "a paste of other text is an edit, and it ended the copy");
    }

    [Fact]
    public void ACopyEndsAtTheNextEditButNotAtAResize()
    {
        var grid = new Grid().Has(("C1", "=A1"));
        var copied = grid.Selects("C1").Sheet.CopyText();

        grid.Sheet.Resize(SheetAxis.Cols, 4, 150f);
        grid.Selects("C5").Sheet.Paste(copied);

        grid["C5"].Should().Be("=A5", "the size of a column is no edit of the cells");
    }

    // ---- Review: a column picked by its header spans the sheet, whatever its size ------------------

    [Fact]
    public void AWholeColumnOfASmallSheet_FollowsAMove_LikeOneOfExcelsSize()
    {
        var grid = new Grid().Has(("A1", "4"), ("F1", "=SUM(A:A)"), ("F2", "=SUM(B:B)"), ("F3", "=SUM(C:D)"));
        grid.Sheet.Document.Rows.Should().Be(100);

        grid.Sheet.MoveRange(new SheetRange(At("A1"), At("A100")), At("D1")).Should().BeTrue();

        grid["F1"].Should().Be("=SUM(D:D)", "the header's column spans every row of the sheet, as it does in Excel");
        grid["F2"].Should().Be("=SUM(B:B)");
        grid["F3"].Should().Be("=SUM(C:D)", "partly overwritten keeps its text");
        grid.Value("F1").Should().Be(Number(4));
    }

    [Fact]
    public void AWholeColumnOfASmallSheetWhollyOverwritten_IsRef_AndAWholeRowFollows()
    {
        var grid = new Grid().Has(("A1", "4"), ("F1", "=SUM(D:D)"), ("A3", "5"), ("F5", "=SUM(3:3)"));

        grid.Sheet.MoveRange(new SheetRange(At("A1"), At("A100")), At("D1")).Should().BeTrue();
        grid["F1"].Should().Be("=SUM(#REF!)");
        grid.Sheet.Undo();
        grid["F1"].Should().Be("=SUM(D:D)");

        grid.Sheet.MoveRange(new SheetRange(At("A3"), At("Z3")), At("A8")).Should().BeTrue();
        grid["F5"].Should().Be("=SUM(8:8)", "a header's row spans every column of the sheet");
    }

    // ---- Review: whole rows and columns follow a move like any other range -----------------------

    [Fact]
    public void AWholeColumnWhollyInsideTheMovedCells_FollowsThem_AtExcelsSize()
    {
        var sheet = new SheetController(1_048_576, 16_384, new FormulaCalculator());
        sheet.SetCell(At("A1"), "4");
        sheet.SetCell(At("F1"), "=SUM(A:A)");
        sheet.SetCell(At("F2"), "=SUM(B:B)");
        sheet.SetCell(At("G1"), "=SUM(1:1)");

        sheet.MoveRange(new SheetRange(At("A1"), At("A1048576")), At("D1")).Should().BeTrue();

        sheet.Document.GetCell(At("F1")).Should().Be("=SUM(D:D)");
        sheet.Document.GetCell(At("F2")).Should().Be("=SUM(B:B)", "a column the move does not touch stays");
        sheet.Document.GetCell(At("G1")).Should().Be("=SUM(1:1)", "a whole row is partly overwritten and keeps its text");
        sheet.Document.GetValue(At("F1")).Should().Be(Number(4));
    }

    [Fact]
    public void AWholeColumnWhollyOverwritten_IsRef_AndOnePartlyOverwrittenKeepsItsText()
    {
        var sheet = new SheetController(1_048_576, 16_384, new FormulaCalculator());
        sheet.SetCell(At("A1"), "4");
        sheet.SetCell(At("F1"), "=SUM(D:D)");
        sheet.SetCell(At("F2"), "=SUM(C:D)");

        sheet.MoveRange(new SheetRange(At("A1"), At("A1048576")), At("D1")).Should().BeTrue();

        sheet.Document.GetCell(At("F1")).Should().Be("=SUM(#REF!)");
        sheet.Document.GetCell(At("F2")).Should().Be("=SUM(C:D)");
        sheet.Undo();
        sheet.Document.GetCell(At("F1")).Should().Be("=SUM(D:D)");
    }

    [Fact]
    public void AWholeRowFollowsAMoveOfWholeRows_AndIsRefWhenOverwritten()
    {
        var sheet = new SheetController(1_048_576, 16_384, new FormulaCalculator());
        sheet.SetCell(At("A1"), "4");
        sheet.SetCell(At("D5"), "=SUM(1:1)");
        sheet.SetCell(At("D6"), "=SUM(3:3)");
        sheet.SetCell(At("D7"), "=SUM(2:3)");

        sheet.MoveRange(new SheetRange(At("A1"), At("XFD1")), At("A3")).Should().BeTrue();

        sheet.Document.GetCell(At("D5")).Should().Be("=SUM(3:3)", "the row moved from 1 to 3");
        sheet.Document.GetCell(At("D6")).Should().Be("=SUM(#REF!)", "row 3 was overwritten whole");
        sheet.Document.GetCell(At("D7")).Should().Be("=SUM(2:3)", "partly overwritten keeps its text");
    }

    // ---- Review: a move overwrites what it lands on, and references to it are #REF! ------------------

    [Fact]
    public void AReferenceToACellAMoveOverwrites_IsRef_AndItsUndoGivesItBack()
    {
        var grid = new Grid().Has(("A1", "5"), ("D4", "9"), ("E1", "=D4"));
        var before = grid.Everything();

        grid.Sheet.MoveRange(new SheetRange(At("A1")), At("D4")).Should().BeTrue();

        grid["D4"].Should().Be("5");
        grid["E1"].Should().Be("=#REF!");
        grid.Value("E1").Should().Be(Error(SheetError.Reference));
        var after = grid.Everything();

        grid.Sheet.Undo();
        grid["E1"].Should().Be("=D4");
        grid["D4"].Should().Be("9");
        grid.Value("E1").Should().Be(Number(9));
        grid.Everything().Should().Equal(before);
        grid.Sheet.Redo();
        grid.Everything().Should().Equal(after);
    }

    // What Excel does, measured in Excel for Mac by cut and paste: D3:D5, G3:G5 and J3:J5 hold 1, 2, 3; A1 (9) goes onto D4,
    // A2 (9) onto G3, and A5:A7 (7, 8, 9) onto J3:J5.
    private static Grid ThreeColumnsOfOneTwoThree() =>
        new Grid().Has(("D3", "1"), ("D4", "2"), ("D5", "3"), ("G3", "1"), ("G4", "2"), ("G5", "3"), ("J3", "1"), ("J4", "2"),
            ("J5", "3"), ("A1", "9"), ("A2", "9"), ("A5", "7"), ("A6", "8"), ("A7", "9"), ("E1", "=SUM(D3:D5)"), ("F1", "=D4"),
            ("H1", "=SUM(G3:G5)"), ("K1", "=SUM(J3:J5)"));

    [Fact]
    public void ARangeWithItsMiddleOverwritten_KeepsItsText()
    {
        var grid = ThreeColumnsOfOneTwoThree();

        grid.Sheet.MoveRange(new SheetRange(At("A1")), At("D4"));

        grid["F1"].Should().Be("=#REF!", "one cell overwritten is a reference to nothing");
        grid.Value("F1").Should().Be(Error(SheetError.Reference));
        grid["E1"].Should().Be("=SUM(D3:D5)");
        grid.Value("E1").Should().Be(Number(13), "1 + 9 + 3");
    }

    [Fact]
    public void ARangeWithACornerOverwritten_KeepsItsText()
    {
        var grid = ThreeColumnsOfOneTwoThree();

        grid.Sheet.MoveRange(new SheetRange(At("A2")), At("G3"));

        grid["H1"].Should().Be("=SUM(G3:G5)");
        grid.Value("H1").Should().Be(Number(14), "9 + 2 + 3");
    }

    [Fact]
    public void ARangeWhollyOverwritten_IsRef()
    {
        var grid = ThreeColumnsOfOneTwoThree();

        grid.Sheet.MoveRange(new SheetRange(At("A5"), At("A7")), At("J3"));

        grid["K1"].Should().Be("=SUM(#REF!)");
        grid.Value("K1").Should().Be(Error(SheetError.Reference));
        grid.Sheet.Undo();
        grid["K1"].Should().Be("=SUM(J3:J5)");
        grid.Value("K1").Should().Be(Number(6));
    }

    [Fact]
    public void ARangeWhollyInsideTheMovedCells_FollowsThem_AndOneApartIsNotTouched()
    {
        var grid = new Grid().Has(("A1", "5"), ("E2", "=SUM(D6:D7)"), ("E3", "=SUM(A1:A1)"));

        grid.Sheet.MoveRange(new SheetRange(At("A1")), At("D4"));

        grid["E2"].Should().Be("=SUM(D6:D7)");
        grid["E3"].Should().Be("=SUM(D4:D4)");
    }

    [Fact]
    public void AMoveOverItself_OverwritesOnlyWhatIsNotMoving()
    {
        var grid = new Grid().Has(("A1", "1"), ("A2", "2"), ("A3", "3"), ("A4", "4"), ("C1", "=A2"), ("C2", "=A4"));

        grid.Sheet.MoveRange(new SheetRange(At("A1"), At("A3")), At("A2"));

        grid["C1"].Should().Be("=A3", "A2 moved to A3");
        grid["C2"].Should().Be("=#REF!", "A4 was overwritten by what moved onto it");
        grid["A4"].Should().Be("3");
    }

    // ---- Review: a selection is walked by what it holds, never by what it could hold ------------

    [Fact]
    public void ASelectAllAtExcelsSize_DeletedClearsTheHeldCells_Quickly()
    {
        var sheet = new SheetController(1_048_576, 16_384, new FormulaCalculator());
        sheet.SetCell(At("A1"), "1");
        sheet.SetCell(At("B2"), "=A1+1");
        sheet.SetCell(At("XFD1048576"), "last");
        sheet.Selection = new SheetRange(At("A1"), At("XFD1048576"));
        var clock = Stopwatch.StartNew();

        sheet.ClearSelection().Should().BeTrue();

        clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(2), "three cells are held, and only they are walked");
        sheet.Document.Cells.Should().BeEmpty();
        sheet.Undo();
        sheet.Document.GetCell(At("B2")).Should().Be("=A1+1");
        sheet.Document.GetCell(At("XFD1048576")).Should().Be("last");
        sheet.Document.GetValue(At("B2")).Should().Be(Number(2));
    }

    [Fact]
    public void AClearOfAFewCellsInABigSheet_WalksTheFewCellsOfTheRange()
    {
        var sheet = new SheetController(100_000, 100);
        for (var row = 0; row < 3000; row++) sheet.Document.SetCell(new CellRef(row, 3), row.ToString());
        sheet.Selection = new SheetRange(At("D1"), At("D5"));

        sheet.ClearSelection().Should().BeTrue();

        sheet.Document.Cells.Should().HaveCount(2995, "five of the held cells were in the selection");
        sheet.History.CanUndo.Should().BeTrue();
        sheet.Undo();
        sheet.Document.Cells.Should().HaveCount(3000);
    }
}
