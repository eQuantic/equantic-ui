/**
 * What a spreadsheet of 100 000 rows by 100 columns costs on the web: a keystroke, which builds the
 * sheet again, lowers it and reconciles the window, a scroll step inside the cells already built,
 * which moves the bands' layers and lowers nothing, and the status bar's summary of the whole sheet
 * selected, Excel's 1 048 576 rows by 100 columns over a hundred thousand cells in use, which a key that
 * moves nothing reads from the cache. Each is counted, never timed (#2508, #2510): a test decides on what happened,
 * never on the clock (#2085), and a shared runner's clock moves for reasons of its own. What the counts catch is a
 * sheet that lowers on every step, builds what it does not show, or writes every cell when one moved: the cells a key
 * keeps, the nodes it adds or removes, the attributes and texts it writes, and the cells the summary reads.
 */

import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { Spreadsheet } from './components/Spreadsheet';
import { SheetController } from './components/SheetController';
import { CellRef } from './components/CellRef';
import { SheetRange } from './components/SheetRange';
import { SizeValue } from './value-types';

/** Where the sheet's data and its window sit, deep under its first rows: a window found by a walk over the rows from
 * the first would ask its spans ninety thousand questions more there. */
const DEEP = 90_000;

/** What a key, a character or a step may ask the sheet's spans (#2510, the C# twin's `Questions`): a frame that finds
 * its window by a search and places the cells in it asks a few thousand here (2,926 for a key, 6,300 for a character,
 * 71 for a step that builds nothing), and a walk over the rows ninety thousand more. */
const QUESTIONS = 10_000;

/** The questions the sheet's two axes have been asked: what finding the window costs outside the tree. */
const asked = (sheet: SheetController) => sheet.document.rowSpans.asked + sheet.document.columnSpans.asked;

/** The frames the runtime asks for, run when the spec says: a flush timed by itself, with no wait. */
const frames: FrameRequestCallback[] = [];
const runFrames = () => {
  while (frames.length > 0) frames.shift()!(performance.now());
};

async function settle(): Promise<void> {
  for (let i = 0; i < 3; i++) {
    await Promise.resolve();
    runFrames();
  }
}

async function open(): Promise<{ grid: HTMLElement; view: HTMLElement; sheet: SheetController }> {
  const sheet = new SheetController(100_000, 100);
  for (let row = 0; row < 200; row++)
    for (let column = 0; column < 4; column++) sheet.document.setCell(new CellRef(DEEP + row, column), `r${row}c${column}`);
  // The window brought down to the data, as a selection made from code brings its cell into view.
  sheet.selection = new SheetRange(new CellRef(DEEP + 20, 0));
  const container = document.createElement('div');
  document.body.appendChild(container);
  new Spreadsheet(sheet, { width: SizeValue.fill, height: SizeValue.fill }).mount(container);
  const view = container.querySelector('[data-eq-table]') as HTMLElement;
  Object.defineProperty(view, 'clientWidth', { value: 1440, configurable: true });
  Object.defineProperty(view, 'clientHeight', { value: 900, configurable: true });
  await settle();
  // The keys reach the sheet through its door, the textarea that holds its stop of the Tab order.
  const grid = container.querySelector('.eq-sheet-surface textarea.eq-code-input') as HTMLElement;
  grid.focus = () => {};
  return { grid, view: container.querySelector('[data-eq-table]') as HTMLElement, sheet };
}

/** What a run of keys, characters or steps changed in the page: the nodes it added or removed, and the attributes and
 * the texts it wrote. Read from the page's own record of its mutations, so it is the same on a quiet machine and a
 * loaded one. */
async function changes(run: () => Promise<void>): Promise<{ nodes: number; writes: number }> {
  let nodes = 0;
  let writes = 0;
  const count = (records: MutationRecord[]) => {
    for (const record of records) {
      nodes += record.addedNodes.length + record.removedNodes.length;
      if (record.type === 'attributes' || record.type === 'characterData') writes++;
    }
  };
  const observer = new MutationObserver(count);
  observer.observe(document.body, { subtree: true, childList: true, attributes: true, characterData: true });
  await run();
  // What the last change queued and the observer has not delivered yet.
  count(observer.takeRecords());
  observer.disconnect();
  return { nodes, writes };
}

/** The cells the body's band holds: the same elements when nothing was lowered again. */
const cells = (view: HTMLElement) => [...view.children[0].firstElementChild!.children];

function key(grid: HTMLElement, name: string): void {
  grid.dispatchEvent(new KeyboardEvent('keydown', { key: name, bubbles: true, cancelable: true }));
}

function wheel(view: HTMLElement, deltaX: number, deltaY: number): void {
  view.dispatchEvent(new WheelEvent('wheel', { bubbles: true, cancelable: true, deltaX, deltaY }));
}

/** How long a test here may run before it counts as a hang, and nothing more (#2544). The gates are the counts above, so a
 * limit on the clock would be the one gate left that a shared runner decides: vitest's default of 5 s failed the typed
 * entry in a merge queue's run that took 9.3 s over this file's work, about 2 s on a quiet machine, with every count in
 * bounds. A test that never returns still ends here, named. */
const HANG_MS = 120_000;

