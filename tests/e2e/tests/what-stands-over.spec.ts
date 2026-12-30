import { test, expect, type Page } from '@playwright/test';
import { hydration } from '../support/pages';

// Firefox too: which element a held pointer is over, past the copy that follows it and into a frame, is each engine's own (#2834).

/**
 * What takes a carried item, or files, in a page (#2834): what a press at the same point would reach. What only a browser
 * does is asked here: which elements it finds under the pointer, the copy that follows it and a layout's empty boxes left
 * out, and which one it sends a file to. The tree is mounted by the runtime the page is served with, in the dashboard's page,
 * over the boxes `dom/what-stands-over.spec.ts` gives jsdom.
 */
type Holder = 'zone' | 'list' | 'files';
type Over =
  | 'nothing' | 'a box' | 'words' | 'a box that draws nothing' | 'a button that draws nothing' | 'an anchored panel' | 'a holder of another group'
  | 'an opaque listener' | 'its own box' | 'its own panel' | 'its own fixed header' | 'its own fixed header, empty at its end';

async function mount(page: Page, holder: Holder, over: Over): Promise<void> {
  await page.goto('/');
  await hydration(page);
  await page.evaluate(async ([kind, on]) => {
    const parts = ['@equantic/runtime', ...['zone-nodes', 'sortable-nodes', 'listener-node'].map((name) => `@equantic/runtime/${name}.js`)];
    const v = Object.assign({}, ...(await Promise.all(parts.map((part) => import(part))))) as Record<string, any>;
    const heard: string[] = ((window as any).heard = []);
    const empty = (width: number, height: number) => new v.Box(new v.BoxStyle({ width, height }));
    const filled = (width: number, height: number) => new v.Box(new v.BoxStyle({ width, height, background: v.getPhotonTheme().surface }));
    const panel = () => new v.Anchored(empty(200, 1), filled(200, 100), 'bottomStart', null, 0, true);
    const holding = (child: unknown, id: string, group: string) => {
      const took = (drop: any) => void heard.push(`${id} took ${Array.isArray(drop) ? drop[0].name : drop.item}`);
      const onHovered = (drop: unknown) => void heard.push(drop === null ? `${id} left` : `${id} hovered`);
      if (kind === 'zone') return new v.DropZone(child, id, took, null, { group, onHovered });
      if (kind === 'list') return Object.assign(new v.Sortable(child, id, took), { group, onHovered });
      return Object.assign(new v.DropTarget(child, took), { onDragOverChanged: (is: boolean) => void heard.push(`${id} ${is ? 'hovered' : 'left'}`) });
    };
    const overs: Record<string, () => unknown> = {
      'a box': () => filled(200, 100),
      words: () => new v.Box(new v.BoxStyle({ width: 200, height: 100, padding: v.EdgeInsets.symmetric(60, 40) }), new v.Text('Out of office')),
      'a box that draws nothing': () => empty(200, 100),
      'a button that draws nothing': () => new v.Pressable(empty(200, 100), () => undefined),
      'an anchored panel': panel,
      'a holder of another group': () => holding(filled(200, 100), 'other', 'else'),
      'an opaque listener': () => Object.assign(new v.Listener(empty(200, 100)), { behavior: 'opaque' }),
      'its own box': () => filled(200, 100),
      'its own listener': () => new v.Listener(filled(200, 100)),
      'its own panel': panel,
    };
    const lower = (node: unknown) => new v.Positioned(node, 200, null, null, 100);
    const headed = on.startsWith('its own fixed header');
    // Drawn as far as the holder's own box, and empty from there on, over a second holder.
    const open = on.endsWith('empty at its end');
    class Page extends v.StatefulComponent {
      build() {
        const held = new v.Stack('topStart', { width: 400, height: 400 });
        // A control, as every card that opens is: what it draws answers a pointer again under an element that does not.
        const card = new v.Pressable(filled(100, 48), () => undefined);
        const item = kind === 'zone' ? new v.DragItem(card, 'dentist') : kind === 'list' ? new v.SortableItem(card, 'dentist') : card;
        held.add(new v.Positioned(item, headed ? 80 : 0, null, null, 0));
        // A box that paints nothing and holds something is found under the pointer in a browser, wherever it holds nothing.
        const end = new v.Box(new v.BoxStyle({ width: 580, height: 40 }), empty(10, 10));
        const bar = open ? new v.Row().with(filled(700, 40)).with(end) : filled(1280, 40);
        if (headed) held.add(Object.assign(new v.Pinned(bar), { float: true }));
        else if (on.startsWith('its own')) held.add(lower(overs[on]()));
        // The holder and a card after it in a line, from the window's top, where the header lies over both.
        const all = headed ? new v.Row() : new v.Stack('topStart', { width: 400, height: 400 });
        all.add(holding(held, 'page', 'week'));
        // As tall as the holder, since a row centres what it holds: what is under the header there is the card.
        if (headed) all.add(open ? holding(filled(200, 400), 'beside', 'week') : filled(200, 400));
        if (overs[on] && !on.startsWith('its own')) all.add(lower(overs[on]()));
        return all;
      }
    }
    const host = document.createElement('div');
    host.id = 'probe';
    host.style.cssText = 'position: fixed; left: 300px; top: 80px; width: 400px; height: 400px; z-index: 1200; background: white;';
    if (headed) Object.assign(host.style, { top: '0', width: '700px' });
    document.body.appendChild(host);
    new Page().mount(host);
  }, [holder, over]);
}

