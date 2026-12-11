using System.Globalization;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A formula is stored in Excel's own form and shown in the culture's (#989): a sheet holds the same formulas and computes
/// the same values whatever culture reads it, and the person types and reads the culture's decimal separator, list separator
/// and words for true and false. <see cref="FormulaCalculator.Store"/> turns what was typed into what the cell holds, and
/// <see cref="FormulaCalculator.Display"/> what the cell holds into what the entry and the formula bar show.
/// </summary>
public class FormulaCultureTests
{
    private static CellRef At(string a1) => CellRef.ParseA1(a1)!.Value;

    /// <summary>The standard catalogue, its tier-1 IF and SUM among them, as the test support builds it.</summary>
    private static readonly FormulaCatalog Catalog = new FormulaTestSupport().Catalog;

    /// <summary>Runs <paramref name="body"/> in a culture and puts the thread's own back.</summary>
    private static void In(string culture, Action body)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            body();
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void TypedInPortuguese_IsStoredAsExcels_AndShownAsTyped()
    {
        In("pt-BR", () =>
        {
            var sheet = new SheetController(20, 10, new FormulaCalculator(Catalog));
            sheet.BeginEdit("=SUM(1,5;2)", SheetEditMode.Enter);

            sheet.CommitEdit().Should().BeTrue();

            sheet.Document.GetCell(At("A1")).Should().Be("=SUM(1.5,2)");
            sheet.Document.GetValue(At("A1")).Should().Be(SheetValue.FromNumber(3.5));
            sheet.FormulaBar.Reading.Text.Should().Be("=SUM(1,5;2)");
            sheet.Document.Shown(At("A1")).Should().Be("3,5");
        });
    }

    [Fact]
    public void TheEntryOpenedOnAFormula_ShowsTheCulturesForm_AndCommitsItBackUnchanged()
    {
        In("pt-BR", () =>
        {
            var sheet = new SheetController(20, 10, new FormulaCalculator(Catalog));
            sheet.Document.SetCell(At("A1"), "=SUM(1.5,2)");

            sheet.BeginEdit(sheet.Document.Entered(At("A1")), SheetEditMode.Edit);
            sheet.Entry.Document.Text.Should().Be("=SUM(1,5;2)");
            sheet.CommitEdit().Should().BeFalse("the entry read back is the formula the cell holds: nothing changed");

            sheet.Editing.Should().BeFalse();
            sheet.Document.GetCell(At("A1")).Should().Be("=SUM(1.5,2)", "what the person did not change is not changed");
        });
    }

    [Fact]
    public void TheSameSheet_ReadsAsTheCulturesFormInTwoCultures_AndHoldsTheSameValue()
    {
        var calculator = new FormulaCalculator(Catalog);
        var document = new SheetDocument { Calculator = calculator };
        In("en-US", () =>
        {
            document.SetCell(At("A1"), "=IF(TRUE,1.5,0)+B1");
            document.Entered(At("A1")).Should().Be("=IF(TRUE,1.5,0)+B1");
            document.GetValue(At("A1")).Should().Be(SheetValue.FromNumber(1.5));
        });
        In("de-DE", () =>
        {
            document.Reader = new SheetValueReader("WAHR", "FALSCH");
            document.Entered(At("A1")).Should().Be("=IF(WAHR;1,5;0)+B1");
            document.SetCell(At("B1"), "0");
            document.GetCell(At("A1")).Should().Be("=IF(TRUE,1.5,0)+B1", "the cell holds Excel's form in every culture");
            document.GetValue(At("A1")).Should().Be(SheetValue.FromNumber(1.5));
        });
    }

    [Theory]
    [InlineData("en-US", "=SUM(1.5,2)&\"a;b,c\"")]
    [InlineData("pt-BR", "=SUM(1,5;2)&\"a;b,c\"")]
    [InlineData("de-DE", "=SUM(1,5;2)&\"a;b,c\"")]
    [InlineData("fr-FR", "=SUM(1,5;2)&\"a;b,c\"")]
    [InlineData("de-CH", "=SUM(1.5;2)&\"a;b,c\"")]
    [InlineData("ja-JP", "=SUM(1.5,2)&\"a;b,c\"")]
    public void TheCulturesForm_IsStoredAsExcels_AndReadBackAsTyped(string culture, string typed)
    {
        In(culture, () =>
        {
            var calculator = new FormulaCalculator(Catalog);
            var reading = calculator.Store(typed);

            reading.Problem.Should().Be(SheetEntryProblem.None);
            reading.Input.Should().Be("=SUM(1.5,2)&\"a;b,c\"", "the text inside quotes is the text, in every culture");
            calculator.Display(reading.Input).Should().Be(typed);
        });
    }

    [Fact]
    public void ACultureWhoseListSeparatorIsItsDecimalSeparator_SeparatesArgumentsWithASemicolon()
    {
        // .NET's en-PT on macOS writes a comma as both (the Studio's window found it), and Windows' tables for en-PT do
        // not, so the collision is built here rather than taken from one platform's data.
        var colliding = (CultureInfo)CultureInfo.GetCultureInfo("en-US").Clone();
        colliding.NumberFormat.NumberDecimalSeparator = ",";
        colliding.NumberFormat.NumberGroupSeparator = ".";
        colliding.TextInfo.ListSeparator = ",";
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = colliding;
            var calculator = new FormulaCalculator(Catalog);

            var reading = calculator.Store("=SUM(1,5;2)&\"a;b,c\"");

            reading.Problem.Should().Be(SheetEntryProblem.None);
            reading.Input.Should().Be("=SUM(1.5,2)&\"a;b,c\"", "a comma is the decimal mark there, so a semicolon separates");
            calculator.Display(reading.Input).Should().Be("=SUM(1,5;2)&\"a;b,c\"");
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [InlineData("en-US", "TRUE", "FALSE", "=AND(TRUE,FALSE)")]
    [InlineData("pt-BR", "VERDADEIRO", "FALSO", "=AND(VERDADEIRO;FALSO)")]
    [InlineData("de-DE", "WAHR", "FALSCH", "=AND(WAHR;FALSCH)")]
    [InlineData("fr-FR", "VRAI", "FAUX", "=AND(VRAI;FAUX)")]
    public void TheWordsForTrueAndFalse_AreTheSheetsOwn(string culture, string yes, string no, string shown)
    {
        In(culture, () =>
        {
            var calculator = new FormulaCalculator(Catalog);
            var document = new SheetDocument { Calculator = calculator, Reader = new SheetValueReader(yes, no) };

            calculator.Display("=AND(TRUE,FALSE)").Should().Be(shown);
            calculator.Store(shown).Input.Should().Be("=AND(TRUE,FALSE)");
        });
    }

    [Fact]
    public void WhatIsNoFormula_OrDoesNotRead_IsShownAsItIs()
    {
        In("pt-BR", () =>
        {
            var calculator = new FormulaCalculator(Catalog);

            calculator.Display("1.5").Should().Be("1.5");
            calculator.Display("text, with; marks").Should().Be("text, with; marks");
            calculator.Display("=1+(2").Should().Be("=1+(2");
            calculator.Display("").Should().Be("");
        });
    }

    [Fact]
    public void AFormulaTypedInTheWrongForm_IsRefusedAsExcelRefusesIt()
    {
        In("pt-BR", () =>
        {
            var calculator = new FormulaCalculator(Catalog);

            calculator.Store("=SUM(1;;2").Problem.Should().NotBe(SheetEntryProblem.None);
        });
    }

    [Fact]
    public void ANumberInAFormula_IsWrittenWithTheCulturesSeparator_AndNoGrouping()
    {
        In("de-DE", () =>
        {
            var calculator = new FormulaCalculator(Catalog);

            calculator.Display("=1234567.5+0.001+1E+15").Should().Be("=1234567,5+0,001+1000000000000000",
                "Excel writes a number out up to 1E+20");
        });
    }
}
