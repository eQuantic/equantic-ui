import { expect, test, type Locator, type Page } from '@playwright/test';
import { hydration, limitFor, mounted, nextFrames, open } from '../support/pages';

/**
 * A `DataTable` wider than its room scrolls sideways, its headings and its rows together (#2722), as
 * `ATableWiderThanItsRoomScrollsTests` proves it on Photon.
 *
 * jsdom lays nothing out, so this is the browser's own answer. The first case reads the dashboard's payments table as the
 * server wrote it, with no script (the C# lowering), and hydrated. The others mount a table of the runtime's own modules in the
 * page, as an app's page does: the same columns, with the least width a flexible one has by default.
 */
interface Table {
  /** The room: what shows of the table. */
  view: number;
  /** How wide the table is, and how far it is scrolled of how far it can be. */
  table: number;
  at: number;
  range: number;
  /** How much of the rows the view hides under its bottom edge. */
  hidden: number;
  /** How much of the view is empty under the last row. */
  spare: number;
  /** Each column's start and end from the view's start edge, the header's first. */
  rows: [number, number][][];
}

/** Reads the first table under `root`, scrolled by `across` first (toward its end, whichever side that is). */
async function read(page: Page, root: string, across = 0): Promise<Table> {
  // Read twice, two frames apart, where the page runs its script: what a scroll makes it draw again has landed by then. In a page
  // with no script a frame that is asked for never comes, and there is nothing to wait for.
  const table = await scrolled(page, root, across);
  if (!(await page.evaluate(() => '__EQ_HYDRATION__' in window))) return table;
  await nextFrames(page);
  return scrolled(page, root, across);
}

async function scrolled(page: Page, root: string, across: number): Promise<Table> {
  return page.evaluate(({ root, across }) => {
    const rows = [...document.querySelector(root)!.querySelectorAll<HTMLElement>('div')]
      .filter((row) => getComputedStyle(row).display === 'grid' && row.childElementCount === 6 && row.checkVisibility());
    let view = rows[0] as HTMLElement;
    while (!/auto|scroll/.test(getComputedStyle(view).overflowX)) view = view.parentElement!;
    const reversed = getComputedStyle(view).direction === 'rtl';
    view.scrollLeft = reversed ? -across : across;
    const room = view.getBoundingClientRect();
    const from = (x: number) => Math.round(reversed ? room.right - x : x - room.left);
    const mine = rows.filter((row) => view.contains(row));
    return {
      view: Math.round(room.width),
      table: Math.round(mine[0].parentElement!.getBoundingClientRect().width),
      at: Math.round(Math.abs(view.scrollLeft)),
      range: view.scrollWidth - view.clientWidth,
      hidden: Math.max(0, Math.round(mine.at(-1)!.getBoundingClientRect().bottom - room.bottom)),
      spare: Math.max(0, Math.round(room.bottom - mine.at(-1)!.getBoundingClientRect().bottom)),
      rows: mine.map((row) => [...row.children].map((cell) => {
        const { left, right } = cell.getBoundingClientRect();
        return (reversed ? [from(right), from(left)] : [from(left), from(right)]) as [number, number];
      })),
    };
  }, { root, across });
}