const heard = (page: Page) => page.evaluate(() => (window as any).heard as string[]);

/** Picks the item up by a point of it and takes it to another, both of the page, in steps. */
async function lift(page: Page, x: number, y: number, steps = 5): Promise<void> {
  await page.mouse.move(310, 90);
  await page.mouse.down();
  await page.mouse.move(320, 100, { steps: 3 });
  await page.mouse.move(300 + x, 80 + y, { steps });
}

/** Carries the item, or a file, to a point of the page and lets it go there. */
async function carry(page: Page, holder: Holder, x: number, y: number): Promise<void> {
  if (holder !== 'files') {
    await lift(page, x, y);
    // The copy leans as it travels, away from the pointer, and is under it again once the pointer rests.
    await page.waitForTimeout(400);
    await page.mouse.move(301 + x, 80 + y);
    await page.mouse.up();
    return;
  }
  // A page may not start a drag of files: the events the browser sends are sent where it would, at the element in front.
  await page.evaluate(([left, top]) => {
    const at = document.elementFromPoint(left, top)!;
    const dataTransfer = new DataTransfer();
    dataTransfer.items.add(new File(['x'], 'dentist'));
    for (const type of ['dragenter', 'dragover', 'drop'])
      at.dispatchEvent(new DragEvent(type, { bubbles: true, cancelable: true, clientX: left, clientY: top, dataTransfer }));
  }, [300 + x, 80 + y]);
}

for (const holder of ['zone', 'list', 'files'] as Holder[]) {
  // A target for files has no group and hears its own panel, which the page's tree holds: it is the browser's own event.
  const covering: Over[] = ['a box', 'words', 'a button that draws nothing', 'an anchored panel', 'an opaque listener'];
  if (holder !== 'files') covering.push('a holder of another group', 'its own panel');

  for (const over of covering)
    test(`${over} standing over it keeps the drop from it (${holder})`, async ({ page }) => {
      await mount(page, holder, over);

      await carry(page, holder, 200, 250);

      const said = await heard(page);
      expect(said.filter((word) => word.startsWith('page took'))).toEqual([]);
      if (holder !== 'files') expect(said[said.length - 1]).toBe('page left');
    });

  const through: Over[] = ['nothing', 'a box that draws nothing', 'its own box', 'its own listener'];
  for (const over of through)
    test(`${over} keeps nothing from it (${holder})`, async ({ page }) => {
      await mount(page, holder, over);

      await carry(page, holder, 200, 250);

      expect(await heard(page)).toContain('page took dentist');
    });

  // The header is fixed to the window's top, and reaches past the holder's box, over a card written after it.
  for (const [where, y, takes] of [['its own fixed header takes the drop for it', 20, true], ['the card under its own fixed header does not', 70, false]] as const)
    test(`${where} (${holder})`, async ({ page }) => {
      await mount(page, holder, 'its own fixed header');

      await carry(page, holder, 450, y - 80);

      expect((await heard(page)).filter((word) => word.startsWith('page took'))).toEqual(takes ? ['page took dentist'] : []);
    });
}

