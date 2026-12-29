import { test, expect, type Browser, type Page } from '@playwright/test';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { mounted, settled } from '../support/pages';

// Firefox too: what is painted between a box that resizes above what is read and the offset that follows it is each engine's own (#2067).

/**
 * A box that is a sliver, measured where it stands in a real browser (#2067), on the sample's `/trail-log`, in chromium and
 * in firefox.
 *
 * The page is one scroll view: a list, a note that opens and closes, a list of three hundred sightings and a wall of
 * photographs. Nothing states the note's height. What the sightings must build with the note closed and open, at each
 * offset, is `fixtures/sliver-to-box-adapter.json`, written once: Photon reads the same file over the same screen
 * (`TheTrailLogTableTests`).
 *
 * The cases after the table are what no unit test can say, because they are about what was PAINTED. A box that changes
 * height above what is being read must move nothing on the screen, not for one frame, so each frame is read as the
 * browser is about to paint it, once the size is reported, the slivers are built and the offset is corrected.
 */

type Offset = { offset: number; firstBuilt: number; lastBuilt: number };
type Note = { open: boolean; noteExtent: number; contentExtent: number; offsets: Offset[] };
type Table = { width: number; viewHeight: number; sightingCount: number; notes: Note[] };

const table: Table = JSON.parse(readFileSync(join(__dirname, '..', 'fixtures', 'sliver-to-box-adapter.json'), 'utf8'));
const [closed, open] = table.notes;

const HEADING = 'Note from the ridge';

/** How many photographs the wall at the end holds. */
const PHOTOS = 120;

/** What a paragraph left to wrap looks like at any width the page is read at: a few lines, and one more beside a scrollbar. */
const PARAGRAPH = 'The path leaves the shelter by the north door and climbs between the pines to the gate. '.repeat(6).trim();

/** What the page reports as wrong while it is used: a measurement taken on a page that threw proves nothing. */
function watch(page: Page): string[] {
  const problems: string[] = [];
  page.on('pageerror', (error) => problems.push(`error: ${error.message}`));
  page.on('console', (message) => {
    if (message.type() === 'error') problems.push(`console: ${message.text()}`);
  });
  return problems;
}

async function visit(page: Page): Promise<void> {
  // The console's frame is at its widest, so the scroller's own width is the test's to choose and never the frame's.
  await page.setViewportSize({ width: 1400, height: 900 });
  await page.goto('/trail-log');
  await settled(page);
}

/** The page's own scroll view, which stands in the console's. */
const view = (page: Page) => page.locator('[data-eq-scroll] [data-eq-scroll]');

/** Sizes the scroller as a resized window would, the room inside it being `width`. */
async function widen(page: Page, width: number): Promise<void> {
  await view(page).evaluate((element, target) => {
    const scroller = element as HTMLElement;
    Object.assign(scroller.style, { flex: '0 0 auto', maxWidth: 'none', width: `${target}px` });
    const bar = scroller.offsetWidth - scroller.clientWidth;
    if (bar > 0) scroller.style.width = `${target + bar}px`;
  }, width);
}

const scrollTo = (page: Page, offset: number) =>
  view(page).evaluate((element, top) => {
    element.scrollTop = top;
  }, offset);

type Reading = { scrollTop: number; scrollHeight: number; clientHeight: number; note: number; sightings: number[] };

function read(page: Page): Promise<Reading> {
  return view(page).evaluate((element): Reading => ({
    scrollTop: element.scrollTop,
    scrollHeight: element.scrollHeight,
    clientHeight: element.clientHeight,
    note: element.querySelector('[data-eq-measured]')!.getBoundingClientRect().height,
    sightings: [...element.querySelectorAll('*')]
      .filter((node) => node.children.length === 0)
      .map((node) => /^Sighting (\d+)$/.exec((node.textContent ?? '').trim()))
      .filter((match) => match !== null)
      .map((match) => Number(match![1])),
  }));
}

