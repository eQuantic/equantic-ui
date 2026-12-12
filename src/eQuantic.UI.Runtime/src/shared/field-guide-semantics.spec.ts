/**
 * What a reader meets in a screen like the field guide's, in the browser (#1558; C# twin: FieldGuideSemanticsTests): an
 * app bar that collapses into a pinned toolbar over a cover, and sections that are each a pinned header over their rows.
 * The transpiled `CustomScrollView` and slivers are mounted, scrolled as the browser scrolls them, and the DOM a reader's
 * tree is computed from is read: the bar's title is ONE level-1 heading at every stage of the collapse, the reading order
 * is the bar and then each section's header before its rows, and a header its section has pushed off is still in the tree
 * (sticky moves it on screen and never in the document). jsdom lays nothing out, so the scroll view's client height is
 * the one thing faked and the scroll offset is the one a scroll event reads.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import { CustomScrollView } from './components/CustomScrollView';
import { FlexibleSpaceBar } from './components/FlexibleSpaceBar';
import { IconButton } from './components/IconButton';
import { SliverAppBar } from './components/SliverAppBar';
import { SliverList } from './components/SliverList';
import { SliverMainAxisGroup } from './components/SliverMainAxisGroup';
import { SliverPersistentHeader } from './components/SliverPersistentHeader';
import type { VisualNodeValue } from './nodes';
import { Box, BoxStyle, Icon, IconGlyph, Text } from './vocabulary';

const VIEWPORT = 560;
const EXPANDED = 200;
const HEADER = 40;
const ROW = 56;
const ROWS = 8;
const FAMILIES = ['Mammals', 'Birds', 'Reptiles', 'Amphibians', 'Fishes', 'Insects'];

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

beforeEach(() => {
  document.body.innerHTML = '';
  vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockImplementation(function (
    this: HTMLElement,
  ) {
    return this.hasAttribute('data-eq-scroll') ? VIEWPORT : 0;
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

const rowName = (family: number, row: number) => `${FAMILIES[family]} ${row}`;

/** A screen like the field guide's: the bar over a cover, then a section per family. */
const guide = () =>
  new CustomScrollView([
    new SliverAppBar(
      new Text('Field guide') as never,
      new IconButton(new Icon(IconGlyph.fromIcons('chevronLeft')), 'Back') as never,
      [new IconButton(new Icon(IconGlyph.fromIcons('search')), 'Search') as never],
      new FlexibleSpaceBar(new Box(new BoxStyle({}), null) as never),
      EXPANDED,
      true,
    ),
    ...FAMILIES.map(
      (family, f) =>
        new SliverMainAxisGroup([
          new SliverPersistentHeader(
            new Text(family, 'label', null, 1, null, false, false, null, 2) as never,
            HEADER,
            null,
            true,
          ),
          new SliverList(ROWS, (i: number) => new Text(rowName(f, i), 'bodyM') as never, ROW),
        ]),
    ),
  ]);

async function mount(): Promise<HTMLElement> {
  class Page extends StatefulComponent {
    build(): VisualNodeValue {
      return guide() as unknown as VisualNodeValue;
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

const headings = (container: HTMLElement, level: number) =>
  [...container.querySelectorAll(`h${level}`)].map((element) => element.textContent);

/** What a reader walks, in document order: a button by its name, a heading and a row by its words. */
function stops(container: HTMLElement): string[] {
  return [...container.querySelectorAll<HTMLElement>('*')]
    .filter(
      (element) =>
        element.matches('button, h1, h2') ||
        (element.children.length === 0 && /^[A-Z][a-z]+ \d+$/.test(element.textContent ?? '')),
    )
    .map((element) =>
      element.matches('button')
        ? (element.getAttribute('aria-label') ?? '')
        : (element.textContent ?? ''),
    );
}

describe('the bar of a collapsing header in the browser', () => {
  it.each([0, 72, 144, 2000])(
    'names the screen with ONE level-1 heading at offset %d',
    async (offset) => {
      const container = await mount();
      if (offset > 0) await scrollTo(container, offset);

      // The plausible wrong tree draws a toolbar title and a flexible title, each a heading, and has two.
      expect(headings(container, 1)).toEqual(['Field guide']);
    },
  );
});

describe('the reading order in the browser', () => {
  const orderOf = (read: string[]) => {
    const at = (name: string) => read.indexOf(name);
    // The first section built: far sections build nothing, so the view scrolled into the later ones has no first.
    const first = FAMILIES.map(at).find((where) => where >= 0)!;
    for (const bar of ['Back', 'Search', 'Field guide']) {
      expect(at(bar), `${bar} is in the tree`).toBeGreaterThanOrEqual(0);
      expect(at(bar), `${bar} before the first header`).toBeLessThan(first);
    }
    let sections = 0;
    FAMILIES.forEach((family, f) => {
      const header = at(family);
      if (header < 0) return;
      sections++;
      const next =
        f + 1 < FAMILIES.length && at(FAMILIES[f + 1]) >= 0 ? at(FAMILIES[f + 1]) : read.length;
      for (let row = 0; row < ROWS; row++) {
        const where = at(rowName(f, row));
        if (where < 0) break;
        expect(where, `${rowName(f, row)} after its header`).toBeGreaterThan(header);
        expect(where, `${rowName(f, row)} before the next section`).toBeLessThan(next);
      }
    });
    return sections;
  };

  it('is the bar, then each sections header before its rows, at rest', async () => {
    const container = await mount();

    expect(orderOf(stops(container))).toBeGreaterThan(1);
    expect(headings(container, 2).slice(0, 2)).toEqual(['Mammals', 'Birds']);
  });

  it('holds after the view has scrolled into the sections', async () => {
    const container = await mount();
    await scrollTo(container, 1000);

    expect(orderOf(stops(container))).toBeGreaterThan(0);
  });
});

describe('a header its section has pushed off, in the browser', () => {
  // The first section ends at the bar plus its header and rows; sticky pushes its header up past the toolbar there.
  const sectionEnd = EXPANDED + HEADER + ROWS * ROW;
  const pushedOff = sectionEnd - 56 - HEADER + 24;

  it('stays in the tree where the document has it, before the next sections header', async () => {
    const container = await mount();
    await scrollTo(container, pushedOff);

    const read = headings(container, 2);
    expect(read.slice(0, 2), 'the section that ended is still in the tree, in its place').toEqual([
      'Mammals',
      'Birds',
    ]);
    const header = [...container.querySelectorAll('h2')].find((h) => h.textContent === 'Mammals')!;
    expect(
      header.closest('[data-eq-pinned]'),
      'it is the pinned header, in the document',
    ).not.toBeNull();
  });
});
