/**
 * A render the page's owners asked for is answered by what they built (E3b-3, #1455): a nested
 * component's `setState` lowers that component alone and patches the DOM it drew, and the DOM it
 * leaves is the DOM a whole-page lowering leaves. Lowerings are COUNTED, since what the change moves
 * is how much of the page lowers.
 */

import { beforeEach, describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import { activeShortcuts } from '../dom/shortcuts';
import { componentLowerings } from './lowered-records';
import { RenderManager } from '../dom/renderer';
import type { HtmlNode } from '../core/types';
import { effectiveStyle } from './style-atomizer';
import { Overlay } from './overlay-nodes';
import { AdaptiveNode, Anchored, Box, Column, Flexible, Group, InView, Navigable, Presence, Pressable, Row, ScrollView, Shortcut, Stack, Text, Theme } from './vocabulary';
import { photonTheme } from './design-system.generated';
import { AnimatedBuilder } from './animated-builder-node';
import { Curve, MotionSpec } from './runtime-exports';
import type { VisualNodeValue } from './nodes';

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

/** The instance each label's position keeps: the first made, which the engine keeps. */
const kept: Record<string, Counter> = {};

/** The labels of the counters whose `onUnmount` ran, in order. */
const unmounted: string[] = [];

/** A counter with a press: the smallest thing whose state shows. */
class Counter extends StatefulComponent {
  label: string;
  count = 0;

  constructor(label: string) {
    super();
    this.label = label;
    kept[label] ??= this;
  }

  bump(): void {
    this.setState(() => this.count++);
  }

  adoptConfig(next: Counter): void {
    this.label = next.label;
  }

  onUnmount(): void {
    unmounted.push(this.label);
  }

  build(): VisualNodeValue {
    return new Pressable(new Text(`${this.label}: ${this.count}`, 'label'), () => this.setState(() => this.count++), `bump ${this.label}`) as unknown as VisualNodeValue;
  }
}

/** A page whose tree is what `tree` answers, and which can be told to build itself again. */
class Page extends StatefulComponent {
  constructor(private readonly tree: () => VisualNodeValue) {
    super();
  }

  build(): VisualNodeValue {
    return this.tree();
  }

  /** Something no build is told of changes (a theme, a language): the page builds and lowers whole. */
  rebuild(): void {
    this._scheduleRender();
  }
}

function column(...children: unknown[]): VisualNodeValue {
  const node = new Column(0);
  for (const child of children) node.add(child as never);
  return node as unknown as VisualNodeValue;
}

function row(...children: unknown[]): VisualNodeValue {
  const node = new Row(0);
  for (const child of children) node.add(child as never);
  return node as unknown as VisualNodeValue;
}

function mount(page: Page): HTMLElement {
  const container = document.createElement('div');
  document.body.appendChild(container);
  page.mount(container);
  return container;
}

async function press(container: HTMLElement, label: string): Promise<void> {
  const trigger = Array.from(container.querySelectorAll('button')).find(
    (button) => button.getAttribute('aria-label') === label,
  ) as HTMLElement;
  trigger.click();
  await nextFrame();
}

/**
 * Presses `label`, counting what lowered, then has the page lower whole and answers whether the DOM
 * the patch left is the DOM the whole lowering leaves.
 */
async function pressAndCompare(page: Page, container: HTMLElement, label: string) {
  const before = componentLowerings();
  await press(container, label);
  const lowered = componentLowerings() - before;
  const patched = container.innerHTML;
  page.rebuild();
  await nextFrame();
  return { lowered, patched, whole: container.innerHTML };
}

beforeEach(() => {
  document.body.innerHTML = '';
  unmounted.length = 0;
  for (const label of Object.keys(kept)) delete kept[label];
  for (const label of Object.keys(bound)) delete bound[label];
});

/** A component whose box states a width on every other press. */
class Resizing extends StatefulComponent {
  fixed = false;

  build(): VisualNodeValue {
    const size = this.fixed ? { width: { kind: 'fixed', value: 60 } } : {};
    const press = new Pressable(new Text('resize', 'label'), () => this.setState(() => (this.fixed = !this.fixed)), 'resize');
    return new Box(size as never, press as never) as unknown as VisualNodeValue;
  }
}

/** A button as large as the box it holds, whose size a press leaves as it was. */
class Sized extends StatefulComponent {
  presses = 0;

  constructor(
    public label: string,
    public size: object,
  ) {
    super();
  }

  build(): VisualNodeValue {
    const box = new Box(this.size as never, new Text(`${this.presses}`, 'label') as never);
    return new Pressable(box as never, () => this.setState(() => this.presses++), this.label) as unknown as VisualNodeValue;
  }
}

describe('a component in a share, inside a wrapper that takes its size (#2590)', () => {
  it('is not lowered without the wrapper, whose element fills the axes the component leaves free', async () => {
    const page = new Page(() => row(new Flexible(new Group(new Resizing() as never, { label: 'group' }) as never)));
    const container = mount(page);
    const { patched, whole } = await pressAndCompare(page, container, 'resize');
    expect(patched).toBe(whole);
    const group = container.querySelector('[role="group"]') as HTMLElement;
    expect(effectiveStyle({ attributes: { class: group.className } } as never)).toContain('justify-self: start');
  });

  it.each<[string, (resizing: Resizing) => unknown]>([
    ['an InView', (resizing) => new InView(resizing as never, () => {})],
    ['an AnimatedBuilder', (resizing) => new AnimatedBuilder(0, (() => resizing) as never, new MotionSpec(200, Curve.standard), null, 'none', null)],
    ['an AdaptiveNode', (resizing) => new AdaptiveNode(resizing as never, null, new Box({ width: { kind: 'fixed', value: 60 } } as never) as never)],
    ['a component', (resizing) => new Page(() => resizing as unknown as VisualNodeValue)],
  ])('nor when %s stands between the two', async (_, around) => {
    const resizing = new Resizing();
    const page = new Page(() => row(new Flexible(new Group(around(resizing) as never, { label: 'group' }) as never)));
    const container = mount(page);
    const { patched, whole } = await pressAndCompare(page, container, 'resize');
    expect(patched).toBe(whole);
    const group = container.querySelector('[role="group"]') as HTMLElement;
    expect(effectiveStyle({ attributes: { class: group.className } } as never)).toContain('justify-self: start');
  });

  it('is lowered alone with nothing left of the share another component stands in', async () => {
    const fixed = { width: { kind: 'fixed', value: 60 }, height: { kind: 'fixed', value: 24 } };
    const page = new Page(() => row(new Flexible(new Sized('fills', {})), new Flexible(new Sized('keeps', fixed))));
    const container = mount(page);
    await press(container, 'fills');
    const { lowered, patched, whole } = await pressAndCompare(page, container, 'keeps');
    expect(lowered).toBe(1);
    expect(patched).toBe(whole);
    const button = container.querySelector('[aria-label="keeps"]') as HTMLElement;
    expect(effectiveStyle({ attributes: { class: button.className } } as never)).toContain('align-self: start');
  });
});

/** A component that draws a box and, on every other press, a scroll view that states no height. */
class Turning extends StatefulComponent {
  scrolls: boolean;

  constructor(scrolls = false) {
    super();
    this.scrolls = scrolls;
  }

  build(): VisualNodeValue {
    const press = new Pressable(new Text('turn', 'label'), () => this.setState(() => (this.scrolls = !this.scrolls)), 'turn');
    return (this.scrolls ? new ScrollView(press as never) : new Box({} as never, press as never)) as unknown as VisualNodeValue;
  }
}

// A share stops at its row while it holds such a view, and a stack's layer is that view's height (#2697): what a component
// draws alone says which, as a whole lowering would.
describe('a component that turns into a scroll view with no height, and back', () => {
  const styleOf = (element: Element) => effectiveStyle({ attributes: { class: element.className } } as never);
  const view = (container: HTMLElement) => container.querySelector('[data-eq-scroll]');

  it.each<[string, (turning: Turning) => unknown]>([
    ['on its own', (turning) => turning],
    ['inside a component', (turning) => new Page(() => turning as unknown as VisualNodeValue)],
    ['inside an AnimatedBuilder', (turning) => new AnimatedBuilder(0, (() => turning) as never, new MotionSpec(200, Curve.standard), null, 'none', null)],
  ])('has its share of a row stop at the row, %s', async (_, around) => {
    const turning = new Turning();
    const page = new Page(() => row(new Flexible(around(turning) as never)));
    const container = mount(page);
    for (const scrolls of [true, false]) {
      const { patched, whole } = await pressAndCompare(page, container, 'turn');
      expect(patched).toBe(whole);
      expect(view(container) !== null).toBe(scrolls);
      const share = Array.from(container.querySelectorAll('div')).find((element) => styleOf(element).includes('flex: 1 1 0%'))!;
      expect(styleOf(share).includes('max-height: 100%')).toBe(scrolls);
    }
  });

  it('hugs its content as a layer of a stack, lowered alone', async () => {
    const turning = new Turning();
    const page = new Page(() => {
      const stack = new Stack();
      stack.add(new Theme(photonTheme as never, turning as never) as never);
      return stack as unknown as VisualNodeValue;
    });
    const container = mount(page);
    const { lowered, patched, whole } = await pressAndCompare(page, container, 'turn');
    expect(lowered).toBe(1);
    expect(patched).toBe(whole);
    expect(styleOf(view(container)!)).toContain('max-height: 100%');
  });
});

/** A page that draws three shares of a line, each under its item's key, and rotates them. */
class Shares extends StatefulComponent {
  order = ['a', 'b', 'c'];

  constructor(private readonly held: (counting: Sized) => unknown = (counting) => new Group(counting as never, { label: 'group' })) {
    super();
  }

  rotate(): void {
    this.setState(() => (this.order = [...this.order.slice(1), this.order[0]]));
  }

  rebuild(): void {
    this.setState(() => {});
  }

  build(): VisualNodeValue {
    const fixed = { width: { kind: 'fixed', value: 60 }, height: { kind: 'fixed', value: 24 } };
    const share = (id: string) => new Flexible(this.held(new Sized(id, id === 'b' ? fixed : {})) as never, 1, 0, 1, { key: id });
    return row(...this.order.map(share));
  }
}

// The two rules meet on the share's element: it carries the key the line reorders by (#2566), and it is the cell the child
// is placed in, through the wrapper around it (#2590).
describe('keyed shares of a line that reorders', () => {
  const parts = (container: HTMLElement) =>
    Array.from(container.querySelectorAll('button')).map((button) => {
      let held: HTMLElement = button;
      while (!effectiveStyle({ attributes: { class: held.parentElement!.className } } as never).includes('flex: 1 1 0%')) held = held.parentElement!;
      const style = effectiveStyle({ attributes: { class: held.className } } as never);
      return {
        name: button.getAttribute('aria-label')!,
        count: button.textContent,
        button,
        share: held.parentElement!,
        keepsItsSize: style.includes('justify-self: start') && style.includes('align-self: start'),
      };
    });

  it('moves each share whole, with its count, its focus and the size its child keeps in it', async () => {
    const page = new Shares();
    const container = mount(page as never);
    await press(container, 'a');
    await press(container, 'b');
    await press(container, 'b');
    const before = parts(container);
    before[1].button.focus();

    page.rotate();
    await nextFrame();

    const after = parts(container);
    expect(after.map(({ name, count }) => `${name}: ${count}`)).toEqual(['b: 2', 'c: 0', 'a: 1']);
    for (const { name, share, button } of after) {
      const old = before.find((part) => part.name === name)!;
      expect(share, `${name} keeps its element in the line`).toBe(old.share);
      expect(button, `${name} keeps its button`).toBe(old.button);
    }
    expect(document.activeElement).toBe(after[0].button);
    expect(after.map(({ keepsItsSize }) => keepsItsSize), 'only b states a size').toEqual([true, false, false]);
  });

  // A wrapper is sized by what the component in it states, so it is lowered with it; with none, the component is alone.
  it.each<[string, string, (counting: Sized) => unknown, boolean]>([
    ['a', 'on its own', (counting) => counting, true],
    ['b', 'on its own', (counting) => counting, true],
    ['a', 'inside a group', (counting) => new Group(counting as never, { label: 'group' }), false],
    ['b', 'inside a group', (counting) => new Group(counting as never, { label: 'group' }), false],
  ])('and draws %s again where it stands now, %s', async (id, _, held, alone) => {
    const page = new Shares(held);
    const container = mount(page as never);
    page.rotate();
    await nextFrame();
    const before = parts(container);

    const { lowered, patched, whole } = await pressAndCompare(page as never, container, id);

    if (alone) expect(lowered).toBe(1);
    expect(patched).toBe(whole);
    const after = parts(container);
    expect(after.map(({ name, count }) => `${name}: ${count}`)).toEqual(['b', 'c', 'a'].map((name) => `${name}: ${name === id ? 1 : 0}`));
    expect(after.map(({ button }) => button)).toEqual(before.map(({ button }) => button));
    expect(after.map(({ keepsItsSize }) => keepsItsSize)).toEqual([true, false, false]);
  });
});

/** A cell of a grid that counts its presses. */
class CellCounter extends StatefulComponent {
  count = 0;

  build(): VisualNodeValue {
    return new Pressable(new Text(`inner: ${this.count}`, 'label'), () => this.setState(() => this.count++), 'bump inner', null, false, null, 'gridCell') as unknown as VisualNodeValue;
  }
}

/** A day of a grid: a cell while it is free, and a label once it is taken. */
class Day extends StatefulComponent {
  taken = false;

  build(): VisualNodeValue {
    if (this.taken) return new Text('taken', 'label') as unknown as VisualNodeValue;
    return new Pressable(new Text('free', 'label'), () => this.setState(() => (this.taken = true)), 'take', null, false, null, 'gridCell') as unknown as VisualNodeValue;
  }
}

/** A component holding a counter of its own, both with a state that shows. */
class Holder extends StatefulComponent {
  count = 0;

  bump(): void {
    this.setState(() => this.count++);
  }

  build(): VisualNodeValue {
    holder ??= this;
    return column(new Text(`holder: ${this.count}`, 'label'), new Counter('inner'));
  }
}
let holder: Holder | null = null;

/** The instance each label's position keeps, for a component that declares a shortcut on its own key. */
const bound: Record<string, Bound> = {};

/** A component that declares a shortcut on the key its label names, from the start or only once bumped. */
class Bound extends StatefulComponent {
  label: string;
  late: boolean;
  count = 0;

  constructor(label: string, late = false) {
    super();
    this.label = label;
    this.late = late;
    bound[label] ??= this;
  }

  bump(): void {
    this.setState(() => this.count++);
  }

  adoptConfig(next: Bound): void {
    this.label = next.label;
    this.late = next.late;
  }

  build(): VisualNodeValue {
    const body = new Text(`${this.label}: ${this.count}`, 'label');
    if (this.late && this.count === 0) return body as unknown as VisualNodeValue;
    return new Shortcut(body, { key: this.label, modifiers: 4 } as never, () => {}) as unknown as VisualNodeValue;
  }
}

describe('a dirty element lowers its own subtree', () => {
  it('lowers the component that built and patches its DOM, and the DOM is the whole lowering’s', async () => {
    const page = new Page(() => column(new Counter('a'), new Counter('b')));
    const container = mount(page);

    const { lowered, patched, whole } = await pressAndCompare(page, container, 'bump a');

    expect(lowered, 'one component lowered: the one that built').toBe(1);
    expect(container.textContent).toContain('a: 1');
    expect(container.textContent).toContain('b: 0');
    expect(patched).toBe(whole);
  });

  it('does again what a parent did to its root: a presence names its motion on what a component drew', async () => {
    const page = new Page(() => row(new Flexible(new Presence(new Counter('a'))), new Counter('b')));
    const container = mount(page);

    const { lowered, patched, whole } = await pressAndCompare(page, container, 'bump a');

    expect(lowered).toBe(1);
    expect(patched, 'the motion class and the exit marker are on the patched element').toContain('eq-presence-fade');
    expect(patched).toContain('data-eq-exit="fade"');
    expect(patched).toBe(whole);
  });

  it('lowers the page whole when a parent reads what the component lowered to', async () => {
    // A shortcut joins its marker to the one its child already carries: the child is not its own.
    const page = new Page(() =>
      column(new Shortcut(new Counter('a'), { key: 'k', modifiers: 4 } as never, () => {}), new Counter('b')),
    );
    const container = mount(page);

    const { lowered, patched, whole } = await pressAndCompare(page, container, 'bump a');

    expect(lowered, 'the page lowered whole, and the counter beside it stood').toBe(1);
    expect(container.textContent).toContain('a: 1');
    expect(patched).toBe(whole);
  });

  // A grid ids its cells below the roots of the rows it is given (#2691), and a component inside a cell, or that is one,
  // holds nothing the grid wrote below its root.
  it.each([
    ['inside a cell', () => new Pressable(column(new Counter('inner')) as never, () => undefined, 'cell', null, false, null, 'gridCell')],
    ['that is a cell', () => new CellCounter()],
  ])('lowers a component %s of a grid alone', async (_, cell) => {
    const page = new Page(
      () => new Navigable(() => undefined, [row(cell(), new Counter('beside'))] as never, 'Rows') as unknown as VisualNodeValue,
    );
    const container = mount(page);
    await nextFrame();

    const { lowered, patched, whole } = await pressAndCompare(page, container, 'bump inner');

    expect(lowered).toBe(1);
    expect(patched).toBe(whole);
    expect(patched).toContain('inner: 1');
    expect(container.querySelector('[role="gridcell"]')!.id).toMatch(/-0-0$/);
  });

  it('counts a grid’s cells again when a component that was one draws something else', async () => {
    const cell = () => new Pressable(new Text('next', 'label'), () => undefined, 'next', null, false, null, 'gridCell');
    const page = new Page(
      () => new Navigable(() => undefined, [row(new Day(), cell())] as never, 'Days') as unknown as VisualNodeValue,
    );
    const container = mount(page);
    await nextFrame();
    expect(container.querySelector('[aria-label="next"]')!.id).toMatch(/-0-1$/);

    const { patched, whole } = await pressAndCompare(page, container, 'take');

    expect(patched).toContain('taken');
    expect(patched).toBe(whole);
    expect(container.querySelector('[aria-label="next"]')!.id).toMatch(/-0-0$/);
    expect(container.querySelectorAll('[id^="eq-cell-"]')).toHaveLength(1);
  });

  it('lowers each of two components that built, and nothing between them', async () => {
    const page = new Page(() => column(new Counter('a'), new Text('between', 'label'), new Counter('b')));
    const container = mount(page);
    const before = componentLowerings();

    kept.a.bump();
    kept.b.bump();
    await nextFrame();

    expect(componentLowerings() - before).toBe(2);
    const patched = container.innerHTML;
    expect(container.textContent).toContain('a: 1');
    expect(container.textContent).toContain('b: 1');
    page.rebuild();
    await nextFrame();
    expect(patched).toBe(container.innerHTML);
  });

  it('lowers a component and one inside it that both built as one subtree, from the outer', async () => {
    holder = null;
    const page = new Page(() => column(new Holder(), new Counter('other')));
    const container = mount(page);
    const before = componentLowerings();

    holder!.bump();
    kept.inner.bump();
    await nextFrame();

    expect(componentLowerings() - before, 'the holder and the counter inside it').toBe(2);
    const patched = container.innerHTML;
    expect(container.textContent).toContain('holder: 1');
    expect(container.textContent).toContain('inner: 1');
    page.rebuild();
    await nextFrame();
    expect(patched).toBe(container.innerHTML);
  });

  it('keeps the shortcuts the components it did not lower declared', async () => {
    const page = new Page(() =>
      column(
        new Shortcut(new Text('saves', 'label'), { key: 's', modifiers: 4 } as never, () => {}),
        new Counter('a'),
      ),
    );
    const container = mount(page);
    expect(activeShortcuts().map((binding) => binding.chord)).toEqual(['command+s']);

    const before = componentLowerings();
    await press(container, 'bump a');

    expect(componentLowerings() - before).toBe(1);
    expect(activeShortcuts().map((binding) => binding.chord)).toEqual(['command+s']);
  });

  it('lists the shortcuts of two components it lowered where a whole lowering lists them, around one between', async () => {
    // The later binding answers first, so the order decides which of two on one chord a keystroke reaches.
    const page = new Page(() =>
      column(
        new Bound('a'),
        new Shortcut(new Text('between', 'label'), { key: 'x', modifiers: 4 } as never, () => {}),
        new Bound('b'),
      ),
    );
    mount(page);
    const before = componentLowerings();

    bound.a.bump();
    bound.b.bump();
    await nextFrame();

    expect(componentLowerings() - before, 'the two components, each alone').toBe(2);
    const listed = activeShortcuts().map((binding) => binding.chord);
    page.rebuild();
    await nextFrame();
    expect(listed).toEqual(activeShortcuts().map((binding) => binding.chord));
    expect(listed).toEqual(['command+a', 'command+x', 'command+b']);
  });

  it('lowers the page whole when one of two components it lowered starts declaring a shortcut', async () => {
    const page = new Page(() =>
      column(
        new Bound('a'),
        new Shortcut(new Text('between', 'label'), { key: 'x', modifiers: 4 } as never, () => {}),
        new Bound('b', true),
      ),
    );
    mount(page);
    const before = componentLowerings();

    bound.a.bump();
    bound.b.bump();
    await nextFrame();

    expect(componentLowerings() - before, 'lowered alone, then the page whole, to list the new binding in its place').toBe(4);
    const listed = activeShortcuts().map((binding) => binding.chord);
    page.rebuild();
    await nextFrame();
    expect(listed).toEqual(activeShortcuts().map((binding) => binding.chord));
    expect(listed).toEqual(['command+a', 'command+x', 'command+b']);
  });

  it('lowers the page whole when the component starts declaring a shortcut it had no place for', async () => {
    class Saver extends StatefulComponent {
      armed = false;

      arm(): void {
        this.setState(() => (this.armed = true));
      }

      build(): VisualNodeValue {
        saver ??= this;
        const body = new Text(this.armed ? 'armed' : 'idle', 'label');
        return (this.armed
          ? new Shortcut(body, { key: 'k', modifiers: 4 } as never, () => {})
          : body) as unknown as VisualNodeValue;
      }
    }
    let saver: Saver | null = null;
    const page = new Page(() =>
      column(new Saver(), new Shortcut(new Text('saves', 'label'), { key: 's', modifiers: 4 } as never, () => {})),
    );
    const container = mount(page);
    const before = componentLowerings();

    saver!.arm();
    await nextFrame();

    expect(componentLowerings() - before, 'lowered alone, then the page whole, to list the new binding in its place').toBe(2);
    const listed = activeShortcuts().map((binding) => binding.chord);
    page.rebuild();
    await nextFrame();
    expect(listed).toEqual(activeShortcuts().map((binding) => binding.chord));
    expect(container.textContent).toContain('armed');
  });
});

/** Presses the button `label` names wherever it is drawn: a layer is drawn outside the page's box. */
async function pressAnywhere(label: string): Promise<void> {
  const trigger = Array.from(document.querySelectorAll('button')).find(
    (button) => button.getAttribute('aria-label') === label,
  ) as HTMLElement;
  trigger.click();
  await nextFrame();
}

/** A component that holds an anchored panel and closes it when it is pressed. */
class Closer extends StatefulComponent {
  open = true;

  build(): VisualNodeValue {
    const anchor = new Pressable(new Text('closer', 'label'), () => this.setState(() => (this.open = false)), 'close');
    return new Anchored(anchor, new Counter('panel'), 'bottomStart', null, 4, this.open) as unknown as VisualNodeValue;
  }
}

/**
 * A patch draws only the components lowered again, and the owner's frame judges the layers among them
 * and no other (#1575). A patch used to end a frame that showed none of the page's open layers, so an
 * overlay or an anchored panel elsewhere on the page had its components unmounted while its DOM stayed,
 * dead: a press inside it changed nothing.
 */
describe('a patch leaves the layers it did not draw', () => {
  it('keeps an open overlay outside the component it lowered mounted, and live', async () => {
    const page = new Page(() => column(new Counter('a'), new Overlay(new Counter('b'), false)));
    mount(page);
    await nextFrame();

    await pressAnywhere('bump a');
    await pressAnywhere('bump a');
    expect(unmounted, 'the overlay outside the patched counter keeps its counter').toEqual([]);

    await pressAnywhere('bump b');
    expect(document.body.textContent).toContain('a: 2');
    expect(document.body.textContent).toContain('b: 1');
    expect(unmounted).toEqual([]);
  });

  it('keeps an open anchored panel outside the component it lowered mounted, and live', async () => {
    const anchored = () => new Anchored(new Text('anchor', 'label'), new Counter('c'), 'bottomStart', null, 4, true);
    const page = new Page(() => column(new Counter('a'), anchored()));
    mount(page);
    await nextFrame();

    await pressAnywhere('bump a');
    expect(unmounted, 'the panel outside the patched counter keeps its counter').toEqual([]);

    await pressAnywhere('bump c');
    expect(document.body.textContent).toContain('c: 1');
    expect(unmounted).toEqual([]);
  });

  it('still takes out a panel that closed in the component it lowered', async () => {
    const page = new Page(() => column(new Counter('a'), new Closer()));
    mount(page);
    await nextFrame();
    expect(document.body.textContent).toContain('panel: 0');

    const before = componentLowerings();
    await pressAnywhere('close');

    expect(componentLowerings() - before, 'the closer alone lowered again: a patch').toBe(1);
    expect(unmounted, 'the closed panel left with its counter').toEqual(['panel']);
  });
});

describe('a patch finds the DOM it patches', () => {
  it('refuses a patch whose element is not where the tree says, as after a hydration that wrote no empty text', () => {
    const text = (content: string): HtmlNode => ({ tag: '#text', attributes: {}, events: {}, children: [], textContent: content });
    const span: HtmlNode = { tag: 'span', attributes: {}, events: {}, children: [text('a')] };
    const tail: HtmlNode = { tag: 'em', attributes: {}, events: {}, children: [text('b')] };
    const tree: HtmlNode = { tag: 'div', attributes: {}, events: {}, children: [text(''), span, tail] };
    const container = document.createElement('div');
    document.body.appendChild(container);
    const manager = new RenderManager();
    manager.mount(tree, container);
    // The markup the server wrote for an empty text has no node for it.
    container.firstChild!.removeChild(container.firstChild!.firstChild!);

    const next: HtmlNode = { tag: 'span', attributes: { class: 'patched' }, events: {}, children: [text('a!')] };
    expect(manager.patch(span, next)).toBe(false);
    expect(container.innerHTML).toBe('<div><span>a</span><em>b</em></div>');
  });
});

