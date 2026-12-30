import { test, expect, type Page } from '@playwright/test';
import { settled } from '../support/pages';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';

// Firefox too: flexible tracks in a scroller of a fractional width are each engine's own rounding (#2066).

/** The page's own scroll view, which stands in the layout's: every scroll view carries the marker. */
const VIEW = '[data-eq-scroll] [data-eq-scroll]';

/**
 * A grid that is a sliver of a scroll view, measured in a real browser (#2066, task 5.2), on the sample's `/specimen-wall`,
 * in chromium and in firefox.
 *
 * The wall is a list and then a grid of six hundred plates, laid out by the maximum-extent delegate. The count of columns,
 * the window of rows built and the content's extent are the C#'s, transpiled and run by the browser, and the browser only
 * divides the width among the columns the C# counted. What each scroller width and each scroll offset must read is
 * `fixtures/sliver-grid.json`, written once: Photon reads the same file over the same screen (`TheSliverGridTableTests`),
 * so the two targets are held to one set of numbers and not to two that agree.
 *
 * A width is the room INSIDE the scroller (its `clientWidth`). The scroller is sized by the test as a window being resized
 * would size it, and the runtime's `ResizeObserver` reports the new width; each case waits for the plates the table names
 * to be built, so a window that came late is waited for and a wrong number is reported, not timed out on.
 *
 * The last test is the one the table cannot be: a scroller of a FRACTIONAL width (801.5 CSS px). The browser reports its
 * `clientWidth` rounded (802), and tracks that summed to the rounded width would overflow the scroller by the rounding. The
 * grid's tracks are flexible ones, so the browser divides the true width: the last plate is inside the edge, and the
 * scroller cannot be scrolled across. `scrollWidth` is NOT the instrument, since it and `clientWidth` are both rounded and
 * a 0.5 px overflow reads equal; the position a plate ends at is.
 */

type Offset = { offset: number; firstBuilt: number; lastBuilt: number };

type Width = {
  width: number;
  columns: number;
  plateWidth: number;
  plateHeight: number;
  rowStride: number;
  gridExtent: number;
  contentExtent: number;
  offsets: Offset[];
};

type Table = {
  viewHeight: number;
  listExtent: number;
  plateCount: number;
  widths: Width[];
};

const table: Table = JSON.parse(readFileSync(join(__dirname, '..', 'fixtures', 'sliver-grid.json'), 'utf8'));

/** A plate as the browser has laid it out: its index, from its label, and its box from the scroller's own edges. */
type Plate = { index: number; left: number; top: number; width: number; height: number; right: number };

/** What the scroller reads now. */
type Reading = {
  scrollTop: number;
  scrollLeft: number;
  clientWidth: number;
  clientHeight: number;
  scrollHeight: number;
  /** How far the scroller's laid-out width goes: its rectangle's right edge, less a scrollbar that takes space. */
  edge: number;
  rectWidth: number;
  plates: Plate[];
};

/**
 * Collects what the page reports as wrong while it is used: an exception, a console error or a rejected promise would be
 * what the runtime's development overlay shows, and a measurement taken on a page that threw proves nothing.
 */
function watch(page: Page): string[] {
  const problems: string[] = [];
  page.on('pageerror', (error) => problems.push(`error: ${error.message}`));
  page.on('console', (message) => {
    if (message.type() === 'error') problems.push(`console: ${message.text()}`);
  });
  return problems;
}

async function open(page: Page): Promise<void> {
  // The console's frame is at its widest, so the scroller's own width is the test's to choose and never the frame's.
  await page.setViewportSize({ width: 1400, height: 900 });
  await page.goto('/specimen-wall');
  await settled(page);
}

/**
 * Sizes the scroller as a resized window would: its width is set, and the runtime's observer reports the room inside it.
 * A scrollbar that takes space is added to what is set, so `clientWidth` is the width asked for (a system with overlay
 * scrollbars adds nothing).
 */
async function widen(page: Page, width: number): Promise<void> {
  await page.locator(VIEW).evaluate((view, target) => {
    const scroller = view as HTMLElement;
    scroller.style.flex = '0 0 auto';
    scroller.style.maxWidth = 'none';
    scroller.style.width = `${target}px`;
    const bar = scroller.offsetWidth - scroller.clientWidth;
    if (bar > 0) scroller.style.width = `${target + bar}px`;
  }, width);
}

