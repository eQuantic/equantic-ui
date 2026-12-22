using System.Text.Json;
using System.Text.Json.Nodes;
using eQuantic.UI.Native.Engine.Tests;
using FluentAssertions;
using Xunit;
using Xunit.Abstractions;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The formula engine's budget in the runtime, under Bun (#989, "Recalculation touches only what follows"): a chain of
/// 100 000 cells whose head changes is recalculated within 400 ms when the record in <c>tests/Fixtures/formulas.budget.json</c>
/// is written, and every run, the chain's load (which binds every formula) included, within an order of magnitude above it, and so
/// are the chain with a volatile cell in its middle and the one whose middle waits for the half before it (#2212). The .NET half is
/// <c>FormulaBudgetTests</c>, with 100 ms. The time is read by the script that drives the twin, around the calls, and never
/// in a browser pane, whose animation frames are throttled.
/// <para>
/// The twin is the package's own sources through <c>AppBuild</c> (<see cref="FormulaTwin"/>), so what is timed is what an app
/// ships. A time is the FASTEST of a few runs, since a loaded machine slows a run and never makes one faster. And a chain
/// evaluated by recursion never gets to a time: Bun's stack ends well before 100 000 frames, in a <c>RangeError</c> the
/// answer carries instead of a number (<see cref="TheChain"/> asserts the answer of every run, not only its time).
/// </para>
/// </summary>
public class FormulaBudgetConformanceTests(ITestOutputHelper output)
{
    private const int Length = 100_000;

    /// <summary>The spec's: a chain whose head changes is recalculated within this many milliseconds in the runtime.</summary>
    private const double RecalculationBudget = 400;

    /// <summary>How far above its record a run may go before it fails: an order of magnitude, the perf harness's rule for a
    /// time read on any machine. A shared runner measured this chain at 621 ms against the 215 its record holds.</summary>
    private const double Alarm = 10;

    private const string Probe =
        """
        using System.Globalization;
        using eQuantic.UI.Sheet;
        using eQuantic.UI.Sheet.Formulas;

        namespace Probe;

        public static class ChainProbe
        {
            private static SheetDocument? _document;

            /// <summary>The chain, loaded in one step as an app loads a workbook: A1 is 1 and each A(n) is =A(n-1)+1, but the
            /// middle one where it is not empty, which may call two volatile functions of the app's own: NOTHING() answers
            /// 0, and AT(text) the cell a text names.</summary>
            public static void Bind(int length, string middle)
            {
                var document = new SheetDocument(length + 1, 4);
                document.Calculator = new FormulaCalculator(FormulaCatalog.Standard
                    .With(new FormulaFunction("NOTHING", [], _ => SheetValue.FromNumber(0), Volatile: true))
                    .With(new FormulaFunction("AT", [new FormulaParameter("text")],
                        args => FormulaOperand.FromReference(new SheetRange(CellRef.ParseA1(args.Text(0))!.Value)), Volatile: true)));
                using (document.BeginStep())
                {
                    document.SetCell(new CellRef(0, 0), "1");
                    for (var row = 1; row < length; row++)
                        document.SetCell(new CellRef(row, 0), row == length / 2 && middle != "" ? middle : "=A" + row + "+1");
                }
                _document = document;
            }

            public static void Change(int head) => _document!.SetCell(new CellRef(0, 0), head.ToString());

            public static double Last(int length) => _document!.GetValue(new CellRef(length - 1, 0)).Number;

            /// <summary>A column of ones with a running total beside each: B(n) is =SUM($A$1:A(n)).</summary>
            public static void BindTotals(int rows)
            {
                var document = new SheetDocument(rows + 1, 4);
                document.Calculator = new FormulaCalculator();
                using (document.BeginStep())
                {
                    for (var row = 0; row < rows; row++)
                    {
                        document.SetCell(new CellRef(row, 0), "1");
                        document.SetCell(new CellRef(row, 1), "=SUM($A$1:A" + (row + 1) + ")");
                    }
                }
                _document = document;
            }

            public static double LastTotal(int rows) => _document!.GetValue(new CellRef(rows - 1, 1)).Number;

            /// <summary>Keys and values down two columns, and beside each a lookup of its key and a conditional sum of
            /// it.</summary>
            public static void BindLookups(int rows)
            {
                var document = new SheetDocument(rows, 4);
                document.Calculator = new FormulaCalculator();
                using (document.BeginStep())
                {
                    for (var row = 0; row < rows; row++)
                    {
                        var n = row + 1;
                        document.SetCell(new CellRef(row, 0), n.ToString());
                        document.SetCell(new CellRef(row, 1), n.ToString());
                        document.SetCell(new CellRef(row, 2), "=VLOOKUP(A" + n + ",$A$1:$B$" + rows + ",2,FALSE)");
                        document.SetCell(new CellRef(row, 3), "=SUMIF($A$1:$A$" + rows + ",A" + n + ",$B$1:$B$" + rows + ")");
                    }
                }
                _document = document;
            }

            public static void Revalue(int value) => _document!.SetCell(new CellRef(0, 1), value.ToString());

            public static double Found(int row) => _document!.GetValue(new CellRef(row, 2)).Number;

            public static double Summed(int row) => _document!.GetValue(new CellRef(row, 3)).Number;
        }
        """;

