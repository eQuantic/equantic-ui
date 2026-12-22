using System.Globalization;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The fill handle continues what its source holds, as Excel does (#987): numbers by their trend, one number copied
/// and counted on when the copy is swapped, a date by a day, the culture's weekday and month names, a text's number,
/// backwards up and to the left; dragged back it clears, and a double-click fills down to the data beside it.
/// </summary>
public class SheetFillSeriesTests
{
    private static CellRef Cell(string a1)
    {
        SheetReference.TryParse(a1, 1_048_576, CellRef.MaxCols, out var range).Should().BeTrue();
        return range.TopLeft;
    }

    private static T InCulture<T>(string culture, Func<T> act)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            return act();
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    /// <summary>Selects <paramref name="from"/>, drags its handle to <paramref name="to"/> and releases, holding Ctrl
    /// when <paramref name="swapped"/>.</summary>
    private static bool Drag(SheetController sheet, string from, string to, bool swapped = false)
    {
        SheetReference.TryParse(from, 1_048_576, CellRef.MaxCols, out var range).Should().BeTrue();
        sheet.Selection = range;
        sheet.BeginFill();
        sheet.UpdateFill(Cell(to));
        return sheet.CommitFill(swapped);
    }

    private static SheetController Sheet(string culture, params (string Cell, string Input)[] cells)
    {
        var sheet = new SheetController(100, 10);
        InCulture(culture, () =>
        {
            foreach (var (cell, input) in cells) sheet.Document.SetCell(Cell(cell), input);
            return 0;
        });
        return sheet;
    }

    private static string[] Column(SheetController sheet, string from, int count)
    {
        var start = Cell(from);
        return Enumerable.Range(0, count).Select(i => sheet.Document.GetCell(new CellRef(start.Row + i, start.Col))).ToArray();
    }

    [Fact]
    public void TwoNumbers_CountOnByTheirStep()
    {
        var sheet = Sheet("en-US", ("B2", "1"), ("B3", "3"));
        InCulture("en-US", () => Drag(sheet, "B2:B3", "B6")).Should().BeTrue();

        Column(sheet, "B4", 3).Should().Equal("5", "7", "9");
        sheet.Document.GetValue(Cell("B6")).Should().Be(SheetValue.FromNumber(9));
    }

    /// <summary>No day stands past either end of Excel's calendar, and the series goes on there as the number it is.</summary>
    [Fact]
    public void ADate_CountsPastTheCalendarsEnds_AsANumber()
    {
        var sheet = Sheet("en-US", ("A1", "12/30/9999"), ("B4", "1/2/1900"));
        InCulture("en-US", () => Drag(sheet, "A1", "A3")).Should().BeTrue();
        InCulture("en-US", () => Drag(sheet, "B4", "B1")).Should().BeTrue();

        Column(sheet, "A2", 2).Should().Equal("12/31/9999", "2958466");
        sheet.Document.GetValue(Cell("A3")).Should().Be(SheetValue.FromNumber(2958466));
        Column(sheet, "B1", 3).Should().Equal("-1", "0", "1/1/1900");
    }

    [Fact]
    public void ManyNumbers_FollowTheirBestFit_AsExcelsTrend()
    {
        // Excel's own example of a linear trend: 1, 3 and 4 continue with 5.67, 7.17 and 8.67.
        var sheet = Sheet("en-US", ("B2", "1"), ("B3", "3"), ("B4", "4"));
        InCulture("en-US", () => Drag(sheet, "B2:B4", "B7"));

        Column(sheet, "B5", 3).Should().Equal("5.66666666666667", "7.16666666666667", "8.66666666666667");
    }

    [Fact]
    public void OneNumber_IsCopied_AndCountsOnWhenTheCopyIsSwapped()
    {
        var sheet = Sheet("en-US", ("B2", "7"));
        InCulture("en-US", () => Drag(sheet, "B2", "B4"));
        Column(sheet, "B3", 2).Should().Equal("7", "7");

        sheet.Undo();
        InCulture("en-US", () => Drag(sheet, "B2", "B4", swapped: true));
        Column(sheet, "B3", 2).Should().Equal("8", "9");
    }

    [Fact]
    public void NamesDatesAndNumberedTexts_CountOn_AndASwapCopiesThem()
    {
        var sheet = Sheet("en-US", ("B2", "Mon"), ("C2", "January"), ("D2", "12/10/2026"), ("E2", "Item 1"), ("F2", "TUESDAY"));
        foreach (var column in new[] { "B", "C", "D", "E", "F" })
            InCulture("en-US", () => Drag(sheet, column + "2", column + "4"));

        Column(sheet, "B3", 2).Should().Equal("Tue", "Wed");
        Column(sheet, "C3", 2).Should().Equal("February", "March");
        Column(sheet, "D3", 2).Should().Equal("12/11/2026", "12/12/2026");
        Column(sheet, "E3", 2).Should().Equal("Item 2", "Item 3");
        Column(sheet, "F3", 2).Should().Equal("WEDNESDAY", "THURSDAY");   // a name keeps the case it was written in

        InCulture("en-US", () => Drag(sheet, "E2", "E4", swapped: true));
        Column(sheet, "E3", 2).Should().Equal("Item 1", "Item 1");
    }

    [Fact]
    public void Portuguese_CountsItsOwnNamesAndDates()
    {
        var sheet = Sheet("pt-BR", ("B2", "dezembro"), ("C2", "10/12/2026"), ("D2", "seg"));
        foreach (var column in new[] { "B", "C", "D" })
            InCulture("pt-BR", () => Drag(sheet, column + "2", column + "3"));

        Column(sheet, "B3", 1).Should().Equal("janeiro");
        Column(sheet, "C3", 1).Should().Equal("11/12/2026");
        Column(sheet, "D3", 1).Should().Equal("ter");   // a short name written without its point continues without one
    }

    [Fact]
    public void ANumberedText_KeepsLeadingZeros_AndAddsNone()
    {
        var sheet = Sheet("en-US", ("B5", "Item 10"), ("C2", "Item 007"));
        InCulture("en-US", () => Drag(sheet, "B5", "B3"));
        InCulture("en-US", () => Drag(sheet, "C2", "C3"));

        Column(sheet, "B3", 2).Should().Equal("Item 8", "Item 9");
        sheet.Document.GetCell(Cell("C3")).Should().Be("Item 008");
    }

    [Fact]
    public void NamesThatDoNotStepEvenly_AreCopied()
    {
        var sheet = Sheet("en-US", ("B2", "Mon"), ("B3", "Wed"), ("B4", "Thu"));
        InCulture("en-US", () => Drag(sheet, "B2:B4", "B7"));

        Column(sheet, "B5", 3).Should().Equal("Mon", "Wed", "Thu");
    }

    /// <summary>Excel's calendar ends with 9999, and its fill goes on with the numbers dates are.</summary>
    [Fact]
    public void ADateSeriesThatLeavesTheCalendar_GoesOnAsNumbers()
    {
        var sheet = Sheet("en-US", ("A1", "12/30/9999"), ("A2", "12/31/9999"));

        InCulture("en-US", () => Drag(sheet, "A1:A2", "A4"));

        Column(sheet, "A1", 4).Should().Equal("12/30/9999", "12/31/9999", "2958466", "2958467");
    }

    [Fact]
    public void ATimeBesideADate_KeepsTheDates()
    {
        var sheet = Sheet("en-US", ("B2", "6:00 AM"), ("B3", "1/2/1900 6:00 AM"));
        InCulture("en-US", () => Drag(sheet, "B2:B3", "B4"));

        sheet.Document.GetValue(Cell("B4")).Number.Should().BeGreaterThan(1, "a line of a time and a date steps by days");
    }

    [Fact]
    public void ATimeOfDay_CountsOnByTheHour()
    {
        var sheet = Sheet("pt-BR", ("B2", "14:30"));
        InCulture("pt-BR", () => Drag(sheet, "B2", "B4"));

        Column(sheet, "B3", 2).Should().Equal("15:30", "16:30");
    }

    [Fact]
    public void AFillUpOrLeft_CountsBack()
    {
        var sheet = Sheet("en-US", ("B5", "5"), ("B6", "6"), ("E2", "Item 2"), ("F2", "10"), ("G2", "20"));
        InCulture("en-US", () => Drag(sheet, "B5:B6", "B3"));
        InCulture("en-US", () => Drag(sheet, "E2", "E1"));
        InCulture("en-US", () => Drag(sheet, "F2:G2", "D2"));

        Column(sheet, "B3", 2).Should().Equal("3", "4");
        sheet.Document.GetCell(Cell("E1")).Should().Be("Item 1");
        sheet.Document.GetCell(Cell("D2")).Should().Be("-10");
        sheet.Document.GetCell(Cell("E2")).Should().Be("0", "the row's fill reaches E2, the cell before F2");
    }

    [Fact]
    public void Percents_StayPercents_AndTextIsCopied()
    {
        var sheet = Sheet("en-US", ("B2", "10%"), ("B3", "20%"), ("C2", "north"), ("C3", "south"));
        InCulture("en-US", () => Drag(sheet, "B2:B3", "B4"));
        InCulture("en-US", () => Drag(sheet, "C2:C3", "C5"));

        sheet.Document.GetCell(Cell("B4")).Should().Be("30%");
        sheet.Document.GetValue(Cell("B4")).Number.Should().BeApproximately(0.3, 1e-12);
        Column(sheet, "C4", 2).Should().Equal("north", "south");
    }

    [Fact]
    public void FillDown_StillCopies()
    {
        var sheet = Sheet("en-US", ("B2", "1"), ("B3", "3"));
        sheet.Selection = new SheetRange(Cell("B2"), Cell("B5"));
        InCulture("en-US", () => sheet.FillDown());

        Column(sheet, "B3", 3).Should().Equal("1", "1", "1");   // Ctrl+D copies the first row, as Excel's does
    }

    [Fact]
    public void TheHandleDraggedBack_ShadesAndClears_AsOneUndo()
    {
        var sheet = Sheet("en-US", ("B2", "1"), ("B3", "2"), ("B4", "3"), ("B5", "4"));
        sheet.Selection = new SheetRange(Cell("B2"), Cell("B5"));
        sheet.BeginFill();
        sheet.UpdateFill(Cell("B3"));

        sheet.FillClear.Should().Be(new SheetRange(Cell("B4"), Cell("B5")));
        sheet.FillTarget.Should().BeNull();
        sheet.CommitFill().Should().BeTrue();
        Column(sheet, "B2", 4).Should().Equal("1", "2", "", "");
        sheet.Selection.Should().Be(new SheetRange(Cell("B2"), Cell("B3")));

        sheet.Undo().Should().BeTrue();
        Column(sheet, "B2", 4).Should().Equal("1", "2", "3", "4");
    }

    [Fact]
    public void ADoubleClickedHandle_FillsDownToTheDataBesideIt()
    {
        var cells = Enumerable.Range(2, 9).Select(row => ($"A{row}", $"name {row}")).Append(("B2", "1")).Append(("B3", "2")).ToArray();
        var sheet = Sheet("en-US", cells);
        sheet.Selection = new SheetRange(Cell("B2"), Cell("B3"));

        InCulture("en-US", () => sheet.FillToData()).Should().BeTrue();

        Column(sheet, "B4", 7).Should().Equal("3", "4", "5", "6", "7", "8", "9");
        sheet.Document.GetCell(Cell("B11")).Should().BeEmpty();
        sheet.Selection.Should().Be(new SheetRange(Cell("B2"), Cell("B10")));
    }

    [Fact]
    public void ADoubleClickedHandle_WithNothingBeside_FillsNothing()
    {
        var sheet = Sheet("en-US", ("C2", "1"));
        sheet.Selection = new SheetRange(Cell("C2"));

        sheet.FillToData().Should().BeFalse();
        sheet.Filling.Should().BeFalse();
    }

    [Theory]
    [InlineData("en-US", "0:03", "0:02", "0:01")]
    [InlineData("en-US", "0:30", "0:20", "0:10")]
    [InlineData("pt-BR", "00:07", "00:05", "00:03")]
    [InlineData("pt-BR", "00:00:03", "00:00:02", "00:00:01")]
    [InlineData("pt-BR", "00:13", "00:12", "00:11")]
    [InlineData("pt-BR", "00:59", "00:58", "00:57")]
    public void ATimesSeriesDownToMidnight_StaysATimeOfDay(string culture, string first, string second, string third)
    {
        var sheet = Sheet(culture, ("B2", first), ("B3", second), ("B4", third));
        InCulture(culture, () => Drag(sheet, "B2:B4", "B20"));

        // Every cell after the three is a time of day, whatever a step of a fraction leaves of the serial: a serial
        // a hair below midnight is 00:00, never the day before.
        for (var row = 5; row <= 20; row++)
        {
            var cell = Cell("B" + row);
            var value = sheet.Document.GetValue(cell);
            value.Kind.Should().Be(SheetValueKind.Date, "B{0} is a time", row);
            value.Number.Should().BeInRange(0, 1, "B{0} is a time of the same day", row).And.NotBe(1, "B{0} is not a day", row);
        }
    }
}