/** Waits for the sightings built to run from `first` to `last`, then reads. A wrong window is a number in the failure. */
async function settle(page: Page, expected: { first: number; last: number }, what: string): Promise<Reading> {
  let reading!: Reading;
  await expect
    .poll(
      async () => {
        reading = await read(page);
        return { first: reading.sightings[0], last: reading.sightings.at(-1) };
      },
      { message: `the sightings built ${what}` },
    )
    .toEqual(expected);
  return reading;
}

const near = (value: number, expected: number, what: string, tolerance = 1) =>
  expect(Math.abs(value - expected), `${what}: ${value}, not ${expected}`).toBeLessThanOrEqual(tolerance);

/** What the page's frames held while something changed: where one item stood from the view's top, frame by frame. */
type Watched = { label: string; before: { offset: number; at: number }; seen: (number | null)[]; after: number };

/**
 * Runs `change` with every frame read, from before it to twelve frames after it. What is followed is the first whole
 * item in view, a sighting unless a photograph is asked for.
 *
 * It is read INSIDE the frame, by an observer of a probe whose size changes in every one: a browser hands observers their
 * sizes in the order they were made, after layout and before paint, so this one, made last, reads what the frame is about
 * to paint. A read in the task after the frame is not that: an image that arrives between the two is laid out by the read
 * itself, in a state no frame ever painted.
 */
async function whileReading(page: Page, change: () => Promise<unknown>, item = 'Sighting'): Promise<Watched> {
  await view(page).evaluate(async (element, name) => {
    const top = () => element.getBoundingClientRect().top;
    const rows = () =>
      [...element.querySelectorAll('*')].filter(
        (node) => node.children.length === 0 && new RegExp(`^${name} \\d+$`).test((node.textContent ?? '').trim()),
      );
    const label = rows().find((node) => node.getBoundingClientRect().top >= top())!.textContent!;
    const standsAt = () => {
      const row = rows().find((node) => node.textContent === label);
      return row ? row.getBoundingClientRect().top - top() : null;
    };
    const seen: (number | null)[] = [];
    const before = { offset: element.scrollTop, at: standsAt()! };
    const probe = document.createElement('div');
    Object.assign(probe.style, { position: 'fixed', top: '0', left: '0', width: '1px', height: '1px', visibility: 'hidden' });
    document.body.appendChild(probe);
    let left = Number.POSITIVE_INFINITY;
    let started!: () => void;
    let ended!: () => void;
    const start = new Promise<void>((done) => (started = done));
    const end = new Promise<void>((done) => (ended = done));
    const observer = new ResizeObserver(() => {
      seen.push(standsAt());
      started();
      if (--left > 0) return next();
      observer.disconnect();
      probe.remove();
      ended();
    });
    const next = () =>
      requestAnimationFrame(() => {
        probe.style.width = probe.style.width === '1px' ? '2px' : '1px';
      });
    observer.observe(probe);
    (window as never as { stopReading: () => Promise<Watched> }).stopReading = async () => {
      left = 12;
      await end;
      return { label, before, seen, after: element.scrollTop };
    };
    await start;
  }, item);
  await change();
  return page.evaluate(() => (window as never as { stopReading: () => Promise<Watched> }).stopReading());
}

/** Every frame held the item where it was, within the pixel a browser keeps an offset in. */
function nothingMoved({ label, before, seen }: Watched, what: string): void {
  const moved = seen.map((at) => (at === null ? Number.POSITIVE_INFINITY : Math.abs(at - before.at)));
  expect(Math.max(...moved), `${label} from ${before.at}, frame by frame, ${what}: ${seen.join(', ')}`).toBeLessThanOrEqual(1);
}

/** Presses the note's heading where it stands, out of view, as a page that opens a note by itself would. */
const toggle = (page: Page) =>
  view(page).evaluate((element) => element.querySelector<HTMLElement>('[aria-expanded]')!.click());