    private const string Reach = "ChainProbe.Last(1).ToString()";

    private const string Import = "import { ChainProbe } from './out/ChainProbe.js';\n";

    /// <summary>What a driver measures: the fastest load, the fastest change of the head, and every answer it read.</summary>
    private sealed record Chain(double? Bind, double? Change, double Last, double[] Lasts, string? Threw);

    /// <summary>The chain loaded three times and its head changed five, each time read back, in the twin.</summary>
    private static Chain TheChain(FormulaTwin twin, string middle = "") =>
        JsonSerializer.Deserialize<Chain>(twin.Run("chain", Import,
            $$"""
            const now = () => performance.now();
            const length = {{Length}};
            const middle = {{JsonSerializer.Serialize(middle)}};
            const answer = { bind: null, change: null, last: 0, lasts: [], threw: null };
            const fastest = (was, took) => was === null ? took : Math.min(was, took);
            try {
              for (let load = 0; load < 3; load++) {
                const start = now();
                ChainProbe.bind(length, middle);
                answer.bind = fastest(answer.bind, now() - start);
              }
              answer.last = ChainProbe.last(length);
              for (let head = 2; head < 7; head++) {
                const start = now();
                ChainProbe.change(head);
                answer.change = fastest(answer.change, now() - start);
                answer.lasts.push(ChainProbe.last(length));
              }
            } catch (e) {
              answer.threw = String(e);
            }
            console.log(JSON.stringify(answer));
            """), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

    [SkippableTheory]
    [InlineData("recalculationMilliseconds", "")]
    [InlineData("volatileRecalculationMilliseconds", "=A50000+1+NOTHING()")]
    [InlineData("waitingRecalculationMilliseconds", "=AT(\"A50000\")+1")]
    public void AChainOfAHundredThousandCells_IsRecalculatedInTheRuntimeWithinItsBudget(string figure, string middle)
    {
        using var twin = new FormulaTwin(Reach, ("ChainProbe.cs", Probe));

        var chain = TheChain(twin, middle);

        chain.Threw.Should().BeNull("a chain of 100 000 cells is loaded and recalculated with no stack overflow, which a walk that recurses down it meets");
        chain.Last.Should().Be(Length, "the last cell counts the chain");
        chain.Lasts.Should().Equal(Enumerable.Range(2, 5).Select(head => (double)(Length + head - 1)),
            "each change of the head reached the end of the chain");
        output.WriteLine($"{Length} cells in the runtime, {(middle == "" ? "all alike" : middle)}: head changed and recalculated in {chain.Change!.Value:F1} ms (budget {RecalculationBudget} ms)");
        if (FormulaBudgetRecord.Updating)
        {
            // The budget is held where the record is made, a deliberate measurement: a record above it is refused.
            chain.Change!.Value.Should().BeLessThanOrEqualTo(RecalculationBudget,
                "a chain of 100 000 cells whose head changes is recalculated within 400 ms in the runtime, whatever the depth of the chain");
            var section = FormulaBudgetRecord.Read()["runtime"] as JsonObject ?? new JsonObject();
            section[figure] = Math.Ceiling(chain.Change!.Value);
            FormulaBudgetRecord.Record("runtime", Length, section);
            return;
        }

        var recorded = (double)FormulaBudgetRecord.Of("runtime")[figure]!;
        chain.Change!.Value.Should().BeLessThanOrEqualTo(Alarm * recorded,
            $"recalculating the chain costs an order of magnitude above its record ({recorded} ms) at most, on any machine");
    }

    [SkippableFact]
    public void LoadingAChainOfAHundredThousandCells_CostsAnOrderOfMagnitudeAboveItsRecordAtMostInTheRuntime()
    {
        using var twin = new FormulaTwin(Reach, ("ChainProbe.cs", Probe));

        var chain = TheChain(twin);

        chain.Threw.Should().BeNull("the chain is loaded and recalculated with no stack overflow");
        chain.Last.Should().Be(Length, "the chain was loaded");
        output.WriteLine($"{Length} cells in the runtime: bound and computed in {chain.Bind!.Value:F0} ms");
        if (FormulaBudgetRecord.Updating)
        {
            var section = FormulaBudgetRecord.Read()["runtime"] as JsonObject ?? new JsonObject();
            section["bindingMilliseconds"] = Math.Ceiling(chain.Bind!.Value);
            FormulaBudgetRecord.Record("runtime", Length, section);
            return;
        }

        var recorded = (double)FormulaBudgetRecord.Of("runtime")["bindingMilliseconds"]!;
        chain.Bind!.Value.Should().BeLessThanOrEqualTo(Alarm * recorded,
            $"loading the chain costs an order of magnitude above its record ({recorded} ms) at most, on any machine");
    }

    /// <summary>
    /// A sheet of running totals, <c>B(n) = SUM($A$1:A(n))</c> down the rows, is quadratic in Excel too, and is benched and
    /// recorded and never budgeted (design decision 5). The same rows as the .NET bench, with the answer checked.
    /// </summary>
    [SkippableFact]
    public void ASheetOfRunningTotals_IsBenchedAndRecordedInTheRuntime()
    {
        using var twin = new FormulaTwin(Reach, ("ChainProbe.cs", Probe));
        var rows = FormulaBudgetRecord.RunningTotalRows;

        var totals = JsonSerializer.Deserialize<JsonObject>(twin.Run("totals", Import,
            $$"""
            const rows = {{rows}};
            const answer = {};
            try {
              let start = performance.now();
              ChainProbe.bindTotals(rows);
              answer.bind = performance.now() - start;
              answer.last = ChainProbe.lastTotal(rows);
              start = performance.now();
              ChainProbe.change(3);
              answer.change = performance.now() - start;
              answer.changed = ChainProbe.lastTotal(rows);
            } catch (e) {
              answer.threw = String(e);
            }
            console.log(JSON.stringify(answer));
            """))!;

        totals["threw"].Should().BeNull("the sheet of running totals loads and recalculates");
        ((double)totals["last"]!).Should().Be(rows, "the last total adds every cell above it");
        ((double)totals["changed"]!).Should().Be(rows + 2, "the head's change reached the last total");
        output.WriteLine($"{rows} running totals in the runtime: bound and computed {(double)totals["bind"]!:F0} ms, head changed and recalculated {(double)totals["change"]!:F0} ms");
        var measured = new JsonObject
        {
            ["rows"] = rows,
            ["bindingMilliseconds"] = Math.Ceiling((double)totals["bind"]!),
            ["recalculationMilliseconds"] = Math.Ceiling((double)totals["change"]!),
        };
        if (FormulaBudgetRecord.Updating)
        {
            var section = FormulaBudgetRecord.Read()["runtime"] as JsonObject ?? new JsonObject();
            section["runningTotals"] = measured;
            FormulaBudgetRecord.Record("runtime", Length, section);
            return;
        }

        var recorded = FormulaBudgetRecord.Of("runtime")["runningTotals"] as JsonObject;
        recorded.Should().NotBeNull($"the sheet of running totals is recorded: run this test with {FormulaBudgetRecord.Variable}=1");
        ((int)recorded!["rows"]!).Should().Be(rows, "the record was measured over another sheet");
    }

    /// <summary>As many exact lookups and conditional sums as the running totals have rows, over as many rows: quadratic
    /// with no index by value, benched and recorded and never budgeted. The same sheet as the .NET bench.</summary>
    [SkippableFact]
    public void LookupsAndConditionalSums_AreBenchedAndRecordedInTheRuntime()
    {
        using var twin = new FormulaTwin(Reach, ("ChainProbe.cs", Probe));
        var rows = FormulaBudgetRecord.RunningTotalRows;

        var lookups = JsonSerializer.Deserialize<JsonObject>(twin.Run("lookups", Import,
            $$"""
            const rows = {{rows}};
            const answer = {};
            try {
              let start = performance.now();
              ChainProbe.bindLookups(rows);
              answer.bind = performance.now() - start;
              answer.found = ChainProbe.found(rows - 1);
              answer.summed = ChainProbe.summed(rows - 1);
              start = performance.now();
              ChainProbe.revalue(3);
              answer.change = performance.now() - start;
              answer.changed = [ChainProbe.found(0), ChainProbe.summed(0)];
            } catch (e) {
              answer.threw = String(e);
            }
            console.log(JSON.stringify(answer));
            """))!;

        lookups["threw"].Should().BeNull("the sheet of lookups loads and recalculates");
        ((double)lookups["found"]!).Should().Be(rows, "the last lookup finds its row");
        ((double)lookups["summed"]!).Should().Be(rows, "the last sum meets its row alone");
        lookups["changed"]!.AsArray().Select(value => (double)value!).Should().Equal(3, 3);
        output.WriteLine($"{rows} lookups and {rows} conditional sums in the runtime: bound and computed {(double)lookups["bind"]!:F0} ms, one value changed and recalculated {(double)lookups["change"]!:F0} ms");
        var measured = new JsonObject
        {
            ["rows"] = rows,
            ["bindingMilliseconds"] = Math.Ceiling((double)lookups["bind"]!),
            ["recalculationMilliseconds"] = Math.Ceiling((double)lookups["change"]!),
        };
        if (FormulaBudgetRecord.Updating)
        {
            var section = FormulaBudgetRecord.Read()["runtime"] as JsonObject ?? new JsonObject();
            section["lookupsAndConditionalSums"] = measured;
            FormulaBudgetRecord.Record("runtime", Length, section);
            return;
        }

        var recorded = FormulaBudgetRecord.Of("runtime")["lookupsAndConditionalSums"] as JsonObject;
        recorded.Should().NotBeNull($"the sheet of lookups is recorded: run this test with {FormulaBudgetRecord.Variable}=1");
        ((int)recorded!["rows"]!).Should().Be(rows, "the record was measured over another sheet");
    }
}