// Files are the browser's own event, which goes to whatever box it finds there, painted or not.
for (const holder of ['zone', 'list'] as Holder[])
  for (const [part, x, taker] of [['the drawn part', 350, 'page'], ['the empty end', 450, 'beside']] as const)
    test(`${part} of its own fixed header gives the drop to what a press there would reach (${holder})`, async ({ page }) => {
      await mount(page, holder, 'its own fixed header, empty at its end');

      await carry(page, holder, x, -60);

      expect((await heard(page)).filter((word) => word.includes('took'))).toEqual([`${taker} took dentist`]);
    });

type Scene = 'two columns' | 'a tooltip' | 'a frame' | 'a tray' | 'a tray under a veil' | 'a dialog of its own' | 'a header over it'
  | 'a column in a page that scrolls' | 'a header over a page with its tray' | 'notes beside it' | 'a day of one column' | 'a tray that empties';

/**
 * A page where what is in the way opens, embeds a document or stays while the week scrolls: a week that takes the item (`week`), and the item
 * in it, in a tray an open panel lists, or beside it.
 */
async function scene(page: Page, kind: Scene): Promise<void> {
  await page.goto('/');
  await hydration(page);
  await page.evaluate(async (on) => {
    const parts = ['@equantic/runtime', ...['zone-nodes', 'sortable-nodes', 'Tooltip', 'web-frame-node'].map((name) => `@equantic/runtime/${name}.js`)];
    const loaded = await Promise.all(parts.map((part) => import(part).catch(() => ({}))));
    const v = Object.assign({}, ...loaded) as Record<string, any>;
    const heard: string[] = ((window as any).heard = []);
    const theme = v.getPhotonTheme();
    const filled = (width: number, height: number) => new v.Box(new v.BoxStyle({ width, height, background: theme.surface }));
    const empty = (width: number, height: number) => new v.Box(new v.BoxStyle({ width, height }));
    const at = (node: unknown, top: number, start: number) => new v.Positioned(node, top, null, null, start);
    const stack = (width: number, height: number, ...layers: unknown[]) => {
      const held = new v.Stack('topStart', { width, height });
      layers.forEach((layer) => held.add(layer));
      return held;
    };
    const zone = (id: string, child: unknown) =>
      new v.DropZone(child, id, (drop: any) => void heard.push(`${id} took ${drop.item}`), null, {
        group: 'week',
        onHovered: (drop: unknown) => void heard.push(drop === null ? `${id} left` : `${id} hovered`),
      });
    const card = () => new v.Pressable(filled(100, 48), () => undefined);
    const item = () => new v.DragItem(card(), 'dentist');
    class Page extends v.StatefulComponent {
      moved = false;
      build() {
        if (on === 'a tray that empties') {
          // An app that moves the item while it is carried: the tray had only that one, and says so in the element it had.
          const tray = this.moved ? new v.Column(8, { width: 100 }).with(new v.Text('Nothing to schedule')) : zone('tray', new v.Column(8, { width: 100 }).with(item()));
          const week = zone('week', empty(200, 400));
          const hovered = week.onHovered;
          week.onHovered = (drop: unknown) => {
            hovered(drop);
            if (drop !== null) this.setState(() => (this.moved = true));
          };
          return stack(400, 400, at(tray, 0, 0), at(week, 0, 200));
        }
        if (on === 'two columns') {
          // As a board is written: a column of cards, and an empty one, neither painted.
          const list = (id: string, child: unknown) => Object.assign(new v.Sortable(child, id, (drop: any) => void heard.push(`${id} took ${drop.item}`)), { group: 'week' });
          const column = (...cards: unknown[]) => cards.reduce((all: any, one) => all.with(one), new v.Column(20, { width: 150, height: 400 }));
          return stack(400, 400, at(list('todo', column(new v.SortableItem(card(), 'a'), new v.SortableItem(card(), 'b'))), 0, 0), at(list('done', column()), 0, 200));
        }
        if (on === 'a tooltip')
          return zone('week', stack(400, 400, at(new v.Tooltip(item(), new v.Text('The dentist, at ten')), 340, 0), at(new v.Tooltip(card(), new v.Text('The gym, at noon')), 200, 0)));
        if (on === 'a frame') {
          const frame = new v.WebFrame('about:blank', 'A map', { width: 200, height: 400 });
          return stack(400, 400, at(zone('tray', stack(100, 400, at(item(), 0, 0))), 0, 0), at(frame, 0, 150));
        }
        if (on === 'a tray' || on === 'a tray under a veil') {
          const tray = new v.Anchored(empty(100, 1), zone('tray', stack(100, 100, at(item(), 0, 0))), 'bottomStart', null, 0, true, () => void heard.push('tray closed'));
          if (on === 'a tray under a veil') tray.scrimStyle = new v.BoxStyle({ background: theme.surface });
          return stack(400, 400, at(zone('week', empty(200, 400)), 0, 200), at(tray, 0, 0));
        }
        if (on === 'a dialog of its own') {
          const dialog = new v.Overlay(stack(400, 400, at(filled(200, 100), 200, 100)), false);
          return zone('week', stack(400, 400, at(item(), 0, 0), at(dialog, 0, 0)));
        }
        const scrolling = (width: number, height: number, child: unknown) => new v.ScrollView(child, 'vertical', { height, width });
        if (on === 'a column in a page that scrolls') {
          const column = scrolling(160, 300, zone('tray', stack(160, 1200, at(item(), 0, 0))));
          return scrolling(400, 400, stack(400, 700, at(column, 376, 20)));
        }
        if (on === 'a header over a page with its tray') {
          const tray = scrolling(100, 200, zone('tray', stack(100, 1200, at(item(), 0, 0))));
          const held = scrolling(400, 400, stack(400, 2000, at(tray, 800, 0), at(zone('week', empty(280, 2000)), 0, 120)));
          return stack(400, 400, at(held, 0, 0), at(filled(280, 48), 0, 120), at(filled(280, 48), 352, 120));
        }
        if (on === 'notes beside it')
          return stack(400, 400, at(zone('week', stack(100, 400, at(item(), 0, 0))), 0, 0), at(scrolling(200, 300, filled(200, 1200)), 0, 150));
        if (on === 'a day of one column') {
          // An event as a week draws it: its day but for a gutter of 2 at each side.
          const event = new v.DragItem(new v.Pressable(filled(96, 48), () => undefined), 'dentist');
          return stack(400, 400, at(Object.assign(zone('week', stack(100, 400, at(event, 0, 2))), { step: new v.Size(0, 24) }), 0, 0));
        }
        const week = new v.ScrollView(stack(280, 2000, at(zone('week', empty(280, 2000)), 0, 0)), 'vertical', { height: 400, width: 280 });
        return stack(400, 400, at(zone('tray', stack(100, 400, at(item(), 0, 0))), 0, 0), at(week, 0, 120), at(filled(280, 48), 0, 120));
      }
    }
    const host = document.createElement('div');
    host.id = 'probe';
    host.style.cssText = 'position: fixed; left: 300px; top: 80px; width: 400px; height: 400px; z-index: 1200; background: white;';
    document.body.appendChild(host);
    new Page().mount(host);
  }, kind);
}