test('the payments table scrolls sideways where it is wider than its room, and fills it where it is not (#2722)', async ({ browser, baseURL }) => {
  test.setTimeout(limitFor(10));
  for (const javaScriptEnabled of [false, true]) {
    const context = await browser.newContext({ baseURL, javaScriptEnabled });
    const page = await context.newPage();
    // The window, and the room its table has. The columns take 746: 500 of known width, 44 of selection, 2 of border, and the
    // customer's 200 at least.
    for (const [window, room] of [[390, 316], [500, 426], [900, 602], [700, 626], [1280, 982]]) {
      await page.setViewportSize({ width: window, height: 1000 });
      await open(page, '/');
      if (javaScriptEnabled) await hydration(page);

      const where = `${javaScriptEnabled ? 'hydrated' : 'as the server wrote it'}, a room of ${room}`;
      const width = Math.max(room, 746);
      const start = await read(page, 'body');
      expect(start, where).toMatchObject({ view: room, table: width, at: 0, range: width - room, hidden: 0 });
      expect(start.rows.length, `${where}: the header and the page's rows`).toBeGreaterThan(5);
      expect(start.rows[0][1], `${where}: the customers' column`).toEqual([45, width - 501]);

      for (const across of [0, 100, 5000]) {
        const { at, rows } = await read(page, 'body', across);
        expect(at, `${where}, scrolled by ${across}`).toBe(Math.min(across, width - room));
        for (const row of rows) expect(row, `${where}, scrolled by ${at}: the cells stand under their headings`).toEqual(rows[0]);
      }
      const end = await read(page, 'body', 5000);
      expect(end.rows[0][5][1], `${where}: the last column's end, at the end`).toBe(room - 1);
      expect(await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth),
        `${where}: the page itself does not scroll sideways`).toBe(0);
    }
    await context.close();
  }
});

/** What a case asks of the table it mounts. */
interface Mounted {
  /** The room the table has. */
  width: number;
  /** The height of the column the table stands in, when it has one. */
  height?: number;
  /** The height of a box beside the table in a row that stretches both. */
  beside?: number;
  rows?: number;
  empty?: boolean;
  /** Whether the page around the table scrolls down, in a view 300 tall. */
  scrolls?: boolean;
  direction?: 'rtl';
}

/** Mounts a table of the payments columns, with a button in its last one, over the dashboard. */
async function mount(page: Page, asked: Mounted): Promise<void> {
  await open(page, '/');
  await hydration(page);
  await mounted(page, async (asked) => {
    const load = (name: string) => import(`@equantic/runtime/${name}.js`);
    const { StatefulComponent, Text, SizeValue, GridTrack, Column, Row, Box, BoxStyle, ScrollView } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const [{ DataTable }, { DataColumn }, { DataRow }, { Button }] =
      await Promise.all(['DataTable', 'DataColumn', 'DataRow', 'Button'].map(load));
    const resized = ((window as unknown as { __resized: [number, number][] }).__resized = []);

    class Probe extends StatefulComponent {
      build() {
        const rows = Array.from({ length: asked.empty ? 0 : (asked.rows ?? 3) }, (_, row) => new DataRow(`${row}`, [
          new Text(`Customer ${row}`), new Text('Card'), new Text('12 Jul 2026'), new Text('Paid'),
          new Button(new Text(`Pay ${row}`), 'primary', 'small', () => {}),
        ]));
        const table = new DataTable(
          [new DataColumn('Customer', GridTrack.flex(), 'start', true), new DataColumn('Method', GridTrack.fixed(120)),
            new DataColumn('Date', GridTrack.fixed(120), 'start', true), new DataColumn('Status', GridTrack.fixed(120), 'start', true),
            new DataColumn('Amount', GridTrack.fixed(140), 'end', true)],
          rows, null, null, {
            selection: new Set(), onSort: () => {}, onToggleAll: () => {}, onToggleRow: () => {},
            onColumnResized: (column: number, width: number) => resized.push([column, width] as never),
            empty: new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fixed(80) }), new Text('No payments yet')),
          });
        const under = new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fixed(20) }), new Text('under the table'));
        const column = new Column(0, 'start', 'start', false, null, null, {
          width: SizeValue.fill, ...(asked.height ? { height: SizeValue.fixed(asked.height) } : {}),
        });
        column.add(table);
        column.add(under);
        if (asked.beside) {
          const row = new Row(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
          row.add(table);
          row.add(new Box(new BoxStyle({ width: SizeValue.fixed(10), height: SizeValue.fixed(asked.beside) })));
          return row;
        }
        if (!asked.scrolls) return column;
        column.add(new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fixed(900) })));
        return new ScrollView(column, 'vertical', { width: SizeValue.fill, height: SizeValue.fixed(300) });
      }
    }
    const host = document.createElement('div');
    host.id = 'wide-probe';
    if (asked.direction) host.dir = asked.direction;
    host.style.cssText = `position: fixed; left: 20px; top: 40px; width: ${asked.width}px; z-index: 9; background: white;`;
    document.body.appendChild(host);
    new Probe().mount(host);
  }, asked);
  await nextFrames(page);
}

