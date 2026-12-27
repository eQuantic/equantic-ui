import { expect, test, type Page } from '@playwright/test';
import { hydration, mounted, nextFrames, open } from '../support/pages';

/**
 * What a table's cell draws stays inside its column (#2681). A flexible column holds its share of the table whatever its cells
 * ask for (#2554), down to nothing, and a cell drew all of its content all the same: in a table 624 wide the customers' names
 * covered the payment methods beside them.
 *
 * jsdom lays nothing out, so this is the browser's own answer. The first case reads the dashboard's payments table as the server
 * wrote it, with no script (the C# lowering), and hydrated. The others mount a table of the runtime's own modules in the page,
 * as an app's page does, because no table of the sample holds a control that opens a panel.
 */
interface Drawn { text: string; column: number; past: number; hidden: number }

/** Every text of the payments table: how far what shows of it runs past its column, and how much of it does not show. */
async function textsOfThePaymentsTable(page: Page): Promise<{ width: number; rows: number; texts: Drawn[] }> {
  return page.evaluate(() => {
    const rows = [...document.querySelectorAll<HTMLElement>('div')].filter(
      (row) => getComputedStyle(row).display === 'grid' && row.childElementCount === 6 && row.checkVisibility(),
    );
    const texts = rows.flatMap((row) =>
      [...row.children].flatMap((cell, column) => {
        // A column ends where the next one starts: a cell can be wider than the column it stands in.
        const { left: start, right: last } = cell.getBoundingClientRect();
        const end = cell.nextElementSibling?.getBoundingClientRect().left ?? last;
        return [...cell.querySelectorAll('*')].filter((leaf) => !leaf.childElementCount && leaf.textContent!.trim()).map((leaf) => {
          const range = document.createRange();
          range.selectNodeContents(leaf);
          const text = range.getBoundingClientRect();
          let { left, right } = text;
          for (let box: Element | null = leaf; box && box !== row; box = box.parentElement) {
            if (getComputedStyle(box).overflowX === 'visible') continue;
            left = Math.max(left, box.getBoundingClientRect().left);
            right = Math.min(right, box.getBoundingClientRect().right);
          }
          const shown = Math.max(0, right - left);
          return {
            text: leaf.textContent!,
            column,
            past: shown === 0 ? 0 : Math.round(Math.max(right - end, start - left)),
            hidden: Math.round(text.width - shown),
          };
        });
      }),
    );
    return { width: Math.round(rows[0].getBoundingClientRect().width), rows: rows.length, texts };
  });
}

test('no text of the payments table is drawn over another column, at any width (#2681)', async ({ browser, baseURL }) => {
  test.setTimeout(120_000);
  for (const javaScriptEnabled of [false, true]) {
    const context = await browser.newContext({ baseURL, javaScriptEnabled });
    const page = await context.newPage();
    // The window and the room it leaves the table's rows: the two widths the issue measured are 624 and 980. A row is never
    // narrower than 744, what its columns take with the customer's at 200, and the table scrolls in the rest (#2722).
    for (const [window, room] of [[390, 314], [500, 424], [700, 624], [900, 600], [1280, 980]]) {
      const table = Math.max(room, 744);
      await page.setViewportSize({ width: window, height: 1000 });
      await open(page, '/');
      if (javaScriptEnabled) await hydration(page);

      const { width, rows, texts } = await textsOfThePaymentsTable(page);
      const where = `${javaScriptEnabled ? 'hydrated' : 'as the server wrote it'}, a table ${table} wide in a room of ${room}`;
      expect(width, where).toBe(table);
      expect(rows, `${where}: the header and the page's rows`).toBeGreaterThan(5);
      expect(texts.filter((text) => text.past > 0), `${where}: what is drawn past its column`).toEqual([]);
      // Where every column holds its content nothing is cut, and no fixed column is ever cut at these widths.
      expect(texts.filter((text) => text.hidden > 0 && (table === 980 || text.column !== 1)), `${where}: what is cut`).toEqual([]);
    }
    await context.close();
  }
});

/** One cell of a row: how far its edges stand from the row's border, and how far the middle of what it draws from the row's. */
interface Stood { row: number; cell: number; over: number; under: number; off: number }

/** Every cell of the rows under the headings of the table under `root`, its rows told by the least height they state. */
async function cellsUnder(page: Page, root: string): Promise<{ heights: number[]; cells: Stood[] }> {
  return page.evaluate((root) => {
    const grids = [...document.querySelectorAll<HTMLElement>(`${root} div`)].filter((grid) =>
      getComputedStyle(grid).display === 'grid' && grid.checkVisibility() && parseFloat(getComputedStyle(grid.parentElement!).minHeight) > 0);
    const heights = grids.map((grid) => Math.round(grid.parentElement!.getBoundingClientRect().height));
    // To a tenth: what a browser lays out on halves of a pixel is no distance.
    const tenth = (distance: number) => Math.round(distance * 10) / 10 + 0;
    const cells = grids.flatMap((grid, row) => [...grid.children].map((cell, column) => {
      const [box, own] = [grid.parentElement!, cell.getBoundingClientRect()];
      const edge = box.getBoundingClientRect();
      const drawn = cell.firstElementChild!.firstElementChild!.getBoundingClientRect();
      const { borderTopWidth, borderBottomWidth } = getComputedStyle(box);
      return {
        row, cell: column,
        over: tenth(own.top - edge.top - parseFloat(borderTopWidth)),
        under: tenth(edge.bottom - parseFloat(borderBottomWidth) - own.bottom),
        off: tenth((drawn.top + drawn.bottom) / 2 - (edge.top + edge.bottom) / 2),
      };
    }));
    return { heights, cells };
  }, root);
}