const said = async (page: Page, zone: string) => (await heard(page)).filter((word) => word.startsWith(zone));

test('is taken by a list that draws nothing, below its cards or with none, which takes the pointer for that alone', async ({ page }) => {
  await scene(page, 'two columns');
  const takes = () => page.locator('#probe [data-eq-sort-id="done"]').evaluate((list) => getComputedStyle(list).pointerEvents);
  expect(await takes()).toBe('none');

  await carry(page, 'list', 250, 300);
  await carry(page, 'list', 50, 300);
  expect(await heard(page)).toEqual(['done took a', 'todo took a']);
  expect(await takes()).toBe('none');
});

test('is not kept from it by the tooltip of the item, nor by those it passes over', async ({ page }) => {
  await scene(page, 'a tooltip');
  // The pointer rests on the card before it is picked up, as a person's does, and its tooltip opens above it.
  await page.mouse.move(350, 444);
  const own = page.locator('#probe .eq-anchor-panel').first();
  await expect(own).toBeVisible();
  await expect.poll(() => own.evaluate((panel) => getComputedStyle(panel).opacity)).toBe('1');
  const at = (await own.boundingBox())!;

  // Straight to where its own tooltip stands, sooner than one takes to fade out.
  await page.mouse.down();
  await page.mouse.move(350, 434);
  await page.mouse.move(at.x + at.width / 2, at.y + at.height / 2);
  expect(await said(page, 'week')).not.toContain('week left');

  // And up over the other card, whose own stays closed, at a hand's pace: a tooltip takes a moment to open.
  for (let y = Math.round(at.y); y >= 210; y -= 5) {
    await page.mouse.move(350, y);
    await page.waitForTimeout(12);
  }
  expect(await said(page, 'week')).not.toContain('week left');
  await page.mouse.up();

  expect(await said(page, 'week took')).toEqual(['week took dentist']);
});

