/**
 * What an ancestor writes on its child's own element BY WHAT THE CHILD SAYS ITSELF (#2309): the direction of a section,
 * the group a named list or zone is to a reader and the Tab stop of an item the keyboard picks up, each only where the
 * child says none, and the pointer a dragged surface takes, whatever the child said. The child may be a component, and a
 * component is lowered again alone when its own state changes, so what it says about itself can come or go with no
 * ancestor lowering again. The DOM it leaves is the DOM a whole-page lowering leaves, and it is still lowered ALONE: a
 * section must not cost its page a whole lowering on every press inside it.
 */

import { beforeEach, describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import { componentLowerings } from './lowered-records';
import { effectiveStyle } from './style-atomizer';
import type { VisualNodeValue } from './nodes';
import { Sortable, SortableItem } from './sortable-nodes';
import { Adjustable, Column, Directionality, DragDismiss, Draggable, Pressable, Text } from './vocabulary';
import { DragItem, DropZone } from './zone-nodes';

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

type Tree = () => unknown;

/** The component under test, as the page keeps it: the first made, which the engine keeps. */
let changing: Changes | null = null;

/** A component that builds one tree until its state changes, and another from then on. */
class Changes extends StatefulComponent {
  changed = false;

  constructor(
    private readonly before: Tree,
    private readonly after: Tree,
  ) {
    super();
    changing ??= this;
  }

  change(): void {
    this.setState(() => (this.changed = true));
  }

  build(): VisualNodeValue {
    return (this.changed ? this.after() : this.before()) as VisualNodeValue;
  }
}

/** A component whose build returns another, so the two share one root. */
class Wraps extends StatefulComponent {
  constructor(private inner: Tree) {
    super();
  }

  adoptConfig(next: Wraps): void {
    this.inner = next.inner;
  }

  build(): VisualNodeValue {
    return this.inner() as VisualNodeValue;
  }
}

/** A component beside the section that never changes: it lowers only when the whole page does. */
class Still extends StatefulComponent {
  build(): VisualNodeValue {
    return new Text('still', 'label') as unknown as VisualNodeValue;
  }
}

class Page extends StatefulComponent {
  constructor(private readonly tree: Tree) {
    super();
  }

  build(): VisualNodeValue {
    return column(this.tree(), new Still()) as VisualNodeValue;
  }

  /** Something no build is told of changes (a theme, a language): the page builds and lowers whole. */
  rebuild(): void {
    this._scheduleRender();
  }
}

function column(...children: unknown[]): unknown {
  const node = new Column(0);
  for (const child of children) node.add(child as never);
  return node;
}

const words = () => new Text('words', 'label');
const button = () => new Pressable(words(), () => {}, 'press');
const plain = () => column(words());
const ltr = () => new Directionality('leftToRight', words());
const rtl = (child: unknown) => new Directionality('rightToLeft', child as never);
/** A tree that says its own role. */
const tabs = () => new Adjustable(plain() as never, () => {}, null, 'tablist', null, 'horizontal', 'tabs');

/** Mounts `tree`, changes the component in it, and has the page lower whole for the DOM to compare with. */
async function changeAndCompare(tree: Tree) {
  const page = new Page(tree);
  const container = document.createElement('div');
  document.body.appendChild(container);
  page.mount(container);
  const first = container.innerHTML;
  const before = componentLowerings();
  changing!.change();
  await nextFrame();
  const lowered = componentLowerings() - before;
  const patched = container.innerHTML;
  page.rebuild();
  await nextFrame();
  return { first, lowered, patched, whole: container.innerHTML };
}

beforeEach(() => {
  document.body.innerHTML = '';
  changing = null;
});

interface Case {
  readonly name: string;
  /** The tree, given the component whose state changes. */
  readonly around: (child: unknown) => unknown;
  readonly before: Tree;
  readonly after: Tree;
  /** What the whole lowering says after the change, which the patch must have written by itself. */
  readonly says: string;
  /** What it must not say. */
  readonly not?: string;
}

const sortable = (child: unknown) =>
  new Sortable(child as never, 'list', () => {}, null, null, '', 'vertical', false, null, null, true, 'Tasks');
const zone = (child: unknown) =>
  new DropZone(child as never, 'zone', () => {}, null, '', undefined, null, null, null, true, 'Board');

const bookmarked = (node: unknown) => Object.assign(node as object, { bookmark: 'here' });

/** What the classes an element's markup carries declare, whatever they are named. */
const styleOf = (markup: string): string => effectiveStyle({ attributes: { class: /class="([^"]*)"/.exec(markup)?.[1] } });
const element = (container: string) => container.slice(container.indexOf('>') + 1, container.indexOf('>', container.indexOf('>') + 1));

const CASES: readonly Case[] = [
  { name: "a section's direction, when the child's own goes", around: rtl, before: ltr, after: words, says: 'dir="rtl"' },
  { name: "a section's direction, when the child gains its own", around: rtl, before: words, after: ltr, says: 'dir="ltr"', not: 'dir="rtl"' },
  { name: 'the nearest of two sections, when the child\'s own goes', around: (child) => rtl(new Directionality('leftToRight', child as never)), before: () => rtl(words()), after: words, says: 'dir="ltr"', not: 'dir="rtl"' },
  { name: "a sorted item's Tab stop, when the child stops being a button", around: (child) => new SortableItem(child as never, 'a'), before: button, after: plain, says: 'tabindex="0"' },
  { name: "a sorted item's Tab stop, when the child becomes a button", around: (child) => new SortableItem(child as never, 'a'), before: plain, after: button, says: '<button', not: 'tabindex="0"' },
  { name: "a dragged item's Tab stop, when the child stops being a button", around: (child) => new DragItem(child as never, 'a'), before: button, after: plain, says: 'tabindex="0"' },
  { name: "a dragged item's Tab stop, when the child becomes a button", around: (child) => new DragItem(child as never, 'a'), before: plain, after: button, says: '<button', not: 'tabindex="0"' },
  { name: "a named list's group, when the child's own role goes", around: sortable, before: tabs, after: plain, says: 'role="group"' },
  { name: "a named list's group, when the child gains a role", around: sortable, before: plain, after: tabs, says: 'role="tablist"', not: 'role="group"' },
  { name: "a named zone's group, when the child's own role goes", around: zone, before: tabs, after: plain, says: 'role="group"' },
  { name: "a named zone's group, when the child gains a role", around: zone, before: plain, after: tabs, says: 'role="tablist"', not: 'role="group"' },
  { name: "a dragged surface's pointer, when the child stops taking it", around: (child) => new Draggable(child as never, null, 'vertical', 0, 0, 0, () => {}, false, false), before: button, after: plain, says: 'data-eq-drag="y"' },
  { name: "a dismissed surface's pointer, when the child stops taking it", around: (child) => new DragDismiss(child as never, () => {}), before: button, after: plain, says: 'data-eq-drag-dismiss' },
];

describe('what an ancestor writes by what its child says itself', () => {
  it.each(CASES)('$name', async ({ around, before, after, says, not }) => {
    const { first, lowered, patched, whole } = await changeAndCompare(() => around(new Changes(before, after)));

    expect(whole).not.toBe(first);
    expect(whole).toContain(says);
    if (not) expect(whole).not.toContain(not);
    expect(patched, 'the component drawn again alone leaves what the page drawn whole leaves').toBe(whole);
    expect(lowered, 'the component lowered alone, and nothing else').toBe(1);
  });

  it.each(CASES)('$name, through a component that shares its root', async ({ around, before, after, says }) => {
    const { patched, whole } = await changeAndCompare(() => around(new Wraps(() => new Changes(before, after))));

    expect(whole).toContain(says);
    expect(patched).toBe(whole);
  });

  it.each(CASES)('$name, when the change is of the component that builds the one at the root', async ({ around, before, after, says }) => {
    const { lowered, patched, whole } = await changeAndCompare(() =>
      around(new Changes(() => new Wraps(before), () => new Wraps(after))),
    );

    expect(whole).toContain(says);
    expect(patched).toBe(whole);
    expect(lowered, 'the component that changed and the one it builds').toBe(2);
  });

  it.each([
    { name: 'a sorted item', around: (child: unknown) => new SortableItem(child as never, 'a') },
    { name: 'a dragged item', around: (child: unknown) => new DragItem(child as never, 'a') },
  ])('$name takes the pointer after its child stops taking it itself', async ({ around }) => {
    const { patched } = await changeAndCompare(() => around(new Changes(button, plain)));

    const item = styleOf(element(patched));
    expect(item).toContain('pointer-events: auto');
    expect(item, 'the two would leave the answer to the order of the rules').not.toContain('pointer-events: none');
  });

  it.each([
    {
      name: 'a sorted item',
      around: (child: unknown) => new SortableItem(child as never, 'a', true, '', 0, { bookmark: 'here' }),
    },
    {
      name: 'a dragged item',
      around: (child: unknown) => new DragItem(child as never, 'a', true, '', { bookmark: 'here' }),
    },
    { name: 'a dismissed surface', around: (child: unknown) => bookmarked(new DragDismiss(child as never, () => {})) },
    { name: 'a named list', around: (child: unknown) => bookmarked(sortable(child)) },
  ])('$name that is bookmarked still draws the component alone', async ({ around }) => {
    // The bookmark's class is appended behind the ones the rule sorted, so the two are done again in that order.
    const { first, lowered, patched, whole } = await changeAndCompare(() => around(new Changes(button, plain)));

    expect(whole).not.toBe(first);
    expect(whole).toContain('id="here"');
    expect(patched).toBe(whole);
    expect(lowered).toBe(1);
  });

  it('is written again on every later change, not on the first alone', async () => {
    let turn = 0;
    const trees = [ltr, words, ltr, words];
    class Turns extends StatefulComponent {
      constructor() {
        super();
        turns ??= this;
      }
      next(): void {
        this.setState(() => turn++);
      }
      build(): VisualNodeValue {
        return trees[turn]() as unknown as VisualNodeValue;
      }
    }
    let turns: Turns | null = null;
    const page = new Page(() => rtl(new Turns()));
    const container = document.createElement('div');
    document.body.appendChild(container);
    page.mount(container);
    const seen = [container.querySelector('[dir]')!.getAttribute('dir')];
    for (let step = 1; step < trees.length; step++) {
      const before = componentLowerings();
      turns!.next();
      await nextFrame();
      expect(componentLowerings() - before).toBe(1);
      seen.push(container.querySelector('[dir]')!.getAttribute('dir'));
    }
    expect(seen).toEqual(['ltr', 'rtl', 'ltr', 'rtl']);
  });
});
