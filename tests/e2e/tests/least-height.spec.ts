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
    const { StatefulComponent, SizeValue, Box, BoxStyle, BoxConstraints, EdgeInsets, Row, Column, Flexible, Pressable, ScrollView } =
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
      'inside a border': box({ minHeight: 60, borderWidth: 2 }, row()),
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