test('is carried on and let go over a frame, whose page would take the pointer', async ({ page }) => {
  await scene(page, 'a frame');

  await lift(page, 250, 200, 25);
  const copy = page.locator('body > [inert][aria-hidden="true"]');
  await expect.poll(async () => (await copy.boundingBox())?.x, { message: 'the copy is over the frame' }).toBeGreaterThan(480);
  const cursor = await page.evaluate(() => getComputedStyle([...document.querySelectorAll(':hover')].pop()!).cursor);
  expect(cursor, 'the pointer is the hand that carries').toBe('grabbing');
  await page.mouse.up();

  await expect(copy).toHaveCount(0);
  await page.mouse.move(340, 300);
  expect((await heard(page)).pop()).toBe('tray left');
});

test('is taken out of an open tray, onto the week in plain sight', async ({ page }) => {
  await scene(page, 'a tray');
  await carry(page, 'zone', 300, 250);
  expect(await said(page, 'week took')).toEqual(['week took dentist']);
});

test('stays in an open tray that covers the week with a veil', async ({ page }) => {
  await scene(page, 'a tray under a veil');
  await carry(page, 'zone', 300, 250);
  expect(await said(page, 'week')).toEqual([]);
  expect((await heard(page)).pop(), 'it was carried, and put down where nothing takes it').toBe('tray left');
});

test('is kept from the week by a dialog the week itself declares', async ({ page }) => {
  await scene(page, 'a dialog of its own');
  // The dialog covers the window: its box is at 200 down and 100 across of it.
  await lift(page, -100, 200);
  await page.mouse.up();
  expect(await said(page, 'week took')).toEqual([]);
});

