/**
 * FOR SPECS: a sheet's calculator and the help it gives the entry, the twin's `ISheetEntryAssist`, over a fixed text
 * grammar, so the web's specs can write a formula with help (#989) without the formula package. The grammar is the
 * smallest the scenarios need: A1 references with their `$` anchors, ranges joined by `:`, texts between quotes, and a
 * catalogue of two functions, `SUM(number1, [number2], ...)` and `COUNT(value1, [value2], ...)`.
 *
 * It is NOT the real assist. `FormulaEntryAssist` is the formula package's, compiled by eqc and proved twin against
 * .NET by FormulaEntryAssistConformanceTests. What the specs that use this one prove is what CARRIES that help: the
 * door handing keys, compositions and presses to the controller, and the spreadsheet family drawing the references,
 * the pointed range, the list and the hint from what the controller holds.
 *
 * Nothing in the runtime imports it, so no bundle carries it.
 */

import { CellRef } from './components/CellRef';
import { CodeCompletionItem } from './components/CodeCompletionItem';
import { CodeCompletionList } from './components/CodeCompletionList';
import { CodeDocument } from './components/CodeDocument';
import { CodePosition } from './components/CodePosition';
import { CodeRange } from './components/CodeRange';
import { CodeSignature } from './components/CodeSignature';
import { CodeSignatureHelp } from './components/CodeSignatureHelp';
import { CodeSignatureParameter } from './components/CodeSignatureParameter';
import type { ISheetCalculator } from './components/ISheetCalculator';
import type { ISheetEntryAssist } from './components/ISheetEntryAssist';
import type { SheetDocument } from './components/SheetDocument';
import { SheetEntryReading } from './components/SheetEntryReading';
import { SheetRange } from './components/SheetRange';
import type { SheetRecalculation } from './components/SheetRecalculation';
import { SheetReferenceMark } from './components/SheetReferenceMark';
import { SheetValue } from './components/SheetValue';

/** The two functions the grammar knows, each its parameters, the last of which repeats. */
const CATALOGUE: Record<string, [string, string]> = {
  SUM: ['number1', 'number2'],
  COUNT: ['value1', 'value2'],
};

/** A reference: a cell, or two joined by `:`, each with its optional `$` anchors. */
const REFERENCE = /\$?[A-Z]{1,3}\$?[0-9]+(?::\$?[A-Z]{1,3}\$?[0-9]+)?/g;

/** What may stand before an operand: where a pointed reference goes. */
const OPERAND_STARTS = '=+-*/^&(,<>';

/** The parts of a formula outside its quoted texts, as runs of [start, end). */
function outsideTexts(text: string): [number, number][] {
  const runs: [number, number][] = [];
  let from = 0;
  let quoted = false;
  for (let i = 0; i < text.length; i++) {
    if (text[i] !== '"') continue;
    if (!quoted) runs.push([from, i]);
    else from = i + 1;
    quoted = !quoted;
  }
  if (!quoted) runs.push([from, text.length]);
  return runs;
}

