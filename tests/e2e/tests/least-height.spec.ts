import { expect, test } from '@playwright/test';
import { hydration, mounted, nextFrames, open } from '../support/pages';

// Firefox too: what a percentage is of, inside a box that states only a least or a greatest height, is each engine's own (#3108).

/**
 * A box states a least height, or a greatest one, and what fills it is as tall as the box, as it is on Photon (#3108), whose twin
 * of this is <c>ABoxsLeastHeightReachesWhatFillsItTests</c>. A browser reads neither as a height: `height: 100%` of it is no
 * height at all, so a list's row drew at its top, and a scroller two boxes down a capped one grew past it and scrolled nothing.
 *
 * jsdom lays nothing out, so this is the browser's own answer, of the runtime's own modules mounted in a page.
 */
interface Stood { box: number; child: string; drawn: string }

test('what fills a box is as tall as its least height, and no taller than its greatest (#3108)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  await mounted(page, async () => {
    const load = (name: string) => import(`@equantic/runtime/${name}.js`);
    const { StatefulComponent, SizeValue, Box, BoxStyle, BoxConstraints, Border, Color, ColorToken, EdgeInsets, Row, Column, Flexible, Pressable, ScrollView } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const { ConstrainedBox } = await load('ConstrainedBox');
    const { fill, fixed } = { fill: SizeValue.fill, fixed: SizeValue.fixed };
    const box = (style: object, child: unknown = null) => new Box(new BoxStyle(style), child);
    const drawn = (height: number) => box({ width: fixed(60), height: fixed(height) });
    const row = (height = 24, size: object = { width: fill, height: fill }) => {
      const line = new Row(0, 'start', 'center', false, null, null, size);
      line.add(drawn(height));
      return line;
    };
    const shared = (child: unknown) => {
      const column = new Column(0, 'start', 'stretch', false, null, null, { width: fill, height: fill });
      column.add(new Flexible(child));
      return column;
    };
    const cases: Record<string, unknown> = {
      'a row that fills': box({ minHeight: 60 }, row()),
      'inside a padding': box({ minHeight: 60, padding: EdgeInsets.all(8) }, row()),
      'inside a border': box({ minHeight: 60, border: new Border(2, new ColorToken(Color.black, Color.black)) }, row()),
      'a box that fills, and a row that fills it': box({ minHeight: 60 }, box({ height: fill }, row())),
      'a box that fills what states no height': box({ height: fill, minHeight: 60 }, row()),
      'a ConstrainedBox': new ConstrainedBox(new BoxConstraints(0, Infinity, 60), row()),
      'under a cap': box({ minHeight: 60, maxHeight: 100 }, row()),
      'taller than the least height': box({ minHeight: 60 }, row(90)),
      'a row that hugs': box({ minHeight: 60 }, row(24, { width: fill })),
      'a pressable as wide as what it holds': box({ minHeight: 60 }, new Pressable(box({ width: fixed(60), height: fill }, row()), () => {}, 'Press')),
      'a scroller in a capped box': box({ maxHeight: 100 }, new ScrollView(drawn(300))),
      'a scroller in a box that fills a capped one': box({ maxHeight: 100 }, box({ height: fill }, new ScrollView(drawn(300)))),
      'the share of a column that fills': box({ minHeight: 60 }, shared(row())),
      'a scroller in the share of a column that fills a capped box': box({ maxHeight: 100 }, shared(new ScrollView(drawn(300)))),
    };
    class Probe extends StatefulComponent {
      build() {
        const column = new Column(0, 'start', 'stretch', false, null, null, { width: fill });
        for (const child of Object.values(cases)) column.add(child);
        return column;
      }
    }
    const host = document.createElement('div');
    host.id = 'least-probe';
    host.dataset.cases = JSON.stringify(Object.keys(cases));
    host.style.cssText = 'position: fixed; left: 0; top: 0; width: 240px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  });
  await nextFrames(page);

  const stood = await page.locator('#least-probe').evaluate((host) => {
    const names: string[] = JSON.parse(host.dataset.cases!);
    const boxes = [...host.firstElementChild!.children];
    // Where an element starts, across and down, and its size, from its box's own corner.
    const place = (element: Element, box: Element) => {
      const [own, outer] = [element.getBoundingClientRect(), box.getBoundingClientRect()];
      return [own.left - outer.left, own.top - outer.top, own.width, own.height].map((at) => Math.round(at) + 0).join(' ');
    };
    return Object.fromEntries(names.map((name, i) => {
      let last = boxes[i];
      while (last.firstElementChild) last = last.firstElementChild;
      return [name, { box: Math.round(boxes[i].getBoundingClientRect().height), child: place(boxes[i].firstElementChild!, boxes[i]), drawn: place(last, boxes[i]) }];
    }));
  });

  const middle: Stood = { box: 60, child: '0 0 240 60', drawn: '0 18 60 24' };
  expect(stood).toEqual({
    'a row that fills': middle,
    'inside a padding': { box: 60, child: '8 8 224 44', drawn: '8 18 60 24' },
    'inside a border': { box: 60, child: '2 2 236 56', drawn: '2 18 60 24' },
    'a box that fills, and a row that fills it': middle,
    'a box that fills what states no height': middle,
    'a ConstrainedBox': middle,
    'under a cap': middle,
    'taller than the least height': { box: 90, child: '0 0 240 90', drawn: '0 0 60 90' },
    // A child that asks for no height keeps its own, at the box's top, as on Photon.
    'a row that hugs': { box: 60, child: '0 0 240 24', drawn: '0 0 60 24' },
    'a pressable as wide as what it holds': { box: 60, child: '0 0 60 60', drawn: '0 18 60 24' },
    'a scroller in a capped box': { box: 100, child: '0 0 240 100', drawn: '0 0 60 300' },
    'a scroller in a box that fills a capped one': { box: 100, child: '0 0 240 100', drawn: '0 0 60 300' },
    'the share of a column that fills': middle,
    'a scroller in the share of a column that fills a capped box': { box: 100, child: '0 0 240 100', drawn: '0 0 60 300' },
  });
});

