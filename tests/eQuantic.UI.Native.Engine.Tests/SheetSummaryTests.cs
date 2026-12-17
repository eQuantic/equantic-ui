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
    /// hundred million, and a key that moves nothing reads it from the cache. Counted in
    /// <see cref="SheetController.SummaryReads"/>, never timed (#2508): a ceiling of 5 ms on the cached read failed on a
    /// shared Linux runner that took 7.7 ms to answer from the cache, and a test decides on what happened, never on the
    /// clock (#2085). A summary walking the sheet reads its hundred million cells, and one reading again on every key
    /// reads the hundred thousand once more.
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

        var before = sheet.SummaryReads;
        var summary = InCulture("pt-BR", () => sheet.Summary);
        summary.Should().Be(new SheetSummary(100_000, 100_000, 150_000m, 1.5m));
        (sheet.SummaryReads - before).Should().Be(100_000,
            "a whole sheet selected costs the cells it holds, never the sheet's hundred million");

        // Counted from before the key, so a key that read the summary itself would count too.
        var read = sheet.SummaryReads;
        ((ISheetSurfaceModel)sheet).HandleKey("Backspace", KeyModifiers.Command, KeyboardConvention.Standard, null);
        var cached = InCulture("pt-BR", () => sheet.Summary);
        cached.Should().Be(summary);
        sheet.SummaryReads.Should().Be(read, "nothing moved, so nothing is read again");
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

        var before = sheet.SummaryReads;
        var covered = 0;
        for (var row = 10; row < 60; row++)
        {
            sheet.Selection = new SheetRange(Cell("B2"), new CellRef(row, 3));
            _ = sheet.Summary;
            covered += row * 3;
        }

        sheet.Summary.Should().Be(new SheetSummary(59 * 3, 59 * 3, 59 * 3 * 2, 2));
        // Fifty moves of a drag, counted rather than timed (#2508): each reads the cells its range covers, from B2 to
        // the row it reached, and never the sheet's million cells in use, which reading took 1.4 s.
        (sheet.SummaryReads - before).Should().Be(covered, "a move reads the cells its range covers, never the sheet's");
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