describe('a spreadsheet of 100 000 × 100 on the web', { timeout: HANG_MS }, () => {
  const requestFrame = window.requestAnimationFrame;

  beforeEach(() => {
    document.body.innerHTML = '';
    frames.length = 0;
    window.requestAnimationFrame = ((callback: FrameRequestCallback) => frames.push(callback)) as never;
    window.matchMedia = ((query: string) => ({ matches: query.includes('reduce'), media: query })) as never;
  });

  afterEach(() => {
    window.requestAnimationFrame = requestFrame;
  });

  it('builds the window again on a keystroke, and nothing past it', async () => {
    const { grid, view, sheet } = await open();
    for (let i = 0; i < 5; i++) {
      key(grid, i % 2 === 0 ? 'ArrowRight' : 'ArrowLeft');
      await settle();
    }

    const before = cells(view);
    const keys = 40;
    // Each key's questions, so a walk on one key in forty is not averaged away.
    const questions: number[] = [];
    const changed = await changes(async () => {
      for (let i = 0; i < keys; i++) {
        const asking = asked(sheet);
        key(grid, i % 2 === 0 ? 'ArrowRight' : 'ArrowLeft');
        await settle();
        questions.push(asked(sheet) - asking);
      }
    });
    const after = cells(view);

    expect(sheet.activeCell).toEqual(new CellRef(DEEP + 20, 1));
    expect(after.length, 'the window and its overscan, never a row or a column whole').toBeLessThan(1500);
    expect(after.length, 'the window was built').toBeGreaterThan(100);
    expect(after.length).toBe(before.length);
    expect(after.every((cell, index) => cell === before[index]), 'a keystroke keeps every cell it built').toBe(true);
    expect(changed.nodes, 'a keystroke adds and removes no node').toBe(0);
    expect(changed.writes / keys, 'a keystroke writes what moved, never every cell').toBeLessThan(after.length);
    expect(Math.max(...questions), 'a keystroke finds its window without a walk over the rows').toBeLessThan(QUESTIONS);
  });

  it('builds the window and its editor again on a character typed into an entry', async () => {
    const { grid, view, sheet } = await open();
    const type = (text: string) =>
      grid.dispatchEvent(new InputEvent('beforeinput', { inputType: 'insertText', data: text, bubbles: true, cancelable: true }));
    for (let i = 0; i < 5; i++) {
      type('w');
      await settle();
    }

    const before = cells(view);
    const keys = 40;
    const questions: number[] = [];
    const changed = await changes(async () => {
      for (let i = 0; i < keys; i++) {
        const asking = asked(sheet);
        type(i % 2 === 0 ? 'a' : 'b');
        await settle();
        questions.push(asked(sheet) - asking);
      }
    });
    const after = cells(view);

    expect(sheet.editing).toBe(true);
    expect(sheet.entry.document.text.length).toBe(45);
    expect(after.length).toBe(before.length);
    expect(after.every((cell, index) => cell === before[index]), 'a character keeps every cell it built').toBe(true);
    expect(changed.nodes, 'a character adds and removes no node').toBe(0);
    expect(changed.writes / keys, 'a character writes its editor, never every cell').toBeLessThan(after.length);
    expect(Math.max(...questions), 'a character finds its window without a walk over the rows').toBeLessThan(QUESTIONS);
  });

  it('moves the layers on a step inside the built cells, lowering nothing', async () => {
    const { view, sheet } = await open();
    const before = cells(view);

    const steps = 200;
    const questions: number[] = [];
    const changed = await changes(async () => {
      for (let i = 0; i < steps; i++) {
        const asking = asked(sheet);
        wheel(view, i % 2 === 0 ? 2 : -2, i % 2 === 0 ? 2 : -2);
        runFrames();
        questions.push(asked(sheet) - asking);
      }
      await settle();
    });
    const after = cells(view);

    expect(after.length).toBe(before.length);
    expect(after.every((cell, index) => cell === before[index]), 'a step inside the built cells lowers none').toBe(true);
    expect(changed.nodes, 'a step adds and removes no node').toBe(0);
    expect(changed.writes / steps, 'a step inside the window only moves layers').toBeLessThan(after.length);
    expect(Math.max(...questions), 'a step finds its window without a walk over the rows').toBeLessThan(QUESTIONS);
  });

  it('sums the cells in use with the whole sheet selected, and reads the sum again from the cache', () => {
    // A hundred thousand cells in use under Excel's rows: the summary reads them, never the sheet's hundred
    // million, which a summary walking the selection read in 10.8 s here. Counted in summaryReads, never timed
    // (#2508): a test decides on what happened, never on the clock (#2085), and a shared runner's clock moves for
    // reasons of its own.
    const sheet = new SheetController(1_048_576, 100);
    for (let row = 0; row < 100_000; row++) sheet.document.setCell(new CellRef(row, 0), '1.5');
    sheet.selectAll();

    const before = sheet.summaryReads;
    const summary = sheet.summary;
    const reads = sheet.summaryReads - before;
    // Counted from before the key, so a key that read the summary itself would count too.
    const read = sheet.summaryReads;
    sheet.handleKey('Backspace', 4, 'standard', null);
    const cached = sheet.summary;

    expect(summary.count).toBe(100_000);
    expect(summary.sum?.toString()).toBe('150000.0');
    expect(reads, 'the summary reads the cells in use, never the sheet').toBe(100_000);
    expect(sheet.summaryReads, 'nothing moved, so nothing is read again').toBe(read);
    expect(cached, 'a key that moved nothing answers the summary it kept').toBe(summary);
  });
});
