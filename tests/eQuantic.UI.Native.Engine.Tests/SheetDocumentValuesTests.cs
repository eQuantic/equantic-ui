using System.Globalization;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A cell holds the value its input means beside the input (#987): read when the input is written, kept through an
/// insert, a delete and an undo as it was read, and answered by a calculator for the inputs it claims.
/// </summary>
public class SheetDocumentValuesTests
{
    private static readonly CellRef B2 = new(1, 1);
    private static readonly CellRef B3 = new(2, 1);
    private static readonly CellRef C2 = new(1, 2);

    private static void InCulture(string culture, Action act)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            act();
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void AnInput_IsReadWhenItIsWritten_AndKeptWhenTheCultureChanges()
    {
        var document = new SheetDocument();
        InCulture("pt-BR", () => document.SetCell(B2, "7,01"));

        InCulture("en-US", () =>
        {
            document.GetCell(B2).Should().Be("7,01");
            document.GetValue(B2).Should().Be(SheetValue.FromNumber(7.01));
        });
    }

    [Fact]
    public void AnUndo_RestoresTheValueRead_NotOneReadAgain()
    {
        var sheet = new SheetController(100, 10);
        InCulture("pt-BR", () => sheet.SetCell(B2, "7,01"));
        InCulture("en-US", () =>
        {
            sheet.SetCell(B2, "texto").Should().BeTrue();
            sheet.Undo().Should().BeTrue();
            sheet.Document.GetValue(B2).Should().Be(SheetValue.FromNumber(7.01), "the cell meant 7.01 when it was written");
            sheet.Redo().Should().BeTrue();
            sheet.Document.GetValue(B2).Should().Be(SheetValue.FromText("texto"));
        });
    }

    [Fact]
    public void AnInsertAndADelete_MoveTheValuesWithTheirInputs()
    {
        var sheet = new SheetController(100, 10);
        InCulture("pt-BR", () =>
        {
            sheet.Document.SetCell(B2, "7,01");
            sheet.Document.SetCell(B3, "verdade");
        });
        sheet.Selection = new SheetRange(new CellRef(0, 0));

        sheet.Insert(SheetAxis.Rows, 0);
        sheet.Document.GetValue(B3).Should().Be(SheetValue.FromNumber(7.01));
        sheet.Delete(SheetAxis.Rows, 2);
        sheet.Document.GetValue(B3).Should().Be(SheetValue.FromText("verdade"));
        sheet.Undo();
        sheet.Document.GetValue(B3).Should().Be(SheetValue.FromNumber(7.01), "the deleted row comes back with its value");
        sheet.Document.Values.Should().HaveCount(2);
    }

    [Fact]
    public void ALoadThatKnowsItsValues_SetsThem()
    {
        var document = new SheetDocument();
        document.SetValue(B2, "=A1*2", SheetValue.FromNumber(84));

        document.GetCell(B2).Should().Be("=A1*2");
        document.GetValue(B2).Should().Be(SheetValue.FromNumber(84));
        document.SetValue(B2, "", SheetValue.FromNumber(1));
        document.Values.Should().BeEmpty("an empty input holds no value");
    }

    [Fact]
    public void NoCalculator_ReadsAFormulaAsText()
    {
        var document = new SheetDocument();
        document.SetCell(B2, "=7*6");

        document.GetValue(B2).Should().Be(SheetValue.FromText("=7*6"));
    }

    [Fact]
    public void ACalculator_AnswersTheInputsItClaims_AndTheirDependentsFollow()
    {
        var calculator = new SummingCalculator();
        var document = new SheetDocument { Calculator = calculator };
        document.SetCell(B2, "21");
        document.SetCell(C2, "=B2*2");

        document.GetValue(C2).Should().Be(SheetValue.FromNumber(42));
        document.GetCell(C2).Should().Be("=B2*2", "the input stays what was written");

        var version = document.Version;
        document.SetCell(B2, "50");
        document.GetValue(C2).Should().Be(SheetValue.FromNumber(100), "C2 follows B2");
        document.Version.Should().Be(version + 2, "B2's write and C2's new value each count once");

        document.SetCell(B2, "texto");
        document.GetValue(C2).Should().Be(SheetValue.FromError(SheetError.Value));
    }

    [Fact]
    public void TheFirstDaysOf1900_HoldExcelsSerials_AndShowWhatWasTyped()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            var document = new SheetDocument();
            string[] typed = ["1/1/1900", "2/28/1900", "3/1/1900", "12/31/1899"];
            for (var row = 0; row < typed.Length; row++) document.SetCell(new CellRef(row, 0), typed[row]);

            var values = typed.Select((_, row) => document.GetValue(new CellRef(row, 0))).ToList();
            values.Should().Equal(SheetValue.FromSerial(1), SheetValue.FromSerial(59), SheetValue.FromSerial(61),
                SheetValue.FromText("12/31/1899"));
            typed.Select((_, row) => document.Shown(new CellRef(row, 0))).Should().Equal(typed);
            values.Take(3).Select(value => document.Reader.Write(value)).Should().Equal(typed.Take(3));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void AnEmptyWriteOverAnEmptyCell_ChangesNothing()
    {
        var calculator = new SummingCalculator();
        var document = new SheetDocument { Calculator = calculator };
        document.SetCell(C2, "=B2*2");
        var version = document.Version;
        var evaluated = calculator.Evaluated.Count;
        var bound = calculator.Bound.Count;

        document.SetValue(B2, "", SheetValue.FromNumber(1));

        document.Version.Should().Be(version, "nothing was written, so nothing changed");
        calculator.Evaluated.Should().HaveCount(evaluated, "what reads B2 is not computed again");
        calculator.Bound.Should().HaveCount(bound);
        document.Values.Should().HaveCount(1);
    }
}
