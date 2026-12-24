/**
 * A box is a sliver measured where it stands, in the browser (#2067; C# twin: SliverToBoxAdapterTests): the transpiled
 * `SliverToBoxAdapter`, `SliverContext` and `CustomScrollView`, mounted and measured after the pass. happy-dom lays
 * nothing out and scrolls nothing, so what a browser would answer is faked: the view's client size, the computed height
 * of a measured box (by the words in it), an observer the test drives, and a scroller that raises its `scroll` event on
 * the next frame. That a real browser paints nothing between a resize and the corrected offset is the e2e's to prove.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import { CustomScrollView } from './components/CustomScrollView';
import { Sliver } from './components/Sliver';
import { SliverConstraints } from './components/SliverConstraints';
import { SliverContext } from './components/SliverContext';
import { SliverGeometry } from './components/SliverGeometry';
import { SliverList } from './components/SliverList';
import { SliverMainAxisGroup } from './components/SliverMainAxisGroup';
import { SliverPersistentHeader } from './components/SliverPersistentHeader';
import { SliverSequence } from './components/SliverSequence';
import { SliverToBoxAdapter } from './components/SliverToBoxAdapter';
import { photonTheme } from './design-system.generated';
import { Box, BoxStyle, Text, TextEntry } from './vocabulary';
import type { VisualNodeValue } from './nodes';

/** The height each measured box computes to, by the words in it. */
const heights = new Map<string, number>();

/** The observers watching something, each delivered by `resize`. */
const observers = new Set<() => void>();

/** The farthest offset each scroller has, given by `ends`; one that was given none has no end. */
let lasts = new WeakMap<Element, number>();

/** Ends a scroller's content at `last`, and pulls the scroller back to it, as a browser does at layout. */
function ends(view: HTMLElement, last: number): void {
  lasts.set(view, last);
  Object.defineProperty(view, 'scrollHeight', { get: () => (lasts.get(view) ?? 0) + 400, configurable: true });
  if (view.scrollTop > last) view.scrollTop = last;
}

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

/** Enough frames for a report to build, the build to be measured, and a correction to be scrolled to. */
async function settle(): Promise<void> {
  for (let i = 0; i < 6; i++) await nextFrame();
}

const scrollTopBefore = Object.getOwnPropertyDescriptor(HTMLElement.prototype, 'scrollTop');

beforeEach(() => {
  document.body.innerHTML = '';
  heights.clear();
  observers.clear();
  for (const size of ['clientHeight', 'clientWidth'] as const) {
    vi.spyOn(HTMLElement.prototype, size, 'get').mockImplementation(function (this: HTMLElement) {
      return this.hasAttribute('data-eq-scroll') ? 400 : 0;
    });
  }
  const computed = window.getComputedStyle.bind(window);
  vi.spyOn(window, 'getComputedStyle').mockImplementation((element) =>
    element.hasAttribute('data-eq-measured')
      ? ({ width: '400px', height: `${heights.get(element.textContent ?? '') ?? 0}px` } as CSSStyleDeclaration)
      : computed(element),
  );
  const tops = new WeakMap<Element, number>();
  lasts = new WeakMap();
  Object.defineProperty(HTMLElement.prototype, 'scrollTop', {
    configurable: true,
    get(this: HTMLElement) {
      return tops.get(this) ?? 0;
    },
    set(this: HTMLElement, value: number) {
      const next = Math.max(0, Math.min(lasts.get(this) ?? Infinity, Math.round(value)));
      if (next === (tops.get(this) ?? 0)) return;
      tops.set(this, next);
      requestAnimationFrame(() => this.dispatchEvent(new Event('scroll')));
    },
  });
  vi.stubGlobal(
    'ResizeObserver',
    class {
      private readonly deliver: () => void;
      constructor(callback: ResizeObserverCallback) {
        this.deliver = () => callback([], this as unknown as ResizeObserver);
      }
      observe(): void {
        observers.add(this.deliver);
      }
      unobserve(): void {}
      disconnect(): void {
        observers.delete(this.deliver);
      }
    },
  );
});