/** Scrolls the wall's own view, as a reader does. */
async function scrollTo(page: Page, offset: number): Promise<void> {
  await page.locator(VIEW).evaluate((view, top) => {
    view.scrollTop = top;
  }, offset);
}

/** Reads the scroller, and every plate the grid has built. */
function read(page: Page): Promise<Reading> {
  return page.locator(VIEW).evaluate((view): Reading => {
    const scroller = view as HTMLElement;
    const rect = scroller.getBoundingClientRect();
    const plates: Plate[] = [];
    // The grid is the one box of the wall that is laid out as a grid; each of its children is one plate's cell.
    const grid = [...scroller.querySelectorAll('div')].find((box) => getComputedStyle(box).display === 'grid');
    for (const cell of grid ? [...grid.children] : []) {
      const label = /^Plate (\d+)$/.exec((cell.textContent ?? '').trim());
      if (!label) throw new Error(`a cell of the grid is not a plate: ${cell.textContent}`);
      const box = cell.getBoundingClientRect();
      plates.push({
        index: Number(label[1]),
        left: box.left - rect.left,
        top: box.top - rect.top,
        width: box.width,
        height: box.height,
        right: box.right - rect.left,
      });
    }
    const bar = scroller.offsetWidth - scroller.clientWidth;
    return {
      scrollTop: scroller.scrollTop,
      scrollLeft: scroller.scrollLeft,
      clientWidth: scroller.clientWidth,
      clientHeight: scroller.clientHeight,
      scrollHeight: scroller.scrollHeight,
      edge: rect.width - bar,
      rectWidth: rect.width,
      plates,
    };
  });
}

/** The columns a set of plates stands in: the distinct places they start at across the scroller. */
const columnsOf = (plates: Plate[]): number => new Set(plates.map((plate) => Math.round(plate.left * 10))).size;

const rangeOf = (plates: Plate[]) =>
  plates.length === 0 ? { first: -1, last: -1 } : { first: plates[0].index, last: plates[plates.length - 1].index };

/**
 * Waits until the wall has settled at `offset` with the plates the table names built (which says the window moved and the
 * count of columns followed the width), then reads. The poll reports the range it found, so a wrong window is a number
 * in the failure and not a timeout.
 */
async function settle(page: Page, offset: number, expected: { first: number; last: number }, what: string): Promise<Reading> {
  await scrollTo(page, offset);
  let reading!: Reading;
  await expect
    .poll(
      async () => {
        reading = await read(page);
        return rangeOf(reading.plates);
      },
      { message: `the plates built ${what}` },
    )
    .toEqual(expected);
  expect(Math.abs(reading.scrollTop - offset), `the wall is scrolled to ${offset}, ${what}`).toBeLessThan(1.5);
  return reading;
}

/** Waits until the grid holds `columns` columns, which says the reported width reached the C# and its count came back. */
async function columnsSettle(page: Page, columns: number, what: string): Promise<Reading> {
  let reading!: Reading;
  await expect
    .poll(
      async () => {
        reading = await read(page);
        return columnsOf(reading.plates);
      },
      { message: `the columns of the grid, ${what}` },
    )
    .toBe(columns);
  return reading;
}

const near = (value: number, expected: number, what: string, tolerance = 0.6) =>
  expect(Math.abs(value - expected), `${what}: ${value}, not ${expected}`).toBeLessThanOrEqual(tolerance);

