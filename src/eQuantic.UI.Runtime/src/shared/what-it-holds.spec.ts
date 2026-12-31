/**
 * What a node decides from all that it holds follows a component that changes inside it (#3383): a scroll view and a
 * focus are Tab stops while nothing in them is one, and a pressable is a `button` or, around a control, a `span`. A
 * component's `setState` lowers that component alone, so the DOM it leaves is compared with a whole lowering's, and what
 * keeps it alone is counted. Every kind of node is around a component that changes in `patched-as-whole.spec.ts`.
 */

import { beforeEach, describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import { CodeSurface } from './code-surface-node';
import { CodeEditorController } from './components/CodeEditorController';
import { componentLowerings } from './lowered-records';
import { Focus } from './focus-nodes';
import { Box, Column, Pressable, ScrollView, Text, TextEntry } from './vocabulary';
import type { VisualNodeValue } from './nodes';

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

const node = (value: unknown): VisualNodeValue => value as VisualNodeValue;
const box = (child: unknown): VisualNodeValue => node(new Box({} as never, child as never));
const column = (...children: unknown[]): VisualNodeValue => {
  const line = new Column(0);
  for (const child of children) line.add(child as never);
  return node(line);
};

const text = (says: string): VisualNodeValue => node(new Text(says, 'body'));
const button = (says: string, disabled = false): VisualNodeValue =>
  node(new Pressable(text(says) as never, () => {}, undefined as never, undefined as never, disabled));
const field = (): VisualNodeValue => node(new TextEntry('', () => {}, 'Name'));

/** The component the page keeps, whose state picks what it draws. */
let inner: Swap;

class Swap extends StatefulComponent {
  at = 0;

  constructor(private readonly draws: readonly (() => VisualNodeValue)[], keep: (made: Swap) => void) {
    super();
    keep(this);
  }

  next(): void {
    this.setState(() => this.at++);
  }

  build(): VisualNodeValue {
    return this.draws[this.at % this.draws.length]();
  }
}

class Page extends StatefulComponent {
  constructor(private readonly tree: () => VisualNodeValue) {
    super();
  }

  build(): VisualNodeValue {
    return this.tree();
  }

  /** Draws the page whole, every position in it built again. */
  rebuild(): void {
    this._scheduleRender();
  }

  /** Builds the page's own tree again, over what stands in it. */
  again(): void {
    this.setState(() => {});
  }
}

const swap = (...draws: (() => VisualNodeValue)[]): VisualNodeValue =>
  node(new Swap(draws, (made) => (inner ??= made)));

beforeEach(() => {
  document.body.innerHTML = '';
  inner = undefined as never;
});

/** What stands beside the tree in every page: a field stands in no render, so one that lowers the page whole lowers it. */
class Beside extends StatefulComponent {
  build(): VisualNodeValue {
    return field();
  }
}

function mount(tree: () => VisualNodeValue): { page: Page; host: HTMLElement } {
  const host = document.createElement('div');
  document.body.appendChild(host);
  const beside = new Beside();
  const page = new Page(() => column(tree(), beside));
  page.mount(host);
  return { page, host };
}

/** The page as `change` leaves it, how many components that lowered, one where it was lowered alone, and the page a whole
 * lowering draws. */
async function after(page: Page, host: HTMLElement, change: () => void) {
  const before = componentLowerings();
  change();
  await nextFrame();
  const lowered = componentLowerings() - before;
  const patched = host.innerHTML;
  page.rebuild();
  await nextFrame();
  return { lowered, patched, whole: host.innerHTML };
}

/** Builds the page again, and whether the component in it stood: the one beside it alone was lowered. */
async function stands(page: Page): Promise<boolean> {
  const before = componentLowerings();
  page.again();
  await nextFrame();
  return componentLowerings() === before + 1;
}

const TWO = { text: () => text('Nothing to press'), button: () => button('Press') };

describe('what a node decides from all it holds follows a component that changes inside it (#3383)', () => {
  it('a scroll view is a stop again once its only button is gone, and none once it comes', async () => {
    const { host } = mount(() => node(new ScrollView(box(swap(TWO.button, TWO.text)) as never)));
    const stops = () => [...host.querySelectorAll('button, [tabindex="0"]')].map((stop) => stop.tagName);
    expect(stops()).toEqual(['BUTTON']);

    inner.next();
    await nextFrame();
    expect(stops()).toEqual(['DIV']);

    inner.next();
    await nextFrame();
    expect(stops()).toEqual(['BUTTON']);
  });

  it('a component that changes and answers the same is lowered alone', async () => {
    const { page, host } = mount(() =>
      node(new ScrollView(column(box(swap(() => button('One'), () => button('Two'))), text('more')) as never)),
    );

    const { lowered, patched, whole } = await after(page, host, () => inner.next());

    expect(patched).toBe(whole);
    expect(patched).toContain('Two');
    expect(lowered).toBe(1);
  });

  it('a component after the first stop is lowered alone, whatever it becomes', async () => {
    const { page, host } = mount(() =>
      node(new ScrollView(column(button('First'), box(swap(TWO.text, TWO.button))) as never)),
    );

    const { lowered, patched, whole } = await after(page, host, () => inner.next());

    expect(patched).toBe(whole);
    expect(lowered).toBe(1);
  });

  it('a component is asked again after a change it was lowered alone for', async () => {
    const { page, host } = mount(() =>
      node(new ScrollView(box(swap(() => button('One'), () => button('Two'), TWO.text)) as never)),
    );
    inner.next();
    await nextFrame();

    const { patched, whole } = await after(page, host, () => inner.next());

    expect(patched).toBe(whole);
    expect(host.querySelectorAll('[tabindex="0"]')).toHaveLength(1);
  });

  it('a component inside another is asked too', async () => {
    class Outer extends StatefulComponent {
      build(): VisualNodeValue {
        return box(swap(TWO.text, TWO.button));
      }
    }
    const { page, host } = mount(() => node(new ScrollView(box(new Outer()) as never)));

    const { patched, whole } = await after(page, host, () => inner.next());

    expect(patched).toBe(whole);
  });

  it('a component that stood in the last render is asked still', async () => {
    const held = box(swap(TWO.text, TWO.button));
    const { page, host } = mount(() => node(new ScrollView(held as never)));
    expect(await stands(page)).toBe(true);

    const { patched, whole } = await after(page, host, () => inner.next());

    expect(patched).toBe(whole);
    expect(host.querySelectorAll('[tabindex="0"]')).toHaveLength(0);
  });

  it('a focus is no stop around a control nobody can use, and one once it is gone', async () => {
    const { page, host } = mount(() =>
      node(new Focus(box(swap(() => button('Off', true), TWO.text)) as never)),
    );
    expect(host.querySelectorAll('[tabindex="0"]')).toHaveLength(0);

    const { patched, whole } = await after(page, host, () => inner.next());

    expect(patched).toBe(whole);
    expect(host.querySelectorAll('[tabindex="0"]')).toHaveLength(1);
  });

  it('a pressable takes the name of the one control it holds, once that is all it holds', async () => {
    const two = () => column(button('One'), button('Two'));
    const { page, host } = mount(() =>
      node(new Pressable(box(swap(two, () => button('One'))) as never, () => {}, 'around')),
    );

    const { patched, whole } = await after(page, host, () => inner.next());

    expect(patched).toBe(whole);
    expect(host.querySelector('[aria-label="around"]')?.tagName).toBe('BUTTON');
  });

  it('a pressable hugs the press it holds, and no longer once that holds more', async () => {
    const press = (child: VisualNodeValue) => node(new Pressable(child as never, () => {}, 'inside'));
    const { page, host } = mount(() =>
      node(
        new Pressable(
          swap(() => press(button('One')), () => press(column(button('One'), button('Two')))) as never,
          () => {},
          'around',
        ),
      ),
    );

    const { patched, whole } = await after(page, host, () => inner.next());

    expect(patched).toBe(whole);
  });

  it('a focus that asks for the keyboard marks the field that comes to stand first in it', async () => {
    const asking = (child: VisualNodeValue) => node(new Focus(child as never, null, true));
    const { page, host } = mount(() => asking(box(swap(TWO.text, field))));

    const { patched, whole } = await after(page, host, () => inner.next());

    expect(patched).toBe(whole);
    expect(host.querySelector('input')?.hasAttribute('autofocus')).toBe(true);
  });

  it('a field a focus marked keeps the mark while its component draws it again', async () => {
    const asking = (child: VisualNodeValue) => node(new Focus(child as never, null, true));
    const { page, host } = mount(() =>
      asking(box(swap(() => column(field(), text('One')), () => column(field(), text('Two'))))),
    );
    expect(host.querySelector('input')?.hasAttribute('autofocus')).toBe(true);

    const { patched, whole } = await after(page, host, () => inner.next());

    expect(patched).toBe(whole);
    expect(patched).toContain('Two');
  });

  it('a field no focus asks for any more keeps no mark, though its component built nothing', async () => {
    let asks = true;
    const { page, host } = mount(() =>
      node(new Focus(box(swap(() => column(field(), text('One')))) as never, null, asks)),
    );
    asks = false;
    page.rebuild();
    await nextFrame();

    expect(host.querySelector('input')?.hasAttribute('autofocus')).toBe(false);
  });

  it('a component is lowered alone past a question nobody asks any more', async () => {
    let takes = true;
    const held = box(swap(TWO.text, TWO.button));
    const { page, host } = mount(() => node(new Focus(held as never, null, false, null, takes)));
    takes = false;
    expect(await stands(page)).toBe(true);

    const { lowered, patched, whole } = await after(page, host, () => inner.next());

    expect(patched).toBe(whole);
    expect(lowered).toBe(1);
  });

  it('code takes the stop out of the button a component comes to draw in it', async () => {
    const { page, host } = mount(() =>
      node(new CodeSurface(box(swap(TWO.text, TWO.button)) as never, new CodeEditorController('x'))),
    );

    const { patched, whole } = await after(page, host, () => inner.next());

    expect(patched).toBe(whole);
    expect(host.querySelector('button')?.getAttribute('tabindex')).toBe('-1');
  });

  it('a component in code that holds no stop is lowered alone', async () => {
    const { page, host } = mount(() =>
      node(new CodeSurface(box(swap(() => text('One'), () => text('Two'))) as never, new CodeEditorController('x'))),
    );

    const { lowered, patched, whole } = await after(page, host, () => inner.next());

    expect(patched).toBe(whole);
    expect(lowered).toBe(1);
  });
});