afterEach(() => {
  if (scrollTopBefore) Object.defineProperty(HTMLElement.prototype, 'scrollTop', scrollTopBefore);
  else delete (HTMLElement.prototype as { scrollTop?: number }).scrollTop;
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

/** A box of `words` that computes to `height`, with a key when one is given. */
function box(words: string, height: number, key: string | null = null): Box {
  heights.set(words, height);
  const drawn = new Box(new BoxStyle({ height }), new Text(words, 'bodyM'));
  drawn.key = key;
  return drawn;
}

/** A box that changes size with no build of the view: an image that loads, a disclosure that opens. */
async function resize(words: string, height: number): Promise<void> {
  heights.set(words, height);
  for (const deliver of [...observers]) deliver();
  await settle();
}

const row = (words: string, height: number) =>
  new Box(new BoxStyle({ height }), new Text(words, 'bodyM')) as never;

const list = (name: string, count: number, height: number) =>
  new SliverList(count, (i) => row(`${name} ${i}`, height), height);

/** A list of 10 rows of 50, the box, and a list of 100 items of 20. */
const twoListsAround = (banner: Box): Sliver[] => [
  list('Row', 10, 50),
  new SliverToBoxAdapter(banner),
  list('Item', 100, 20),
];

/** A sliver that stands for another and keeps what the view handed it and what it answered. */
class Watched extends Sliver {
  handed: SliverConstraints[] = [];
  extent = 0;
  context: SliverContext | null = null;

  constructor(private readonly inner: Sliver) {
    super();
  }

  layout(constraints: SliverConstraints, context: SliverContext): SliverGeometry {
    this.handed.push(constraints);
    this.context = context;
    const geometry = this.inner.layout(constraints, context);
    this.extent = geometry.scrollExtent;
    return geometry;
  }

  build(constraints: SliverConstraints, context: SliverContext) {
    return this.inner.build(constraints, context);
  }
}

/** A group an app wrote: its slivers one after another, each handed its own context. */
class Group extends Sliver {
  /** The scroll extent each sliver answered, at every layout. */
  extents: number[][] = [];

  constructor(private readonly held: Sliver[]) {
    super();
  }

  layout(constraints: SliverConstraints, context: SliverContext): SliverGeometry {
    const extents: number[] = [];
    let start = 0;
    this.held.forEach((sliver, i) => {
      const geometry = sliver.layout(from(constraints, start), context.at(i, sliver));
      extents.push(geometry.scrollExtent);
      start = Math.fround(start + geometry.scrollExtent);
    });
    this.extents.push(extents);
    const paint = Math.min(Math.max(start - constraints.scrollOffset, 0), constraints.remainingPaintExtent);
    return new SliverGeometry(start, paint, 0, this.held.length - 1);
  }

  build(constraints: SliverConstraints, context: SliverContext) {
    const column = SliverSequence.holder();
    let start = 0;
    this.held.forEach((sliver, i) => {
      const at = context.at(i, sliver);
      const handed = from(constraints, start);
      column.add(sliver.build(handed, at));
      start = Math.fround(start + sliver.layout(handed, at).scrollExtent);
    });
    return column;
  }
}

const from = (group: SliverConstraints, start: number): SliverConstraints =>
  group.with({ scrollOffset: Math.max(0, group.scrollOffset - start) });

/** A sliver that shows one of the slivers it holds, each at a place of its own. */
class OneOf extends Sliver {
  constructor(
    private readonly index: number,
    private readonly held: Sliver[],
  ) {
    super();
  }

  layout(constraints: SliverConstraints, context: SliverContext): SliverGeometry {
    return this.held[this.index].layout(constraints, context.at(this.index, this.held[this.index]));
  }

  build(constraints: SliverConstraints, context: SliverContext) {
    return this.held[this.index].build(constraints, context.at(this.index, this.held[this.index]));
  }
}

/** A group that hands its own context on to both of its boxes. */
class Forgets extends Sliver {
  constructor(
    private readonly first: Sliver,
    private readonly second: Sliver,
  ) {
    super();
  }

  layout(constraints: SliverConstraints, context: SliverContext): SliverGeometry {
    const extent =
      this.first.layout(constraints, context).scrollExtent + this.second.layout(constraints, context).scrollExtent;
    return new SliverGeometry(extent, Math.min(extent, constraints.remainingPaintExtent), 0, 1);
  }

  build(constraints: SliverConstraints, context: SliverContext) {
    const column = SliverSequence.holder();
    column.add(this.first.build(constraints, context));
    column.add(this.second.build(constraints, context));
    return column;
  }
}

/** Twenty groups of a pinned header of 40, a box of 80 and ten rows of 50, each watched. */
const sections = (): Watched[] =>
  Array.from(
    { length: 20 },
    (_, group) =>
      new Watched(
        new SliverMainAxisGroup([
          new SliverPersistentHeader(row(`Title ${group}`, 40), 40, null, true),
          new SliverToBoxAdapter(box(`Box ${group}`, 80)),
          list(`Row ${group}-`, 10, 50),
        ]),
      ),
  );

const extentOf = (slivers: Watched[]) => slivers.reduce((sum, sliver) => sum + sliver.extent, 0);

/** A page that holds a view and builds it again, with slivers made again. */
class Page extends StatefulComponent {
  private version = 0;

  constructor(private readonly slivers: (version: number) => Sliver[]) {
    super();
  }

  rebuild(): void {
    this.setState(() => this.version++);
  }

  build(): VisualNodeValue {
    return new CustomScrollView(this.slivers(this.version)) as unknown as VisualNodeValue;
  }
}

async function mount(slivers: (version: number) => Sliver[]): Promise<{ container: HTMLElement; page: Page }> {
  const container = document.createElement('div');
  document.body.appendChild(container);
  const page = new Page(slivers);
  page.mount(container);
  await settle();
  return { container, page };
}

const view = (container: HTMLElement) => container.querySelector<HTMLElement>('[data-eq-scroll]')!;

async function scrollTo(container: HTMLElement, offset: number): Promise<void> {
  view(container).scrollTop = offset;
  await settle();
}

/** The elements that hold only words, in document order. */
const words = (container: HTMLElement) =>
  [...container.querySelectorAll<HTMLElement>('*')]
    .filter((element) => element.children.length === 0 && !!element.textContent)
    .map((element) => element.textContent!);

/** The items a list built, by its name. */
function built(container: HTMLElement, name: string): number[] {
  const prefix = name.endsWith('-') ? name : `${name} `;
  return words(container)
    .filter((text) => text.startsWith(prefix))
    .map((text) => Number(text.slice(prefix.length)));
}

const range = (count: number) => Array.from({ length: count }, (_, i) => i);

/** Where a sliver handed these constraints at the top of the view starts. */
const startOf = (constraints: SliverConstraints) => 650 - constraints.remainingCacheExtent;

/** The words of a built tree, before anything lays it out. */
function texts(node: unknown): string[] {
  const at = node as { nodeKind: string; content?: string; child?: unknown; children?: unknown[] };
  if (at.nodeKind === 'text') return [at.content!];
  if (at.nodeKind === 'box') return texts(at.child);
  return (at.children ?? []).flatMap(texts);
}

describe('a SliverToBoxAdapter in the browser', () => {
  it('stands between two lists, windowed from what it measured', async () => {
    const watched: Watched[] = [];
    const { container } = await mount(() => {
      watched.splice(0, watched.length, ...twoListsAround(box('Banner', 300)).map((sliver) => new Watched(sliver)));
      return watched;
    });

    expect(built(container, 'Item')).toEqual([]);
    expect(extentOf(watched)).toBe(2800);

    await scrollTo(container, 1000);

    expect(built(container, 'Item')).toEqual(range(43));
    expect(extentOf(watched)).toBe(2800);
  });

  it('is served whole, and the list after it windowed as if it were not there', () => {
    const served = new CustomScrollView(twoListsAround(box('Banner', 300))).build({
      theme: photonTheme,
    } as never) as unknown as { child: { children: { nodeKind: string; child?: unknown }[] } };

    const [, banner, items] = served.child.children;
    expect(banner.nodeKind).toBe('measured');
    expect(texts(banner.child)).toEqual(['Banner']);
    expect(texts(items)).toEqual(range(28).map((i) => `Item ${i}`));
  });

  it('brings the rows after it into the window when it shrinks below the view', async () => {
    const { container } = await mount(() => twoListsAround(box('Banner', 300)));

    await resize('Banner', 50);

    expect(built(container, 'Item')).toEqual(range(5));
    expect(view(container).scrollTop).toBe(0);
  });

  it('answers what of it is in view, and no obstruction', async () => {
    const adapter = new SliverToBoxAdapter(box('Banner', 300));
    const watched = new Watched(adapter);
    await mount(() => [watched, list('Item', 100, 20)]);
    const at = (offset: number, paint: number) => new SliverConstraints(offset, 0, paint, 650, 400, 250, 400);
    const answer = (constraints: SliverConstraints, context: SliverContext) => {
      const { scrollExtent, paintExtent, maxScrollObstructionExtent, firstBuilt, lastBuilt } = adapter.layout(
        constraints,
        context,
      );
      return [scrollExtent, paintExtent, maxScrollObstructionExtent, firstBuilt, lastBuilt];
    };

    expect(answer(at(100, 400), watched.context!)).toEqual([300, 200, 0, 0, 0]);
    expect(answer(at(0, 120), watched.context!)).toEqual([300, 120, 0, 0, 0]);
    expect(answer(at(900, 400), watched.context!)).toEqual([300, 0, 0, 0, 0]);
    expect(answer(at(0, 400), new SliverContext(photonTheme))).toEqual([0, 0, 0, 0, 0]);
  });

  it('hands the headers around it the overlap they had, whatever it measures', async () => {
    const banner = new Watched(new SliverToBoxAdapter(box('Banner', 300)));
    const second = new Watched(new SliverPersistentHeader(row('Second', 20), 20, null, true));
    await mount(() => [
      new SliverPersistentHeader(row('First', 40), 40, null, true),
      banner,
      second,
      list('Item', 100, 20),
    ]);

    expect(banner.handed.map((handed) => handed.overlap)).toEqual(banner.handed.map(() => 40));
    expect(second.handed.map((handed) => handed.overlap)).toEqual(second.handed.map(() => 40));
  });

  it('counts what it measured in the first build of slivers made again', async () => {
    let after!: Watched;
    const { container, page } = await mount(() => {
      after = new Watched(list('Item', 100, 20));
      return [list('Row', 10, 50), new SliverToBoxAdapter(box('Banner', 300)), after];
    });
    await scrollTo(container, 1000);

    page.rebuild();
    await settle();

    // 1000, less the list's 500 and the box's 300.
    expect(after.handed[0].scrollOffset).toBe(200);
  });

  it('keeps its own number by its key when its neighbour leaves', async () => {
    let after!: Watched;
    const { page } = await mount((version) => {
      after = new Watched(list('Item', 100, 20));
      const b = new SliverToBoxAdapter(box('B', 100, 'b'));
      return version === 0 ? [new SliverToBoxAdapter(box('A', 300, 'a')), b, after] : [b, after];
    });

    page.rebuild();
    await settle();

    expect(startOf(after.handed[0])).toBe(100);
  });

  it('follows its key in a group an app wrote', async () => {
    let group!: Group;
    const { page } = await mount((version) => {
      const b = new SliverToBoxAdapter(box('B', 100, 'b'));
      group = new Group(version === 0 ? [b] : [new SliverToBoxAdapter(box('A', 300, 'a')), b]);
      return [group, list('Item', 100, 20)];
    });
    expect(group.extents[group.extents.length - 1]).toEqual([100]);

    page.rebuild();
    await settle();

    // The box inserted before counts nothing in the first build, and b keeps its own number.
    expect(group.extents[0]).toEqual([0, 100]);
    expect(group.extents[group.extents.length - 1]).toEqual([300, 100]);
  });

  it('never shares a number with a box of the same key', async () => {
    const after = new Watched(list('Item', 100, 20));
    await mount(() => [
      new SliverToBoxAdapter(box('First', 300, 'x')),
      new SliverToBoxAdapter(box('Second', 100, 'x')),
      after,
    ]);

    expect(startOf(after.handed[after.handed.length - 1])).toBe(400);
  });

  it.each([
    ['no key', null],
    ['an empty key', ''],
  ])('is measured for itself where another of the same height stood, at a place of its own, with %s', async (_, key) => {
    let after!: Watched;
    const { container, page } = await mount((version) => {
      after = new Watched(list('Item', 100, 20));
      const held = [box('First', 100, key), box('Second', 100, key)].map((drawn) => new SliverToBoxAdapter(drawn));
      return [new OneOf(version, held), after];
    });
    expect(startOf(after.handed[after.handed.length - 1])).toBe(100);

    page.rebuild();
    await settle();

    expect(words(container)).toContain('Second');
    // Never measured in the first build, and the first box's number is not its own.
    expect(startOf(after.handed[0])).toBe(0);
    expect(startOf(after.handed[after.handed.length - 1])).toBe(100);
  });

  it('is refused at one place with another, naming the call', () => {
    const refused = new CustomScrollView([
      new Forgets(new SliverToBoxAdapter(box('First', 80)), new SliverToBoxAdapter(box('Second', 80))),
    ]);

    expect(() => refused.build({ theme: photonTheme } as never)).toThrow(/SliverContext\.At/);
  });

  it('keeps its number in the spacer of a group that leaves the build', async () => {
    const groups = sections();
    const { container } = await mount(() => groups);

    await scrollTo(container, 3000);

    expect(built(container, 'Row 0-')).toEqual([]);
    expect(words(container)).not.toContain('Box 0');
    expect(groups[0].extent).toBe(620);
  });

  it('moves the offset with it when it grows above what is read', async () => {
    const { container } = await mount(() => twoListsAround(box('Banner', 300)));
    await scrollTo(container, 1000);

    await resize('Banner', 500);

    // The second list starts at 1000 then 1200, with the offset: its item 10 stays at the view's top.
    expect(view(container).scrollTop).toBe(1200);
    expect(built(container, 'Item')).toEqual(range(43));
  });

  // The first list and the box end at 800, or at 1500, and at 600 once the box is 100 tall. The browser pulls the view
  // back to the new end, 2200, before anything is reported, and says so with a scroll event a frame later.
  it.each([
    [300, 2300, 75],
    [300, 2400, 80],
    [1000, 3000, 75],
    [1000, 2700, 60],
  ])('moves once when a box of %i shrinks to 100 above a view at %i, near its end', async (extent, at, first) => {
    const { container } = await mount(() => twoListsAround(box('Banner', extent)));
    ends(view(container), 2100 + extent);
    await scrollTo(container, at);

    ends(view(container), 2200);
    expect(view(container).scrollTop).toBe(Math.min(at, 2200));
    await resize('Banner', 100);

    expect(view(container).scrollTop).toBe(at - extent + 100);
    expect(built(container, 'Item')).toEqual(expect.arrayContaining(range(20).map((i) => first + i)));
  });

  it('leaves the offset where it is when it opens in view', async () => {
    const { container } = await mount(() => twoListsAround(box('Banner', 300)));
    await scrollTo(container, 600);
    expect(built(container, 'Item')).toEqual(range(23));

    await resize('Banner', 500);

    expect(view(container).scrollTop).toBe(600);
    expect(built(container, 'Item')).toEqual(range(13));
  });

  it.each([
    [299, 299],
    [300, 500],
    [320, 520],
  ])('counts the pinned headers over the view start: from %i the offset is %i', async (start, expected) => {
    const { container } = await mount(() => [
      new SliverPersistentHeader(row('Title', 40), 40, null, true),
      new SliverToBoxAdapter(box('Banner', 300)),
      list('Item', 100, 20),
    ]);
    await scrollTo(container, start);

    await resize('Banner', 500);

    expect(view(container).scrollTop).toBe(expected);
  });

  it('moves the offset by a box met for the first time from below', async () => {
    const groups = sections();
    const { container } = await mount(() => groups);

    await scrollTo(container, 5000);

    expect(view(container).scrollTop).toBe(5080);
    expect(extentOf(groups)).toBe(11200);
  });

  it('keeps what its field holds while it is out of view', async () => {
    heights.set('', 44);
    const { container } = await mount(() => [
      new SliverToBoxAdapter(new TextEntry('', null, 'Field')),
      list('Item', 400, 20),
    ]);
    const field = container.querySelector('input')!;
    field.value = 'hello';
    field.dispatchEvent(new Event('input', { bubbles: true }));

    await scrollTo(container, 5000);
    expect(built(container, 'Item')).not.toContain(0);
    await scrollTo(container, 0);

    expect(container.querySelector('input')).toBe(field);
    expect(field.value).toBe('hello');
  });

  it('builds nothing again once it is measured and nothing changes', async () => {
    let builds = 0;
    await mount(() => [
      new SliverToBoxAdapter(box('Banner', 300)),
      new SliverList(100, (i) => (builds++, row(`Item ${i}`, 20)), 20),
    ]);
    const built = builds;

    for (const deliver of [...observers]) deliver();
    await settle();

    expect(builds).toBe(built);
  });
});