const resize = (page: Page, width: number) =>
  view(page).evaluate((element, target) => {
    (element as HTMLElement).style.width = `${target}px`;
  }, width);

test.describe('the trail log, measured in the browser', () => {
  for (const note of table.notes) {
    test(`with the note ${note.open ? 'open' : 'closed'}, the sightings built and the content's extent are the table's`, async ({ page }) => {
      const problems = watch(page);
      await visit(page);
      await widen(page, table.width);
      if (note.open) await page.getByRole('button', { name: HEADING }).click();

      for (const named of note.offsets) {
        const at = `at ${named.offset}, the note ${note.open ? 'open' : 'closed'}`;
        await scrollTo(page, named.offset);
        const reading = await settle(page, { first: named.firstBuilt, last: named.lastBuilt }, at);
        expect(reading.sightings, `every sighting of the window, once and in order, ${at}`).toEqual(
          Array.from({ length: named.lastBuilt - named.firstBuilt + 1 }, (_, i) => named.firstBuilt + i),
        );
        near(reading.note, note.noteExtent, `the note, ${at}`, 0.1);
        near(reading.scrollHeight, note.contentExtent, `the content's extent, ${at}`);
        near(reading.clientHeight, table.viewHeight, 'the view');
        near(reading.scrollTop, named.offset, 'the offset, which nothing corrects');
      }
      expect(problems).toEqual([]);
    });
  }

  test('a note opened and closed above what is read moves nothing, not for a frame', async ({ page }) => {
    const problems = watch(page);
    await visit(page);
    await widen(page, table.width);
    const [, , middle] = closed.offsets;
    await scrollTo(page, middle.offset);
    await settle(page, { first: middle.firstBuilt, last: middle.lastBuilt }, 'before the note opens');
    const grown = open.noteExtent - closed.noteExtent;

    const opened = await whileReading(page, () => toggle(page));
    near((await read(page)).note, open.noteExtent, 'the note is open', 0.1);
    nothingMoved(opened, 'as the note opens');
    near(opened.after, middle.offset + grown, 'the offset, moved by what the note grew');

    const shut = await whileReading(page, () => toggle(page));
    near((await read(page)).note, closed.noteExtent, 'the note is closed', 0.1);
    nothingMoved(shut, 'as the note closes');
    near(shut.after, middle.offset, 'the offset, back where it was');
    // The window is the one the offset asks for, so what was built is right too and not only what was seen.
    await settle(page, { first: middle.firstBuilt, last: middle.lastBuilt }, 'after the note closes');
    expect(problems).toEqual([]);
  });

  // Closing the note takes 160 points from the content, so its end comes nearer too, and the browser pulls the view back to
  // it before the note's new height is reported. The view must go back by the 160 and not by both.
  for (const short of [0, 76]) {
    test(`a note closed above a view ${short} points from its end moves nothing, not for a frame`, async ({ page }) => {
      const problems = watch(page);
      await visit(page);
      await widen(page, table.width);
      await page.getByRole('button', { name: HEADING }).click();
      await expect.poll(async () => (await read(page)).note).toBeCloseTo(open.noteExtent, 0);
      const from = open.contentExtent - table.viewHeight - short;
      await scrollTo(page, from);
      await expect(page.getByText(`Photo ${PHOTOS - 1}`, { exact: true })).toBeVisible();

      const shut = await whileReading(page, () => toggle(page), 'Photo');

      near((await read(page)).note, closed.noteExtent, 'the note is closed', 0.1);
      nothingMoved(shut, `as the note closes, ${short} points from the end`);
      near(shut.after, from - (open.noteExtent - closed.noteExtent), 'the offset, moved by what the note shrank');
      expect(problems).toEqual([]);
    });
  }

  test('an image that loads above what is read moves nothing, not for a frame', async ({ page }) => {
    const problems = watch(page);
    // One pixel, stretched: what matters is that its height arrives late.
    const pixel = Buffer.from(
      'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==',
      'base64',
    );
    await page.route('**/late.png', async (route) => {
      await new Promise((done) => setTimeout(done, 150));
      await route.fulfill({ contentType: 'image/png', body: pixel });
    });
    await visit(page);
    await widen(page, table.width);
    await scrollTo(page, 2000);
    await settle(page, { first: closed.offsets[2].firstBuilt, last: closed.offsets[2].lastBuilt }, 'before the image');

    const loaded = await whileReading(page, () =>
      view(page).evaluate(async (scroller) => {
        const image = document.createElement('img');
        // 200 wide and as tall as that makes it, once there is something to be in proportion to.
        Object.assign(image.style, { display: 'block', width: '200px', height: 'auto' });
        image.src = '/late.png';
        scroller.querySelector('[data-eq-measured]')!.firstElementChild!.appendChild(image);
        await new Promise((done) => (image.onload = done));
      }),
    );

    near((await read(page)).note, closed.noteExtent + 200, 'the note, with the image in it', 0.1);
    nothingMoved(loaded, 'as the image loads');
    near(loaded.after, 2200, 'the offset, moved by the image');
    expect(problems).toEqual([]);
  });

  test('a note opened in view stays under the pointer', async ({ page }) => {
    const problems = watch(page);
    await visit(page);
    await widen(page, table.width);
    await scrollTo(page, 200);

    await page.getByRole('button', { name: HEADING }).click();

    await expect.poll(async () => (await read(page)).note).toBeCloseTo(open.noteExtent, 0);
    near((await read(page)).scrollTop, 200, 'the offset');
    expect(problems).toEqual([]);
  });

  test('what is typed in the note is there after scrolling away and back', async ({ page }) => {
    const problems = watch(page);
    await visit(page);
    await widen(page, table.width);
    const field = page.getByRole('textbox', { name: 'Your note' });
    await field.fill('Two vultures');
    // Firefox brings the caret into view in the frame after an edit, over any offset set in between: on a page with none
    // of this framework in it, 18 scrolls in 24 were undone. So the edit is over before the view is scrolled.
    await page.evaluate(() => new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(done))));

    await scrollTo(page, 12000);
    await settle(page, { first: closed.offsets[3].firstBuilt, last: closed.offsets[3].lastBuilt }, 'far from the note');
    await scrollTo(page, 0);

    await expect(field).toHaveValue('Two vultures');
    expect(problems).toEqual([]);
  });
});