/**
 * Draws boxes around an adaptive node twice in the page. A page is sent with every arm, each behind its media gate, and holds the
 * one its window shows once it has hydrated: `lowerVisualNode` holds every arm, as the page is sent, and a mounted component one.
 */
async function drawBothWays(what: 'sizes' | 'a layer'): Promise<void> {
  const load = (name: string) => import(`@equantic/runtime/${name}.js`);
  const { StatefulComponent, SizeValue, EdgeInsets, Box, BoxStyle, Row, Column, Link, Pressable, ScrollView, AdaptiveNode, lowerVisualNode, ambientLoweringContext } =
    (await import('@equantic/runtime')) as Record<string, any>;
  const { Overlay } = await load('overlay-nodes');
  const { fill, fixed } = { fill: SizeValue.fill, fixed: SizeValue.fixed };
  const box = (style: object, child: unknown = null) => new Box(new BoxStyle(style), child);
  const drawn = (height: number) => box({ width: fixed(60), height: fixed(height) });
  const row = (size: object) => {
    const line = new Row(0, 'start', 'center', false, null, null, size);
    line.add(drawn(24));
    return line;
  };
  const fills = () => row({ width: fill, height: fill });
  const cut = (height: number, own: object = {}) => box({ clip: true, ...own }, drawn(height));
  const press = () => new Pressable(box({ width: fixed(60), height: fill }, fills()), () => {}, 'Press');
  const cases = () => {
    const column = new Column(0, 'start', 'stretch', false, null, null, { width: fill });
    const boxes = what === 'a layer' ? [box({ minHeight: 60 }, new AdaptiveNode(new Overlay(drawn(24)), fills()))] : [
      box({ minHeight: 60 }, new AdaptiveNode(fills(), row({ height: fill }), press())),
      box({ minHeight: 60 }, new AdaptiveNode(fills(), row({ width: fill }), box({}, drawn(24)))),
      box({ maxHeight: 100 }, new AdaptiveNode(new ScrollView(drawn(300)), cut(300), row({ width: fill }))),
      box({ maxHeight: 100 }, new AdaptiveNode(new Pressable(drawn(24), () => {}, 'Press'), box({ height: SizeValue.windowMinus(0) }, drawn(24)), fills())),
      box({ maxHeight: 100, padding: EdgeInsets.all(8) },
        new AdaptiveNode(cut(400, { maxHeight: fixed(300) }), cut(400, { maxHeight: fixed(50) }), fills())),
      box({ height: fixed(80) }, box({ height: fill, minHeight: 60 }, new AdaptiveNode(cut(300), new Link('/', drawn(24)), fills()))),
    ];
    for (const one of boxes) column.add(one);
    return column;
  };
  class Probe extends StatefulComponent {
    build() {
      return cases();
    }
  }
  interface Lowered { tag: string; attributes: Record<string, string | undefined>; children: Lowered[] }
  const element = (node: Lowered): HTMLElement => {
    const made = document.createElement(node.tag);
    for (const [name, value] of Object.entries(node.attributes)) if (value !== undefined) made.setAttribute(name, value);
    made.append(...node.children.map(element));
    return made;
  };
  document.querySelectorAll('[data-arms]').forEach((host) => host.remove());
  for (const how of ['as it is sent', 'hydrated']) {
    const host = document.createElement('div');
    host.dataset.arms = how;
    host.style.cssText = 'position: fixed; left: 0; top: 0; width: 240px; z-index: 9; background: white;';
    document.body.appendChild(host);
    if (how === 'hydrated') new Probe().mount(host);
    else host.append(element(lowerVisualNode(cases(), ambientLoweringContext())));
  }
}