const PROBE = '#wide-probe';

test('a table is as tall as its rows, in a taller room and in a shorter one (#2722)', async ({ page }) => {
  test.setTimeout(limitFor(10));
  for (const width of [314, 980]) {
    for (const room of [{ height: 900 }, { height: 200 }, { beside: 900 }, { beside: 60 }, {}]) {
      await mount(page, { width, rows: 10, ...room });
      const where = `${width} wide, ${JSON.stringify(room)}`;
      const { hidden, spare, rows } = await read(page, PROBE);
      expect(rows, where).toHaveLength(11);
      expect(hidden, `${where}: no row is hidden`).toBe(0);
      expect(spare, `${where}: the view ends at the last row's border`).toBeLessThanOrEqual(2);
      if ('beside' in room) continue;
      const gap = await page.locator(PROBE).evaluate((host) => {
        const row = [...host.querySelectorAll<HTMLElement>('div')].filter((box) => getComputedStyle(box).display === 'grid' && box.childElementCount > 1).at(-1)!;
        const under = [...host.querySelectorAll('*')].find((box) => !box.childElementCount && box.textContent === 'under the table')!;
        return Math.round(under.getBoundingClientRect().top - row.getBoundingClientRect().bottom);
      });
      expect(gap, `${where}: what follows the table stands under its last row`).toBeLessThanOrEqual(2);
    }
  }
});

test('columns of weights under 1 fill the table beside one held at its least width (#2722)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  await mounted(page, async () => {
    const { StatefulComponent, Text, GridTrack } = (await import('@equantic/runtime')) as Record<string, any>;
    const [{ DataTable }, { DataColumn }, { DataRow }] =
      await Promise.all(['DataTable', 'DataColumn', 'DataRow'].map((name) => import(`@equantic/runtime/${name}.js`)));
    class Probe extends StatefulComponent {
      build() {
        return new DataTable([0.5, 0.3, 0.2].map((weight) => new DataColumn(`${weight}`, GridTrack.flex(weight))),
          [new DataRow('a', [new Text('one'), new Text('two'), new Text('three')])]);
      }
    }
    const host = document.createElement('div');
    host.id = 'weights-probe';
    host.style.cssText = 'position: fixed; left: 20px; top: 40px; width: 302px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  });
  await nextFrames(page);
  // A border of 1 on each side leaves 300: the last column's fifth is 60, under its 64, and the others share 236 by 0.5 and 0.3.
  const widths = await page.locator('#weights-probe').evaluate((host) =>
    [...host.querySelectorAll<HTMLElement>('div')].filter((row) => getComputedStyle(row).display === 'grid' && row.childElementCount === 3)
      .map((row) => [...row.children].map((cell) => cell.getBoundingClientRect().width)));
  expect(widths, 'the heading and the row').toHaveLength(2);
  for (const row of widths) [147.5, 88.5, 64].forEach((width, column) => expect(row[column]).toBeCloseTo(width, 0));
});

