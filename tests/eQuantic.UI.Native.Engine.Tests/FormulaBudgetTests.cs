using System.Diagnostics;
using System.Text.Json.Nodes;
using eQuantic.UI.Sheet;
using eQuantic.UI.Sheet.Formulas;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The formula engine's budget, in .NET (#989, "Recalculation touches only what follows"): a chain of 100 000 cells whose
/// head changes is recalculated within 100 ms when the record in <c>tests/Fixtures/formulas.budget.json</c> is written, and
/// every run, the chain's load (which binds every formula) included, within an order of magnitude above that record. The runtime's half is
/// <c>FormulaBudgetConformanceTests</c>, under Bun, with 400 ms. Measured here, in the engine, and never in a browser pane,
/// whose animation frames are throttled.
/// <para>
/// The same budget holds for two more chains (#2212): one with a volatile cell in its middle, and one whose middle reads
/// the cell above through a reference it computes, which no edge puts before it, so it waits for the half of the chain
/// that is before it. That a chain with many such cells computes each cell once is counted, not timed, in
/// <see cref="FormulaWalkTests"/>.
/// </para>
/// <para>
/// A time is the FASTEST of a few runs, since a loaded machine slows a run and never makes one faster, and the budget is
/// what the engine can do, not what a busy machine happened to let it. A chain evaluated by recursion does not get as far as
/// a time: a precedent is evaluated before its dependent by calling down the chain, and 100 000 frames are more than the stack
/// holds (the walk is Kahn's, from a queue and a counter, <c>FormulaWalk</c>).
/// </para>
/// </summary>
[Collection(PerfHarnessCollection.Name)]
public class FormulaBudgetTests(ITestOutputHelper output)
{
    private const int Length = 100_000;

    /// <summary>The spec's: a chain whose head changes is recalculated within this many milliseconds in .NET.</summary>
    private const double RecalculationBudget = 100;

    /// <summary>How far above its record a run may go before it fails: an order of magnitude, the perf harness's rule for a
    /// time read on any machine (<see cref="SpreadsheetPerfTests"/>). A shared runner measured the runtime's chain three
    /// times slower than the machine that recorded it.</summary>
    private const double Alarm = 10;

    /// <summary>How many times the chain is loaded, and how many times its head is changed, the fastest of each being the time.</summary>
    private const int Loads = 3;

    private const int Changes = 5;

    private static CellRef At(int row) => new(row, 0);

    private static SheetDocument Empty(int rows) => new(rows, 4) { Calculator = new FormulaCalculator() };

    /// <summary>The chain's middle, where the chains that are not all alike differ.</summary>
    private const int Middle = Length / 2;

    /// <summary>A calculator with two functions of an app's own, both volatile: <c>NOTHING()</c> answers 0, and
    /// <c>AT(text)</c> the cell a text names.</summary>
    private static FormulaCalculator Calculator() => new(FormulaCatalog.Standard
        .With(new FormulaFunction("NOTHING", [], _ => SheetValue.FromNumber(0), Volatile: true))
        .With(new FormulaFunction("AT", [new FormulaParameter("text")],
            args => FormulaOperand.FromReference(new SheetRange(CellRef.ParseA1(args.Text(0))!.Value)), Volatile: true)));

    /// <summary>The chain, loaded in one step as an app loads a workbook: A1 is 1 and each A(n) is <c>=A(n-1)+1</c>, but the
    /// middle one where it is given.</summary>
    private static (SheetDocument Document, double Milliseconds) LoadedChain(string? middle = null)
    {
        var document = Empty(Length + 1);
        if (middle is not null) document.Calculator = Calculator();
        var clock = Stopwatch.StartNew();
        using (document.BeginStep())
        {
            document.SetCell(At(0), "1");
            for (var row = 1; row < Length; row++)
                document.SetCell(At(row), row == Middle && middle is not null ? middle : "=A" + row + "+1");
        }
        return (document, clock.Elapsed.TotalMilliseconds);
    }

    private static (double Milliseconds, SheetDocument Document) FastestLoad(string? middle = null)
    {
        var fastest = double.MaxValue;
        SheetDocument? last = null;
        for (var load = 0; load < Loads; load++)
        {
            var (document, milliseconds) = LoadedChain(middle);
            document.GetValue(At(Length - 1)).Number.Should().Be(Length, "the last cell counts the chain");
            fastest = Math.Min(fastest, milliseconds);
            last = document;
        }
        return (fastest, last!);
    }

