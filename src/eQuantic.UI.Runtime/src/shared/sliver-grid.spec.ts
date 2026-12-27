/**
 * A grid is a sliver of a scroll view in the browser (#2066; C# twin: SliverGridTests): the transpiled `SliverGrid`,
 * its delegates and `SliverGridLayout`, mounted in the transpiled `CustomScrollView`, measured after the pass and
 * scrolled as the browser scrolls them. jsdom lays nothing out, so the scroll view's client size is the one thing
 * faked, and the scroll offset is the one a scroll event reads.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import { CustomScrollView } from './components/CustomScrollView';
import { SliverConstraints } from './components/SliverConstraints';
import { SliverContext } from './components/SliverContext';
import { SliverGrid } from './components/SliverGrid';
import { SliverGridDelegateWithFixedCrossAxisCount } from './components/SliverGridDelegateWithFixedCrossAxisCount';
import { SliverGridDelegateWithMaxCrossAxisExtent } from './components/SliverGridDelegateWithMaxCrossAxisExtent';
import { SliverGridLayout } from './components/SliverGridLayout';
import { SliverList } from './components/SliverList';
import { photonTheme } from './design-system.generated';
import { Space } from './value-types';
import { Box, BoxStyle, Directionality, Text } from './vocabulary';
import type { VisualNodeValue } from './nodes';

const context = new SliverContext(photonTheme as never);

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

/** The width the scroll view reports, set by each case before it mounts. */
let width = 400;

beforeEach(() => {
  document.body.innerHTML = '';
  width = 400;
  vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockImplementation(function (
    this: HTMLElement,
  ) {
    return this.hasAttribute('data-eq-scroll') ? 400 : 0;
  });
  vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockImplementation(function (
    this: HTMLElement,
  ) {
    return this.hasAttribute('data-eq-scroll') ? width : 0;
  });
  vi.stubGlobal(
    'ResizeObserver',
    class {
      observe(): void {}
      unobserve(): void {}
      disconnect(): void {}
    },
  );
});