test('a box that fills a sideways view is as wide as the view, or as the least width it states (#2722)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  // What Photon answers from one measure (InASidewaysView_ABoxThatFills_IsAsWideAsTheView_OrAsItsLeastWidth), drawn here, and
  // with an item 900 wide under the text (InASidewaysView_WhatRunsPastTheBox_IsScrolledTo_AndLeavesTheTextBesideItWrapped).
  for (const [room, wide, item] of [[400, 400, 0], [200, 300, 0], [400, 400, 900]]) {
    const drawn = await mounted(page, async ([room, item]) => {
      const { StatefulComponent, Text, SizeValue, Box, BoxStyle, Column, ScrollView } = (await import('@equantic/runtime')) as Record<string, any>;
      class Probe extends StatefulComponent {
        build() {
          const content = new Column(0);
          content.add(new Text(Array(60).fill('words').join(' ')));
          content.add(new Box(new BoxStyle({ width: item, height: 20 })));
          const words = new Box(new BoxStyle({ width: SizeValue.fill, minWidth: 300 }), content);
          return new ScrollView(words, 'horizontal', { width: SizeValue.fill, fillViewport: true });
        }
      }
      const host = document.createElement('div');
      host.style.cssText = `position: fixed; left: 20px; top: 40px; width: ${room}px; z-index: 9;`;
      document.body.appendChild(host);
      new Probe().mount(host);
      const view = [...host.querySelectorAll('*')].find((it) => /auto|scroll/.test(getComputedStyle(it).overflowX))!;
      const box = view.firstElementChild!.getBoundingClientRect();
      const read = { wide: box.width, across: view.scrollWidth - view.clientWidth, tall: box.height > 60 };
      host.remove();
      return read;
    }, [room, item]);
    expect(drawn, `a room of ${room}, an item of ${item}`).toEqual({ wide, across: Math.max(wide, item) - room, tall: true });
  }
});

test('what a table shows when it has no rows keeps the room\'s width (#2722)', async ({ page }) => {
  await mount(page, { width: 314, empty: true });
  const { range } = await read(page, PROBE, 5000);
  expect(range, 'the headings scroll').toBe(296);
  const message = await page.locator(PROBE).getByText('No payments yet').evaluate((text) => {
    const { left } = text.getBoundingClientRect();
    return Math.round(left - document.querySelector('#wide-probe')!.getBoundingClientRect().left);
  });
  expect(message, 'the message starts at the room\'s start').toBe(0);
});

test('the keyboard brings a control of the last column into view, the first heading back, and a column\'s handle (#2722)', async ({ page }) => {
  await mount(page, { width: 314 });
  const probe = page.locator(PROBE);
  // How much of a control the view shows, and how wide it is. A browser scrolls to a control the focus reaches when less than 32 of
  // it shows, and leaves one that shows more as it is.
  const seen = async (control: Locator) => {
    const { x, width } = (await control.boundingBox())!;
    return { shown: Math.max(0, Math.min(x + width, 20 + 314) - Math.max(x, 20)), width };
  };
  const pay = probe.getByRole('button', { name: 'Pay 0' });
  expect((await seen(pay)).shown, 'the button starts out of sight').toBe(0);

  await probe.getByRole('checkbox').nth(1).focus();
  await page.keyboard.press('Tab');
  await expect(pay).toBeFocused();
  await nextFrames(page);
  const button = await seen(pay);
  expect(button.shown, 'the button is in view, whole').toBeCloseTo(button.width, 0);

  const customers = probe.getByRole('button', { name: 'Sort by Customer' });
  for (let presses = 0; presses < 12 && !(await customers.evaluate((it) => it === document.activeElement)); presses++)
    await page.keyboard.press('Shift+Tab');
  await expect(customers).toBeFocused();
  await nextFrames(page);
  const heading = await seen(customers);
  expect(heading.shown, `the heading is in view: ${JSON.stringify(heading)}`).toBeGreaterThanOrEqual(32);

  // The edge that resizes the last column is the stop before the row's checkbox, which brings the table back to its start.
  const handle = probe.getByRole('separator').last();
  await probe.getByRole('checkbox').nth(1).focus();
  await nextFrames(page);
  expect((await seen(handle)).shown, 'the last handle is out of sight').toBe(0);
  await page.keyboard.press('Shift+Tab');
  await expect(handle).toBeFocused();
  await nextFrames(page);
  const edge = await seen(handle);
  expect(edge.shown, 'the handle is in view, whole').toBeCloseTo(edge.width, 0);
});

