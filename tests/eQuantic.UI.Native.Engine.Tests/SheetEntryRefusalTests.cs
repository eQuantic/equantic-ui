using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// An entry the calculator claims and cannot read is not committed (#989): it stays open, marked with the problem, and
/// nothing that would close it moves anywhere, until it is corrected or Escape cancels it. What is committed is stored as
/// the calculator normalises it, and an entry no calculator claims is committed as it always was.
/// </summary>
public class SheetEntryRefusalTests
{
    private static readonly CellRef A1 = new(0, 0);
    private static readonly CellRef B1 = new(0, 1);

    private static (SheetController Sheet, SummingCalculator Calculator) Open()
    {
        var calculator = new SummingCalculator { Reading = new FormulaEntry(FormulaDialect.Excel).Store };
        var sheet = new SheetController(20, 10, calculator);
        sheet.Document.SetCell(A1, "old");
        return (sheet, calculator);
    }

    private static void Type(SheetController sheet, string text)
    {
        sheet.BeginEdit(text, SheetEditMode.Enter);
    }

    [Fact]
    public void AnEntryThatDoesNotRead_IsNotCommitted_AndSaysWhy()
    {
        var (sheet, _) = Open();
        Type(sheet, "=1+(2");

        sheet.CommitEdit().Should().BeFalse();

        sheet.Editing.Should().BeTrue("the entry stays open");
        sheet.EntryProblem.Should().Be(SheetEntryProblem.Parentheses);
        sheet.Entry.Document.Text.Should().Be("=1+(2");
        sheet.Document.GetCell(A1).Should().Be("old", "the cell is as it was");
    }

    [Fact]
    public void Escape_LeavesTheCellAsItWas_AndClearsTheProblem()
    {
        var (sheet, _) = Open();
        Type(sheet, "=1+(2");
        sheet.CommitEdit();

        sheet.CancelEdit();

        sheet.Editing.Should().BeFalse();
        sheet.EntryProblem.Should().Be(SheetEntryProblem.None);
        sheet.Document.GetCell(A1).Should().Be("old");
    }

    [Fact]
    public void ACorrectedEntry_IsCommittedNormalised_AndTheMarkGoesWithTheOldText()
    {
        var (sheet, _) = Open();
        Type(sheet, "=sum(c1");
        sheet.CommitEdit().Should().BeFalse();
        sheet.EntryProblem.Should().Be(SheetEntryProblem.Parentheses);

        sheet.Entry.Insert(")");

        sheet.EntryProblem.Should().Be(SheetEntryProblem.None, "the mark is for the text that was refused");
        sheet.CommitEdit().Should().BeTrue();
        sheet.Editing.Should().BeFalse();
        sheet.Document.GetCell(A1).Should().Be("=SUM(C1)", "committed, a formula is stored normalised");
    }

    [Fact]
    public void EnterAndTab_MoveNowhere_WhileTheEntryIsRefused()
    {
        var (sheet, _) = Open();
        Type(sheet, "=1+");

        sheet.HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);
        sheet.HandleKey("Tab", KeyModifiers.None, KeyboardConvention.Standard, null);
        sheet.HandleKey("ArrowDown", KeyModifiers.None, KeyboardConvention.Standard, null);

        sheet.Editing.Should().BeTrue();
        sheet.ActiveCell.Should().Be(A1, "a refused commit moves nothing");
        sheet.EntryProblem.Should().Be(SheetEntryProblem.Misplaced);
    }

    [Fact]
    public void AGoToAndAPressElsewhere_WaitForTheEntry()
    {
        var (sheet, _) = Open();
        Type(sheet, "=\"open");
        sheet.CommitEdit();

        sheet.GoTo("C3").Should().BeFalse("the entry is still open");

        sheet.Editing.Should().BeTrue();
        sheet.ActiveCell.Should().Be(A1);
        sheet.EntryProblem.Should().Be(SheetEntryProblem.Text);
    }

    [Fact]
    public void CtrlEnter_IsRefusedToo_AndWritesNothing()
    {
        var (sheet, _) = Open();
        sheet.Selection = new SheetRange(A1, B1);
        Type(sheet, "=1+(");

        sheet.FillSelectionWithEntry().Should().BeFalse();

        sheet.Editing.Should().BeTrue();
        sheet.Document.GetCell(B1).Should().BeEmpty();
        sheet.Document.GetCell(A1).Should().Be("old");
    }

    [Fact]
    public void CtrlEnter_WritesTheNormalisedEntry()
    {
        var (sheet, _) = Open();
        sheet.Selection = new SheetRange(A1, B1);
        Type(sheet, "=sum(c1:c1)");

        sheet.FillSelectionWithEntry();

        sheet.Document.GetCell(A1).Should().Be("=SUM(C1:C1)");
        sheet.Document.GetCell(B1).Should().Be("=SUM(C1:C1)");
    }

    [Fact]
    public void AnEntryNoCalculatorClaims_IsCommittedAsItWas()
    {
        var sheet = new SheetController(20, 10);
        Type(sheet, "=1+(2");

        sheet.CommitEdit().Should().BeTrue();

        sheet.Document.GetCell(A1).Should().Be("=1+(2");
        sheet.EntryProblem.Should().Be(SheetEntryProblem.None);
    }
}