afterEach(() => {
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

const tile = (grid: string, index: number) => new Text(`${grid} ${index}`, 'bodyM') as never;

const item = (list: string, index: number, height: number) =>
  new Box(new BoxStyle({ height }), new Text(`${list} ${index}`, 'bodyM')) as never;

async function mount(build: () => unknown): Promise<HTMLElement> {
  class Page extends StatefulComponent {
    build(): VisualNodeValue {
      return build() as VisualNodeValue;
    }
  }
  const container = document.createElement('div');
  document.body.appendChild(container);
  new Page().mount(container);
  // The pass measures the viewport after the write, and the windows build again against it.
  await nextFrame();
  await nextFrame();
  return container;
}

async function scrollTo(container: HTMLElement, offset: number): Promise<void> {
  const view = container.querySelector<HTMLElement>('[data-eq-scroll]')!;
  Object.defineProperty(view, 'scrollTop', { value: offset, configurable: true });
  view.dispatchEvent(new Event('scroll'));
  await nextFrame();
  await nextFrame();
}

/** The elements that hold only the words of a tile or an item of `name`, in document order. */
function leaves(container: HTMLElement, name: string): HTMLElement[] {
  return [...container.querySelectorAll<HTMLElement>('*')].filter(
    (element) => element.children.length === 0 && (element.textContent ?? '').startsWith(`${name} `),
  );
}

/** The tiles or items a sliver built, by its name, in document order. */
function built(container: HTMLElement, name: string): number[] {
  return leaves(container, name).map((element) => Number(element.textContent!.slice(name.length + 1)));
}

/** The element of the grid that holds the tiles of `name`: the parent of a tile's box. */
function gridOf(container: HTMLElement, name: string): HTMLElement {
  let element = leaves(container, name)[0];
  while (element && getComputedStyle(element).display !== 'grid') element = element.parentElement!;
  return element;
}

const range = (from: number, count: number) => Array.from({ length: count }, (_, i) => from + i);

/** How many equal flexible columns a template holds, written `1fr` or `minmax(0, 1fr)` (#2554), and none when a track of
 * any other kind stands among them. */
const flexibleColumns = (template: string): number =>
  /^(1fr|minmax\(0(px)?, 1fr\))( \1)*$/.test(template) ? template.split('1fr').length - 1 : 0;

/** A spacing as eqc hands it to a delegate: the conversion C# makes of the number. */
const dp = (points: number) => Space.fromFloat(points);

const maxExtent = () => new SliverGridDelegateWithMaxCrossAxisExtent(200, dp(10), dp(10));

describe('a SliverGrid in the browser', () => {
  it('builds the rows at its new end when it is made wider there', async () => {
    const resized: (() => void)[] = [];
    vi.stubGlobal(
      'ResizeObserver',
      class {
        constructor(callback: ResizeObserverCallback) {
          resized.push(() => callback([], this as unknown as ResizeObserver));
        }
        observe(): void {}
        unobserve(): void {}
        disconnect(): void {}
      },
    );
    width = 590;
    const container = await mount(
      () =>
        new CustomScrollView([
          new SliverGrid(600, new SliverGridDelegateWithMaxCrossAxisExtent(150, dp(10), dp(10), Math.fround(4 / 3)), (i) =>
            tile('Tile', i),
          ),
        ]),
    );
    // Four columns of 105 tall: 150 rows, 17240 points, and the farthest offset is 16840.
    await scrollTo(container, 16840);
    expect(built(container, 'Tile').slice(-1)).toEqual([599]);

    // Five columns of 96 tall: 12710 points, so the offset is past the end until the browser clamps it and says so,
    // which jsdom never does. The rows are those of the farthest offset there is, 12310: from 12060, row 113.
    width = 680;
    for (const deliver of resized) deliver();
    await nextFrame();
    expect(built(container, 'Tile')).toEqual(range(565, 35));
  });

  it('refuses a layout no grid can draw, saying what the delegate answered', () => {
    const answers = (count: number, stride: number) =>
      new SliverGrid(9, { getLayout: () => new SliverGridLayout(count, stride, stride, 100, 100) } as never, (i) => tile('Tile', i));
    const constraints = new SliverConstraints(0, 0, 400, 650, 400, 250, 150);

    expect(() => answers(0, 100).layout(constraints, context)).toThrow(/answered 0 columns/);
    expect(() => answers(2, 90).layout(constraints, context)).toThrow(/stride shorter than its tile/);
  });

  it('builds the whole rows the viewport and its cache reach', async () => {
    const container = await mount(
      () =>
        new CustomScrollView([
          new SliverGrid(1000, new SliverGridDelegateWithFixedCrossAxisCount(4, dp(0), dp(0), 1, 100), (i) => tile('Tile', i)),
        ]),
    );

    await scrollTo(container, 2000);

    // Rows 17 to 26 reach the cache's 1750 to 2650, as the C# side builds: tiles 68 to 107.
    expect(built(container, 'Tile')).toEqual(range(68, 40));
    const grid = gridOf(container, 'Tile');
    expect(
      flexibleColumns(grid.style.gridTemplateColumns || getComputedStyle(grid).getPropertyValue('grid-template-columns')),
    ).toBe(4);
  });

  it('draws four columns of the maximum in 630 points, and builds the rows in reach after a list', async () => {
    width = 630;
    const container = await mount(
      () =>
        new CustomScrollView([
          new SliverList(100, (i) => item('Item', i, 40), 40),
          new SliverGrid(200, maxExtent(), (i) => tile('Tile', i)),
        ]),
    );

    await scrollTo(container, 5600);

    expect(built(container, 'Item')).toEqual([]);
    expect(built(container, 'Tile')).toEqual(range(32, 28));
    const grid = gridOf(container, 'Tile');
    const style = getComputedStyle(grid);
    expect(flexibleColumns(style.getPropertyValue('grid-template-columns'))).toBe(4);
    expect(style.getPropertyValue('gap')).toBe('10px');
    // Each tile is 150 tall, the width of a column over the aspect ratio of 1.
    expect(getComputedStyle(grid.children[0] as HTMLElement).height).toBe('150px');
  });

  it('builds only the row the cache reaches when the grid starts below the view', async () => {
    width = 630;
    const container = await mount(
      () =>
        new CustomScrollView([
          new SliverList(10, (i) => item('Item', i, 50), 50),
          new SliverGrid(200, maxExtent(), (i) => tile('Tile', i)),
        ]),
    );

    expect(built(container, 'Tile')).toEqual([0, 1, 2, 3]);
  });

  it('builds nothing again for a scroll inside the window it built', async () => {
    let builds = 0;
    const container = await mount(
      () =>
        new CustomScrollView([
          new SliverGrid(1000, new SliverGridDelegateWithFixedCrossAxisCount(4, dp(0), dp(0), 1, 100), (i) => {
            builds++;
            return tile('Tile', i);
          }),
        ]),
    );
    await scrollTo(container, 2000);
    const before = builds;

    await scrollTo(container, 2010);

    expect(builds).toBe(before);
    // The counter is a real one: a scroll past a row's edge builds again.
    await scrollTo(container, 2200);
    expect(builds).toBeGreaterThan(before);
  });

  it('corrects the count the guess served once the width is reported', async () => {
    width = 630;
    const view = new CustomScrollView([new SliverGrid(200, maxExtent(), (i) => tile('Tile', i))]);
    // Before any viewport is reported: four columns of 192.5 against the guess of 800, rows 0 to 5.
    const served = view.build({ theme: photonTheme } as never) as unknown as { child: { children: unknown[] } };
    expect(served.child.children.length).toBeGreaterThan(0);

    const container = await mount(() => new CustomScrollView([new SliverGrid(200, maxExtent(), (i) => tile('Tile', i))]));

    expect(built(container, 'Tile')).toEqual(range(0, 20));
  });

  it('draws the first tile of a row at its reading start: the grid is the browser\'s, under the page\'s direction', async () => {
    const container = await mount(
      () =>
        new Directionality(
          'rightToLeft',
          new CustomScrollView([
            new SliverGrid(8, new SliverGridDelegateWithFixedCrossAxisCount(4, dp(0), dp(0), 1, 100), (i) => tile('Tile', i)),
          ]) as never,
        ),
    );

    // The tiles are in reading order in the grid, which a browser's grid lays from the inline start of the direction
    // its element inherits: the first tile on the right.
    const grid = gridOf(container, 'Tile');
    expect(built(container, 'Tile')).toEqual(range(0, 8));
    expect(grid.closest('[dir]')?.getAttribute('dir')).toBe('rtl');
  });
});

describe('the grid, transpiled', () => {
  /** Constraints at `offset` in a viewport of 400 with a cache of 250, `across` wide. */
  const across = (across: number, offset = 0) => new SliverConstraints(offset, 0, 400, 650, 400, 250, across);

  it.each([
    [630, 200, 10, 4, 150],
    [620, 200, 10, 3, 200],
    [150, 200, 10, 1, 150],
    [300.3, 100.1, 0, 3, Math.fround(100.1)],
    [1000, 180, 16, 6, Math.fround(Math.fround(1000 - 80) / 6)],
    [0, 200, 0, 1, 0],
  ])('counts at %d points, a maximum of %d and a spacing of %d, the columns C# counts', (w, m, s, columns, extent) => {
    const layout = new SliverGridDelegateWithMaxCrossAxisExtent(Math.fround(m), dp(0), dp(s)).getLayout(
      across(Math.fround(w)),
      context,
    );

    expect([layout.crossAxisCount, layout.childCrossAxisExtent]).toEqual([columns, extent]);
  });

  it('takes a main-axis extent over the aspect ratio', () => {
    const byRatio = new SliverGridDelegateWithFixedCrossAxisCount(3, dp(0), dp(12), Math.fround(0.75)).getLayout(across(600), context);
    const stated = new SliverGridDelegateWithFixedCrossAxisCount(3, dp(0), dp(12), Math.fround(0.75), 120).getLayout(
      across(600),
      context,
    );

    expect([byRatio.childCrossAxisExtent, byRatio.childMainAxisExtent]).toEqual([192, 256]);
    expect([stated.childCrossAxisExtent, stated.childMainAxisExtent]).toEqual([192, 120]);
  });

  it('answers its rows by arithmetic, and nothing with no width', () => {
    const grid = new SliverGrid(1000, new SliverGridDelegateWithFixedCrossAxisCount(4, dp(0), dp(0), 1, 100), (i) => tile('Tile', i));
    const window = grid.layout(across(400, 2000), context);
    const unmeasured = new SliverGrid(100, new SliverGridDelegateWithMaxCrossAxisExtent(200), (i) => tile('Tile', i)).layout(
      across(0),
      context,
    );

    expect([window.scrollExtent, window.firstBuilt, window.lastBuilt]).toEqual([25000, 68, 107]);
    expect(unmeasured.lastBuilt < unmeasured.firstBuilt).toBe(true);
  });

  it('refuses a delegate that cannot lay out, naming the argument', () => {
    expect(() => new SliverGridDelegateWithFixedCrossAxisCount(0)).toThrow(
      expect.objectContaining({ paramName: 'crossAxisCount' }),
    );
    expect(() => new SliverGridDelegateWithFixedCrossAxisCount(3, dp(0), dp(0), 0)).toThrow(
      expect.objectContaining({ paramName: 'childAspectRatio' }),
    );
  });
});