test.describe('the specimen wall, measured in the browser', () => {
  test('the grid counts its columns from the width it has, one each side of a threshold, and its plates are the layout\'s size', async ({ page }) => {
    const problems = watch(page);
    await open(page);

    // The first frame is built against the view's guess of 800, and the reported width corrects it: a wall that never
    // corrected would hold the columns of 800 here.
    for (const row of table.widths) {
      await widen(page, row.width);
      const reading = await columnsSettle(page, row.columns, `at a scroller ${row.width} wide`);
      near(reading.clientWidth, row.width, `the room inside the scroller`);
      near(reading.clientHeight, table.viewHeight, 'the view\'s height');

      for (const plate of reading.plates) {
        near(plate.width, row.plateWidth, `plate ${plate.index}'s width at ${row.width}`);
        near(plate.height, row.plateHeight, `plate ${plate.index}'s height at ${row.width}`);
      }
      // A row starts a stride after the one before it.
      near(reading.plates[row.columns].top - reading.plates[0].top, row.rowStride, `a row's stride at ${row.width}`);
      // The first row ends where the scroller does: the columns share the whole width, none of it left over.
      near(Math.max(...reading.plates.map((plate) => plate.right)), row.width, `the last column's edge at ${row.width}`);
    }
    expect(problems).toEqual([]);
  });

  test('the window of rows built and the content\'s extent are the table\'s, at each width and offset', async ({ page }) => {
    const problems = watch(page);
    await open(page);

    for (const row of table.widths) {
      // Back at the top first, so the width changes under the first window and the offsets climb from there.
      await scrollTo(page, 0);
      await widen(page, row.width);
      await columnsSettle(page, row.columns, `at a scroller ${row.width} wide`);

      for (const named of row.offsets) {
        const at = `at a scroller ${row.width} wide, scrolled to ${named.offset}`;
        const reading = await settle(page, named.offset, { first: named.firstBuilt, last: named.lastBuilt }, at);

        near(reading.scrollHeight, row.contentExtent, `the content's extent, ${at}`, 1.5);
        expect(columnsOf(reading.plates), `the columns, ${at}`).toBe(row.columns);
        // Every plate of the window, once and in order, and not only the first and the last that `settle` waits for.
        expect(reading.plates.map((plate) => plate.index), `the plates built, ${at}`).toEqual(
          Array.from({ length: named.lastBuilt - named.firstBuilt + 1 }, (_, i) => named.firstBuilt + i),
        );
        // Whole rows: a window that ended mid-row would be a plate short of its row, and only the grid's last row may be.
        if (named.lastBuilt < table.plateCount - 1)
          expect(reading.plates.length % row.columns, `whole rows, ${at}`).toBe(0);
      }
    }
    expect(problems).toEqual([]);
  });

  test('a plate holding a child wider than its column keeps the layout\'s width, and so does every other', async ({ page }) => {
    const problems = watch(page);
    await open(page);

    for (const row of table.widths) {
      await widen(page, row.width);
      await columnsSettle(page, row.columns, `at a scroller ${row.width} wide`);
      // What an item builder that returns an image or a long word puts in a tile: something with a width of its own.
      await page.locator(VIEW).evaluate((view) => {
        const grid = [...view.querySelectorAll('div')].find((box) => getComputedStyle(box).display === 'grid')!;
        const wide = document.createElement('div');
        wide.style.width = '300px';
        wide.style.height = '1px';
        grid.children[0].appendChild(wide);
      });
      const reading = await read(page);
      for (const plate of reading.plates.slice(0, row.columns))
        near(plate.width, row.plateWidth, `plate ${plate.index}'s width beside a child of 300 at ${row.width}`);
    }
    expect(problems).toEqual([]);
  });
});

test('a wall made wider at its end is never empty, not for a frame', async ({ page }) => {
  const problems = watch(page);
  await open(page);
  const [narrow, wide] = table.widths;
  await widen(page, narrow.width);
  await columnsSettle(page, narrow.columns, `at a scroller ${narrow.width} wide`);
  await settle(page, narrow.offsets.at(-1)!.offset, { first: narrow.offsets.at(-1)!.firstBuilt, last: table.plateCount - 1 }, 'at the end');

  // What each painted frame held: read in the task after the frame, before anything else can run.
  const frames = await page.locator(VIEW).evaluate(async (view, target) => {
    const scroller = view as HTMLElement;
    const frame = () =>
      new Promise((done) =>
        requestAnimationFrame(() => {
          const channel = new MessageChannel();
          channel.port1.onmessage = done;
          channel.port2.postMessage(0);
        }),
      );
    const seen: { inView: number; columns: number }[] = [];
    scroller.style.width = `${target}px`;
    for (let i = 0; i < 6; i++) {
      await frame();
      const box = scroller.getBoundingClientRect();
      const grid = [...scroller.querySelectorAll('div')].find((div) => getComputedStyle(div).display === 'grid');
      const cells = [...(grid?.children ?? [])].map((cell) => cell.getBoundingClientRect());
      seen.push({
        inView: cells.filter((at) => at.bottom > box.top && at.top < box.bottom).length,
        columns: new Set(cells.map((at) => Math.round(at.left))).size,
      });
    }
    return seen;
  }, wide.width);
  const inView = frames.map((frame) => frame.inView);
  expect(Math.min(...inView), `the plates in view, frame by frame: ${inView.join(', ')}`).toBeGreaterThan(0);
  // And the wall was laid out again in those frames: one that never changed its columns is never empty either.
  expect(frames.at(-1)!.columns, 'the columns in the last of those frames').toBe(wide.columns);
  expect(problems).toEqual([]);
});