test('a cell is as tall as its row, and what it draws stands in its middle (#2824)', async ({ browser, baseURL }) => {
  test.setTimeout(120_000);
  const away = ({ over, under, off }: Stood) => Math.abs(over) > 0.5 || Math.abs(under) > 0.5 || Math.abs(off) > 0.5;
  for (const javaScriptEnabled of [false, true]) {
    const context = await browser.newContext({ baseURL, javaScriptEnabled, viewport: { width: 1280, height: 1000 } });
    const page = await context.newPage();
    await open(page, '/');
    if (javaScriptEnabled) await hydration(page);
    const { heights, cells } = await cellsUnder(page, 'body');
    const where = javaScriptEnabled ? 'the payments table, hydrated' : 'the payments table, as the server wrote it';
    expect(heights.length, `${where}: its rows`).toBeGreaterThan(4);
    expect(Math.min(...heights), `${where}: a row is its least height at least`).toBeGreaterThanOrEqual(52);
    expect(cells.filter(away), `${where}: the cells that are not as tall as their row, or draw off its middle`).toEqual([]);
    await context.close();
  }

  // The rows the issue measured, and the ones it names: words alone, a small control, a row taller than its least height, a row
  // still loading, and a row whose height and border an app states.
  // A phone, where a control answers 48 around itself: Firefox emulates none, and reads the rows alone.
  const phone = browser.browserType().name() !== 'firefox';
  const context = await browser.newContext({ baseURL, ...(phone ? { hasTouch: true, isMobile: true } : {}) });
  const page = await context.newPage();
  await open(page, '/');
  await hydration(page);
  await page.evaluate(async () => {
    const load = (name: string) => import(`@equantic/runtime/${name}.js`);
    const { StatefulComponent, Text, SizeValue, GridTrack, Box, BoxStyle, Column, TableTheme } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const [{ DataTable }, { DataColumn }, { DataRow }, { Checkbox }, { Button }] =
      await Promise.all(['DataTable', 'DataColumn', 'DataRow', 'Checkbox', 'Button'].map(load));
    class Probe extends StatefulComponent {
      build() {
        const columns = [new DataColumn('Customer', GridTrack.flex()), new DataColumn('Paid', GridTrack.fixed(80), 'center')];
        const rows = [
          new DataRow('words', [new Text('Ana'), new Text('Yes')]),
          new DataRow('checkbox', [new Text('Ana'), new Checkbox(true, () => {}, null, null, false, 'Paid')]),
          new DataRow('button', [new Text('Ana'), new Button(new Text('Pay'), 'primary', 'small', () => {})]),
          new DataRow('tall', [new Text('Ana'), new Box(new BoxStyle({ width: SizeValue.fixed(20), height: SizeValue.fixed(80) }))]),
        ];
        const column = new Column(0, 'start', 'start', false, null, null, { width: SizeValue.fill });
        column.add(new DataTable(columns, rows, null, null, { pendingRows: 1, selection: new Set(), onToggleRow: () => {}, onToggleAll: () => {} }));
        column.add(new DataTable(columns, rows, null, new TableTheme({ dataRowHeight: 72, borderWidth: 3 })));
        return column;
      }
    }
    const host = document.createElement('div');
    host.id = 'row-probe';
    host.style.cssText = 'position: fixed; left: 0; top: 0; width: 360px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  });
  await nextFrames(page);
  const { heights, cells } = await cellsUnder(page, '#row-probe');
  // The tall row is 80, the cell's inset of 8 on each side and the row's own border.
  expect(heights, 'the rows of the first table, its loading one last, and of the second').toEqual([52, 52, 52, 98, 52, 72, 72, 72, 102]);
  expect(cells, 'every cell was read').toHaveLength(5 * 3 + 4 * 2);
  expect(cells.filter(away), 'the cells that are not as tall as their row, or draw off its middle').toEqual([]);

  if (!phone) return context.close();
  // A cell cuts what is past it, a control's target with it: 40 tall, it left a checkbox 40 of its 48.
  const target = await page.locator('#row-probe').getByRole('checkbox', { name: 'Paid' }).first().evaluate((box) => {
    const { left, right, top, bottom } = box.getBoundingClientRect();
    const [x, y] = [(left + right) / 2, (top + bottom) / 2];
    const answers = (at: number) => { const hit = document.elementFromPoint(x, at); return hit === box || box.contains(hit); };
    let [first, last] = [y, y];
    while (answers(first - 1)) first--;
    while (answers(last + 1)) last++;
    return { coarse: matchMedia('(pointer: coarse)').matches, height: Math.round(last - first) };
  });
  expect(target.coarse, 'the page is under a finger').toBe(true);
  expect(target.height, 'the checkbox answers a finger over its whole target').toBeGreaterThanOrEqual(46);
  await context.close();
});

/**
 * A table 420 wide of three rows, each with a `Select`, a button, and in the last column a tooltip or, in the last row, a menu.
 * Under it stand a `Select` that no box cuts, a table whose amounts, aligned to their column's end, are wider than it, and one
 * whose cell holds more buttons than it has room for. All of it is in a view 420 tall that scrolls.
 */
const NAME = 'The Constantinople and Trebizond Trading Company of the East';

async function mountTable(page: Page): Promise<void> {
  await open(page, '/');
  await hydration(page);
  await mounted(page, async (name) => {
    const load = (name: string) => import(`@equantic/runtime/${name}.js`);
    const { StatefulComponent, Text, SizeValue, GridTrack, Column, Row, Box, BoxStyle, ScrollView } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const [{ DataTable }, { DataColumn }, { DataRow }, { Select }, { Menu }, { MenuItem }, { Tooltip }, { Button }] = await Promise.all(
      ['DataTable', 'DataColumn', 'DataRow', 'Select', 'Menu', 'MenuItem', 'Tooltip', 'Button'].map(load));

    class Probe extends StatefulComponent {
      build() {
        const plans = ['Free', 'Team', 'Enterprise'];
        const last = (row: number) => row === 2
          ? new Menu(new Text('More'), ['Duplicate this row', 'Move to the archive', 'Remove it'].map((item) => new MenuItem(item)), () => {})
          : new Tooltip(new Button(new Text('?'), 'secondary', 'small', () => {}), new Text('A sentence much wider than its column'), null, 'bottomEnd');
        const rows = [0, 1, 2].map((row) => new DataRow(`${row}`, [
          new Text(`Customer ${row}`), new Box(new BoxStyle({ width: SizeValue.fill }), new Select(plans, row, () => {})),
          new Button(new Text('Pay'), 'primary', 'small', () => {}), last(row),
        ]));
        const table = new DataTable(
          [new DataColumn('Customer', GridTrack.flex()), new DataColumn('Plan', GridTrack.fixed(180)),
            new DataColumn('Pay', GridTrack.fixed(90)), new DataColumn('More', GridTrack.fixed(80), 'end')],
          rows, null, null, { onColumnResized: () => {}, onColumnsReordered: () => {} });
        const column = new Column(0, 'start', 'start', false, null, null, { width: SizeValue.fill });
        column.add(table);
        column.add(new Box(new BoxStyle({ width: SizeValue.fixed(156), height: SizeValue.fixed(600) }), new Select(plans, 0, () => {})));
        column.add(new DataTable(
          [new DataColumn('Customer', GridTrack.flex()), new DataColumn('Total', GridTrack.fixed(48), 'end'), new DataColumn('Due', GridTrack.fixed(90))],
          [new DataRow('total', [new Text(name, null, null, 1), new Text('$12,480.00'), new Text('12 Jul')])]));
        const actions = new Row(8);
        for (const action of ['Approve', 'Refund', 'Archive']) actions.add(new Button(new Text(action), 'secondary', 'small', () => {}));
        column.add(new DataTable([new DataColumn('Actions', GridTrack.fixed(120)), new DataColumn('Note', GridTrack.flex())],
          [new DataRow('actions', [actions, new Button(new Text('Note'), 'secondary', 'small', () => {})])]));
        return new ScrollView(column, 'vertical', { width: SizeValue.fill, height: SizeValue.fixed(420) });
      }
    }
    const host = document.createElement('div');
    host.id = 'table-probe';
    host.style.cssText = 'position: fixed; left: 20px; top: 80px; width: 420px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
    // The call ends in a task of its own, once the pass the mount queued has run: Chromium loses the answer of a call that
    // imported modules ("Promise was collected", which Playwright reports as a navigation) when the young heap is collected
    // in the turns between its end and its answer, and that pass allocates in them. It does so with no runtime in the page.
    await new Promise((done) => setTimeout(done));
  }, NAME);
  await nextFrames(page);
}

/** Scrolls the view the tables stand in. */
async function scrollTo(page: Page, top: number): Promise<void> {
  await page.locator('#table-probe').evaluate((host, top) => {
    const view = [...host.querySelectorAll('*')].find((box) => /auto|scroll/.test(getComputedStyle(box).overflowY));
    view!.scrollTop = top;
  }, top);
}

/** Where the panel that shows `name` stands against its host, and how many of its corners something else covers or a box cuts. */
async function panelOf(page: Page, name: string) {
  await nextFrames(page);
  return page.evaluate((name) => {
    const panel = [...document.querySelectorAll<HTMLElement>('#table-probe .eq-anchor-panel')]
      .find((candidate) => candidate.textContent!.includes(name) && getComputedStyle(candidate).visibility === 'visible');
    if (!panel) return null;
    const box = panel.firstElementChild!.getBoundingClientRect();
    const host = panel.parentElement!.getBoundingClientRect();
    const [left, right, top, bottom] = [box.left + 12, box.right - 12, box.top + 12, box.bottom - 12];
    const corners = [[left, top], [right, top], [left, bottom], [right, bottom]];
    // A distance of a hair less than none rounds to a zero of its own, which no zero equals here.
    const from = (at: number) => Math.round(at) + 0;
    return {
      covered: corners.filter(([x, y]) => !panel.contains(document.elementFromPoint(x, y))).length,
      start: from(box.left - host.left),
      end: from(box.right - host.right),
      under: from(box.top - host.bottom),
    };
  }, name);
}

test('a list, a menu and a tooltip opened in a cell are drawn whole, past the cell and the table (#2681)', async ({ page }) => {
  await mountTable(page);
  const probe = page.locator('#table-probe');
  const lists = probe.getByRole('combobox');

  // Outside the table no box cuts the list: it is where every other one is compared with.
  await lists.nth(3).click();
  const place = { covered: 0, start: 0, end: 0, under: 4 };
  expect(await panelOf(page, 'Enterprise'), 'the list outside the table').toEqual(place);
  await page.keyboard.press('Escape');

  // In a cell it stands at the same place against its field, as wide as the field, past the table's bottom edge in the last row.
  for (const row of [0, 2]) {
    await lists.nth(row).click();
    expect(await panelOf(page, 'Enterprise'), `the list of row ${row}`).toMatchObject(place);
    await page.keyboard.press('Escape');
  }

  // The last cell's menu goes past the table's right edge and its bottom one, and the tooltip past the cell's start.
  await probe.getByText('More', { exact: true }).last().click();
  expect(await panelOf(page, 'archive'), 'the menu in the last cell').toMatchObject({ covered: 0, start: 0, under: 4 });
  await page.keyboard.press('Escape');

  await probe.getByRole('button', { name: '?' }).first().hover();
  await expect.poll(() => panelOf(page, 'A sentence'), { message: 'the tooltip in the last column' })
    .toMatchObject({ covered: 0, end: 0 });
});

test('a list opened in a cell follows its field in a scroll, and leaves the screen with it (#2681)', async ({ page }) => {
  await mountTable(page);
  const list = page.locator('#table-probe .eq-anchor-panel', { hasText: 'Enterprise' });
  const listAt = async (top: number) => {
    await scrollTo(page, top);
    return panelOf(page, 'Enterprise');
  };

  await page.locator('#table-probe').getByRole('combobox').first().click();
  expect(await listAt(20), 'scrolled a little').toMatchObject({ covered: 0, start: 0, under: 4 });

  // The row is gone from the view, and its list with it: the view cuts the list as it did before a cell cut anything.
  expect(await listAt(300), 'scrolled past the row').toMatchObject({ covered: 4, start: 0, under: 4 });
  await expect(list).toHaveCSS('position', 'absolute');

  expect(await listAt(0), 'scrolled back').toMatchObject({ covered: 0, start: 0, under: 4 });
});

test('a list opened in a cell follows its field when the page moves it, with no scroll (#2681)', async ({ page }) => {
  await mountTable(page);
  await page.locator('#table-probe').getByRole('combobox').first().click();
  expect(await panelOf(page, 'Enterprise')).toMatchObject({ covered: 0, start: 0, under: 4 });

  // What an image that arrives above the table does: it moves by the image's height, and nothing renders.
  await page.locator('#table-probe').evaluate((host) => (host.style.paddingTop = '37px'));
  expect(await panelOf(page, 'Enterprise'), 'moved down').toMatchObject({ covered: 0, start: 0, under: 4 });
});

test('a list opened in a cell near the foot of the window opens over its field, cut to the room there (#2681, #2696)', async ({ page }) => {
  await mountTable(page);
  const field = page.locator('#table-probe').getByRole('combobox').nth(2);
  const { y, height } = (await field.boundingBox())!;
  // The probe stands still whatever the window's height, and leaves the list 40 under its field.
  const bottom = Math.ceil(y + height) + 40;
  await page.setViewportSize({ width: 1280, height: bottom });

  await field.click();
  const list = (await panelOf(page, 'Enterprise'))!;
  expect(list.covered, 'the whole list shows').toBe(0);
  const panel = page.locator('#table-probe .eq-anchor-panel', { hasText: 'Enterprise' });
  const box = (await panel.boundingBox())!;
  expect(Math.round(box.y + box.height), 'it ends 4 above its field').toBe(Math.round(y) - 4);

  // The page moves the table up, and the window with it: over the field, the side with the more room still, there is not
  // enough for the list any more.
  const up = Math.round(y) - 60;
  await page.locator('#table-probe').evaluate((host, up) => (host.style.top = `${80 - up}px`), up);
  await page.setViewportSize({ width: 1280, height: bottom - up });
  await nextFrames(page);
  const moved = (await panel.boundingBox())!;
  expect(Math.round(moved.y), 'it starts 8 inside the window').toBe(8);
  expect(Math.round(moved.y + moved.height), 'and ends 4 above its field, which it never covers').toBe(60 - 4);
});

test('a tooltip that grows once it is shown stays at its anchor (#2681)', async ({ page }) => {
  await mountTable(page);
  await page.locator('#table-probe').getByRole('button', { name: '?' }).first().hover();
  await expect.poll(() => panelOf(page, 'A sentence')).toMatchObject({ covered: 0, end: 0 });

  // What a picture that arrives in it does, or a font: it is wider, and nothing renders. It ends where its anchor does.
  await page.locator('#table-probe .eq-anchor-panel', { hasText: 'A sentence' }).first()
    .evaluate((panel) => ((panel.firstElementChild as HTMLElement).style.paddingLeft = '60px'));
  expect(await panelOf(page, 'A sentence'), 'wider').toMatchObject({ covered: 0, end: 0 });
});

// Each in a page of its own: an open dialog keeps the page under it from being pressed.
for (const plan of ['Dialog', 'Scaled']) test(`a list opened in a table of a ${plan === 'Dialog' ? 'dialog' : 'scaled box'} is drawn whole at its field (#2681)`, async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  await mounted(page, async (plan) => {
    const load = (name: string) => import(`@equantic/runtime/${name}.js`);
    const { StatefulComponent, Text, SizeValue, GridTrack, Column, Box, BoxStyle, ScrollView } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const [{ DataTable }, { DataColumn }, { DataRow }, { Select }, { Overlay }] = await Promise.all(
      ['DataTable', 'DataColumn', 'DataRow', 'Select', 'overlay-nodes'].map(load));
    // The plan's column holds the longest plan in every machine's fallback font: a list wider than its field for its text alone
    // would end past it, on a Linux machine and not on a Mac.
    const table = () => new DataTable([new DataColumn('Customer', GridTrack.flex()), new DataColumn('Plan', GridTrack.fixed(240))],
      [new DataRow('a', [new Text('Ana'), new Box(new BoxStyle({ width: SizeValue.fill }), new Select([`${plan} Free`, `${plan} Enterprise`], 0, () => {}))])]);

    // A list 200 wide that scrolls, one of whose rows shows a layer over the page, as a row that opens a dialog does.
    class Probe extends StatefulComponent {
      build() {
        const column = new Column(0, 'start', 'start', false, null, null, { width: SizeValue.fill });
        column.add(plan === 'Dialog'
          ? new Overlay(new Box(new BoxStyle({ width: SizeValue.fixed(400), height: SizeValue.fixed(200) }), table()))
          : new Box(new BoxStyle({ width: SizeValue.fill, transform: { scaleX: 0.8, scaleY: 0.8 } }), table()));
        return new ScrollView(column, 'vertical', { width: SizeValue.fill, height: SizeValue.fixed(300) });
      }
    }
    const host = document.createElement('div');
    host.id = 'table-probe';
    host.style.cssText = 'position: fixed; left: 700px; top: 80px; width: 400px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  }, plan);
  await nextFrames(page);
  await page.locator('#table-probe').getByText(`${plan} Free`, { exact: true }).first().click({ force: true });
  expect(await panelOf(page, `${plan} Enterprise`)).toMatchObject({ covered: 0, start: 0, end: 0 });
});

/**
 * Mounts one table of one row whose last cell, 120 wide, holds what `cell` makes, in a page the runtime runs. `under` asks for what
 * stands under the table, and a press on "Again" renders it all again.
 */
async function mountCell(page: Page, kind: 'glide' | 'nested' | 'tip' | 'long' | 'whole' | 'said'): Promise<void> {
  await open(page, '/');
  await hydration(page);
  await mounted(page, async (kind) => {
    const load = (name: string) => import(`@equantic/runtime/${name}.js`);
    const { StatefulComponent, Text, SizeValue, GridTrack, Column, Box, BoxStyle, Anchored, TransitionSpec } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const [{ DataTable }, { DataColumn }, { DataRow }, { Select }, { Tooltip }, { Button }] = await Promise.all(
      ['DataTable', 'DataColumn', 'DataRow', 'Select', 'Tooltip', 'Button'].map(load));

    class Probe extends StatefulComponent {
      open = false;
      copied = false;
      cell() {
        const button = (text: string, act = () => {}) => new Button(new Text(text), 'secondary', 'small', act);
        const panel = new Box(new BoxStyle({ width: SizeValue.fixed(200), height: SizeValue.fixed(kind === 'whole' ? 20 : 100) }), new Text('The panel'));
        const toggle = button('Open', () => this.setState(() => (this.open = !this.open)));
        if (kind === 'glide') return new Anchored(toggle, panel, 'bottomEnd', null, 4, this.open, null, false, false, 'none', -1, false, null, new TransitionSpec(6, 400));
        if (kind === 'long') return new Select(Array.from({ length: 80 }, (_, i) => `Plan ${i}`), 0, () => {});
        if (kind === 'tip') return new Tooltip(button('?'), new Text('A sentence much wider than its column'), null, 'bottomEnd');
        if (kind === 'nested') return new Tooltip(new Tooltip(button('?'), new Text('The inner sentence, wider than it'), null, 'topEnd'), new Text('The outer sentence, wider than it'), null, 'bottomEnd');
        return new Box(new BoxStyle({ width: SizeValue.fixed(260), height: SizeValue.fixed(80), clip: true }), new Anchored(toggle, panel, 'bottomStart', null, 4, this.open));
      }
      build() {
        const column = new Column(0, 'start', 'start', false, null, null, { width: SizeValue.fill });
        column.add(new DataTable([new DataColumn('Customer', GridTrack.flex()), new DataColumn('Plan', GridTrack.fixed(kind === 'whole' ? 300 : 120), 'end')],
          [new DataRow('a', [new Text('Ana'), this.cell()])]));
        column.add(new Button(new Text('Again'), 'secondary', 'small', () => this.setState(() => {})));
        if (kind === 'said') column.add(new Tooltip(new Button(new Text('Copy the address'), 'secondary', 'small', () => this.setState(() => (this.copied = true))),
          new Text(this.copied ? 'Copied to the clipboard, with every line of it' : 'Copy'), null, 'bottomStart'));
        return column;
      }
    }
    const host = document.createElement('div');
    host.id = 'table-probe';
    host.style.cssText = 'position: fixed; left: 300px; top: 200px; width: 480px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  }, kind);
  await nextFrames(page);
}

/** Leaves `room` under the control named `name` in the window, and says where the control stands. */
async function endTheWindowUnder(page: Page, name: string, room: number) {
  const { y, height } = (await page.locator('#table-probe').getByRole('button', { name }).boundingBox())!;
  await page.setViewportSize({ width: 1280, height: Math.ceil(y + height) + room });
  await nextFrames(page);
  return y;
}

test('a panel that glides open in a cell rests at its field, above it where there is no room under it (#2681)', async ({ page }) => {
  await mountCell(page, 'glide');
  const top = await endTheWindowUnder(page, 'Open', 40);
  await page.locator('#table-probe').getByRole('button', { name: 'Open' }).click();
  const panel = page.locator('#table-probe .eq-anchor-panel');
  await panel.evaluate((box) => Promise.all(box.getAnimations().map((glide) => glide.finished)));
  const { y, height } = (await panel.boundingBox())!;
  expect(Math.round(top - y - height), 'it rests 4 above its field').toBe(4);
  expect(await panelOf(page, 'The panel')).toMatchObject({ covered: 0, end: 0 });
});

test('a tooltip with no room under its control stands above it at its distance (#2681)', async ({ page }) => {
  await mountCell(page, 'tip');
  const top = await endTheWindowUnder(page, '?', 20);
  await page.locator('#table-probe').getByRole('button', { name: '?' }).hover();
  await expect.poll(() => panelOf(page, 'A sentence')).toMatchObject({ covered: 0, end: 0 });
  const shown = (await page.locator('#table-probe .eq-anchor-panel > *').boundingBox())!;
  expect(Math.round(top - shown.y - shown.height)).toBe(4);
});

test('a tooltip in a cell is drawn whole for a person who asked for less motion (#2681)', async ({ page }) => {
  // Its fade takes no time then, and the browser says nothing of a transition that takes none.
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await mountCell(page, 'tip');
  await page.locator('#table-probe').getByRole('button', { name: '?' }).hover();
  await expect.poll(() => panelOf(page, 'A sentence')).toMatchObject({ covered: 0, end: 0 });
});

test('a tooltip that says more while it shows stays inside the window (#2681)', async ({ page }) => {
  await mountCell(page, 'said');
  const button = page.locator('#table-probe').getByRole('button', { name: 'Copy the address' });
  const { x, width } = (await button.boundingBox())!;
  await page.setViewportSize({ width: Math.ceil(x + width) + 12, height: 720 });
  await button.hover();
  await expect.poll(() => panelOf(page, 'Copy')).toMatchObject({ covered: 0, start: 0 });
  await button.click();
  await expect.poll(() => panelOf(page, 'Copied to')).toMatchObject({ covered: 0 });
  const said = (await page.locator('#table-probe .eq-anchor-panel', { hasText: 'Copied to' }).boundingBox())!;
  expect(Math.round(said.x + said.width), 'it ends 8 inside the window').toBe(Math.ceil(x + width) + 12 - 8);
});

test('every tooltip the styles show in a cell is drawn whole, whatever shows it (#2681)', async ({ page }) => {
  await mountCell(page, 'nested');
  const button = page.locator('#table-probe').getByRole('button', { name: '?' });
  const whole = async (why: string) => {
    for (const sentence of ['The inner', 'The outer'])
      await expect.poll(() => panelOf(page, sentence), { message: `${sentence} sentence, ${why}` }).toMatchObject({ covered: 0, end: 0 });
  };

  // The keyboard reaches the control, and both sentences show.
  await button.focus();
  await page.keyboard.press('Shift+Tab');
  await page.keyboard.press('Tab');
  await expect(button).toBeFocused();
  await whole('with the keyboard on the control');

  // Escape hides them while the pointer rests there too, and as the keyboard leaves they show for the pointer.
  await button.hover();
  await page.keyboard.press('Escape');
  await expect.poll(() => panelOf(page, 'The inner')).toBeNull();
  await page.keyboard.press('Tab');
  await whole('with the pointer on it once the keyboard left');
});

test('a list longer than the window, opened in a cell, keeps what it shows when the page renders again (#2681)', async ({ page }) => {
  await mountCell(page, 'long');
  await page.locator('#table-probe').getByRole('combobox').click();
  // The box that draws the list scrolls, inside a panel that cuts nothing.
  const list = page.locator('#table-probe .eq-anchor-panel', { hasText: 'Plan 79' }).locator('> *');
  const end = await list.evaluate((box) => {
    box.scrollTop = box.scrollHeight;
    return box.scrollTop;
  });
  expect(end).toBeGreaterThan(100);
  await page.locator('#table-probe').getByText('Again').dispatchEvent('click');
  await nextFrames(page);
  expect(await list.evaluate((box) => box.scrollTop)).toBe(end);
});

test('a panel that was whole in the box that cuts leaves it when it grows past it (#2681)', async ({ page }) => {
  await mountCell(page, 'whole');
  await page.locator('#table-probe').getByRole('button', { name: 'Open' }).click();
  expect(await panelOf(page, 'The panel')).toMatchObject({ covered: 0, start: 0, under: 4 });
  // What a picture that arrives in it does.
  await page.locator('#table-probe .eq-anchor-panel').evaluate((panel) => ((panel.firstElementChild as HTMLElement).style.height = '160px'));
  expect(await panelOf(page, 'The panel'), 'grown').toMatchObject({ covered: 0, start: 0, under: 4 });
});

test('a list opened in a cell of a table view goes under the header with its field (#2681)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  await mounted(page, async () => {
    const load = (name: string) => import(`@equantic/runtime/${name}.js`);
    const { StatelessComponent, Text, SizeValue, Box, BoxStyle } = (await import('@equantic/runtime')) as Record<string, any>;
    const [{ TableView }, { UniformTableSpans }, { Select }] = await Promise.all(['TableView', 'UniformTableSpans', 'Select'].map(load));
    class Probe extends StatelessComponent {
      build(context: any) {
        const cell = (row: number, column: number) => new Box(
          new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, clip: true, background: context.theme.surface }),
          row === 3 && column === 0 ? new Select(['Free', 'Team', 'Enterprise'], 0, () => {}) : new Text(row === 0 ? `Header ${column}` : `${row}:${column}`));
        return new TableView(new UniformTableSpans(200, 60), new UniformTableSpans(2, 200), cell,
          { pinnedRows: 1, width: SizeValue.fixed(400), height: SizeValue.fixed(400) });
      }
    }
    const host = document.createElement('div');
    host.id = 'table-probe';
    host.style.cssText = 'position: fixed; left: 300px; top: 100px; width: 400px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  });
  await nextFrames(page);
  await page.locator('#table-probe').getByRole('combobox').click();
  expect(await panelOf(page, 'Enterprise')).toMatchObject({ covered: 0, start: 0 });

  // A wheel's notch glides, a frame at a time, and the list stands at its field in every one of them, as the page paints it.
  await page.mouse.move(600, 420);
  const painted = page.evaluate(async () => {
    const panel = [...document.querySelectorAll<HTMLElement>('#table-probe .eq-anchor-panel')].find((box) => box.textContent!.includes('Enterprise'))!;
    const places = new Set<string>();
    const tops = new Set<number>();
    const turn = new MessageChannel();
    for (let i = 0; i < 60; i++) {
      await new Promise<void>((done) => requestAnimationFrame(() => { turn.port1.onmessage = () => done(); turn.port2.postMessage(0); }));
      const [box, host] = [panel.getBoundingClientRect(), panel.parentElement!.getBoundingClientRect()];
      places.add(`${Math.round(box.left - host.left)} across, ${Math.round(box.top - host.bottom)} under`);
      tops.add(Math.round(host.top));
    }
    return { places: [...places], moved: tops.size > 2 };
  });
  await page.mouse.wheel(0, 100);
  expect(await painted).toEqual({ places: ['0 across, 4 under'], moved: true });

  // The field stood at 180 under the view's top, and the header is 60: scrolled by 200, it is under the header.
  await page.mouse.wheel(0, 100);
  await nextFrames(page);
  await expect.poll(() => page.evaluate(() => {
    const header = [...document.querySelectorAll('#table-probe *')].find((box) => !box.childElementCount && box.textContent === 'Header 0')!;
    const { left, top, height } = header.getBoundingClientRect();
    const over = document.elementFromPoint(left + 4, top + height / 2);
    return over?.closest('.eq-anchor-panel') ? 'the list' : 'the header';
  }), { message: 'what stands over the header' }).toBe('the header');
  await expect(page.locator('#table-probe .eq-anchor-panel', { hasText: 'Enterprise' })).toHaveCSS('position', 'absolute');
});

test('a cell the keyboard scrolled to a control past its edge goes back to its start (#2681)', async ({ page }) => {
  await mountTable(page);
  const probe = page.locator('#table-probe');
  const startOf = () => probe.getByRole('button', { name: 'Approve' }).evaluate((button) => {
    let cell = button.parentElement!;
    while (getComputedStyle(cell).overflowX !== 'hidden') cell = cell.parentElement!;
    return Math.round(button.getBoundingClientRect().left - cell.getBoundingClientRect().left);
  });
  expect(await startOf()).toBe(12);

  await probe.getByRole('button', { name: 'Approve' }).focus();
  await page.keyboard.press('Tab');
  await page.keyboard.press('Tab');
  await expect(probe.getByRole('button', { name: 'Archive' })).toBeFocused();
  expect(await startOf(), 'the browser shows the focused button').toBeLessThan(0);

  await page.keyboard.press('Tab');
  await expect(probe.getByRole('button', { name: 'Note' })).toBeFocused();
  await expect.poll(startOf, { message: 'the keyboard left the cell' }).toBe(12);
});

test('a button its cell cuts a part of shows whole while the keyboard is on it, its ring included (#2681)', async ({ page }) => {
  await mountTable(page);
  const probe = page.locator('#table-probe');
  // The room between each edge of the button and where its cell cuts, less than nothing where a part of it does not show.
  const roomOf = (name: string) => probe.getByRole('button', { name }).evaluate((button) => {
    let cell = button.parentElement!;
    while (getComputedStyle(cell).overflowX !== 'hidden') cell = cell.parentElement!;
    const [own, edge] = [button.getBoundingClientRect(), cell.getBoundingClientRect()];
    return {
      start: own.left - edge.left, end: edge.right - own.right, width: own.width, spare: edge.width - own.width,
      further: cell.scrollWidth - cell.clientWidth - cell.scrollLeft,
    };
  });
  const refund = await roomOf('Refund');
  expect(refund.end, 'the cell cuts a part of the second button').toBeLessThan(0);
  expect(refund.end + refund.width, 'and shows a part of it').toBeGreaterThan(0);

  await probe.getByRole('button', { name: 'Approve' }).focus();
  for (const [key, name] of [['Tab', 'Refund'], ['Tab', 'Archive'], ['Shift+Tab', 'Refund'], ['Shift+Tab', 'Approve']]) {
    await page.keyboard.press(key);
    await expect(probe.getByRole('button', { name })).toBeFocused();
    const { start, end, spare, further } = await roomOf(name);
    expect(spare, `the cell has room for ${name} and its ring of 4`).toBeGreaterThan(8);
    // The ring takes 4, and a box scrolls by whole pixels.
    expect(start, `${key} to ${name}: the room its ring needs before it`).toBeGreaterThanOrEqual(3);
    // The last button ends what the cell holds, and no cell scrolls past that: the button shows whole, its ring but for that side.
    expect(end, `${key} to ${name}: and after it`).toBeGreaterThanOrEqual(name === 'Archive' && further < 1 ? -0.5 : 3);
  }
});

test('a cell a text selection scrolled goes back to its start (#2681)', async ({ page }) => {
  await mountTable(page);
  await scrollTo(page, 800);
  await nextFrames(page);
  const amount = page.locator('#table-probe').getByText('$12,480.00');
  const cell = await amount.evaluateHandle((text) => {
    let cell = text.parentElement!;
    while (getComputedStyle(cell).overflowX !== 'hidden') cell = cell.parentElement!;
    cell.addEventListener('scroll', () => (cell.dataset.scrolled = 'yes'));
    return cell;
  });

  // The amount is wider than its cell: a person selects a part of it, and then more with the keyboard. The
  // cell holds no control, so no focus leaves it afterwards.
  const { x, y, height } = (await cell.boundingBox())!;
  await page.mouse.move(x + 13, y + height / 2);
  await page.mouse.down();
  await page.mouse.move(x + 34, y + height / 2, { steps: 4 });
  await page.mouse.up();
  for (let more = 0; more < 7; more++) await page.keyboard.press('Shift+ArrowRight');
  await expect.poll(() => cell.evaluate((box) => box.dataset.scrolled), { message: 'the browser follows the selection' }).toBe('yes');
  await expect.poll(() => cell.evaluate((box) => box.scrollLeft), { message: 'the cell shows its start' }).toBe(0);
});

test('the ring of a focused button and the handle of a column are drawn whole in a cell (#2681)', async ({ page }) => {
  await mountTable(page);
  await page.locator('#table-probe').getByRole('combobox').first().focus();
  await page.keyboard.press('Tab');
  const { focused, ring, room } = await page.evaluate(() => {
    const button = document.activeElement as HTMLElement;
    // The ring is in the shadows of the control's own box, each a spread around it.
    const spreads = [...getComputedStyle(button.firstElementChild!).boxShadow.matchAll(/0px 0px 0px (\d+)px/g)];
    let cut = button.parentElement!;
    while (cut.id !== 'table-probe' && getComputedStyle(cut).overflowX !== 'hidden') cut = cut.parentElement!;
    const [own, edge] = [button.getBoundingClientRect(), cut.getBoundingClientRect()];
    return {
      focused: button.textContent,
      ring: Math.max(0, ...spreads.map(([, spread]) => Number(spread))),
      room: Math.min(own.left - edge.left, edge.right - own.right, own.top - edge.top, edge.bottom - own.bottom),
    };
  });
  expect(focused).toBe('Pay');
  expect(ring, 'the button draws a ring').toBeGreaterThan(0);
  expect(room, 'the room between the button and where its cell cuts').toBeGreaterThanOrEqual(ring);

  const reached = await page.locator('#table-probe [role="separator"]').evaluateAll((handles) => handles.map((handle) => {
    const box = handle.getBoundingClientRect();
    return [box.left + 0.5, box.right - 0.5].every((x) => handle.contains(document.elementFromPoint(x, box.top + box.height / 2)));
  }));
  expect(reached, 'both edges of every handle take a press').toEqual([true, true, true]);
});

test('an amount wider than its column starts in it, and is cut at its end (#2681)', async ({ page }) => {
  await mountTable(page);
  const { start, whole, shown } = await page.locator('#table-probe').getByText('$12,480.00').evaluate((text) => {
    const range = document.createRange();
    range.selectNodeContents(text);
    const own = range.getBoundingClientRect();
    let [left, right] = [0, own.right];
    // Up to the row's grid: a cell is one too, of the one row that shares its least height (#3108).
    const isRow = (box: HTMLElement) => getComputedStyle(box).display === 'grid' && box.childElementCount > 1;
    for (let box = text as HTMLElement; !isRow(box); box = box.parentElement!) {
      const edge = box.getBoundingClientRect();
      if (getComputedStyle(box).overflowX !== 'visible') right = Math.min(right, edge.right);
      left = edge.left;
    }
    return { start: own.left - left, whole: own.right - left, shown: right - left };
  });
  expect(whole, 'the amount is wider than its column').toBeGreaterThan(48);
  expect({ start, shown }, 'its start stands where the cell\'s inset ends, and it shows up to the column\'s edge')
    .toEqual({ start: 12, shown: 48 });
});

test('a name of one line ends in an ellipsis where its cell\'s inset starts (#2681)', async ({ page }) => {
  await mountTable(page);
  const { look, room, wanted, past } = await page.locator('#table-probe').getByText(NAME).evaluate((text) => {
    let cell = text as HTMLElement;
    const isRow = (box: HTMLElement) => getComputedStyle(box).display === 'grid' && box.childElementCount > 1;
    while (!isRow(cell.parentElement!)) cell = cell.parentElement!;
    const { textOverflow, whiteSpace } = getComputedStyle(text);
    return {
      look: [textOverflow, whiteSpace], room: text.clientWidth, wanted: text.scrollWidth,
      past: Math.round(text.getBoundingClientRect().right - cell.getBoundingClientRect().right),
    };
  });
  expect(wanted, 'the name is wider than its cell').toBeGreaterThan(room);
  expect({ look, past }).toEqual({ look: ['ellipsis', 'pre'], past: -12 });
});

test('a panel opened in a table view that was scrolled across stays inside the window (#2681)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  await mounted(page, async () => {
    const load = (name: string) => import(`@equantic/runtime/${name}.js`);
    const { StatefulComponent, Text, SizeValue, Box, BoxStyle, Anchored } = (await import('@equantic/runtime')) as Record<string, any>;
    const [{ TableView }, { UniformTableSpans }, { Button }] = await Promise.all(['TableView', 'UniformTableSpans', 'Button'].map(load));
    class Probe extends StatefulComponent {
      open = false;
      build() {
        const panel = new Box(new BoxStyle({ width: SizeValue.fixed(400), height: SizeValue.fixed(60) }), new Text('The panel'));
        const toggle = new Button(new Text('Open'), 'secondary', 'small', () => this.setState(() => (this.open = !this.open)));
        const cell = (row: number, column: number) => row === 1 && column === 4
          ? new Anchored(toggle, panel, 'bottomStart', null, 4, this.open) : new Text(`${row}:${column}`);
        return new TableView(new UniformTableSpans(20, 60), new UniformTableSpans(40, 200), cell,
          { width: SizeValue.fixed(900), height: SizeValue.fixed(400) });
      }
    }
    const host = document.createElement('div');
    host.id = 'table-probe';
    host.style.cssText = 'position: fixed; left: 300px; top: 100px; width: 900px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
    // Ends in a task of its own, as `mountTable` does and for its reason.
    await new Promise((done) => setTimeout(done));
  });
  await nextFrames(page);
  // Scrolled by 100 the cells' layer is moved and nothing is built again: the pass that opens the panel writes the cells at
  // their new offset and only then takes the layer back.
  await page.mouse.move(600, 420);
  await page.mouse.wheel(100, 0);
  await nextFrames(page);
  await page.locator('#table-probe').getByRole('button', { name: 'Open' }).click();
  await nextFrames(page);
  const { x, width } = (await page.locator('#table-probe .eq-anchor-panel').boundingBox())!;
  expect([Math.round(x), Math.round(width)], 'it ends 8 inside a window 1280 wide').toEqual([872, 400]);
});