/**
 * What a `Measured` reports of a child, mounted from the page's own runtime in a column 590 wide that stretches what it
 * holds, by the import map the page has, before and after `then`. The component inside it draws itself again on `next`,
 * from 200 wide to 320 on the same element, and then to 260 on another.
 */
async function reportsOf(page: Page, child: 'itself' | 'words' | 'scroller', then: (page: Page) => Promise<unknown>) {
  await mounted(page, async (kind: string) => {
    const runtime = (await import('@equantic/runtime' as string)) as Record<string, any>;
    const { StatefulComponent, Column, ScrollView, Box, BoxStyle, Text, SizeValue } = runtime;
    const { Measured } = (await import('@equantic/runtime/measured-node.js' as string)) as Record<string, any>;
    const box = (width: number, height: number) => new Box(new BoxStyle({ width, height }));
    const steps: [string, number][] = [['one', 200], ['one', 320], ['other', 260]];
    class Itself extends StatefulComponent {
      step = 0;
      build() {
        const [key, width] = steps[this.step];
        return Object.assign(box(width, 100), { key });
      }
    }
    const itself = new Itself();
    (window as any).next = () => itself.setState(() => itself.step++);
    const children: Record<string, () => unknown> = {
      itself: () => itself,
      words: () => new Text('Offer', 'bodyM'),
      scroller: () => new ScrollView(box(100, 900), 'vertical', { width: SizeValue.fixed(300), height: SizeValue.fixed(120) }),
    };
    const reports: number[][] = ((window as any).reports = []);
    class Probe extends StatefulComponent {
      build() {
        const column = new Column();
        column.add(new Measured(children[kind](), (size: { width: number; height: number }) => reports.push([size.width, size.height])));
        return column;
      }
    }
    const host = document.createElement('div');
    host.id = 'measured-probe';
    host.style.cssText = 'position: fixed; left: 0; top: 0; width: 590px; z-index: 99999; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  }, child);
  await frames(page);
  await then(page);
  await frames(page);
  return page.evaluate(() => (window as any).reports as number[][]);
}

/** Two frames and what they leave behind them, so an observer has answered. */
const frames = (page: Page) =>
  page.evaluate(() => new Promise((done) => requestAnimationFrame(() => requestAnimationFrame(() => setTimeout(done, 50)))));

const narrow = (page: Page) =>
  page.locator('#measured-probe').evaluate((host) => {
    host.style.width = '400px';
  });

test.describe('a Measured in a column wider than its child', () => {
  test('it reports the child, once, and nothing when only the column gets narrower', async ({ page }) => {
    const problems = watch(page);
    await visit(page);
    expect(await reportsOf(page, 'itself', narrow)).toEqual([[200, 100]]);
    expect(problems).toEqual([]);
  });

  test('it reports a child that draws itself again, on its element and on another', async ({ page }) => {
    const problems = watch(page);
    await visit(page);
    const element = page.locator('#measured-probe [data-eq-measured] > *');
    // The column is as wide and as tall as it was, so only the child's own element can tell.
    const reports = await reportsOf(page, 'itself', async () => {
      const first = await element.elementHandle();
      await page.evaluate(() => (window as any).next());
      await frames(page);
      expect(await element.evaluate((now, was) => now === was, first), 'the first change keeps the element').toBe(true);
      await page.evaluate(() => (window as any).next());
      expect(await element.evaluate((now, was) => now === was, first), 'and the second takes another').toBe(false);
    });
    expect(reports).toEqual([
      [200, 100],
      [320, 100],
      [260, 100],
    ]);
    expect(problems).toEqual([]);
  });

  test('a run of words is as wide as the column, which stretches it, as on Photon', async ({ page }) => {
    const problems = watch(page);
    await visit(page);
    const reports = await reportsOf(page, 'words', narrow);
    expect(reports.map(([width]) => width)).toEqual([590, 400]);
    expect(problems).toEqual([]);
  });
});

// Chromium alone draws a scrollbar that takes space on every system when it is told to, and hides them all by default here,
// so these cases start a browser of their own. The page's policy takes no inline style, hence the bypass.
test.describe('a note of wrapped text above a grid, beside a scrollbar that takes space', () => {
  test.skip(({ browserName }) => browserName !== 'chromium', 'the scrollbar is styled as only Chromium allows');

  /** Opens the page with a 15 px scrollbar and the note's first line a paragraph that wraps, in a scroller 680 wide. */
  async function wrapped(playwright: typeof import('@playwright/test'), baseURL: string | undefined) {
    const browser = await playwright.chromium.launch({ ignoreDefaultArgs: ['--hide-scrollbars'] });
    try {
      return { browser, ...(await prepared(browser, baseURL)) };
    } catch (error) {
      await browser.close();
      throw error;
    }
  }

  async function prepared(browser: Browser, baseURL: string | undefined) {
    const page = await (await browser.newContext({ baseURL, bypassCSP: true })).newPage();
    const problems = watch(page);
    await visit(page);
    await page.addStyleTag({
      content: `:is([data-eq-scroll], #measured-probe *) { scrollbar-width: auto !important; scrollbar-color: auto !important }
        :is([data-eq-scroll], #measured-probe *)::-webkit-scrollbar { width: 15px }
        :is([data-eq-scroll], #measured-probe *)::-webkit-scrollbar-thumb { background: gray }`,
    });
    await page.getByRole('button', { name: HEADING }).click();
    await view(page).evaluate((element, paragraph) => {
      const scroller = element as HTMLElement;
      Object.assign(scroller.style, { flex: '0 0 auto', maxWidth: 'none', maxHeight: 'none', width: '680px' });
      const line = [...scroller.querySelectorAll('[data-eq-measured] *')].find(
        (node) => node.children.length === 0 && node.textContent!.startsWith('Fog until nine'),
      )!;
      line.textContent = paragraph;
      // The line stands in a box of a fixed height, which the paragraph is let out of.
      line.parentElement!.style.height = 'auto';
    }, PARAGRAPH);
    return { page, problems };
  }

  test('where the bar comes and goes with the content, it settles and writes nothing after', async ({ playwright, baseURL }) => {
    const { browser, page, problems } = await wrapped(playwright as never, baseURL);
    try {
      const measured = await view(page).evaluate(async (element) => {
        const scroller = element as HTMLElement;
        const wait = (ms: number) => new Promise((done) => setTimeout(done, ms));
        // How tall the content is laid out beside the bar, and how tall across the whole width.
        await wait(300);
        const beside = scroller.scrollHeight;
        scroller.style.width = '695px';
        await wait(300);
        const across = scroller.scrollHeight;
        // Between the two, so the content overflows without the bar and fits beside it.
        Object.assign(scroller.style, { width: '680px', height: `${Math.round((beside + across) / 2)}px` });
        await wait(600);
        let written = 0;
        new MutationObserver((records) => (written += records.length)).observe(scroller, {
          subtree: true, childList: true, attributes: true,
        });
        await wait(1000);
        return { beside, across, written, offset: scroller.scrollTop, room: scroller.scrollHeight - scroller.clientHeight };
      });
      expect(measured.across - measured.beside, 'the content is taller across the whole width, or nothing comes and goes').toBeGreaterThan(20);
      expect(measured.written, 'what the page wrote in a second with nobody touching it').toBe(0);
      expect(measured.offset, 'the offset is one the content has').toBeLessThanOrEqual(measured.room);
      expect(problems).toEqual([]);
    } finally {
      await browser.close();
    }
  });

  test('a Measured counts the bar of a scroller it holds, which its computed width leaves out', async ({ playwright, baseURL }) => {
    const { browser, page, problems } = await wrapped(playwright as never, baseURL);
    try {
      expect(await reportsOf(page, 'scroller', narrow)).toEqual([[300, 120]]);
      const bar = await page.locator('#measured-probe [data-eq-measured] > *').evaluate((scroller) => {
        const element = scroller as HTMLElement;
        return element.offsetWidth - element.clientWidth;
      });
      expect(bar, 'the scroller has a bar that takes space').toBeGreaterThan(5);
      expect(problems).toEqual([]);
    } finally {
      await browser.close();
    }
  });

  test('past the note, made narrower and wide again, the offset comes back to where it was', async ({ playwright, baseURL }) => {
    const { browser, page, problems } = await wrapped(playwright as never, baseURL);
    try {
      await scrollTo(page, 2000);
      await page.waitForTimeout(300);
      const start = await read(page);

      let narrowest = 0;
      for (let turn = 0; turn < 5; turn++) {
        const narrowed = await whileReading(page, () => resize(page, 420));
        nothingMoved(narrowed, `made narrower, turn ${turn}`);
        narrowest = Math.max(narrowest, narrowed.after - start.scrollTop);
        const widened = await whileReading(page, () => resize(page, 680));
        nothingMoved(widened, `made wide again, turn ${turn}`);
      }

      expect(narrowest, 'the paragraph wraps into more lines when it is narrower').toBeGreaterThan(20);
      const end = await read(page);
      near(end.scrollTop, start.scrollTop, 'the offset after five turns');
      expect(end.sightings, 'the sightings built').toEqual(start.sightings);
      expect(problems).toEqual([]);
    } finally {
      await browser.close();
    }
  });
});