test('a table on a page that reads right to left starts at its right edge (#2722)', async ({ page }) => {
  await mount(page, { width: 314, direction: 'rtl' });
  const start = await read(page, PROBE);
  expect(start).toMatchObject({ view: 314, table: 610, at: 0, range: 296 });
  expect(start.rows[0][0], 'the selection column stands at the right edge').toEqual([1, 45]);
  const end = await read(page, PROBE, 5000);
  expect(end.at).toBe(296);
  expect(end.rows[0][5][1], 'and the last column ends at the left one').toBe(313);
});

test('a wheel over a wide table scrolls the page down, and a sideways one the table (#2722)', async ({ page }) => {
  await mount(page, { width: 314, scrolls: true });
  await page.mouse.move(120, 140);
  await page.mouse.wheel(0, 120);
  await expect.poll(() => offsets(page)).toEqual({ across: 0, down: 120 });
  await page.mouse.wheel(150, 0);
  await expect.poll(() => offsets(page)).toEqual({ across: 150, down: 120 });
});

/** How far the table is scrolled sideways, and the page around it down. */
async function offsets(page: Page): Promise<{ across: number; down: number }> {
  return page.locator(PROBE).evaluate((host) => {
    const views = [...host.querySelectorAll<HTMLElement>('div')];
    const across = views.find((view) => getComputedStyle(view).overflowX === 'auto' && view.scrollWidth > view.clientWidth);
    const down = views.find((view) => getComputedStyle(view).overflowY === 'auto' && view.scrollHeight > view.clientHeight);
    return { across: Math.round(across?.scrollLeft ?? 0), down: Math.round(down?.scrollTop ?? 0) };
  });
}

test.describe('with a finger', () => {
  test.use({ hasTouch: true });

  /** One finger that travels from (x, y) by (dx, dy), as Chromium's input pipeline receives one. */
  async function drag(page: Page, x: number, y: number, dx: number, dy: number): Promise<void> {
    const cdp = await page.context().newCDPSession(page);
    const touch = (type: string, points: { x: number; y: number; id: number }[]) =>
      cdp.send('Input.dispatchTouchEvent', { type: type as 'touchStart', touchPoints: points });
    await touch('touchStart', [{ x, y, id: 1 }]);
    for (let step = 1; step <= 10; step++) {
      await touch('touchMove', [{ x: x + (dx * step) / 10, y: y + (dy * step) / 10, id: 1 }]);
      await page.waitForTimeout(16);
    }
    await touch('touchEnd', []);
  }

  test('a swipe up over the table scrolls the page, and one along it the table (#2722)', async ({ page }) => {
    await mount(page, { width: 314, scrolls: true });
    await drag(page, 200, 200, 0, -120);
    await expect.poll(async () => (await offsets(page)).down).toBeGreaterThan(60);
    expect((await offsets(page)).across).toBe(0);

    await mount(page, { width: 314, scrolls: true });
    await drag(page, 280, 200, -150, 0);
    await expect.poll(async () => (await offsets(page)).across).toBeGreaterThan(80);
    expect((await offsets(page)).down).toBe(0);
  });

  test('a drag on a column\'s handle resizes the column, and the table keeps its place (#2722)', async ({ page }) => {
    await mount(page, { width: 314, scrolls: true });
    const handle = (await page.locator(`${PROBE} [role="separator"]`).first().boundingBox())!;
    await drag(page, handle.x + handle.width / 2, handle.y + handle.height / 2, 40, 0);

    const resized = await page.evaluate(() => (window as unknown as { __resized: [number, number][] }).__resized);
    expect(resized.at(-1)?.[0], 'the method\'s column').toBe(1);
    expect(resized.at(-1)?.[1]).toBeGreaterThan(130);
    expect(await offsets(page)).toEqual({ across: 0, down: 0 });
  });
});
