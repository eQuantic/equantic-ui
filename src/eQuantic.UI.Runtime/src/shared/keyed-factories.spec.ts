/**
 * A node keyed through its factory keeps its element when its siblings move (#2500). Every factory takes the node's key
 * as its last tail, the key reaches the lowering and the DOM reconciler, and a rebuild that reorders a list moves each
 * keyed item's element instead of handing it to another item: the element the person focused is still the one
 * focused, on the same item. Without keys, the elements stay at their places and each takes the item now there, so the
 * focus lands on another item.
 *
 * The whole path runs here: the factory twins (`UI$column`, `UI$pressable`, `UI$text`), the component's rebuild, the
 * lowering and the real reconciler, in a DOM that drops the focus of a node `insertBefore` moves, as Chromium does.
 */
import { describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import { Column } from './vocabulary';
import { Space } from './value-types';
import { UI$column } from './components/UI$column';
import { UI$pressable } from './components/UI$pressable';
import { UI$text } from './components/UI$text';

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

/** A list of three items, each a button labelled by its id, keyed by it or not. */
class Items extends StatefulComponent {
  order = ['a', 'b', 'c'];

  constructor(private readonly keyed: boolean) {
    super();
  }

  rotate(): void {
    this.setState(() => {
      this.order = [...this.order.slice(1), this.order[0]];
    });
  }

  build(): Column {
    return UI$column(new Space(), 'start', 'stretch', false, null, null, undefined, undefined, null, undefined, null,
      this.order.map((id) =>
        UI$pressable(UI$text(id), () => {}, `item ${id}`, null, false, null, 'button', true, false, null,
          this.keyed ? id : null)));
  }
}

async function mounted(keyed: boolean): Promise<{ items: Items; container: HTMLElement }> {
  document.body.innerHTML = '';
  const container = document.createElement('div');
  document.body.appendChild(container);
  const items = new Items(keyed);
  items.mount(container);
  await nextFrame();
  return { items, container };
}

const byLabel = (container: HTMLElement) =>
  new Map(Array.from(container.querySelectorAll<HTMLElement>('[aria-label^="item "]')).map((element) => [
    element.getAttribute('aria-label')!,
    element,
  ]));

const labels = (container: HTMLElement) =>
  Array.from(container.querySelectorAll('[aria-label^="item "]')).map((element) => element.getAttribute('aria-label'));

describe('a list keyed through its factories', () => {
  it('moves each item element with its item, and the focus stays on the item the person was in', async () => {
    const { items, container } = await mounted(true);
    const before = byLabel(container);
    before.get('item a')!.focus();

    items.rotate();
    await nextFrame();

    expect(labels(container)).toEqual(['item b', 'item c', 'item a']);
    const after = byLabel(container);
    for (const [label, element] of before) expect(after.get(label), `${label} keeps its element`).toBe(element);
    expect(document.activeElement, 'the focus moved with its item').toBe(before.get('item a'));
  });

  it('moves an element with moveBefore where the browser has it, which keeps it whole', async () => {
    const { items, container } = await mounted(true);
    const moved: string[] = [];
    const proto = Element.prototype as Element & { moveBefore?: (node: Node, child: Node | null) => void };
    proto.moveBefore = function (this: Element, node: Node, child: Node | null) {
      moved.push((node as Element).getAttribute?.('aria-label') ?? '');
      this.insertBefore(node, child);
    };
    try {
      items.rotate();
      await nextFrame();
    } finally {
      delete proto.moveBefore;
    }

    expect(labels(container)).toEqual(['item b', 'item c', 'item a']);
    expect(moved, 'the one element out of order is moved, and by moveBefore').toEqual(['item a']);
  });

  it('without keys, hands each element to the item now at its place, and the focus to another item', async () => {
    const { items, container } = await mounted(false);
    const first = container.querySelector<HTMLElement>('[aria-label^="item "]')!;
    first.focus();

    items.rotate();
    await nextFrame();

    expect(labels(container)).toEqual(['item b', 'item c', 'item a']);
    expect(container.querySelector('[aria-label^="item "]'), 'the first element stays first').toBe(first);
    expect(document.activeElement?.getAttribute('aria-label'), 'the focus stayed at its place').toBe('item b');
  });
});