/** The box is the same box in both, so an arm draws the same in both. */
test('each arm of an adaptive node is the size it would be alone, in the page as it is sent and once it hydrates (#3108)', async ({ page }) => {
  const middle: Stood = { box: 60, child: '0 0 240 60', drawn: '0 18 60 24' };
  const top: Stood = { box: 60, child: '0 0 240 24', drawn: '0 0 60 24' };
  const capped: Stood = { box: 100, child: '0 0 240 100', drawn: '0 0 60 300' };
  const hugged: Stood = { box: 24, child: '0 0 240 24', drawn: '0 0 60 24' };
  const names = ['widths', 'heights', 'under a cap', "a button, and the window's height, under a cap", 'a cap under a cap', 'in a box that fills'];
  const arms: [number, Stood[]][] = [
    [500, [middle, middle, capped, hugged, { box: 100, child: '8 8 224 84', drawn: '8 8 60 400' }, { box: 80, child: '0 0 240 300', drawn: '0 0 60 300' }]],
    [700, [middle, top, capped, { ...capped, drawn: '0 0 60 24' }, { box: 66, child: '8 8 224 50', drawn: '8 8 60 400' }, { box: 80, child: '0 0 240 24', drawn: '0 0 60 24' }]],
    [1000, [{ ...middle, child: '0 0 60 60' }, top, hugged, hugged, { box: 40, child: '8 8 224 24', drawn: '8 8 60 24' }, { box: 80, child: '0 0 240 80', drawn: '0 28 60 24' }]],
  ];
  await open(page, '/');
  await hydration(page);
  for (const [window, stood] of arms) {
    await page.setViewportSize({ width: window, height: 800 });
    await mounted(page, drawBothWays, 'sizes');
    await nextFrames(page);

    for (const [how, gates] of [['as it is sent', 3 * names.length], ['hydrated', 0]] as const) {
      const host = page.locator(`[data-arms="${how}"]`);
      expect(await host.locator('[class*="eq-vc"], [class*="eq-vm"], [class*="eq-vx"]').count(), `${how}: the arms it holds behind a gate`).toBe(gates);
      expect(await host.evaluate((host, names) => Object.fromEntries([...host.firstElementChild!.children].map((outermost, i) => {
        // The box that fills is measured inside the one that gives it a height.
        const box = names[i] === 'in a box that fills' ? outermost.firstElementChild! : outermost;
        // What draws a box: a gate that is closed draws none, and neither does what is `display: contents`.
        const inside = [...box.querySelectorAll('*')].filter((inner) => inner.getClientRects().length > 0);
        const outer = box.getBoundingClientRect();
        const place = (inner: Element) => {
          const own = inner.getBoundingClientRect();
          return [own.left - outer.left, own.top - outer.top, own.width, own.height].map((at) => Math.round(at) + 0).join(' ');
        };
        return [names[i], { box: Math.round(outer.height), child: place(inside[0]), drawn: place(inside[inside.length - 1]) }];
      })), names), `${how}, in a window of ${window}`).toEqual(Object.fromEntries(stood.map((one, i) => [names[i], one])));
    }
  }
});

