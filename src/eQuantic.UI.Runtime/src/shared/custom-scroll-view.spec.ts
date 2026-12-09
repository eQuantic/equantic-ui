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
import { SliverConstraints } from './components/SliverConstraints';
import { Box, BoxStyle, Text } from './vocabulary';
import type { VisualNodeValue } from './nodes';

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

/** An item's extent by its index: 20 points for an even one, 60 for an odd one. */
const extent = (index: number) => (index % 2 === 0 ? 20 : 60);

beforeEach(() => {
  document.body.innerHTML = '';
  vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockImplementation(function (this: HTMLElement) {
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
  return texts.filter((text) => text.startsWith(`${list} `)).map((text) => Number(text.slice(list.length + 1)));
}

const range = (from: number, count: number) => Array.from({ length: count }, (_, i) => from + i);

describe('a CustomScrollView in the browser', () => {
  it('builds the items of their own extents in view, and the cache around them', async () => {
    const container = await mount(
      () => new CustomScrollView([new SliverList(1000, (i) => item('Item', i, extent(i)), 0, extent)]),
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

    const geometry = list.layout(new SliverConstraints(4000, 0, 400, 400, 400, 0));

    expect([geometry.scrollExtent, geometry.paintExtent, geometry.firstBuilt, geometry.lastBuilt]).toEqual([
      40000, 400, 100, 109,
    ]);
  });

  it('builds what a list below the view has left of the cache', () => {
    const list = new SliverList(100, () => new Text('item', 'bodyM') as never, 20);

    const reached = list.layout(new SliverConstraints(0, 0, 0, 150, 400, 250));
    const beyond = list.layout(new SliverConstraints(0, 0, 0, 0, 400, 250));

    expect([reached.firstBuilt, reached.lastBuilt]).toEqual([0, 7]);
    expect(beyond.lastBuilt < beyond.firstBuilt).toBe(true);
  });
});