/** Every reference of a formula outside its texts: where it stands, and what it reads as written. */
function referencesIn(text: string): { start: number; end: number; written: string }[] {
  const found: { start: number; end: number; written: string }[] = [];
  for (const [from, to] of outsideTexts(text)) {
    const part = text.slice(from, to);
    for (const match of part.matchAll(REFERENCE)) {
      const start = from + match.index!;
      const end = start + match[0].length;
      // Part of a longer name (SUM2) or a call (A1() is no reference.
      if (start > 0 && /[A-Za-z0-9_.]/.test(text[start - 1])) continue;
      if (end < text.length && /[A-Za-z0-9_(]/.test(text[end])) continue;
      found.push({ start, end, written: match[0] });
    }
  }
  return found;
}

function rangeOf(written: string): SheetRange {
  const [from, to] = written.replaceAll('$', '').split(':');
  const anchor = CellRef.parseA1(from)!;
  return new SheetRange(anchor, to === undefined ? anchor : CellRef.parseA1(to)!);
}

/** A1 → $A$1 → A$1 → $A1 → A1, Excel's F4. */
function cycled(cell: string): string {
  const [, column, row] = /^\$?([A-Z]+)\$?([0-9]+)$/.exec(cell)!;
  const absoluteColumn = cell.startsWith('$');
  const absoluteRow = cell.slice(1).includes('$');
  if (!absoluteColumn && !absoluteRow) return `$${column}$${row}`;
  if (absoluteColumn && absoluteRow) return `${column}$${row}`;
  if (absoluteRow) return `$${column}${row}`;
  return `${column}${row}`;
}

/** The calls open before `offset`, innermost last: where each name starts, and the argument the offset is on. */
function callsBefore(text: string, offset: number): { name: string; start: number; argument: number }[] {
  const open: { name: string; start: number; argument: number }[] = [];
  let quoted = false;
  for (let i = 0; i < offset; i++) {
    const character = text[i];
    if (character === '"') quoted = !quoted;
    if (quoted) continue;
    if (character === '(') {
      const name = /[A-Z]+$/i.exec(text.slice(0, i))?.[0] ?? '';
      open.push({ name: name.toUpperCase(), start: i - name.length, argument: 0 });
    } else if (character === ')') open.pop();
    else if (character === ',' && open.length > 0) open[open.length - 1].argument++;
  }
  return open.filter((call) => call.name.length > 0);
}

const at = (column: number) => new CodePosition(0, column);

export class TestFormulaAssist implements ISheetEntryAssist {
  readonly completion = {
    triggerCharacters: [] as string[],
    completeAsync: async (document: CodeDocument, position: CodePosition) => this.names(document.text, position),
    resolveAsync: async (item: CodeCompletionItem) => item,
  };

  readonly signatures = {
    signatureTriggerCharacters: ['('],
    signatureRetriggerCharacters: [','],
    signatureHelpAsync: async (document: CodeDocument, position: CodePosition) => this.hint(document.text, position),
  };

  references(text: string): SheetReferenceMark[] {
    if (!text.startsWith('=')) return [];
    const tints = new Map<string, number>();
    return referencesIn(text).map(({ start, end, written }) => {
      const range = rangeOf(written);
      const key = `${range.topLeft.toA1()}:${new CellRef(range.bottomRow, range.rightCol).toA1()}`;
      if (!tints.has(key)) tints.set(key, tints.size);
      return new SheetReferenceMark(new CodeRange(at(start), at(end)), range, tints.get(key)!);
    });
  }

  referenceSlot(text: string, caret: CodePosition): CodeRange | null {
    if (!text.startsWith('=')) return null;
    const before = text.slice(0, caret.column).trimEnd();
    if ((before.split('"').length - 1) % 2 === 1) return null;
    return OPERAND_STARTS.includes(before[before.length - 1]) ? new CodeRange(caret, caret) : null;
  }

  callStart(text: string, caret: CodePosition): CodePosition | null {
    if (!text.startsWith('=')) return null;
    const calls = callsBefore(text, caret.column);
    return calls.length === 0 ? null : at(calls[calls.length - 1].start);
  }

  cycleAnchor(text: string, selection: CodeRange): [string, CodeRange] {
    const caret = Math.max(selection.anchor.column, selection.focus.column);
    const reference = referencesIn(text).find(({ start, end }) => start <= caret && caret <= end);
    if (reference === undefined) return [text, selection];
    const written = reference.written.split(':').map(cycled).join(':');
    return [
      text.slice(0, reference.start) + written + text.slice(reference.end),
      new CodeRange(at(reference.start), at(reference.start + written.length)),
    ];
  }

  private names(text: string, caret: CodePosition): CodeCompletionList {
    const word = /[A-Za-z]+$/.exec(text.slice(0, caret.column));
    if (!text.startsWith('=') || word === null) return new CodeCompletionList([], true);
    const start = caret.column - word[0].length;
    if (this.referenceSlot(text, at(start)) === null) return new CodeCompletionList([], true);
    const typed = word[0].toUpperCase();
    const items = Object.keys(CATALOGUE)
      .filter((name) => name.startsWith(typed))
      .sort()
      .map((name) => {
        const item = new CodeCompletionItem(name, 'function');
        item.insertText = `${name}(`;
        item.sortText = name;
        item.replacing = new CodeRange(at(start), caret);
        return item;
      });
    return new CodeCompletionList(items, true);
  }

  private hint(text: string, caret: CodePosition): CodeSignatureHelp | null {
    if (!text.startsWith('=')) return null;
    const calls = callsBefore(text, caret.column);
    const call = calls[calls.length - 1];
    const parameters = call === undefined ? undefined : CATALOGUE[call.name];
    if (call === undefined || parameters === undefined) return null;
    const [first, second] = parameters;
    const signature = new CodeSignature(`${call.name}(${first}, [${second}], ...)`);
    signature.parameters = [new CodeSignatureParameter(first), new CodeSignatureParameter(`[${second}]`)];
    const help = new CodeSignatureHelp([signature]);
    help.activeParameter = Math.min(call.argument, 1);
    return help;
  }
}

/**
 * A calculator that claims what begins with `=` and evaluates nothing (every formula reads 0): what the specs need of
 * one is the help it hands the entry, {@link TestFormulaAssist}.
 */
export class TestFormulaCalculator implements ISheetCalculator {
  holder: SheetDocument | null = null;
  readonly circular: CellRef[] = [];
  readonly assist = new TestFormulaAssist();

  claims(input: string): boolean {
    return input.startsWith('=');
  }

  bind(): void {}

  recalculate(step: SheetRecalculation): void {
    for (const cell of step.written) {
      if (step.owed(cell)) step.hold(cell, SheetValue.fromNumber(0));
    }
  }

  shift(): never[] {
    return [];
  }

  relocate(input: string): string {
    return input;
  }

  move(): never[] {
    return [];
  }

  store(typed: string): SheetEntryReading {
    return new SheetEntryReading(typed, 'none');
  }

  display(input: string): string {
    return input;
  }
}
