using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The seam a formula engine plugs into runs alike in the bundle's twin (#989, 7b): a step recalculates once, what
/// follows a write is evaluated once and in order, an input an import loaded is followed, and a calculator serves one
/// document. The calculator gives each value back through the step the document hands it. The calculator is a few lines of JavaScript over a fixed graph, the twin's own side of the interface; the
/// same scenarios run in .NET in <c>SheetCalculationStepsTests</c> against <c>SummingCalculator</c>, which holds the
/// expected facts.
/// </summary>
public class SheetStepTwinTests
{
    private static string Runtime() =>
        ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");

    private static void OnBun() =>
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");

    /// <summary>A calculator whose formulas are a table: each input names what it reads (rectangles of row, column,
    /// row, column) and how it computes from the numbers read. It answers what follows by walking the table.</summary>
    private const string Calculator = """
        class Calculator {
          constructor(table) { this.table = table; this.bound = new Map(); this.evaluated = []; this.asked = []; this.holder = null; this.circular = []; this.assist = null; }
          claims(input) { return input.startsWith('='); }
          bind(cell, input) { this.bound.delete(cell.key); if (this.claims(input)) this.bound.set(cell.key, this.table[input]); }
          reads(key, cell) { return this.bound.get(key).reads.some(([r1, c1, r2, c2]) => cell.row >= r1 && cell.row <= r2 && cell.col >= c1 && cell.col <= c2); }
          compute(step, cell) {
            this.evaluated.push(cell.toA1());
            const formula = this.bound.get(cell.key);
            const numbers = formula.reads.map(([r1, c1, r2, c2]) => { let sum = 0; for (let r = r1; r <= r2; r++) for (let c = c1; c <= c2; c++) { const v = step.document.getValue(new CellRef(r, c)); if (v.kind === 'number') sum += v.number; } return sum; });
            step.hold(cell, SheetValue.fromNumber(formula.compute(numbers)));
          }
          recalculate(step) {
            this.asked.push(step.written.length);
            const order = this.follows(step.written);
            const ordered = new Set(order.map(cell => cell.key));
            for (const cell of step.written) if (step.owed(cell) && !ordered.has(cell.key)) this.compute(step, cell);
            for (const cell of order) this.compute(step, cell);
          }
          follows(changed) {
            const following = []; const seen = new Set(); const frontier = [...changed];
            while (frontier.length > 0) { const read = frontier.shift(); for (const key of this.bound.keys()) if (!seen.has(key) && this.reads(key, read)) { seen.add(key); following.push(key); frontier.push(CellRef.fromKey(key)); } }
            const order = []; const pending = [...following];
            while (pending.length > 0) {
              const ready = pending.filter(key => !pending.some(other => other !== key && this.reads(key, CellRef.fromKey(other)))).sort((a, b) => (a < b ? -1 : 1));
              if (ready.length === 0) break;
              for (const key of ready) { order.push(CellRef.fromKey(key)); pending.splice(pending.indexOf(key), 1); }
            }
            return order;
          }
          shift() { return []; } relocate(input) { return input; } move() { return []; } display(input) { return input; }
        }
        const table = {
          '=A1*2': { reads: [[0, 0, 0, 0]], compute: n => n[0] * 2 },
          '=B1+1': { reads: [[0, 1, 0, 1]], compute: n => n[0] + 1 },
          '=5*5': { reads: [], compute: () => 25 },
          '=SUM(A1:A1000)': { reads: [[0, 0, 999, 0]], compute: n => n[0] },
        };
        """;

    private static string Run(string scenario)
    {
        var program = $$"""
            import { CellRef, SheetController, SheetDocument, SheetValue } from '{{Runtime()}}';
            {{Calculator}}
            {{scenario}}
            """;
        return JsExecutor.Run(program, timeoutMs: 120_000).Trim();
    }

    [SkippableFact]
    public void OnlyWhatFollows_IsEvaluated_EachOnce_InOrder()
    {
        OnBun();
        var result = Run("""
            const calculator = new Calculator(table);
            const document = new SheetDocument(100, 10);
            document.calculator = calculator;
            document.setCell(new CellRef(0, 0), '1');
            document.setCell(new CellRef(0, 1), '=A1*2');
            document.setCell(new CellRef(0, 2), '=B1+1');
            document.setCell(new CellRef(0, 3), '=5*5');
            calculator.evaluated.length = 0;
            document.setCell(new CellRef(0, 0), '3');
            console.log([0, 1, 2, 3].map(col => document.getValue(new CellRef(0, col)).number).join(',') + '|' + calculator.evaluated.join(','));
            """);

        result.Should().Be("3,6,7,25|B1,C1");
    }

    [SkippableFact]
    public void AStep_RecalculatesOnce_WhateverItWrote()
    {
        OnBun();
        var result = Run("""
            const calculator = new Calculator(table);
            const sheet = new SheetController(1100, 10, calculator);
            sheet.setCell(new CellRef(0, 2), '=SUM(A1:A1000)');
            calculator.evaluated.length = 0;
            calculator.asked.length = 0;
            sheet.paste(Array.from({ length: 1000 }, (_, i) => String(i + 1)).join('\n'));
            const pasted = calculator.asked.join(',') + '|' + calculator.evaluated.join(',') + '|' + sheet.document.getValue(new CellRef(0, 2)).number;
            calculator.evaluated.length = 0;
            sheet.undo();
            const undone = calculator.evaluated.join(',') + '|' + sheet.document.getValue(new CellRef(0, 2)).number;
            calculator.evaluated.length = 0;
            sheet.redo();
            const redone = calculator.evaluated.join(',') + '|' + sheet.document.getValue(new CellRef(0, 2)).number;
            console.log([pasted, undone, redone].join(';'));
            """);

        result.Should().Be("1000|C1|500500;C1|0;C1|500500", "one walk, asked for the thousand cells the paste wrote together");
    }

    [SkippableFact]
    public void ALoadedValue_IsFollowed_AsOneThatWasComputed()
    {
        OnBun();
        var result = Run("""
            const calculator = new Calculator(table);
            const document = new SheetDocument(100, 10);
            document.calculator = calculator;
            document.setValue(new CellRef(0, 0), '5', SheetValue.fromNumber(5));
            document.setValue(new CellRef(0, 1), '=A1*2', SheetValue.fromNumber(99));
            const loaded = document.getValue(new CellRef(0, 1)).number + '|' + calculator.evaluated.join(',');
            document.setCell(new CellRef(0, 0), '6');
            console.log(loaded + ';' + document.getValue(new CellRef(0, 1)).number);
            """);

        result.Should().Be("99|;12");
    }

    [SkippableFact]
    public void ACalculator_ServesOneDocument_AndAWriteIsBoundBeforeAnything()
    {
        OnBun();
        var result = Run("""
            const calculator = new Calculator(table);
            const first = new SheetDocument(100, 10);
            first.calculator = calculator;
            const second = new SheetDocument(100, 10);
            let refused = 'no';
            try { second.calculator = calculator; } catch (error) { refused = error.constructor.name || 'threw'; }
            first.setCell(new CellRef(0, 1), '=A1*2');
            first.setCell(new CellRef(0, 1), '7');
            first.calculator = null;
            second.calculator = calculator;
            console.log([refused !== 'no', calculator.holder === second, calculator.bound.size].join('|'));
            """);

        result.Should().Be("true|true|0");
    }
}