    [Theory]
    [InlineData("recalculationMilliseconds", null)]
    [InlineData("volatileRecalculationMilliseconds", "=A50000+1+NOTHING()")]
    [InlineData("waitingRecalculationMilliseconds", "=AT(\"A50000\")+1")]
    public void AChainOfAHundredThousandCells_IsRecalculatedWithinItsBudget(string figure, string? middle)
    {
        var (_, document) = FastestLoad(middle);

        var fastest = double.MaxValue;
        for (var change = 0; change < Changes; change++)
        {
            var head = 2 + change;
            var clock = Stopwatch.StartNew();
            document.SetCell(At(0), head.ToString());
            fastest = Math.Min(fastest, clock.Elapsed.TotalMilliseconds);
            document.GetValue(At(Length - 1)).Number.Should().Be(Length + head - 1, "the head's change reached the end of the chain");
        }

        output.WriteLine($"{Length} cells in .NET, {middle ?? "all alike"}: head changed and recalculated in {fastest:F1} ms (budget {RecalculationBudget} ms)");
        if (FormulaBudgetRecord.Updating)
        {
            // The budget is held where the record is made, a deliberate measurement: a record above it is refused.
            fastest.Should().BeLessThanOrEqualTo(RecalculationBudget,
                "a chain of 100 000 cells whose head changes is recalculated within 100 ms in .NET, whatever the depth of the chain");
            var section = FormulaBudgetRecord.Read()["dotNet"] as JsonObject ?? new JsonObject();
            section[figure] = Math.Ceiling(fastest);
            FormulaBudgetRecord.Record("dotNet", Length, section);
            return;
        }

        var recorded = (double)FormulaBudgetRecord.Of("dotNet")[figure]!;
        fastest.Should().BeLessThanOrEqualTo(Alarm * recorded,
            $"recalculating the chain costs an order of magnitude above its record ({recorded} ms) at most, on any machine");
    }

    [Fact]
    public void LoadingAChainOfAHundredThousandCells_CostsAnOrderOfMagnitudeAboveItsRecordAtMost()
    {
        var (fastest, _) = FastestLoad();

        output.WriteLine($"{Length} cells in .NET: bound and computed in {fastest:F0} ms");
        if (FormulaBudgetRecord.Updating)
        {
            var section = FormulaBudgetRecord.Read()["dotNet"] as JsonObject ?? new JsonObject();
            section["bindingMilliseconds"] = Math.Ceiling(fastest);
            FormulaBudgetRecord.Record("dotNet", Length, section);
            return;
        }

        var recorded = (double)FormulaBudgetRecord.Of("dotNet")["bindingMilliseconds"]!;
        fastest.Should().BeLessThanOrEqualTo(Alarm * recorded,
            $"loading the chain costs an order of magnitude above its record ({recorded} ms) at most, on any machine");
    }

