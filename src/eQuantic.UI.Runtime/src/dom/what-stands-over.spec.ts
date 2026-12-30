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
import { Anchored, Box, BoxStyle, Pinned, Positioned, Pressable, Row, ScrollView, Stack } from '../shared/vocabulary';
import { Listener } from '../shared/listener-node';
import { Overlay } from '../shared/overlay-nodes';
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
  | 'its own dialog'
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

/** An item 100 by 48, in a box a holder can hold it in. */
function itemIn(holder: Holder): unknown {
  const card = filled(100, 48) as never;
  const held = new Stack();
  held.add(holder === 'zone' ? new DragItem(card, 'dentist') : new SortableItem(card, 'dentist'));
  return held;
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
    if (this.over === 'its own dialog') held.add(lower(new Overlay(filled(200, 100) as never)));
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

/** Two holders side by side, and a bar the first holds over both, fixed to the window's top: drawn over the first 100, and
 * empty from there on. `under` draws another bar over that one, and the second holder scrolls. */
class Barred extends StatefulComponent {
  constructor(
    private readonly holder: Holder,
    private readonly under = false,
  ) {
    super();
  }

  build(): never {
    const bar = new Row();
    bar.add(filled(100, 40) as never);
    bar.add(empty(500, 40) as never);
    const held = new Stack();
    held.add(new Positioned(itemIn(this.holder) as never, 80, null, null, 0) as never);
    held.add(Object.assign(new Pinned(bar as never), { float: true }) as never);
    const page = new Row();
    page.add(holding(this.holder, held, 'first', 'week') as never);
    const second = holding(this.holder, new Stack(), 'second', 'week') as never;
    page.add((this.under ? new ScrollView(second) : second) as never);
    if (!this.under) return page as never;
    const covered = new Stack();
    covered.add(page as never);
    covered.add(filled(600, 40) as never);
    return covered as never;
  }
}

/** The bar and the holders drawn: the bar fixed over the page, the second holder included, though it is written before it.
 * What is drawn over the bar in its turn, `above`, is found first. */
function drawBarred(container: HTMLElement, holder: Holder, above: Element | null = null): void {
  const held = (id: string) => container.querySelector(`[${MARK[holder]}-id="${id}"]`)!;
  give(held('first'), { left: 0, top: 0, width: 200, height: 400 });
  give(held('second'), { left: 200, top: 0, width: 200, height: 400 });
  give(container.querySelector(`[${MARK[holder]}-item]`), { left: 0, top: 80, width: 100, height: 48 });
  const bar = held('first').lastElementChild!;
  const whole = [bar, ...Array.from(bar.querySelectorAll('*'))];
  for (const element of whole) give(element, { left: 0, top: 0, width: 600, height: 40 });
  const [drawn, rest] = Array.from(whole.find((element) => element.childElementCount === 2)!.children);
  give(drawn, { left: 0, top: 0, width: 100, height: 40 });
  give(rest, { left: 100, top: 0, width: 500, height: 40 });
  fill(drawn);
  const inOrder = document.elementsFromPoint;
  const layer = (element: Element): number => (above?.contains(element) ? 2 : bar.contains(element) ? 1 : 0);
  document.elementsFromPoint = (x, y) => inOrder.call(document, x, y).sort((one, other) => layer(other) - layer(one));
}

/** A holder whose item stands in a panel open over it, which a press outside closes: `veil` draws what is outside it. */
class Tray extends StatefulComponent {
  constructor(
    private readonly holder: Holder,
    private readonly veil: boolean,
  ) {
    super();
  }

  build(): never {
    const item = itemIn(this.holder);
    const tray = holding(this.holder, item, 'panel', 'week') as never;
    const style = this.veil ? new BoxStyle({ background: photonTheme.surface }) : null;
    const page = new Stack();
    page.add(holding(this.holder, new Stack(), 'page', 'week') as never);
    page.add(
      new Anchored(empty(100, 1) as never, tray, 'bottomStart', null, 0, true, () => undefined, false, false, 'none', -1, false, style) as never,
    );
    return page as never;
  }
}

type Edge =
  | 'a pinned header'
  | 'a header drawn over it'
  | 'a dialog'
  | 'its own end'
  | 'its own end in a page that scrolls'
  | 'a header over a page that scrolls'
  | 'notes';

/** Two holders of one group, and what scrolls: the second with a header at the top of its scroller, pinned in it or drawn
 * over it, or with a dialog there, or the first, the item's own, beside a bar the page draws under it, or inside a page
 * that scrolls too, which has the second in it and a header over it. Or notes that scroll, beside the only holder there is. */
class Scrolled extends StatefulComponent {
  constructor(
    private readonly holder: Holder,
    private readonly edge: Edge,
  ) {
    super();
  }

  build(): never {
    const item = itemIn(this.holder);
    const from = holding(this.holder, item, 'from', 'week') as never;
    const page = new Stack();
    if (this.edge === 'its own end') {
      page.add(new ScrollView(from) as never);
      page.add(filled(400, 100) as never);
      return page as never;
    }
    if (this.edge === 'its own end in a page that scrolls') {
      page.add(new ScrollView(from) as never);
      return new ScrollView(page as never) as never;
    }
    if (this.edge === 'a header over a page that scrolls') {
      page.add(new ScrollView(from) as never);
      page.add(holding(this.holder, new Stack(), 'tall', 'week') as never);
      const headed = new Stack();
      headed.add(new ScrollView(page as never) as never);
      headed.add(filled(200, 40) as never);
      return headed as never;
    }
    if (this.edge === 'notes') {
      page.add(from);
      page.add(new ScrollView(filled(200, 1200) as never) as never);
      return page as never;
    }
    const column = new Stack();
    column.add(holding(this.holder, new Stack(), 'tall', 'week') as never);
    if (this.edge === 'a pinned header') column.add(new Pinned(filled(200, 40) as never) as never);
    page.add(from);
    page.add(new ScrollView(column as never) as never);
    if (this.edge === 'a header drawn over it') page.add(filled(200, 40) as never);
    if (this.edge === 'a dialog') page.add(new Overlay(filled(200, 40) as never) as never);
    return page as never;
  }
}

/** An app that moves the item while it is carried: where its list stood there is a box once the second holder is hovered. */
class Emptied extends StatefulComponent {
  private moved = false;

  constructor(private readonly holder: Holder) {
    super();
  }

  build(): never {
    const page = new Stack();
    page.add((this.moved ? empty(100, 48) : holding(this.holder, itemIn(this.holder), 'from', 'week')) as never);
    const week = holding(this.holder, new Stack(), 'week', 'week') as { onHovered: (drop: unknown) => void };
    const heardOf = week.onHovered;
    week.onHovered = (drop) => {
      heardOf(drop);
      if (drop !== null && !this.moved) this.setState(() => (this.moved = true));
    };
    page.add(week as never);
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
  const drawn = over.endsWith('panel') ? on.querySelector('.eq-anchor-panel') : over.endsWith('dialog') ? on.querySelector('.eq-overlay') : on;
  if (drawn) for (const element of [drawn, ...Array.from(drawn.querySelectorAll('*'))]) give(element, lower);
  if (['a box', 'its own box', 'its own listener', 'its own dialog', 'a holder of another group', 'its own holder of another group'].includes(over)) fill(drawn!);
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
    it.each(['a box', 'a button that draws nothing', 'an anchored panel', 'a holder of another group', 'an opaque listener', 'its own panel', 'its own dialog'] as Over[])(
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

    it('takes what is let go over the empty end of a fixed bar another holds, and not over what the bar draws', () => {
      const container = mount(new Barred(holder));
      drawBarred(container, holder);
      const carryTo = (x: number): void => {
        send(container.querySelector(`[${MARK[holder]}-item]`)!, 'pointerdown', 10, 90);
        send(document, 'pointermove', 20, 100);
        send(document, 'pointermove', x, 20);
        send(document, 'pointerup', x, 20);
      };

      carryTo(300);
      expect(heard[heard.length - 1]).toBe('second took dentist');
      heard = [];
      carryTo(50);
      expect(heard[heard.length - 1]).toBe('first took dentist');
    });

    it.each([false, true])('takes what is carried out of an open panel, unless what is outside it is drawn (%s)', (veil) => {
      const container = mount(new Tray(holder, veil));
      give(container.querySelector(`[${MARK[holder]}-id="page"]`), { left: 0, top: 0, width: 400, height: 400 });
      const scrim = container.querySelector('.eq-anchor-scrim')!;
      for (const element of [scrim, ...Array.from(scrim.querySelectorAll('*'))]) give(element, { left: 0, top: 0, width: 400, height: 400 });
      if (veil) fill(scrim);
      const panel = container.querySelector('.eq-anchor-panel')!;
      for (const element of [panel, ...Array.from(panel.querySelectorAll('*'))]) give(element, { left: 0, top: 0, width: 100, height: 48 });

      carry(container, holder, 200, 250);

      expect(heard.filter((said) => said.includes('took'))).toEqual(veil ? [] : ['page took dentist']);
    });

    it('holds a pointer that carries the item, on the copy, and leaves a finger to the browser', () => {
      const held: [Element, number][] = [];
      vi.spyOn(Element.prototype, 'setPointerCapture').mockImplementation(function (this: Element, id: number) {
        held.push([this, id]);
      });
      const container = open(holder, 'nothing');
      const item = container.querySelector(`[${MARK[holder]}-item]`)!;

      send(item, 'pointerdown', 10, 10);
      expect(held, 'a press that carries nothing is not held').toEqual([]);
      send(document, 'pointermove', 40, 40);
      expect(held.map(([element]) => element)).toEqual([document.querySelector('[aria-hidden="true"][inert]')]);
      send(document, 'pointerup', 40, 40);
      vi.mocked(Element.prototype.setPointerCapture).mockRestore();
    });

    it('marks the document while the item is carried, for the stylesheet to give what takes it the pointer', () => {
      const container = mount(new Scrolled(holder, 'its own end'));
      const item = container.querySelector(`[${MARK[holder]}-item]`)!;
      const carrying = (): boolean => document.documentElement.hasAttribute('data-eq-carrying');

      for (const end of [() => send(document, 'pointerup', 20, 20), () => document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }))]) {
        send(item, 'pointerdown', 10, 10);
        expect(carrying(), 'a press carries nothing yet').toBe(false);
        send(document, 'pointermove', 20, 20);
        expect(carrying()).toBe(true);
        end();
        expect(carrying()).toBe(false);
      }
    });

    it('takes it still, where the app has drawn something else in place of the list it came from', async () => {
      const container = mount(new Emptied(holder));
      const from = container.querySelector(`[${MARK[holder]}-id="from"]`)!;
      give(from, { left: 0, top: 0, width: 100, height: 48 });
      give(container.querySelector(`[${MARK[holder]}-item]`), { left: 0, top: 0, width: 100, height: 48 });
      give(container.querySelector(`[${MARK[holder]}-id="week"]`), { left: 200, top: 0, width: 200, height: 400 });
      send(container.querySelector(`[${MARK[holder]}-item]`)!, 'pointerdown', 10, 10);
      send(document, 'pointermove', 20, 20);
      send(document, 'pointermove', 250, 100);
      await new Promise((drawn) => setTimeout(drawn, 50));
      expect(from.hasAttribute(MARK[holder]), 'the render kept the element, and took its mark').toBe(false);

      send(document, 'pointermove', 250, 200);
      expect(heard, 'it hovers the week all along').not.toContain('week left');
      send(document, 'pointerup', 250, 200);

      expect(heard).toContain('week took dentist');
    });

    describe('near the edge of what scrolls', () => {
      let frame: FrameRequestCallback = () => undefined;
      let scrolled: number[] = [];

      const scroller = (element: Element | null, box: Drawn): void => {
        give(element, box);
        const view = element as HTMLElement;
        view.style.overflowY = 'auto';
        Object.defineProperty(view, 'scrollHeight', { value: 640 });
        Object.defineProperty(view, 'clientHeight', { value: box.height });
        view.scrollBy = ((_: number, down: number) => void scrolled.push(Math.sign(down))) as never;
      };

      const near = (container: HTMLElement, x: number, y: number): number[] => {
        send(container.querySelector(`[${MARK[holder]}-item]`)!, 'pointerdown', 10, 10);
        send(document, 'pointermove', 20, 20);
        send(document, 'pointermove', x, y);
        scrolled = [];
        frame(0);
        const now = scrolled;
        send(document, 'pointerup', x, y);
        return now;
      };

      beforeEach(() => {
        vi.stubGlobal('requestAnimationFrame', (next: FrameRequestCallback) => {
          frame = next;
          return 0;
        });
      });

      const drawn = (edge: Edge): HTMLElement => {
        const own = edge === 'its own end';
        const container = mount(new Scrolled(holder, edge));
        const at = own ? 0 : 150;
        give(container.querySelector(`[${MARK[holder]}-id="from"]`), { left: 0, top: 0, width: 100, height: own ? 640 : 48 });
        give(container.querySelector(`[${MARK[holder]}-item]`), { left: 0, top: 0, width: 100, height: 48 });
        const held = container.querySelector(`[${MARK[holder]}-id="${own ? 'from' : 'tall'}"]`)!;
        const view = container.firstElementChild!.children[own ? 0 : 1];
        const element = [view, ...Array.from(view.querySelectorAll('*'))].find((one) => one.contains(held) && one.className.includes('scroll')) ?? view;
        scroller(element, { left: at, top: 0, width: 200, height: 200 });
        if (own) {
          const bar = container.firstElementChild!.children[1];
          for (const one of [bar, ...Array.from(bar.querySelectorAll('*'))]) give(one, { left: 0, top: 200, width: 400, height: 100 });
          fill(bar);
        } else {
          give(held, { left: 150, top: -100, width: 200, height: 640 });
          const header = edge === 'a pinned header' ? held.closest('[class]')!.parentElement!.lastElementChild! : container.firstElementChild!.children[2];
          for (const one of [header, ...Array.from(header.querySelectorAll('*'))]) give(one, { left: 150, top: 0, width: 200, height: 40 });
          fill(header);
        }
        return container;
      };

      it.each([
        ['a pinned header', [-1]],
        ['a header drawn over it', [-1]],
        ['a dialog', []],
      ] as const)('scrolls what the pointer is over, on at the bottom and back at the top under %s: %j', (edge, back) => {
        expect(near(drawn(edge), 200, 190)).toEqual([1]);
        document.body.innerHTML = '';
        expect(near(drawn(edge), 200, 10)).toEqual(back);
      });

      it("goes on with the item's own, past its edge over what does not scroll", () => {
        expect(near(drawn('its own end'), 50, 210)).toEqual([1]);
      });

      it("goes on with the item's own, and not with the page around it, which is near its edge there too", () => {
        const container = mount(new Scrolled(holder, 'its own end in a page that scrolls'));
        const own = container.querySelector(`[${MARK[holder]}-id="from"]`)!;
        const around = container.firstElementChild as HTMLElement;
        // What its scroller shows of it, whose foot is at 200.
        give(own, { left: 0, top: 0, width: 100, height: 200 });
        give(container.querySelector(`[${MARK[holder]}-item]`), { left: 0, top: 0, width: 100, height: 48 });
        scroller(around, { left: 0, top: 0, width: 400, height: 220 });
        scroller(own.parentElement, { left: 0, top: 0, width: 200, height: 200 });
        const page = (around.scrollBy = vi.fn() as never);

        expect(near(container, 50, 210)).toEqual([1]);
        expect(page).not.toHaveBeenCalled();
      });

      it('scrolls the page under a header drawn over it, and not the list in it the item came from', () => {
        const container = mount(new Scrolled(holder, 'a header over a page that scrolls'));
        const own = container.querySelector(`[${MARK[holder]}-id="from"]`)!;
        const [around, header] = Array.from(container.firstElementChild!.children).map((one) => one.className.includes('scroll') ? one : (one.querySelector('[class*="scroll"]') ?? one));
        give(own, { left: 0, top: 0, width: 100, height: 200 });
        give(container.querySelector(`[${MARK[holder]}-item]`), { left: 0, top: 0, width: 100, height: 48 });
        give(container.querySelector(`[${MARK[holder]}-id="tall"]`), { left: 150, top: -100, width: 200, height: 640 });
        for (const one of [header, ...Array.from(header.querySelectorAll('*'))]) give(one, { left: 150, top: 0, width: 200, height: 40 });
        fill(header);
        scroller(around, { left: 0, top: 0, width: 400, height: 200 });
        scroller(own.parentElement, { left: 0, top: 0, width: 100, height: 150 });
        const tray = ((own.parentElement as HTMLElement).scrollBy = vi.fn() as never);

        expect(near(container, 200, 10)).toEqual([-1]);
        expect(tray).not.toHaveBeenCalled();
      });

      it('scrolls what lies under a bar, behind the empty end of another a list beside it holds', () => {
        const container = mount(new Barred(holder, true));
        const above = container.firstElementChild!.lastElementChild!;
        give(above, { left: 0, top: 0, width: 600, height: 40 });
        fill(above);
        drawBarred(container, holder, above);
        scroller(container.querySelector(`[${MARK[holder]}-id="second"]`)!.parentElement, { left: 200, top: 0, width: 200, height: 200 });

        expect(near(container, 300, 10)).toEqual([-1]);
      });

      it('leaves notes beside it where they are, which take nothing', () => {
        const container = mount(new Scrolled(holder, 'notes'));
        give(container.querySelector(`[${MARK[holder]}-id="from"]`), { left: 0, top: 0, width: 100, height: 48 });
        give(container.querySelector(`[${MARK[holder]}-item]`), { left: 0, top: 0, width: 100, height: 48 });
        const view = container.firstElementChild!.children[1];
        const notes = [view, ...Array.from(view.querySelectorAll('*'))].find((one) => one.className.includes('scroll')) ?? view;
        scroller(notes, { left: 150, top: 0, width: 200, height: 200 });

        expect(near(container, 200, 190)).toEqual([]);
      });
    });
  });
});