test('a layer that is an arm covers the window, in the page as it is sent and once it hydrates (#3108)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  await page.setViewportSize({ width: 500, height: 800 });
  await mounted(page, drawBothWays, 'a layer');
  await nextFrames(page);
  for (const how of ['as it is sent', 'hydrated']) {
    const layer = page.locator(`[data-arms="${how}"] .eq-overlay`);
    expect(await layer.evaluate((layer) => {
      const { left, top, width, height } = layer.getBoundingClientRect();
      return [left, top, width, height].map(Math.round).join(' ');
    }), how).toBe('0 0 500 800');
  }
});

test("a list's rows and a table's draw in their middle (#3108)", async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  await mounted(page, async () => {
    const load = (name: string) => import(`@equantic/runtime/${name}.js`);
    const { StatefulComponent, SizeValue, Box, BoxStyle, Column, Text } = (await import('@equantic/runtime')) as Record<string, any>;
    const [{ List }, { ListItem }, { Table }, { Avatar }, { Switch }] = await Promise.all(['List', 'ListItem', 'Table', 'Avatar', 'Switch'].map(load));
    const text = (words: string) => new Text(words);
    const press = () => {};
    class Probe extends StatefulComponent {
      build() {
        const column = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        column.add(new List([
          new ListItem(text('One line')),
          new ListItem(text('Pressed'), null, press),
          new ListItem(text('Two lines'), text('And its second')),
          new ListItem(text('Three lines'), text('A sentence of context that needs more than the one line it has here'), null, null, null, null, 24, 2),
          new ListItem(text('Between two'), null, null, null, new Avatar(text('AB'), 'large'), new Switch(true, press)),
        ]));
        const tall = new Box(new BoxStyle({ width: SizeValue.fixed(20), height: SizeValue.fixed(80) }));
        column.add(new Table(['Name', 'Size'], [['a', '1'], ['b', '2']]));
        column.add(new Table(['Name', 'Size'], [['a', '1']], null, (_row: number, at: number) => (at === 0 ? tall : text('1'))));
        return column;
      }
    }
    const host = document.createElement('div');
    host.id = 'rows-probe';
    host.style.cssText = 'position: fixed; left: 0; top: 0; width: 320px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  });
  await nextFrames(page);

  /** Each row that states a least height: how tall it is, and how much more is over what it draws than under it. */
  const rows = await page.locator('#rows-probe').evaluate((host) =>
    [...host.querySelectorAll<HTMLElement>('div')].filter((box) => parseFloat(getComputedStyle(box).minHeight) >= 40).map((box) => {
      const outer = box.getBoundingClientRect();
      const drawn = [...box.querySelectorAll('*')].filter((inner) => !inner.firstElementChild).map((leaf) => leaf.getBoundingClientRect())
        .filter((leaf) => leaf.height > 0);
      const over = Math.min(...drawn.map((leaf) => leaf.top)) - outer.top;
      const under = outer.bottom - Math.max(...drawn.map((leaf) => leaf.bottom));
      return { height: Math.round(outer.height), off: Math.abs(over - under) > 1 ? `${over} over, ${under} under` : 'in the middle' };
    }));

  // The last row is as tall as its tallest cell, 80, and its padding.
  expect(rows).toEqual([52, 52, 68, 88, 56, 44, 44, 96].map((height) => ({ height, off: 'in the middle' })));
});

test("a table's cell shorter than its row stands in the row's middle (#3172)", async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  await mounted(page, async () => {
    const { StatefulComponent, SizeValue, Box, BoxStyle, Column, Text } = (await import('@equantic/runtime')) as Record<string, any>;
    const [{ Table }, { Button }] = await Promise.all(['Table', 'Button'].map((name) => import(`@equantic/runtime/${name}.js`)));
    const tall = (height: number) => new Box(new BoxStyle({ width: SizeValue.fixed(20), height: SizeValue.fixed(height) }));
    class Probe extends StatefulComponent {
      build() {
        const cells = [tall(80), new Text('Ana'), new Button(new Text('Pay'), 'primary', 'small', () => {})];
        const words = [new Text('A sentence that needs more than the one line its column has', null, null, 3), new Text('1'), new Text('2')];
        const column = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        column.add(new Table(['Photo', 'Name', 'Pay'], [['', '', '']],
          (at: number) => (at === 0 ? tall(40) : new Text('Name')), (_row: number, at: number) => cells[at]));
        column.add(new Table(['Note', 'Size', 'Kind'], [['', '', '']], null, (_row: number, at: number) => words[at]));
        return column;
      }
    }
    const host = document.createElement('div');
    host.id = 'cells-probe';
    host.style.cssText = 'position: fixed; left: 0; top: 0; width: 360px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  });
  await nextFrames(page);

  /** For each grid of cells, how tall it is and how far each cell's middle is from its own. */
  const grids = await page.locator('#cells-probe').evaluate((host) =>
    [...host.querySelectorAll('div')].filter((box) => getComputedStyle(box).display === 'grid' && box.childElementCount === 3).map((grid) => {
      const outer = grid.getBoundingClientRect();
      const middles = [...grid.children].map((cell) => {
        let last = cell;
        while (last.firstElementChild) last = last.firstElementChild;
        const { top, bottom } = last.getBoundingClientRect();
        return Math.abs((top + bottom) / 2 - (outer.top + outer.bottom) / 2) <= 1;
      });
      return { height: Math.round(outer.height), middles };
    }));

  const middles = [true, true, true];
  const [wrapped] = grids.splice(3, 1);
  expect(grids.map((grid) => grid.middles)).toEqual([middles, middles, middles]);
  expect(grids.slice(0, 2).map((grid) => grid.height)).toEqual([40, 80]);
  // A line beside words that take more than one of the headings' lines.
  expect(wrapped.middles).toEqual(middles);
  expect(wrapped.height).toBeGreaterThan(grids[2].height * 1.5);
});

test('what fills a cell is as tall as its row, and a grid taller than its rows shares the rest among them (#3172)', async ({ page }) => {
  await open(page, '/');
  await hydration(page);
  await mounted(page, async () => {
    const { StatefulComponent, SizeValue, Box, BoxStyle, Column, Grid, GridTrack, Row, Stack } =
      (await import('@equantic/runtime')) as Record<string, any>;
    const { Table } = (await import(`@equantic/runtime/${'Table'}.js`)) as Record<string, any>;
    const drawn = (height: unknown) => new Box(new BoxStyle({ width: SizeValue.fixed(20), height }));
    const px = (height: number) => drawn(SizeValue.fixed(height));
    class Probe extends StatefulComponent {
      build() {
        const layered = new Stack();
        layered.add(px(24));
        const cells = [px(80), drawn(SizeValue.fill), layered];
        const column = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        column.add(new Table(['Photo', 'State', 'Badge'], [['', '', '']],
          (at: number) => (at === 0 ? px(40) : drawn(SizeValue.fill)), (_row: number, at: number) => cells[at]));
        const tall = (cross: string, height: unknown) => {
          const grid = new Grid([GridTrack.flex()], 10, null, cross, { width: SizeValue.fixed(100), height });
          grid.add(px(24));
          grid.add(px(24));
          return grid;
        };
        for (const cross of ['stretch', 'center', 'end']) column.add(tall(cross, SizeValue.fixed(200)));
        const line = new Row(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill, height: SizeValue.fixed(200) });
        line.add(tall('center', SizeValue.hug));
        column.add(line);
        return column;
      }
    }
    const host = document.createElement('div');
    host.id = 'filled-probe';
    host.style.cssText = 'position: fixed; left: 0; top: 0; width: 360px; z-index: 9; background: white;';
    document.body.appendChild(host);
    new Probe().mount(host);
  });
  await nextFrames(page);

  /** For each grid but a stack, where what is 20 wide in it stands from its top, and how tall that is. */
  const grids = await page.locator('#filled-probe').evaluate((host) => {
    const draws = [...host.querySelectorAll<HTMLElement>('div')].filter((box) => !box.childElementCount && box.getBoundingClientRect().width === 20);
    const byGrid = new Map<Element, number[][]>();
    for (const box of draws) {
      let grid = box.parentElement!;
      while (getComputedStyle(grid).display !== 'grid' || grid.querySelector(':scope > .eq-layer')) grid = grid.parentElement!;
      const { top, height } = box.getBoundingClientRect();
      const from = [...(byGrid.get(grid) ?? []), [top - grid.getBoundingClientRect().top, height]];
      byGrid.set(grid, from);
    }
    return [...byGrid.values()];
  });

  expect(grids).toEqual([
    [[0, 40], [0, 40], [0, 40]],
    [[0, 80], [0, 80], [28, 24]],
    [[0, 24], [105, 24]],
    [[35.5, 24], [140.5, 24]],
    [[71, 24], [176, 24]],
    [[35.5, 24], [140.5, 24]],
  ]);
});
