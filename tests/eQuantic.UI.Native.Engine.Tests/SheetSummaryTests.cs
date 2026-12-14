using System.Diagnostics;
using System.Globalization;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the status bar sums (#984): the cells in use the ranges cover, counted once, and the numbers and dates
/// among them, their values read in the page's culture when they were written (#987), with their sum and their
/// average.
/// </summary>
public class SheetSummaryTests
{
    private static CellRef Cell(string a1)
    {
        SheetReference.TryParse(a1, 1_048_576, CellRef.MaxCols, out var range).Should().BeTrue();
        return range.TopLeft;
    }

    private static T InCulture<T>(string culture, Func<T> read)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            return read();
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void Portuguese_ReadsItsDecimalComma()
    {
        var sheet = new SheetController(100, 10);
        var summary = InCulture("pt-BR", () =>
        {
            sheet.Document.SetCell(Cell("B2"), "7,01");
            sheet.Document.SetCell(Cell("B3"), "14,02");
            sheet.Document.SetCell(Cell("B4"), "texto");
            sheet.Selection = new SheetRange(Cell("B2"), Cell("B4"));
            return sheet.Summary;
        });

        summary.Should().Be(new SheetSummary(3, 2, 21.03m, 10.515m));
    }

    [Fact]
    public void English_ReadsItsGroups_AndNotACommaThatGroupsNothing()
    {
        var sheet = new SheetController(100, 10);
        var summary = InCulture("en-US", () =>
        {
            sheet.Document.SetCell(Cell("B2"), "7,01");
            sheet.Document.SetCell(Cell("B3"), "2.5");
            sheet.Document.SetCell(Cell("B4"), "-1e2");
            sheet.Document.SetCell(Cell("B5"), "1,000");
            sheet.Selection = new SheetRange(Cell("B2"), Cell("B5"));
            return sheet.Summary;
        });

        summary.Count.Should().Be(4);
        summary.Numbers.Should().Be(3, "`7,01` is text where the comma groups thousands, and `1,000` is a thousand");
        summary.Sum.Should().Be(902.5m);
    }

    [Fact]
    public void ADate_CountsAsANumber_AndABooleanDoesNot()
    {
        var sheet = new SheetController(100, 10);
        var summary = InCulture("en-US", () =>
        {
            sheet.Document.SetCell(Cell("B2"), "1/1/2026");
            sheet.Document.SetCell(Cell("B3"), "TRUE");
            sheet.Document.SetCell(Cell("B4"), "1");
            sheet.Selection = new SheetRange(Cell("B2"), Cell("B4"));
            return sheet.Summary;
        });

        summary.Should().Be(new SheetSummary(3, 2, 46024, 23012), "the first of January 2026 is Excel's serial 46023");
    }

    [Fact]
    public void OverlappingRanges_CountACellOnce()
    {
        var sheet = new SheetController(100, 10);
        sheet.Document.SetCell(Cell("B2"), "1");
        sheet.Document.SetCell(Cell("B3"), "2");
        sheet.Selection = new SheetRange(Cell("B2"), Cell("B3"));
        ISheetSurfaceModel model = sheet;
        // ⌘ on B3, dragged to B4: a second range over B3.
        model.HandlePointer(PointerPhase.Down, new Point(96 + 48, 2 * 28 + 14), KeyModifiers.Command, 1, PointerKind.Mouse);
        model.HandlePointer(PointerPhase.Move, new Point(96 + 48, 3 * 28 + 14), KeyModifiers.Command, 1, PointerKind.Mouse);
        model.HandlePointer(PointerPhase.Up, new Point(96 + 48, 3 * 28 + 14), KeyModifiers.Command, 1, PointerKind.Mouse);
        sheet.Ranges.Should().HaveCount(2);

        InCulture("en-US", () => sheet.Summary).Should().Be(new SheetSummary(2, 2, 3m, 1.5m));
    }

    [Fact]
    public void NoNumber_HasNoAverage()
    {
        var sheet = new SheetController(100, 10);
        sheet.Document.SetCell(Cell("B2"), "a");
        sheet.Document.SetCell(Cell("B3"), "b");
        sheet.Selection = new SheetRange(Cell("B2"), Cell("B3"));

        sheet.Summary.Should().Be(new SheetSummary(2, 0, 0m, null));
    }

    [Fact]
    public void TheSummary_FollowsTheValuesAndTheRanges()
    {
        var sheet = new SheetController(100, 10);
        sheet.Document.SetCell(Cell("B2"), "1");
        sheet.Document.SetCell(Cell("B3"), "2");
        sheet.Selection = new SheetRange(Cell("B2"), Cell("B3"));
        sheet.Summary.Sum.Should().Be(3);

        sheet.SetCell(Cell("B3"), "5");
        sheet.Summary.Sum.Should().Be(6, "a value changed");

        sheet.Selection = new SheetRange(Cell("B2"));
        sheet.Summary.Count.Should().Be(1, "the ranges changed");
    }

    /// <summary>
    /// The bench (#984): Excel's 1 048 576 rows by 100 columns, a hundred thousand cells in use (the first of
    /// the first rows), and the whole sheet selected. The summary reads the stored cells, never the sheet's
    /// hundred million, and a key that moves nothing reads it from the cache. The ceilings are an order of
    /// magnitude above what was measured, as the other sheet benches keep theirs, because CI machines are
    /// shared: what they catch is a summary that walks the sheet, or reads again on every key.
    /// </summary>
    [Fact]
    public void AWholeSheetSelected_CostsWhatItHolds_AndAKeyThatMovesNothingReadsNothing()
    {
        var sheet = new SheetController(1_048_576, 100);
        // Written in Portuguese, where 1,5 is a number: a value is read when it is written (#987), so the culture the
        // test host runs in, invariant on CI, must not decide it.
        InCulture("pt-BR", () =>
        {
            for (var row = 0; row < 100_000; row++)
                sheet.Document.SetCell(new CellRef(row, 0), "1,5");
            return 0;
        });
        sheet.SelectAll();

        var clock = Stopwatch.StartNew();
        var summary = InCulture("pt-BR", () => sheet.Summary);
        clock.Stop();
        summary.Should().Be(new SheetSummary(100_000, 100_000, 150_000m, 1.5m));
        // Measured at 13 ms on an M-series Mac, and 83 ms for the twin (spreadsheet-perf.spec.ts); a summary
        // walking the selection took 2.6 s, and 10.8 s in the twin. A million cells in use took the twin 262 ms
        // there and 4.2 s on a shared CI runner, whose heap the cells filled.
        clock.Elapsed.TotalMilliseconds.Should().BeLessThan(1000);

        ((ISheetSurfaceModel)sheet).HandleKey("Backspace", KeyModifiers.Command, KeyboardConvention.Standard, null);
        var again = Stopwatch.StartNew();
        var cached = InCulture("pt-BR", () => sheet.Summary);
        again.Stop();
        cached.Should().Be(summary);
        again.Elapsed.TotalMilliseconds.Should().BeLessThan(5, "nothing moved, so nothing is read again");
    }

    [Fact]
    public void ASumPastWhatADecimalHolds_HasNoSumAndNoAverage_AndThrowsNothing()
    {
        var sheet = new SheetController(100, 10);
        sheet.Document.SetCell(Cell("B2"), "79228162514264337593543950335");
        sheet.Document.SetCell(Cell("B3"), "79228162514264337593543950335");
        sheet.Selection = new SheetRange(Cell("B2"), Cell("B3"));

        InCulture("en-US", () => sheet.Summary).Should().Be(new SheetSummary(2, 2, null, null));
    }

    [Fact]
    public void ARangeOverALargeSheet_CostsWhatItCovers()
    {
        // A drag reaches a new cell on every move, and each move reads the summary again: over a million cells
        // in use, a range of a few cells reads those cells, never the sheet's (#984).
        var sheet = new SheetController(100_000, 100);
        for (var row = 0; row < 100_000; row++)
            for (var col = 0; col < 10; col++)
                sheet.Document.SetCell(new CellRef(row, col), "2");
        sheet.Selection = new SheetRange(Cell("B2"), Cell("D10"));
        _ = sheet.Summary;

        var clock = Stopwatch.StartNew();
        for (var row = 10; row < 60; row++)
        {
            sheet.Selection = new SheetRange(Cell("B2"), new CellRef(row, 3));
            _ = sheet.Summary;
        }
        clock.Stop();

        sheet.Summary.Should().Be(new SheetSummary(59 * 3, 59 * 3, 59 * 3 * 2, 2));
        // Fifty moves of a drag; reading the sheet's million cells each time took 1.4 s.
        clock.Elapsed.TotalMilliseconds.Should().BeLessThan(500);
    }

    [Fact]
    public void AChangeOfCulture_KeepsTheValuesRead()
    {
        var sheet = new SheetController(100, 10);
        InCulture("pt-BR", () =>
        {
            sheet.Document.SetCell(Cell("B2"), "7,01");
            sheet.Document.SetCell(Cell("B3"), "14,02");
            return 0;
        });
        sheet.Selection = new SheetRange(Cell("B2"), Cell("B3"));

        InCulture("en-US", () => sheet.Summary).Should().Be(new SheetSummary(2, 2, 21.03m, 10.515m),
            "a value is read when it is written, as Excel keeps it");
    }
}
