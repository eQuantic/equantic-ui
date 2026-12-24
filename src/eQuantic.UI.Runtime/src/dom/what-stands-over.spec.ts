/**
 * What takes a carried item is what a press at the same point would reach (#2834): a zone or a sortable list under
 * something that draws or answers there takes nothing, and what it holds itself never covers it. Photon's
 * `WhatStandsOverADropZoneTests` asks the same over the same boxes. jsdom lays nothing out and hit-tests nothing, so
 * `elementsFromPoint` answers from the boxes the page would draw, in paint order, leaving out what the pointer goes
 * through; `tests/e2e/tests/what-stands-over.spec.ts` asks a real browser.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import { photonTheme } from '../shared/design-system.generated';
import { setPhotonTheme } from '../shared/photon-context';
import { Anchored, Box, BoxStyle, Positioned, Pressable, Stack } from '../shared/vocabulary';
import { Listener } from '../shared/listener-node';
import { Sortable, SortableItem } from '../shared/sortable-nodes';
import { DragItem, DropZone } from '../shared/zone-nodes';
import type { SortDrop, ZoneDrop } from '../shared/value-types';
import { resetDropZoneController } from './drop-zone';
import { resetSortableController } from './sortable';

setPhotonTheme(photonTheme);

type Holder = 'zone' | 'list';
type Over =
  | 'nothing'
  | 'a box'
  | 'a box that draws nothing'
  | 'a button that draws nothing'
  | 'an anchored panel'
  | 'its own box'
  | 'its own listener'
  | 'a holder of another group'
  | 'an opaque listener'
  | 'a holder that is off'
  | 'its own panel'
  | 'its own holder of another group';

let heard: string[] = [];

const filled = (width: number, height: number) => new Box(new BoxStyle({ width, height, background: photonTheme.surface }));
const empty = (width: number, height: number) => new Box(new BoxStyle({ width, height }));

/** An open panel of 200 by 100 that draws nothing of its own. */
const panel = () => new Anchored(empty(200, 1) as never, empty(200, 100) as never, 'bottomStart', null, 0, true);

function holding(holder: Holder, child: unknown, id: string, group: string, enabled = true): unknown {
  const took = (drop: ZoneDrop | SortDrop) => void heard.push(`${id} took ${drop.item}`);
  const onHovered = (drop: ZoneDrop | SortDrop | null) => void heard.push(drop === null ? `${id} left` : `${id} hovered`);
  return holder === 'zone'
    ? new DropZone(child as never, id, took, null, { group, onHovered, enabled })
    : Object.assign(new Sortable(child as never, id, took), { group, onHovered, enabled });
}

/** A holder 400 by 400 with an item 100 by 48 at its top, and `over` on it from 200 down and 100 across, 200 by 100. */
class Page extends StatefulComponent {
  constructor(
    private readonly holder: Holder,
    private readonly over: Over,
  ) {
    super();
  }

  build(): never {
    const item =
      this.holder === 'zone' ? new DragItem(filled(100, 48) as never, 'dentist') : new SortableItem(filled(100, 48) as never, 'dentist');
    const lower = (node: unknown) => new Positioned(node as never, 200, null, null, 100) as never;
    const held = new Stack();
    held.add(new Positioned(item as never, 0, null, null, 0) as never);
    if (this.over === 'its own box') held.add(lower(filled(200, 100)));
    if (this.over === 'its own listener') held.add(lower(new Listener(filled(200, 100) as never)));
    if (this.over === 'its own panel') held.add(lower(panel()));
    if (this.over === 'its own holder of another group') held.add(lower(holding(this.holder, filled(200, 100), 'inner', 'else')));
    const page = new Stack();
    page.add(holding(this.holder, held, 'page', 'week') as never);
    const on = this.on();
    if (on) page.add(lower(on));
    return page as never;
  }

  private on(): unknown {
    switch (this.over) {
      case 'a box':
        return filled(200, 100);
      case 'a box that draws nothing':
        return empty(200, 100);
      case 'a button that draws nothing':
        return new Pressable(empty(200, 100) as never, () => undefined);
      case 'an anchored panel':
        return panel();
      case 'a holder of another group':
        return holding(this.holder, filled(200, 100), 'other', 'else');
      case 'a holder that is off':
        return holding(this.holder, empty(200, 100), 'other', 'week', false);
      case 'an opaque listener':
        return Object.assign(new Listener(empty(200, 100) as never), { behavior: 'opaque' });
      default:
        return null;
    }
  }
}

/** An item of the first of two holders side by side, 100 wide each, which reaches 60 into the second. */
class Neighbours extends StatefulComponent {
  constructor(private readonly holder: Holder) {
    super();
  }

  build(): never {
    const wide = filled(160, 48) as never;
    const held = new Stack();
    held.add(
      new Positioned(
        (this.holder === 'zone' ? new DragItem(wide, 'dentist') : new SortableItem(wide, 'dentist')) as never,
        0,
        null,
        null,
        0,
      ) as never,
    );
    const page = new Stack();
    page.add(new Positioned(holding(this.holder, new Stack(), 'second', 'week') as never, 0, null, null, 100) as never);
    page.add(new Positioned(holding(this.holder, held, 'first', 'week') as never, 0, null, null, 0) as never);
    return page as never;
  }
}

type Drawn = { left: number; top: number; width: number; height: number };

function give(element: Element | null | undefined, box: Drawn): void {
  if (!element) throw new Error('The page drew no such element.');
  boxes.set(element, box);
  element.getBoundingClientRect = () =>
    ({ ...box, right: box.left + box.width, bottom: box.top + box.height, x: box.left, y: box.top }) as DOMRect;
}