    /// <summary>
    /// A sheet of running totals, <c>B(n) = SUM($A$1:A(n))</c> down the rows, is quadratic in Excel too: every total reads
    /// every cell above it, and a change of the first cell changes them all. It is benched and recorded and not budgeted
    /// (design decision 5), over <see cref="FormulaBudgetRecord.RunningTotalRows"/> rows with the answer checked, which is as
    /// many as it can be run in a suite: at 100 000 it is five billion reads.
    /// </summary>
    [Fact]
    public void ASheetOfRunningTotals_IsBenchedAndRecorded()
    {
        const int Rows = FormulaBudgetRecord.RunningTotalRows;
        var document = Empty(Rows + 1);
        var load = Stopwatch.StartNew();
        using (document.BeginStep())
        {
            for (var row = 0; row < Rows; row++)
            {
                document.SetCell(new CellRef(row, 0), "1");
                document.SetCell(new CellRef(row, 1), "=SUM($A$1:A" + (row + 1) + ")");
            }
        }
        load.Stop();
        document.GetValue(new CellRef(Rows - 1, 1)).Number.Should().Be(Rows, "the last total adds every cell above it");

        var recalculation = Stopwatch.StartNew();
        document.SetCell(new CellRef(0, 0), "3");
        recalculation.Stop();
        document.GetValue(new CellRef(Rows - 1, 1)).Number.Should().Be(Rows + 2, "the head's change reached the last total");

        output.WriteLine($"{Rows} running totals in .NET: bound and computed {load.ElapsedMilliseconds} ms, head changed and recalculated {recalculation.ElapsedMilliseconds} ms");
        var measured = new JsonObject
        {
            ["rows"] = Rows,
            ["bindingMilliseconds"] = Math.Ceiling(load.Elapsed.TotalMilliseconds),
            ["recalculationMilliseconds"] = Math.Ceiling(recalculation.Elapsed.TotalMilliseconds),
        };
        if (FormulaBudgetRecord.Updating)
        {
            var section = FormulaBudgetRecord.Read()["dotNet"] as JsonObject ?? new JsonObject();
            section["runningTotals"] = measured;
            FormulaBudgetRecord.Record("dotNet", Length, section);
            return;
        }

        var recorded = FormulaBudgetRecord.Of("dotNet")["runningTotals"] as JsonObject;
        recorded.Should().NotBeNull($"the sheet of running totals is recorded: run this test with {FormulaBudgetRecord.Variable}=1");
        ((int)recorded!["rows"]!).Should().Be(Rows, "the record was measured over another sheet");
    }

    /// <summary>
    /// <see cref="FormulaBudgetRecord.RunningTotalRows"/> exact lookups and as many conditional sums over as many rows are
    /// quadratic with no index by value: each reads the column it searches. The column's cells are read once a step for all
    /// of them (design decision 5), and the sheet is benched and recorded and never budgeted, like the running totals.
    /// </summary>
    [Fact]
    public void LookupsAndConditionalSums_AreBenchedAndRecorded()
    {
        const int Rows = FormulaBudgetRecord.RunningTotalRows;
        var document = Empty(Rows);
        var load = Stopwatch.StartNew();
        using (document.BeginStep())
        {
            for (var row = 0; row < Rows; row++)
            {
                var n = row + 1;
                document.SetCell(new CellRef(row, 0), n.ToString());
                document.SetCell(new CellRef(row, 1), n.ToString());
                document.SetCell(new CellRef(row, 2), $"=VLOOKUP(A{n},$A$1:$B${Rows},2,FALSE)");
                document.SetCell(new CellRef(row, 3), $"=SUMIF($A$1:$A${Rows},A{n},$B$1:$B${Rows})");
            }
        }
        load.Stop();
        document.GetValue(new CellRef(Rows - 1, 2)).Number.Should().Be(Rows, "the last lookup finds its row");
        document.GetValue(new CellRef(Rows - 1, 3)).Number.Should().Be(Rows, "the last sum meets its row alone");

        var recalculation = Stopwatch.StartNew();
        document.SetCell(new CellRef(0, 1), "3");
        recalculation.Stop();
        document.GetValue(new CellRef(0, 2)).Number.Should().Be(3, "the changed value reached its lookup");
        document.GetValue(new CellRef(0, 3)).Number.Should().Be(3, "the changed value reached its sum");

        output.WriteLine($"{Rows} lookups and {Rows} conditional sums in .NET: bound and computed {load.ElapsedMilliseconds} ms, one value changed and recalculated {recalculation.ElapsedMilliseconds} ms");
        var measured = new JsonObject
        {
            ["rows"] = Rows,
            ["bindingMilliseconds"] = Math.Ceiling(load.Elapsed.TotalMilliseconds),
            ["recalculationMilliseconds"] = Math.Ceiling(recalculation.Elapsed.TotalMilliseconds),
        };
        if (FormulaBudgetRecord.Updating)
        {
            var section = FormulaBudgetRecord.Read()["dotNet"] as JsonObject ?? new JsonObject();
            section["lookupsAndConditionalSums"] = measured;
            FormulaBudgetRecord.Record("dotNet", Length, section);
            return;
        }

        var recorded = FormulaBudgetRecord.Of("dotNet")["lookupsAndConditionalSums"] as JsonObject;
        recorded.Should().NotBeNull($"the sheet of lookups is recorded: run this test with {FormulaBudgetRecord.Variable}=1");
        ((int)recorded!["rows"]!).Should().Be(Rows, "the record was measured over another sheet");
    }
}
