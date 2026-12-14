using eQuantic.UI.Code;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Excel's AutoComplete (#987): typed into a cell, a start that only one of the column's texts has shows that text,
/// its rest selected after the caret; typing on replaces it, Backspace takes it away, Enter or Tab writes the whole,
/// and a start two texts share, or a number, offers nothing.
/// </summary>
public class SheetAutoCompleteTests
{
    private static readonly CellRef B5 = new(4, 1);

    private static SheetController Column(params string[] texts)
    {
        var sheet = new SheetController(100, 10);
        for (var i = 0; i < texts.Length; i++) sheet.Document.SetCell(new CellRef(1 + i, 1), texts[i]);
        sheet.Selection = new SheetRange(new CellRef(1 + texts.Length, 1));
        return sheet;
    }

    private static ISheetSurfaceModel Model(SheetController sheet) => sheet;

    private static string Selected(SheetController sheet) => sheet.Entry.Document.TextIn(sheet.Entry.Selection);

    [Fact]
    public void OneNameInTheColumn_IsOffered_AndEnterWritesIt()
    {
        var sheet = Column("Lisbon", "Porto", "Braga");
        Model(sheet).HandleText("P");
        Model(sheet).HandleText("o");

        sheet.Entry.Document.Text.Should().Be("Porto");
        Selected(sheet).Should().Be("rto");
        Model(sheet).HandleKey("Enter", KeyModifiers.None, KeyboardConvention.Standard, null);
        sheet.Document.GetCell(B5).Should().Be("Porto");
    }

    [Fact]
    public void TwoNamesThatStartAlike_OfferNothing()
    {
        var sheet = Column("Paris", "Porto");
        Model(sheet).HandleText("P");

        sheet.Entry.Document.Text.Should().Be("P");
        Selected(sheet).Should().BeEmpty();
    }

    [Fact]
    public void TypingOn_ReplacesTheOffer_AndOffersAgain()
    {
        var sheet = Column("Paris", "Porto");
        Model(sheet).HandleText("P");
        Model(sheet).HandleText("a");

        sheet.Entry.Document.Text.Should().Be("Paris");
        Model(sheet).HandleText("x");
        sheet.Entry.Document.Text.Should().Be("Pax", "the next letter replaces what was offered");
        Selected(sheet).Should().BeEmpty();
    }

    [Fact]
    public void Backspace_TakesTheOfferAway()
    {
        var sheet = Column("Lisbon", "Porto");
        Model(sheet).HandleText("L");
        sheet.Entry.Document.Text.Should().Be("Lisbon");

        Model(sheet).HandleKey("Backspace", KeyModifiers.None, KeyboardConvention.Standard, null);
        sheet.Entry.Document.Text.Should().Be("L");
        Model(sheet).HandleKey("Tab", KeyModifiers.None, KeyboardConvention.Standard, null);
        sheet.Document.GetCell(new CellRef(3, 1)).Should().Be("L", "Tab writes what the entry holds");
    }

    [Fact]
    public void Tab_WritesTheWholeOffer_InItsCase()
    {
        var sheet = Column("Lisbon", "Porto");
        Model(sheet).HandleText("l");
        Model(sheet).HandleKey("Tab", KeyModifiers.None, KeyboardConvention.Standard, null);

        sheet.Document.GetCell(new CellRef(3, 1)).Should().Be("Lisbon");
    }

    [Fact]
    public void ANumber_AndACellPastAGap_OfferNothing()
    {
        var sheet = Column("12 Main St", "Porto");
        Model(sheet).HandleText("12");
        sheet.Entry.Document.Text.Should().Be("12", "a number is never completed");

        var gap = new SheetController(100, 10);
        gap.Document.SetCell(new CellRef(1, 1), "Lisbon");
        gap.Selection = new SheetRange(new CellRef(3, 1));
        Model(gap).HandleText("L");
        gap.Entry.Document.Text.Should().Be("L", "an empty cell ends the column's list");
    }

    [Fact]
    public void NumbersAndDatesInTheColumn_AreNeverOffered()
    {
        // Starts that are no numbers themselves, so only the column's values can keep them from being offered.
        var sheet = Column("2026-12-10", "-100");
        Model(sheet).HandleText("2026-");
        sheet.Entry.Document.Text.Should().Be("2026-", "a date is never offered");

        Model(sheet).HandleKey("Escape", KeyModifiers.None, KeyboardConvention.Standard, null);
        Model(sheet).HandleText("-");
        sheet.Entry.Document.Text.Should().Be("-", "a number is never offered");
    }

    [Fact]
    public void AFormulaBeingTyped_IsNeverCompleted_FromTheFormulasAbove()
    {
        // The column holds formulas whose values are text; a formula being typed is offered none of their texts, as
        // Excel turns AutoComplete off for an entry that starts with =, and no formula's text is offered to a word either.
        var sheet = new SheetController(100, 10, new eQuantic.UI.Sheet.Formulas.FormulaCalculator());
        sheet.Document.SetCell(new CellRef(1, 1), "=IF(A2=1,\"Chase\",\"Ok\")");
        sheet.Document.SetCell(new CellRef(2, 1), "Ordered");
        sheet.Document.SetCell(new CellRef(3, 1), "Shipped");
        sheet.Selection = new SheetRange(new CellRef(4, 1));

        foreach (var c in "=IF(") Model(sheet).HandleText(c.ToString());

        sheet.Entry.Document.Text.Should().Be("=IF(");
        Selected(sheet).Should().BeEmpty();

        Model(sheet).HandleKey("Escape", KeyModifiers.None, KeyboardConvention.Standard, null);
        Model(sheet).HandleText("O");
        sheet.Entry.Document.Text.Should().Be("Ordered", "a word is still completed from the texts the column holds");
        Selected(sheet).Should().Be("rdered");
    }
}