// Chromium alone draws a scrollbar that takes space on every system when it is told to, and hides them all by default here,
// so this case starts a browser of its own. The page's policy takes no inline style, hence the bypass.
test('a wall whose scrollbar comes and goes with its width settles, and builds nothing after', async ({ playwright, browserName, baseURL }) => {
  test.skip(browserName !== 'chromium', 'the scrollbar is styled as only Chromium allows');
  const browser = await playwright.chromium.launch({ ignoreDefaultArgs: ['--hide-scrollbars'] });
  try {
    const page = await (await browser.newContext({ baseURL, bypassCSP: true })).newPage();
    const problems = watch(page);
    await open(page);
    await page.addStyleTag({
      content: `${VIEW} { scrollbar-width: auto !important; scrollbar-color: auto !important }
        ${VIEW}::-webkit-scrollbar { width: 15px } ${VIEW}::-webkit-scrollbar-thumb { background: gray }`,
    });
    // 680 wide the wall is 13046 tall, and 665 wide 12776. In a view 12900 tall the first overflows and the second fits.
    const mutations = await page.locator(VIEW).evaluate(async (view) => {
      const scroller = view as HTMLElement;
      Object.assign(scroller.style, { flex: '0 0 auto', maxWidth: 'none', maxHeight: 'none', width: '680px', height: '12900px' });
      await new Promise((done) => setTimeout(done, 500));
      let seen = 0;
      new MutationObserver((records) => (seen += records.length)).observe(scroller, { subtree: true, childList: true, attributes: true });
      await new Promise((done) => setTimeout(done, 1000));
      return seen;
    });
    expect(mutations, 'what the page wrote in a second with nobody touching it').toBe(0);
    expect(problems).toEqual([]);
  } finally {
    await browser.close();
  }
});

// The fractional width the design measured (task 0.3): 801.5 CSS pixels, which the browser reports as 802. The grid is six
// columns there ((802 + 10) / 160 is 5.07), so the plates are 125.25 wide and the sum of the tracks and their gaps is the
// scroller's, to the pixel the browser lays out.
for (const ratio of [1, 2]) {
  test.describe(`at a device pixel ratio of ${ratio}`, () => {
    test.use({ deviceScaleFactor: ratio });

    test('a scroller of a fractional width holds the last plate inside its edge, and cannot be scrolled across', async ({ page }) => {
      const problems = watch(page);
      await open(page);
      await widen(page, 801.5);
      const first = await columnsSettle(page, 6, 'at a scroller 801.5 wide');
      // The scenario is the one it claims: the width the scroller was laid out at is fractional, and the room reported
      // for it is the rounded one. A browser that snapped the layout to a whole pixel would measure nothing here.
      near(first.edge, 801.5, 'the laid-out width inside the scroller', 0.05);
      near(first.clientWidth, 801.5, 'the width the browser reports, a whole number', 0.5);
      expect(Number.isInteger(first.clientWidth), 'clientWidth is rounded to a whole pixel').toBe(true);

      for (const where of ['the top', 'the end'] as const) {
        if (where === 'the end') await scrollTo(page, 1e9);
        let reading!: Reading;
        // The plates of the window that is in view: the first row at the top, the last plate at the end.
        await expect
          .poll(
            async () => {
              reading = await read(page);
              return where === 'the top' ? reading.plates[0]?.index : reading.plates.at(-1)?.index;
            },
            { message: `the plates built at ${where}` },
          )
          .toBe(where === 'the top' ? 0 : table.plateCount - 1);

        // Inside the edge: no plate ends past where the scroller does. Tracks that summed to the rounded 802 end 0.5 past it.
        const furthest = Math.max(...reading.plates.map((plate) => plate.right));
        expect(furthest, `the furthest plate ends at ${furthest}, past the edge ${reading.edge}, at ${where}`).toBeLessThanOrEqual(
          reading.edge + 0.25,
        );

        // Cannot be scrolled across: a position set past the start reads the start. The edge above is what catches fixed
        // tracks on this page: measured, six of them summing to 802 end at 801.97 in chromium and 802 in firefox, past the
        // 801.5 edge at both ratios, while `scrollLeft` read 0 all the same.
        await page.locator(VIEW).evaluate((view) => {
          view.scrollLeft = 50;
        });
        expect((await read(page)).scrollLeft, `scrollLeft after setting it to 50, at ${where}`).toBe(0);
      }
      expect(problems).toEqual([]);
    });
  });
}
