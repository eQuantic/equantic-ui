/**
 * A scroll view composed of slivers in the browser (#2065; C# twin: CustomScrollViewTests): the transpiled
 * `CustomScrollView` and `SliverList`, mounted, measured after the pass and scrolled as the browser scrolls them.
 * jsdom lays nothing out, so the scroll view's client height is the one thing faked, and the scroll offset is the one
 * a scroll event reads.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import { CustomScrollView } from './components/CustomScrollView';
import { SliverList } from './components/SliverList';
import { Sliver } from './components/Sliver';
import { SliverConstraints } from './components/SliverConstraints';
import { SliverContext } from './components/SliverContext';
import { SliverGeometry } from './components/SliverGeometry';
import { SliverMainAxisGroup } from './components/SliverMainAxisGroup';
import { SliverPersistentHeader } from './components/SliverPersistentHeader';
import { photonTheme } from './design-system.generated';
import { Box, BoxStyle, Spacer, Text } from './vocabulary';
import type { VisualNodeValue } from './nodes';
import { SizeValue } from './value-types';

const context = new SliverContext(photonTheme as never);

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

/** An item's extent by its index: 20 points for an even one, 60 for an odd one. */
const extent = (index: number) => (index % 2 === 0 ? 20 : 60);

beforeEach(() => {
  document.body.innerHTML = '';
  vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockImplementation(function (
    this: HTMLElement,
  ) {
    return this.hasAttribute('data-eq-scroll') ? 400 : 0;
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

const item = (list: string, index: number, height: number) =>
  new Box(new BoxStyle({ height }), new Text(`${list} ${index}`, 'bodyM'));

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

/** The items a list built, by its name, in order. */
function built(container: HTMLElement, list: string): number[] {
  const texts = [...container.querySelectorAll('*')]
    .filter((element) => element.children.length === 0)
    .map((element) => element.textContent ?? '');
  return texts
    .filter((text) => text.startsWith(`${list} `))
    .map((text) => Number(text.slice(list.length + 1)));
}

const range = (from: number, count: number) => Array.from({ length: count }, (_, i) => from + i);

describe('a CustomScrollView in the browser', () => {
  it('builds the items of their own extents in view, and the cache around them', async () => {
    const container = await mount(
      () =>
        new CustomScrollView([new SliverList(1000, (i) => item('Item', i, extent(i)), 0, extent)]),
    );

    await scrollTo(container, 4000);

    // In view, 4000 to 4400; the cache of 250 points widens it to items 93 to 116, as the C# side builds.
    expect(built(container, 'Item')).toEqual(range(93, 24));
  });

  it('builds the second list once the first has scrolled past it', async () => {
    const container = await mount(
      () =>
        new CustomScrollView([
          new SliverList(100, (i) => item('First', i, 40), 40),
          new SliverList(100, (i) => item('Second', i, 20), 20),
        ]),
    );

    await scrollTo(container, 4200);

    expect(built(container, 'First')).toEqual([98, 99]);
    expect(built(container, 'Second')).toEqual(range(0, 43));
  });

  it('builds a list below the view only as far as the cache beyond it reaches', async () => {
    const container = await mount(
      () =>
        new CustomScrollView([
          new SliverList(10, (i) => item('First', i, 50), 50),
          new SliverList(100, (i) => item('Second', i, 20), 20),
          new SliverList(100, (i) => item('Third', i, 20), 20),
        ]),
    );

    // Content to 650 points is kept built: the second list, from 500, reaches items 0 to 7, and the third, from
    // 2500, nothing, as the C# side builds.
    expect(built(container, 'First')).toEqual(range(0, 10));
    expect(built(container, 'Second')).toEqual(range(0, 8));
    expect(built(container, 'Third')).toEqual([]);
  });
});

describe('the sliver protocol, transpiled', () => {
  it("answers a list's geometry by arithmetic over its items' extents", () => {
    const list = new SliverList(1000, () => new Text('item', 'bodyM') as never, 0, extent);

    const geometry = list.layout(new SliverConstraints(4000, 0, 400, 400, 400, 0, 600), context);

    expect([
      geometry.scrollExtent,
      geometry.paintExtent,
      geometry.firstBuilt,
      geometry.lastBuilt,
    ]).toEqual([40000, 400, 100, 109]);
  });

  it('builds what a list below the view has left of the cache', () => {
    const list = new SliverList(100, () => new Text('item', 'bodyM') as never, 20);

    const reached = list.layout(new SliverConstraints(0, 0, 0, 150, 400, 250, 600), context);
    const beyond = list.layout(new SliverConstraints(0, 0, 0, 0, 400, 250, 600), context);

    expect([reached.firstBuilt, reached.lastBuilt]).toEqual([0, 7]);
    expect(beyond.lastBuilt < beyond.firstBuilt).toBe(true);
  });
});

/** The text of every element that holds only text, in document order, that starts with `prefix`. */
function textsOf(container: HTMLElement, prefix: string): string[] {
  return [...container.querySelectorAll('*')]
    .filter((element) => element.children.length === 0)
    .map((element) => element.textContent ?? '')
    .filter((text) => text.startsWith(prefix));
}

/** The `top` every pinned header of the page computes, in document order: its atomic class's, as the browser reads it. */
function pinnedTops(container: HTMLElement): string[] {
  return [...container.querySelectorAll<HTMLElement>('[data-eq-pinned]')].map(
    (element) => getComputedStyle(element).top,
  );
}

describe('headers in a CustomScrollView in the browser (#1558; C# twin: SliverHeaderTests)', () => {
  /** A section: a pinned header of 40 and a list of `rows` rows of `rowExtent`, counting each build of a row. */
  const section = (index: number, counter: { builds: number }, rows = 10, rowExtent = 50) =>
    new SliverMainAxisGroup([
      new SliverPersistentHeader(new Text(`Header ${index}`, 'bodyM') as never, 40, null, true),
      new SliverList(
        rows,
        (i) => {
          counter.builds++;
          return new Text(`Row ${index}.${i}`, 'bodyM') as never;
        },
        rowExtent,
      ),
    ]);

  it('builds nothing as a header collapses', async () => {
    const counter = { builds: 0 };
    const container = await mount(
      () =>
        new CustomScrollView([
          new SliverPersistentHeader(new Text('Bar', 'bodyM') as never, 200, 56, true),
          new SliverList(
            100,
            (i) => {
              counter.builds++;
              return new Text(`Item ${i}`, 'bodyM') as never;
            },
            50,
          ),
        ]),
    );
    await scrollTo(container, 10);
    const before = counter.builds;
    const window = textsOf(container, 'Item ');

    // From 10 to 40 points the header collapses; no sliver's built range moves.
    await scrollTo(container, 40);

    expect(counter.builds).toBe(before);
    expect(textsOf(container, 'Item ')).toEqual(window);
    expect(textsOf(container, 'Bar')).toEqual(['Bar']);

    // The counter is a real one: a scroll that moves the list's window builds again.
    await scrollTo(container, 400);
    expect(counter.builds).toBeGreaterThan(before);
  });

  it('builds a lone header into a column, never as the scroll view\'s own child', async () => {
    // A header held by nothing has no node to be released by, and the runtime's fraction is read from where it is drawn:
    // measured in a browser, a pinned header that is the whole content has no room to move, on either target.
    const container = await mount(
      () =>
        new CustomScrollView([
          new SliverPersistentHeader(new Text('Bar', 'bodyM') as never, 200, 56, true),
        ]),
    );

    const view = container.querySelector<HTMLElement>('[data-eq-scroll]')!;
    const header = view.querySelector<HTMLElement>('[data-eq-pinned]')!;
    expect(header.parentElement).not.toBe(view);
  });

  it('keeps a lone list as the scroll view\'s content, with no column to hold it', async () => {
    // The column holds a header; a list held by one would carry a node, and its markup, that holds nothing.
    const depth = (container: HTMLElement, text: string) => {
      const view = container.querySelector<HTMLElement>('[data-eq-scroll]')!;
      let element = [...view.querySelectorAll<HTMLElement>('*')].find(
        (candidate) => candidate.children.length === 0 && candidate.textContent === text,
      )!;
      let steps = 0;
      while (element !== view) {
        element = element.parentElement!;
        steps++;
      }
      return steps;
    };
    const alone = await mount(
      () => new CustomScrollView([new SliverList(100, (i) => item('Item', i, 20), 20)]),
    );
    const stacked = await mount(
      () =>
        new CustomScrollView([
          new SliverList(100, (i) => item('First', i, 20), 20),
          new SliverList(100, (i) => item('Second', i, 20), 20),
        ]),
    );

    expect(depth(alone, 'Item 0')).toBe(depth(stacked, 'First 0') - 1);
  });

  it('pins a section header under the app bar by the overlap the view hands it', async () => {
    const counter = { builds: 0 };
    const container = await mount(
      () =>
        new CustomScrollView([
          new SliverPersistentHeader(new Text('Bar', 'bodyM') as never, 200, 56, true),
          section(0, counter),
        ]),
    );

    // The bar's sticky top is its offset less the 144 it collapses (200 down to 56), so it shows its last 56, and the
    // section's header pins 56 under it, at the bar's minimum.
    expect(pinnedTops(container)).toEqual(['-144px', '56px']);
  });

  it('builds the view again when a list inside a section moves its window', async () => {
    const counter = { builds: 0 };
    const container = await mount(() => new CustomScrollView([section(0, counter, 100, 20)]));
    expect(textsOf(container, 'Row ').slice(-1)[0]).toBe('Row 0.30');
    const before = counter.builds;

    // The group's own built range does not move: it is built whole at both offsets. The list inside it moves its window.
    await scrollTo(container, 400);

    expect(counter.builds).toBeGreaterThan(before);
    const rows = textsOf(container, 'Row ');
    expect(rows[0]).toBe('Row 0.5');
    expect(rows[rows.length - 1]).toBe('Row 0.50');
  });

  it('builds nothing as a scroll moves no range inside a section', async () => {
    const counter = { builds: 0 };
    const container = await mount(() => new CustomScrollView([section(0, counter, 100, 20)]));
    const before = counter.builds;
    const window = textsOf(container, 'Row ');

    // Neither the group's range nor the list's moves for a point or two.
    await scrollTo(container, 1);
    await scrollTo(container, 2);

    expect(counter.builds).toBe(before);
    expect(textsOf(container, 'Row ')).toEqual(window);

    await scrollTo(container, 400);
    expect(counter.builds).toBeGreaterThan(before);
  });

  it('builds a far section nothing, its header included', async () => {
    const counter = { builds: 0 };
    const container = await mount(
      () => new CustomScrollView(Array.from({ length: 50 }, (_, i) => section(i, counter))),
    );

    // 400 of viewport and 250 of cache reach 650 points: sections of 540 each, so the first two.
    expect(textsOf(container, 'Header ')).toEqual(['Header 0', 'Header 1']);
    expect(textsOf(container, 'Row ')).toEqual([
      ...range(0, 10).map((i) => `Row 0.${i}`),
      ...range(0, 2).map((i) => `Row 1.${i}`),
    ]);
  });

  it('writes a spacer where a header that is not pinned has left the build', async () => {
    const container = await mount(
      () =>
        new CustomScrollView([
          new SliverPersistentHeader(new Text('Bar', 'bodyM') as never, 200, 56),
          new SliverList(100, (i) => new Text(`Item ${i}`, 'bodyM') as never, 50),
        ]),
    );
    expect(textsOf(container, 'Bar')).toEqual(['Bar']);

    await scrollTo(container, 2000);

    expect(textsOf(container, 'Bar')).toEqual([]);
    expect(textsOf(container, 'Item ')[0]).toBe('Item 31');
    // In its place stands a spacer of its extent, with nothing in it.
    const spacers = [...container.querySelectorAll<HTMLElement>('*')].filter(
      (element) =>
        element.children.length === 0 &&
        !element.textContent &&
        getComputedStyle(element).height === '200px',
    );
    expect(spacers).toHaveLength(1);
  });
});

describe('the context the view hands its slivers, transpiled', () => {
  /** A sliver that records the context it was handed, to lay out and to build. */
  class Probe extends Sliver {
    contexts: SliverContext[] = [];
    layout(_constraints: SliverConstraints, handed: SliverContext) {
      this.contexts.push(handed);
      return new SliverGeometry(100, 100, 0, 0);
    }
    build(_constraints: SliverConstraints, handed: SliverContext) {
      this.contexts.push(handed);
      return Spacer.fixed(100) as never;
    }
  }

  it('carries the theme the view builds in, in the build pass and in the layout a scroll runs', async () => {
    const probe = new Probe();
    const container = await mount(
      () =>
        new CustomScrollView([
          probe,
          new SliverList(100, (i: number) => item('Row', i, 50) as never, 50),
        ]),
    );
    const built = probe.contexts.length;

    await scrollTo(container, 30);

    expect(built).toBeGreaterThan(0);
    expect(probe.contexts.length).toBeGreaterThan(built);
    expect(
      probe.contexts.every((seen) => seen.theme != null && seen.theme === probe.contexts[0].theme),
    ).toBe(true);
  });
});

describe('the extent across the axis the view hands its slivers, transpiled (#2066; C# twin: CustomScrollViewTests)', () => {
  /** A sliver of the app's own that records the cross-axis extent it is handed, and counts its builds. */
  class Across extends Sliver {
    handed: number[] = [];
    builds = 0;
    layout(constraints: SliverConstraints) {
      this.handed.push(constraints.crossAxisExtent);
      return new SliverGeometry(100, Math.min(100, constraints.remainingPaintExtent), 0, 0);
    }
    build(constraints: SliverConstraints) {
      this.handed.push(constraints.crossAxisExtent);
      this.builds++;
      return Spacer.fixed(100) as never;
    }
  }

  /** The observers the commit attached, each delivering by hand: a pane resized with no pass. */
  let resized: (() => void)[] = [];
  let width = 630;

  beforeEach(() => {
    resized = [];
    width = 630;
    vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockImplementation(function (this: HTMLElement) {
      return this.hasAttribute('data-eq-scroll') ? width : 0;
    });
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
  });

  it('hands every sliver the width of the view, in a group too, and the guess before it is reported', async () => {
    const alone = new Across();
    const grouped = new Across();

    await mount(() => new CustomScrollView([alone, new SliverMainAxisGroup([grouped])]));

    expect(alone.handed[0]).toBe(800);
    expect(alone.handed[alone.handed.length - 1]).toBe(630);
    expect(grouped.handed[grouped.handed.length - 1]).toBe(630);
  });

  it('hands the width a view states before the viewport is reported', async () => {
    const probe = new Across();
    width = 1000;

    await mount(() => new CustomScrollView([probe], { width: SizeValue.fixed(630) }));

    expect(probe.handed[0]).toBe(630);
  });

  it('hands the height a view states before the viewport is reported, and the guess when it states none', async () => {
    const heights: number[][] = [[], [], []];
    const along = (handed: number[]) =>
      new (class extends Across {
        layout(constraints: SliverConstraints) {
          handed.push(constraints.viewportExtent);
          return super.layout(constraints);
        }
      })();

    await mount(() => new CustomScrollView([along(heights[0])], { height: SizeValue.fixed(1400) }));
    await mount(() => new CustomScrollView([along(heights[1])], { height: SizeValue.fixed(300) }));
    await mount(() => new CustomScrollView([along(heights[2])], { height: SizeValue.fill }));

    expect(heights.map((handed) => handed[0])).toEqual([1400, 300, 800]);
    // The report is what every later build reads, whatever the view stated.
    expect(heights.map((handed) => handed[handed.length - 1])).toEqual([400, 400, 400]);
  });

  it('builds again when the viewport only widens, and hands every sliver the new width', async () => {
    const alone = new Across();
    const grouped = new Across();
    await mount(() => new CustomScrollView([alone, new SliverMainAxisGroup([grouped])]));
    const before = alone.builds;

    width = 850;
    for (const deliver of resized) deliver();
    await nextFrame();
    await nextFrame();

    expect(alone.builds).toBeGreaterThan(before);
    expect(alone.handed[alone.handed.length - 1]).toBe(850);
    expect(grouped.handed[grouped.handed.length - 1]).toBe(850);
  });
});
