/**
 * Which element an InView watches, through whole renders: the box its child draws, where the child is an element that draws none
 * of its own, and the one that is there after a component inside drew itself alone (#3353). The observers are stubs that keep
 * what they were given. A browser is asked in `tests/e2e/tests/in-view.spec.ts`.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import { resetInViewForTests } from './in-view';
import { Column, InView, Text, type VisualNode } from './vocabulary';

class ViewObserver {
  static watching: ViewObserver[] = [];
  target: Element | null = null;
  constructor(private readonly callback: (entries: unknown[]) => void) {}
  observe(target: Element): void {
    this.target = target;
    ViewObserver.watching.push(this);
  }
  disconnect(): void {
    ViewObserver.watching = ViewObserver.watching.filter((other) => other !== this);
  }
  says(isIntersecting: boolean): void {
    this.callback([{ isIntersecting }]);
  }
}

class SizeObserver {
  static made: SizeObserver[] = [];
  readonly boxes = new Set<Element>();
  constructor(private readonly callback: () => void) {
    SizeObserver.made.push(this);
  }
  observe(box: Element): void {
    this.boxes.add(box);
  }
  disconnect(): void {
    this.boxes.clear();
  }
  /** Says that `box` has another size, to whoever follows it. */
  static resize(box: Element): void {
    for (const observer of SizeObserver.made) if (observer.boxes.has(box)) observer.callback();
  }
}

const frame = () => new Promise((resolve) => requestAnimationFrame(resolve));

/** A component whose text is a paragraph, or a heading of a level: another element of the page. */
class Section extends StatefulComponent {
  level = 0;
  words = 'A section';
  /** Draws itself again, and nothing around it. */
  redraw(next: { level?: number; words?: string }): void {
    this.setState(() => Object.assign(this, next));
  }
  build() {
    return Object.assign(new Text(this.words, 'bodyM'), {
      headingLevel: this.level,
    }) as unknown as VisualNode;
  }
}

describe('the element an InView watches', () => {
  let host: HTMLElement;
  let seen: boolean[];

  const mount = async (tree: () => VisualNode) => {
    class Page extends StatefulComponent {
      build() {
        const column = new Column();
        column.add(tree());
        return column as unknown as VisualNode;
      }
    }
    const page = new Page();
    page.mount(host);
    await frame();
    return page;
  };
  const watched = () => ViewObserver.watching.map(({ target }) => target);

  beforeEach(() => {
    vi.stubGlobal('IntersectionObserver', ViewObserver);
    vi.stubGlobal('ResizeObserver', SizeObserver);
    [ViewObserver.watching, SizeObserver.made, seen] = [[], [], []];
    document.body.innerHTML = '<div id="host"></div>';
    host = document.getElementById('host')!;
  });

  afterEach(() => {
    resetInViewForTests();
    vi.unstubAllGlobals();
  });

  it('is the box drawn inside another InView, which draws none', async () => {
    const inner: boolean[] = [];
    await mount(
      () =>
        new InView(
          new InView(new Text('A section', 'bodyM'), (visible) => inner.push(visible)) as never,
          (visible) => seen.push(visible),
        ) as never,
    );

    const text = host.querySelector('span')!;
    expect(watched(), 'one observer each, of the one box there is').toEqual([text, text]);
    for (const observer of ViewObserver.watching) observer.says(true);
    expect([seen, inner]).toEqual([[true], [true]]);
  });

  it('is the one that is there after a component inside drew itself alone', async () => {
    const section = new Section();
    await mount(() => new InView(section as never, (visible) => seen.push(visible)) as never);
    expect(watched()).toEqual([host.querySelector('span')]);
    ViewObserver.watching[0].says(true);

    section.redraw({ level: 2 });
    await frame();
    expect(host.querySelector('span'), 'the element is another').toBeNull();
    expect(watched()).toEqual([host.querySelector('h2')]);
    ViewObserver.watching[0].says(true);
    expect(seen, 'it was on screen, and is').toEqual([true]);
    ViewObserver.watching[0].says(false);
    expect(seen).toEqual([true, false]);
  });

  it("is its own page's, where another page is mounted apart", async () => {
    const [above, below] = [new Section(), new Section()];
    await mount(() => new InView(above as never, () => {}) as never);
    host = document.body.appendChild(document.createElement('div'));
    await mount(() => new InView(below as never, (visible) => seen.push(visible)) as never);
    below.redraw({ level: 2 });
    await frame();
    expect(watched()).toEqual([document.querySelector('span'), host.querySelector('h2')]);
    above.redraw({ level: 3 });
    await frame();
    expect(watched()).toEqual([host.querySelector('h2'), document.querySelector('h3')]);
  });

  it('is the one that is there inside another InView too', async () => {
    const section = new Section();
    await mount(
      () =>
        new InView(new InView(section as never, () => {}) as never, (visible) =>
          seen.push(visible),
        ) as never,
    );
    section.redraw({ level: 3 });
    await frame();
    const heading = host.querySelector('h3');
    expect(heading).not.toBeNull();
    expect(watched()).toEqual([heading, heading]);
  });

  it('keeps its observer when a component inside draws the same element again', async () => {
    const section = new Section();
    await mount(() => new InView(section as never, (visible) => seen.push(visible)) as never);
    const [before] = ViewObserver.watching;
    section.redraw({ words: 'Another section' });
    await frame();
    expect(host.textContent).toBe('Another section');
    expect(ViewObserver.watching).toEqual([before]);
  });

  it('is the box shown now, where the one shown before gave its place to another', async () => {
    await mount(
      () =>
        new InView(new InView(new Text('Narrow', 'bodyM'), () => {}) as never, (visible) =>
          seen.push(visible),
        ) as never,
    );
    // Two boxes of which the style shows one, as the arms of an adaptive node and the pictures of a theme's two modes are.
    const narrow = host.querySelector<HTMLElement>('span')!;
    const wide = document.createElement('p');
    wide.style.display = 'none';
    narrow.after(wide);
    const outer = ViewObserver.watching.filter(({ target }) => target === narrow);
    expect(outer).toHaveLength(2);

    narrow.style.display = 'none';
    wide.style.display = 'block';
    SizeObserver.resize(narrow);
    expect(watched(), 'the inner one watches its own child still').toEqual([narrow, wide]);

    // The new box is followed in its turn, from the next frame on.
    await frame();
    narrow.style.display = 'block';
    wide.style.display = 'none';
    SizeObserver.resize(wide);
    expect(watched()).toEqual([narrow, narrow]);
  });
});

describe('a threshold that is no part of a child', () => {
  it.each([-0.1, 1.1, 50, NaN])('is refused where it is written: %s', (threshold) => {
    expect(
      () => new InView(new Text('A section', 'bodyM'), () => {}, { threshold } as never),
    ).toThrow(/part of the child that has to show/);
  });

  it.each([0, 0.5, 1])('and one that is, is not: %s', (threshold) => {
    expect(
      new InView(new Text('A section', 'bodyM'), () => {}, { threshold } as never).threshold,
    ).toBe(threshold);
  });
});
