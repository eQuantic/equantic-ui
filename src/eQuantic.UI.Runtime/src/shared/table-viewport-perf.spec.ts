/**
 * What a table costs on the web per scroll, over Excel's whole sheet: a step inside the cells already
 * built, which moves the bands' layers and lowers nothing, and a step that leaves them, which builds,
 * lowers and reconciles the window again. Each is counted, never timed (#2544), as Photon's harness counts its
 * own (TableViewportPerfTests, #2511): a test decides on what happened, never on the clock (#2085), and a shared
 * runner's clock moves for reasons of its own. What the counts catch is a table that lowers on every step, builds
 * what it does not show, writes every cell when its layers moved, or finds its window by a walk over the rows, which
 * touches no cell and no node and only the questions it asks the spans show. The times are still printed, as a
 * measurement.
 */

import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { photonTheme } from './design-system.generated';
import { TableView } from './components/TableView';
import { UniformTableSpans } from './components/UniformTableSpans';
import { Text } from './vocabulary';

/** How long a test here may run before it counts as a hang, and nothing more: the gates are counts, and vitest's
 * default of 5 s is a clock a loaded runner fails (#2544). */
const HANG_MS = 120_000;

/** The table's spans, counting the questions the table asks them: what finding its window costs outside the tree. */
class AskedSpans extends UniformTableSpans {
  asked = 0;

  override extentOf(index: number) {
    this.asked++;
    return super.extentOf(index);
  }

  override offsetOf(index: number) {
    this.asked++;
    return super.offsetOf(index);
  }

  override indexAt(offset: number) {
    this.asked++;
    return super.indexAt(offset);
  }
}

/** What a step or a rebuild may ask the table's spans: a window found by their own arithmetic asks a handful a frame,
 * and one found by a walk over the rows, or a height summed over them, a million. */
const QUESTIONS = 10_000;

/** The frames the runtime asks for, run when the spec says: a flush timed by itself, with no wait. */
const frames: FrameRequestCallback[] = [];
const runFrames = () => {
  while (frames.length > 0) frames.shift()!(performance.now());
};

/** What a run of steps changed in the page: the nodes it added or removed, and the attributes and the texts it
 * wrote, the frame and the microtask a step leaves behind included. Read from the page's own record of its mutations,
 * so it is the same on a quiet machine and a loaded one. */
async function changes(run: () => Promise<void>): Promise<{ nodes: number; writes: number }> {
  const changed = { nodes: 0, writes: 0 };
  const count = (records: MutationRecord[]) => {
    for (const record of records) {
      changed.nodes += record.addedNodes.length + record.removedNodes.length;
      if (record.type === 'attributes' || record.type === 'characterData') changed.writes++;
    }
  };
  const observer = new MutationObserver(count);
  observer.observe(document.body, { subtree: true, childList: true, attributes: true, characterData: true });
  await run();
  count(observer.takeRecords());
  observer.disconnect();
  return changed;
}

function wheel(view: HTMLElement, deltaX: number, deltaY: number): void {
  view.dispatchEvent(new WheelEvent('wheel', { bubbles: true, cancelable: true, deltaX, deltaY }));
}

async function open(): Promise<{ view: HTMLElement; built: { count: number }; asked: () => number }> {
  const built = { count: 0 };
  const rows = new AskedSpans(1_048_576 + 1, 28);
  const columns = new AskedSpans(16_384 + 1, 96);
  const container = document.createElement('div');
  document.body.appendChild(container);
  new TableView(
    rows,
    columns,
    (row: number, column: number) => {
      built.count++;
      return new Text(`${row}:${column}`, 'caption', photonTheme.textPrimary);
    },
    { pinnedRows: 1, pinnedColumns: 1 },
  ).mount(container);
  const view = container.querySelector('[data-eq-table]') as HTMLElement;
  Object.defineProperty(view, 'clientWidth', { value: 1440, configurable: true });
  Object.defineProperty(view, 'clientHeight', { value: 900, configurable: true });
  // The commit measures the window and reports it; the table builds for it on the next frame.
  await Promise.resolve();
  runFrames();
  await Promise.resolve();
  return { view, built, asked: () => rows.asked + columns.asked };
}

describe('a table on the web, per scroll, over Excel’s whole sheet', { timeout: HANG_MS }, () => {
  const requestFrame = window.requestAnimationFrame;

  beforeEach(() => {
    document.body.innerHTML = '';
    frames.length = 0;
    window.requestAnimationFrame = ((callback: FrameRequestCallback) => frames.push(callback)) as never;
    // Reduced motion, so a step lands at once rather than gliding over frames.
    window.matchMedia = ((query: string) => ({ matches: query.includes('reduce'), media: query })) as never;
  });

  afterEach(() => {
    window.requestAnimationFrame = requestFrame;
  });

  it('moves the layers on a step inside the built cells, lowering nothing', async () => {
    const { view, built, asked } = await open();
    const before = built.count;
    const cells = view.querySelectorAll('span').length;
    const questions: number[] = [];

    const steps = 200;
    const started = performance.now();
    const changed = await changes(async () => {
      for (let i = 0; i < steps; i++) {
        const asking = asked();
        wheel(view, i % 2 === 0 ? 2 : -2, i % 2 === 0 ? 2 : -2);
        runFrames();
        questions.push(asked() - asking);
      }
      // What the last step scheduled: a window it left would be built on this frame.
      await Promise.resolve();
      runFrames();
      await Promise.resolve();
    });
    const each = (performance.now() - started) / steps;

    console.log(`web: a scroll step inside the window at 1,048,576 × 16,384: ${each.toFixed(3)} ms, ${(changed.writes / steps).toFixed(1)} writes and ${changed.nodes} nodes over ${steps} steps, ${cells} cells, at most ${Math.max(...questions)} questions a step`);
    expect(built.count, 'a step inside the built cells builds none').toBe(before);
    expect(view.querySelectorAll('span').length).toBe(cells);
    expect(changed.nodes, 'a step adds and removes no node').toBe(0);
    expect(changed.writes / steps, 'a step inside the window only moves layers, never writes every cell').toBeLessThan(cells);
    expect(Math.max(...questions), 'a step finds its window without a walk over the rows').toBeLessThan(QUESTIONS);
    // And the steps reached the model: back at the start, one more moves the body's layer by it.
    wheel(view, 0, 2);
    expect((view.children[0].firstElementChild as HTMLElement).style.transform).toBe('translate(0px, -2px)');
  });

  it('rebuilds only the window on a step that leaves the built cells', async () => {
    const { view, built, asked } = await open();
    const before = built.count;

    const steps = 10;
    const questions: number[] = [];
    const started = performance.now();
    for (let i = 0; i < steps; i++) {
      const asking = asked();
      // A page down and across: every visible row and column leaves the cells built.
      wheel(view, 1500, 900);
      runFrames();
      await Promise.resolve();
      questions.push(asked() - asking);
    }
    const each = (performance.now() - started) / steps;
    const cellsEach = (built.count - before) / steps;

    console.log(`web: a window rebuild at 1,048,576 × 16,384: ${each.toFixed(2)} ms, ${cellsEach.toFixed(0)} cells built, at most ${Math.max(...questions)} questions a step`);
    expect(cellsEach, 'a rebuild builds the window and its overscan, never a row or a column whole').toBeLessThan(1500);
    expect(cellsEach, 'the step has to leave the built cells, or nothing was rebuilt').toBeGreaterThan(100);
    expect(Math.max(...questions), 'a rebuild finds its window without a walk over the rows').toBeLessThan(QUESTIONS);
  });
});