test('scrolls the week back under the header drawn over its top', async ({ page }) => {
  await scene(page, 'a header over it');
  const scrolled = () => page.evaluate(() => [...document.querySelectorAll('#probe *')].reduce((most, one) => Math.max(most, one.scrollTop), 0));
  await page.evaluate(() => [...document.querySelectorAll('#probe *')].forEach((one) => (one.scrollTop = 800)));
  expect(await scrolled()).toBe(800);

  await lift(page, 200, 20);
  await expect.poll(scrolled).toBeLessThan(600);
  await page.mouse.up();
  expect(await said(page, 'week took')).toEqual([]);
});

/** How far everything in the scene is scrolled, the outermost first. */
const scrolls = (page: Page) =>
  page.evaluate(() => [...document.querySelectorAll('#probe *')].filter((one) => one.scrollHeight > one.clientHeight && getComputedStyle(one).overflowY === 'auto').map((one) => Math.round(one.scrollTop)));

test('scrolls the column it came from on, past the edge of it, where the page around it is at its end', async ({ page }) => {
  await scene(page, 'a column in a page that scrolls');
  await page.evaluate(() => [...document.querySelectorAll('#probe *')].forEach((one) => (one.scrollTop = one.contains(document.querySelector('#probe [data-eq-zone-item]')) && one.clientHeight === 400 ? 300 : 0)));
  expect(await scrolls(page)).toEqual([300, 0]);

  // The column stands 76 down now, and its foot 24 above the page's.
  await page.mouse.move(330, 170);
  await page.mouse.down();
  await page.mouse.move(340, 180, { steps: 3 });
  await page.mouse.move(340, 470, { steps: 5 });
  await expect.poll(async () => (await scrolls(page))[1]).toBeGreaterThan(300);
  expect((await scrolls(page))[0]).toBe(300);
  await page.mouse.up();
});

for (const [bar, y, way] of [['a header', 20, -1], ['a bar', 380, 1]] as const)
  test(`scrolls the page the week lies in under ${bar} drawn over it, and not the tray the item came from`, async ({ page }) => {
    await scene(page, 'a header over a page with its tray');
    await page.evaluate(() => [...document.querySelectorAll('#probe *')].forEach((one) => (one.scrollTop = one.clientHeight === 400 ? 800 : 0)));
    expect(await scrolls(page)).toEqual([800, 0]);

    await lift(page, 200, y);
    await expect.poll(async () => ((await scrolls(page))[0] - 800) * way).toBeGreaterThan(200);
    expect((await scrolls(page))[1], 'the tray').toBe(0);
    await page.mouse.up();
  });

test('is taken where the app has drawn something else in place of the tray it came from', async ({ page }) => {
  await scene(page, 'a tray that empties');
  await lift(page, 250, 100);
  await expect(page.locator('#probe').getByText('Nothing to schedule')).toBeVisible();
  await page.mouse.move(560, 200, { steps: 5 });
  expect(await said(page, 'week left'), 'it hovers the week all along').toEqual([]);
  await page.mouse.up();
  expect(await said(page, 'week took')).toEqual(['week took dentist']);
});

test('leaves notes that scroll where they are, which take nothing', async ({ page }) => {
  await scene(page, 'notes beside it');
  await lift(page, 250, 290);
  await page.waitForTimeout(500);
  expect(await scrolls(page)).toEqual([0]);
  await page.mouse.up();
});

test('is one place across a day it fills but for its gutter, however far across it goes', async ({ page }) => {
  await scene(page, 'a day of one column');
  await page.mouse.move(320, 90);
  await page.mouse.down();
  for (let x = 321; x <= 395; x++) await page.mouse.move(x, 90);
  const hovered = (await said(page, 'week hovered')).length;
  await page.mouse.up();
  // The gutter is 4 wide: the event settles against the end of its day, and stays there.
  expect(hovered).toBeGreaterThan(0);
  expect(hovered).toBeLessThanOrEqual(4);
});