const boxes = new Map<Element, Drawn>();

/** What the browser answers at a point, topmost first: what is drawn there, in the reverse of the document's order. */
function hitTest(): void {
  document.elementsFromPoint = (x, y) =>
    Array.from(document.querySelectorAll('*'))
      .filter((element) => {
        const b = boxes.get(element);
        return b && x >= b.left && x < b.left + b.width && y >= b.top && y < b.top + b.height && !element.closest('[inert]');
      })
      .reverse();
}

function mount(component: StatefulComponent): HTMLElement {
  const container = document.createElement('div');
  document.body.appendChild(container);
  component.mount(container);
  hitTest();
  return container;
}

const MARK = { zone: 'data-eq-zone', list: 'data-eq-sort' };

function send(target: EventTarget, type: string, x: number, y: number): void {
  target.dispatchEvent(new PointerEvent(type, { clientX: x, clientY: y, bubbles: true, cancelable: true, pointerType: 'mouse', button: 0 }));
}

/** Carries the item by a mouse from its corner to (`x`, `y`), and lets it go there. */
function carry(container: HTMLElement, holder: Holder, x: number, y: number): void {
  send(container.querySelector(`[${MARK[holder]}-item]`)!, 'pointerdown', 10, 10);
  send(document, 'pointermove', 20, 20);
  send(document, 'pointermove', x, y);
  send(document, 'pointerup', x, y);
}

/** The page drawn: the holder and its item where they stand, and every element of what is over it on its box. */
function open(holder: Holder, over: Over): HTMLElement {
  const container = mount(new Page(holder, over));
  const held = container.querySelector(`[${MARK[holder]}-id="page"]`)!;
  give(held, { left: 0, top: 0, width: 400, height: 400 });
  give(container.querySelector(`[${MARK[holder]}-item]`), { left: 0, top: 0, width: 100, height: 48 });
  const lower = { left: 100, top: 200, width: 200, height: 100 };
  const layers = (stack: Element) => Array.from(stack.children);
  const on = over.startsWith('its own') ? layers(held)[1] : layers(container.firstElementChild!)[1];
  const drawn = over.endsWith('panel') ? on.querySelector('.eq-anchor-panel') : on;
  if (drawn) for (const element of [drawn, ...Array.from(drawn.querySelectorAll('*'))]) give(element, lower);
  if (['a box', 'its own box', 'its own listener', 'a holder of another group', 'its own holder of another group'].includes(over)) fill(drawn!);
  return container;
}

/** The fill of the innermost box: its class names a rule of the page's sheet, which jsdom has not. */
function fill(drawn: Element): void {
  let at = drawn;
  while (at.firstElementChild) at = at.firstElementChild;
  (at as HTMLElement).style.backgroundColor = 'rgb(255, 255, 255)';
}

describe('what stands over a zone or a sortable list, while an item is carried (#2834)', () => {
  beforeEach(() => {
    vi.stubGlobal('requestAnimationFrame', () => 0);
    vi.stubGlobal('cancelAnimationFrame', () => undefined);
  });

  afterEach(async () => {
    // A carry's swallowed click is waited for for 50 ms: the next case's first press is not its.
    await new Promise((resolve) => setTimeout(resolve, 60));
    resetDropZoneController();
    resetSortableController();
    vi.unstubAllGlobals();
    document.body.innerHTML = '';
    boxes.clear();
    heard = [];
  });

  describe.each(['zone', 'list'] as Holder[])('a %s', (holder) => {
    it.each(['a box', 'a button that draws nothing', 'an anchored panel', 'a holder of another group', 'an opaque listener', 'its own panel'] as Over[])(
      'takes nothing under %s, and is not hovered there',
      (over) => {
        carry(open(holder, over), holder, 200, 250);

        expect(heard.filter((said) => said.includes('took'))).toEqual([]);
        expect(heard[heard.length - 1]).toBe('page left');
      },
    );

    it.each([
      'nothing',
      'a box that draws nothing',
      'its own box',
      'its own listener',
      'its own holder of another group',
      'a holder that is off',
    ] as Over[])('takes the item through %s', (over) => {
      carry(open(holder, over), holder, 200, 250);

      expect(heard[heard.length - 1]).toBe('page took dentist');
    });

    it('takes the item beside what stands over it', () => {
      carry(open(holder, 'a box'), holder, 50, 250);

      expect(heard[heard.length - 1]).toBe('page took dentist');
    });

    it('is not covered by the item, dimmed where it stood, nor by the copy under the pointer', () => {
      const container = mount(new Neighbours(holder));
      give(container.querySelector(`[${MARK[holder]}-id="second"]`), { left: 100, top: 0, width: 100, height: 400 });
      give(container.querySelector(`[${MARK[holder]}-id="first"]`), { left: 0, top: 0, width: 100, height: 400 });
      const item = container.querySelector(`[${MARK[holder]}-item]`)!;
      give(item, { left: 0, top: 0, width: 160, height: 48 });
      fill(item);

      send(item, 'pointerdown', 10, 10);
      send(document, 'pointermove', 130, 20);
      const copy = document.querySelector('[aria-hidden="true"][inert]');
      expect(copy, 'the copy').not.toBeNull();
      for (const element of [copy!, ...Array.from(copy!.querySelectorAll('*'))]) give(element, { left: 120, top: 10, width: 160, height: 48 });
      send(document, 'pointermove', 131, 20);
      send(document, 'pointerup', 131, 20);

      expect(heard.filter((said) => said.includes('took'))).toEqual(['second took dentist']);
    });
  });
});
