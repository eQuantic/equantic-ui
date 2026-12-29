/**
 * A Hero's flight in the browser (#1561), with the frame clock and every box in the test's hand: a
 * `requestAnimationFrame` that runs when the test says, at the time it says, and a `getBoundingClientRect` that answers
 * the box the test gave the words an element shows, or nothing for an element that is not on the page.
 *
 * WHICH Heroes fly and WHERE one is are `HeroFlights` and `HeroFlight`, the transpiled C# whose answers
 * `HeroFlightConformanceTests` holds to .NET's. What is held here is what the browser adds: which box is read, when, and
 * what the page and the layer over it show. The curve is linear, so half the time is half the way.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent, StatelessComponent } from '../core/component';
import { activeShortcuts } from '../dom/shortcuts';
import { raisePanel } from '../dom/top-layer';
import { LayoutHost } from '../core/layout-host';
import { getRootServiceProvider } from '../core/service-provider';
import { settledUnder, type StubbedMotionQuery } from '../utils/test-reduced-motion';
import { AnimatedBuilder } from './animated-builder-node';
import { Canvas } from './canvas-node';
import { FlightPath } from './components/FlightPath';
import { Control, StyleDiff, Theme } from './vocabulary';
import { photonTheme } from './design-system.generated';
import { WebFrameTicker } from './devices/frame-ticker';
import { Hero } from './hero-node';
import { LayoutBuilder } from './layout-builder-node';
import type { HeroPlaceholder } from './components/HeroPlaceholder';
import type { HeroShuttle } from './components/HeroShuttle';
import type { VisualNodeValue } from './nodes';
import { COLOR_SCOPE } from './markers';
import { blockClass } from './style-atomizer';
import { colorsOf } from './theme-colors';
import type { AppTheme } from './value-types';
import { Overlay } from './overlay-nodes';
import {
  Anchored,
  Box,
  BoxStyle,
  Color,
  ColorToken,
  Column,
  Draggable,
  InView,
  KeyChord,
  MotionSpec,
  Positioned,
  Presence,
  Rect,
  Row,
  Shortcut,
  Stack,
  Text,
  type VisualNode,
} from './runtime-exports';

const LINEAR = { x1: 0, y1: 0, x2: 1, y2: 1 };
const FLIGHT = new MotionSpec(200, LINEAR as never);
const ITEM = new Rect(16, 400, 40, 40);
const HEADER = new Rect(0, 0, 400, 200);

const endOfTask = () => new Promise<void>((resolve) => setTimeout(resolve, 0));

let queue: Array<{ id: number; run: (now: number) => void }> = [];
let nextId = 1;
let clock = 0;
let motion: StubbedMotionQuery;
/** The box of the element that shows each text. */
let boxes: Record<string, Rect> = {};
/** The size the element that shows each text was laid out at, where a transform draws it at another. */
let laid: Record<string, readonly [width: number, height: number]> = {};
/** The texts whose box was read, in order. */
let read: string[] = [];

/** The browser's matrix, as far as the lowering's transforms go: this DOM has none. */
class Matrix {
  a = 1;
  b = 0;
  c = 0;
  d = 1;
  e = 0;
  f = 0;

  constructor(from: string | number[]) {
    if (typeof from !== 'string') [this.a, this.b, this.c, this.d, this.e, this.f] = from;
    else {
      const [, scale] = /scale\(([-0-9.]+)\)/.exec(from) ?? [];
      const [, x, y] = /translate\(([-0-9.]+)px, ([-0-9.]+)px\)/.exec(from) ?? [];
      if (scale) this.a = this.d = Number(scale);
      if (x) [this.e, this.f] = [Number(x), Number(y)];
    }
  }

  multiply(by: Matrix): Matrix {
    return new Matrix([
      this.a * by.a,
      0,
      0,
      this.d * by.d,
      this.a * by.e + this.e,
      this.d * by.f + this.f,
    ]);
  }

  inverse(): Matrix {
    return new Matrix([1 / this.a, 0, 0, 1 / this.d, -this.e / this.a, -this.f / this.d]);
  }

  transformPoint({ x, y }: { x: number; y: number }): { x: number; y: number } {
    return { x: this.a * x + this.e, y: this.d * y + this.f };
  }
}

function frame(now: number): void {
  clock = now;
  const due = queue;
  queue = [];
  for (const entry of due) entry.run(now);
}

beforeEach(() => {
  queue = [];
  nextId = 1;
  clock = 0;
  read = [];
  laid = {};
  boxes = { item: ITEM, header: HEADER };
  document.body.innerHTML = '';
  vi.stubGlobal('requestAnimationFrame', (run: (now: number) => void) => {
    const id = nextId++;
    queue.push({ id, run });
    return id;
  });
  vi.stubGlobal('cancelAnimationFrame', (id: number) => {
    queue = queue.filter((entry) => entry.id !== id);
  });
  vi.spyOn(performance, 'now').mockImplementation(() => clock);
  vi.spyOn(Element.prototype, 'getBoundingClientRect').mockImplementation(function (this: Element) {
    const shows = this.textContent ?? '';
    read.push(shows);
    const drawsNone = getComputedStyle(this).display === 'contents';
    const box = this.isConnected && !drawsNone ? boxes[shows] : undefined;
    if (!box) return new DOMRect(0, 0, 0, 0);
    // What a transform of its own moves, the browser answers where it is.
    const moved = /translate\(([-0-9.e]+)px, ([-0-9.e]+)px\)/.exec(
      (this as HTMLElement).style.transform,
    );
    return new DOMRect(
      box.x + Number(moved?.[1] ?? 0),
      box.y + Number(moved?.[2] ?? 0),
      box.width,
      box.height,
    );
  });
  for (const [name, side] of [
    ['offsetWidth', 0],
    ['offsetHeight', 1],
  ] as const)
    vi.spyOn(HTMLElement.prototype, name, 'get').mockImplementation(function (this: HTMLElement) {
      const shows = this.textContent ?? '';
      const box = boxes[shows];
      return laid[shows]?.[side] ?? (side === 0 ? box?.width : box?.height) ?? 0;
    });
  vi.stubGlobal('DOMMatrixReadOnly', Matrix);
  motion = settledUnder(false);
  getRootServiceProvider().registerInstance('IFrameTicker', new WebFrameTicker());
});

afterEach(async () => {
  frame(1_000_000);
  await endOfTask();
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

type Screen = () => VisualNode;

/** A page that shows one screen or another, as an app that switches with its own state does. */
class Page extends StatefulComponent {
  constructor(private screen: Screen) {
    super();
  }

  adoptConfig(): void {}

  show(screen: Screen): Promise<void> {
    this.setState(() => {
      this.screen = screen;
    });
    return endOfTask();
  }

  build(): VisualNodeValue {
    return this.screen() as unknown as VisualNodeValue;
  }
}

const listOf =
  (...heroes: VisualNode[]): Screen =>
  () => {
    const column = new Column(0);
    for (const hero of heroes) column.add(hero as never);
    return column;
  };
const detailOf =
  (...heroes: VisualNode[]): Screen =>
  () => {
    const row = new Row(0);
    for (const hero of heroes) row.add(hero as never);
    return row;
  };
const hero = (shows: string, tag = 'photo-7', path: FlightPath | null = null) =>
  new Hero(tag, new Text(shows, 'label'), FLIGHT, path);

async function mounted(screen: Screen): Promise<{ page: Page; container: HTMLElement }> {
  const page = new Page(screen);
  const container = document.createElement('div');
  document.body.appendChild(container);
  page.mount(container);
  await endOfTask();
  return { page, container };
}

/** The layer flights are drawn in. One that plays its exit takes no input either. */
const layer = () => document.querySelector<HTMLElement>('body > [inert]:not([data-eq-exiting])');
/** The box a flight is drawn at, as the layer writes it. */
function flown(index = 0): Rect | null {
  const root = layer()?.children[index] as HTMLElement | undefined;
  if (!root) return null;
  const at = /translate\(([-0-9.e]+)px, ([-0-9.e]+)px\)/.exec(root.style.transform)!;
  return new Rect(
    Number(at[1]),
    Number(at[2]),
    Number.parseFloat(root.style.width),
    Number.parseFloat(root.style.height),
  );
}
/** How much of its own opacity the page's element shows, by the animation that holds it. */
function opacityOf(container: HTMLElement, shows: string): number {
  const element = Array.from(container.querySelectorAll('[data-eq-hero]')).find(
    (at) => at.textContent === shows,
  )!;
  const held = element.getAnimations();
  return held.length === 0 ? 1 : Number(held[0].currentTime) / 1000;
}

describe('a Hero in the browser', () => {
  it('flies from the box it left to the box it arrives at, over the page', async () => {
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(detailOf(hero('header')));

    expect(flown()).toEqual(ITEM);
    expect(layer()!.textContent).toBe('header');
    expect(layer()!.getAttribute('aria-hidden')).toBe('true');
    expect(opacityOf(container, 'header')).toBe(0);

    frame(100);
    expect(flown()).toEqual(Rect.lerp(ITEM, HEADER, 0.5));

    frame(200);
    expect(layer()).toBeNull();
    expect(opacityOf(container, 'header')).toBe(1);
    expect(queue).toHaveLength(0);
  });

  it('covers the box in flight with a picture scaled the same both ways', async () => {
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(hero('header')));

    // 400 by 200 over 40 by 40: a fifth of its height, and as much of its width out on each side.
    const picture = layer()!.children[0].children[0].children[0] as HTMLElement;
    expect(picture.style.width).toBe('400px');
    expect(picture.style.transform).toBe('translate(-20px, 0px) scale(0.2)');
  });

  it('follows its destination, and flies on to where it was when the page hides it', async () => {
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(hero('header')));

    boxes.header = new Rect(0, 100, 400, 200);
    frame(100);
    expect(flown()).toEqual(Rect.lerp(ITEM, boxes.header, 0.5));

    const last = boxes.header;
    delete boxes.header;
    frame(150);
    expect(flown()).toEqual(Rect.lerp(ITEM, last, 0.75));
  });

  it('takes the motion of the theme where it stands, and its own before that', async () => {
    const flying = (motion: MotionSpec | null, theme: AppTheme) => (): VisualNode =>
      new Theme(
        theme as never,
        new Hero('photo-7', new Text('header', 'label'), motion) as never,
      ) as never;
    const slow = {
      ...photonTheme,
      motionRoles: { flight: new MotionSpec(500, LINEAR as never) },
    } as AppTheme;
    const { page } = await mounted(listOf(hero('item')));

    await page.show(flying(null, slow));
    frame(250);
    expect(flown()).toEqual(Rect.lerp(ITEM, HEADER, 0.5));
    frame(500);
    expect(layer()).toBeNull();

    await page.show(listOf(hero('item')));
    frame(700);
    await page.show(flying(FLIGHT, slow));
    frame(800);
    expect(flown()).toEqual(Rect.lerp(ITEM, HEADER, 0.5));
  });

  it('counts no Hero the page shows none of, as in an arm the width hides', async () => {
    const said = vi.spyOn(console, 'warn').mockImplementation(() => {});
    boxes.hidden = new Rect(0, 0, 0, 0);
    const { page } = await mounted(listOf(hero('hidden'), hero('item')));
    await page.show(detailOf(hero('hidden'), hero('header')));

    expect(layer()!.children).toHaveLength(1);
    expect(flown()).toEqual(ITEM);
    frame(100);
    expect(flown()).toEqual(Rect.lerp(ITEM, HEADER, 0.5));
    expect(said).not.toHaveBeenCalled();
  });

  it('flies from what a wrapper that draws no box holds', async () => {
    const built = new AnimatedBuilder(1, () => new Text('item', 'label') as never);
    const { page, container } = await mounted(listOf(new Hero('photo-7', built as never, FLIGHT)));
    const wrapper = container.querySelector('[data-eq-hero]')!;
    expect(wrapper.getBoundingClientRect().width).toBe(0);

    await page.show(detailOf(hero('header')));
    expect(flown()).toEqual(ITEM);
  });

  it('takes the arriving Hero’s path', async () => {
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(hero('header', 'photo-7', new FlightPath((begin) => begin))));

    frame(150);
    expect(flown()).toEqual(ITEM);
  });

  it('is held transparent through a render of the page that writes its element again', async () => {
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(detailOf(hero('header')));
    frame(50);

    boxes.changed = HEADER;
    await page.show(detailOf(hero('changed')));
    frame(100);

    expect(opacityOf(container, 'changed')).toBe(0);
    expect(flown()).toEqual(Rect.lerp(ITEM, HEADER, 0.5));
  });

  it('turns back from where it is', async () => {
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(detailOf(hero('header')));
    frame(100);
    const there = flown()!;

    await page.show(listOf(hero('item')));
    expect(layer()!.children).toHaveLength(1);
    expect(flown()).toEqual(there);

    frame(200);
    expect(flown()).toEqual(Rect.lerp(there, ITEM, 0.5));
    frame(300);
    expect(layer()).toBeNull();
    expect(opacityOf(container, 'item')).toBe(1);
  });

  it('ends with the Hero it flies to', async () => {
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(hero('header')));
    frame(100);

    await page.show(listOf(new Text('nothing here', 'label')));
    expect(layer()).toBeNull();
    expect(queue).toHaveLength(0);
  });

  it('does not fly when its tag is on one side only, when the page arrives, or when it only moves', async () => {
    const { page } = await mounted(listOf(hero('item')));
    expect(layer()).toBeNull();

    boxes.item = new Rect(16, 40, 40, 40);
    await page.show(listOf(hero('item')));
    expect(layer()).toBeNull();

    await page.show(detailOf(hero('header', 'photo-8')));
    expect(layer()).toBeNull();
    expect(queue).toHaveLength(0);
  });

  it('reads no box of a page that swaps no Hero', async () => {
    const { page } = await mounted(listOf(hero('item'), new Text('one', 'label')));
    read = [];

    await page.show(listOf(hero('item'), new Text('two', 'label')));
    expect(read).toEqual([]);
  });

  it('reads the boxes of the tags that change place alone', async () => {
    boxes.other = new Rect(16, 460, 40, 40);
    const { page } = await mounted(listOf(hero('item'), hero('other', 'photo-8')));
    read = [];

    await page.show(detailOf(hero('header')));
    expect(read).toContain('item');
    expect(read).not.toContain('other');
  });

  it('flies from a Hero that stays in the tree and draws nothing any more', async () => {
    const maybe = (shows: string | null) =>
      new Hero('photo-7', new Maybe(shows) as never, FLIGHT) as unknown as VisualNode;
    const { page } = await mounted(listOf(maybe('item'), new Text('one', 'label')));
    await page.show(listOf(maybe(null), hero('header')));

    expect(layer()!.children).toHaveLength(1);
    expect(flown()).toEqual(ITEM);
  });

  it('flies the outer of two, the inner one in its picture', async () => {
    boxes.inside = new Rect(20, 404, 32, 32);
    const card = (shows: string) => new Hero('card', hero(shows, 'photo') as VisualNode, FLIGHT);
    const { page } = await mounted(listOf(card('item')));
    await page.show(detailOf(card('header')));

    expect(layer()!.children).toHaveLength(1);
  });

  it('fades in where it stands when the reader asks for less motion', async () => {
    motion = settledUnder(true);
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(detailOf(hero('header')));

    expect(layer()).toBeNull();
    expect(opacityOf(container, 'header')).toBe(0);
    frame(60);
    expect(opacityOf(container, 'header')).toBeGreaterThan(0.1);
    expect(opacityOf(container, 'header')).toBeLessThan(1);
    frame(120);
    expect(opacityOf(container, 'header')).toBe(1);
  });

  it('gives way to the fade when the reader asks for less motion on the way', async () => {
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(detailOf(hero('header')));
    frame(50);
    expect(layer()!.children).toHaveLength(1);

    motion.report(true);
    await endOfTask();
    frame(100);
    expect(layer()?.children ?? []).toHaveLength(0);
    frame(160);
    expect(opacityOf(container, 'header')).toBeGreaterThan(0);
    frame(220);
    expect(opacityOf(container, 'header')).toBe(1);
  });

  it('flies straight when its path throws, and says so once', async () => {
    const said = vi.spyOn(console, 'error').mockImplementation(() => {});
    const lost = new FlightPath(() => {
      throw new Error('no way');
    });
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(detailOf(hero('header', 'photo-7', lost)));

    expect(flown()).toEqual(ITEM);
    frame(100);
    expect(flown()).toEqual(Rect.lerp(ITEM, HEADER, 0.5));
    frame(200);
    expect(layer()).toBeNull();
    expect(opacityOf(container, 'header')).toBe(1);
    expect(said).toHaveBeenCalledTimes(1);
  });

  it('holds the element a wrapper that draws no box holds, and pictures it', async () => {
    const { page, container } = await mounted(listOf(hero('item')));
    const seen = new InView(new Text('header', 'label') as never, () => {});
    await page.show(detailOf(new Hero('photo-7', seen as never, FLIGHT)));

    const wrapper = container.querySelector('[data-eq-hero]')!;
    expect(getComputedStyle(wrapper).display).toBe('contents');
    const [held] = wrapper.firstElementChild!.getAnimations();
    expect(held.currentTime).toBe(0);
    expect(wrapper.getAnimations()).toHaveLength(0);
    frame(200);
    expect(wrapper.firstElementChild!.getAnimations()).toHaveLength(0);
  });

  /** A layer that keeps `shows` while it is closed, over whatever else the screen has. */
  const layered = (open: boolean, shows: string, ...under: VisualNode[]) =>
    listOf(new Overlay(hero(shows) as never, true, null, false, open, FLIGHT as never), ...under);

  it('is on no screen in a layer the page keeps closed', async () => {
    const { page, container } = await mounted(layered(false, 'kept', hero('item')));
    boxes.kept = new Rect(100, 100, 200, 200);
    await page.show(layered(false, 'kept', new Text('one', 'label'), hero('header')));

    // Neither side shows the tag twice, and the layer's own Hero is held by nobody.
    expect(flown()).toEqual(ITEM);
    expect(opacityOf(container, 'kept')).toBe(1);
    frame(200);
    expect(layer()).toBeNull();
  });

  it('flies into a layer that opens, and out of one that closes, which shows it no more', async () => {
    boxes.kept = new Rect(100, 100, 200, 200);
    const { page, container } = await mounted(layered(false, 'kept', hero('item')));
    await page.show(layered(true, 'kept'));
    expect(flown()).toEqual(ITEM);
    expect(opacityOf(container, 'kept')).toBe(0);
    frame(200);
    expect(opacityOf(container, 'kept')).toBe(1);

    await page.show(layered(false, 'kept', hero('item')));
    expect(flown()).toEqual(boxes.kept);
    expect(opacityOf(container, 'kept')).toBe(0);
    expect(opacityOf(container, 'item')).toBe(0);
    frame(400);
    expect(opacityOf(container, 'kept')).toBe(1);
    expect(opacityOf(container, 'item')).toBe(1);
  });

  /** The copy in flight, by the words it shows. */
  const copyOf = (shows: string) =>
    Array.from(layer()!.querySelectorAll<HTMLElement>('[aria-hidden]')).find(
      (at) => at.textContent === shows && !at.hasAttribute('inert'),
    )!;

  it('flies the picture of one drawn at half its size at that size', async () => {
    const half = new Box(
      { transform: { scaleX: 0.5, scaleY: 0.5 } } as never,
      new Text('header', 'label') as never,
    );
    boxes.header = new Rect(100, 50, 200, 120);
    laid.header = [400, 240];
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(new Hero('photo-7', half as never, FLIGHT)));

    const { width, height, left, top, transform } = copyOf('header').style;
    expect([width, height, left, top]).toEqual(['400px', '240px', '-100px', '-60px']);
    expect(transform).toBe('matrix(0.5, 0, 0, 0.5, 0, 0)');
  });

  it('flies the picture of one under a box that scales it as that box draws it', async () => {
    boxes.header = new Rect(100, 50, 200, 120);
    laid.header = [400, 240];
    const { page } = await mounted(listOf(hero('item')));
    const scaled = new Box(
      { transform: { scaleX: 0.5, scaleY: 0.5 } } as never,
      hero('header') as never,
    );
    await page.show(detailOf(scaled));

    const { width, transform } = copyOf('header').style;
    expect([width, transform]).toEqual(['400px', 'matrix(0.5, 0, 0, 0.5, 0, 0)']);
  });

  it('flies the picture of one its own transform moves without moving it again', async () => {
    const aside = new Box(
      { transform: { translateX: 30 } } as never,
      new Text('header', 'label') as never,
    );
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(new Hero('photo-7', aside as never, FLIGHT)));

    const { width, transform } = copyOf('header').style;
    expect([width, transform]).toEqual(['100%', 'none']);
  });

  it('flies the picture of one its own translation moves without moving it again', async () => {
    // Where a dragged surface rests, in the property its `transform` is not (#511).
    const down = new Draggable(new Text('header', 'label') as never, null, 'vertical', 0, 200, 80);
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(new Hero('photo-7', down as never, FLIGHT)));

    const { width, translate, transition } = copyOf('header').style;
    expect([width, translate, transition]).toEqual(['100%', 'none', 'none']);
  });

  it('flies a picture that still holds what is placed in it', async () => {
    const badge = new Stack();
    badge.add(new Text('header', 'label') as never);
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(new Hero('photo-7', badge as never, FLIGHT)));

    expect(copyOf('header').style.position).toBe('relative');
  });

  it('flies the picture of one placed in a stack from no place of its own', async () => {
    const { page } = await mounted(listOf(hero('item')));
    const placed = new Stack();
    placed.add(new Positioned(hero('header') as never, 12, 8) as never);
    await page.show(detailOf(placed));

    const { position, inset } = copyOf('header').style;
    expect([position, inset]).toEqual(['relative', 'auto']);
  });

  it('flies the picture of one without the panel and the dialog open in it', async () => {
    boxes.headermenudialog = HEADER;
    const { page } = await mounted(listOf(hero('item')));
    const holds = new Stack();
    holds.add(
      new Anchored(
        new Text('header', 'label'),
        new Text('menu', 'label'),
        'bottomStart',
        null,
        4,
        true,
      ) as never,
    );
    holds.add(new Overlay(new Text('dialog', 'label') as never) as never);
    await page.show(detailOf(new Hero('photo-7', holds as never, FLIGHT)));

    expect(layer()!.textContent).toBe('header');
  });

  it('stays over a panel that opens on the way', async () => {
    const raised: Element[] = [];
    const matches = Element.prototype.matches;
    vi.spyOn(Element.prototype, 'matches').mockImplementation(function (this: Element, selector) {
      return selector === ':popover-open' ? raised.includes(this) : matches.call(this, selector);
    });
    HTMLElement.prototype.showPopover = function (this: HTMLElement): void {
      if (raised.includes(this)) raised.splice(raised.indexOf(this), 1);
      raised.push(this);
    };
    try {
      const { page, container } = await mounted(listOf(hero('item')));
      await page.show(detailOf(hero('header')));
      expect(raised).toEqual([layer()]);
      const panel = document.createElement('div');
      container.appendChild(panel);
      raisePanel(panel, null);

      expect(raised).toEqual([panel, layer()]);
    } finally {
      delete (HTMLElement.prototype as Partial<HTMLElement>).showPopover;
    }
  });

  it('leaves a layer that plays its exit without the Hero that flies out of it', async () => {
    boxes.kept = new Rect(100, 100, 200, 200);
    const dialog = (shows: string) =>
      new Overlay(new Presence(hero(shows) as never) as never) as unknown as VisualNode;
    const { page, container } = await mounted(listOf(new Text('one', 'label'), dialog('kept')));
    await page.show(listOf(hero('item')));

    const leaving = document.querySelector<HTMLElement>('body > [data-eq-exiting]')!;
    expect(leaving.textContent).toBe('kept');
    expect(flown()).toEqual(boxes.kept);
    expect(opacityOf(leaving, 'kept')).toBe(0);
    expect(opacityOf(container, 'item')).toBe(0);
    leaving.remove();
  });

  it('flies to what a layout builder draws, in the write after the one that gives it a room', async () => {
    const built = new LayoutBuilder(() => hero('header') as unknown as VisualNode);
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(built as never));

    expect(flown()).toEqual(ITEM);
    frame(100);
    expect(flown()).toEqual(Rect.lerp(ITEM, HEADER, 0.5));
  });

  it('flies back from what a layout builder drew, turned where it is', async () => {
    const built = () => new LayoutBuilder(() => hero('header') as unknown as VisualNode);
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(built() as never));
    frame(100);
    const turned = flown();
    boxes.other = new Rect(0, 600, 40, 40);
    await page.show(
      listOf(new LayoutBuilder(() => hero('other') as unknown as VisualNode) as never),
    );

    expect(flown()).toEqual(turned);
    frame(200);
    expect(flown()).toEqual(Rect.lerp(turned!, boxes.other, 0.5));
  });

  it('lets a Hero go that no layout builder draws again', async () => {
    const { page } = await mounted(listOf(hero('item')));
    const empty = new LayoutBuilder(() => new Text('one', 'label') as unknown as VisualNode);
    await page.show(detailOf(empty as never));
    expect(layer()).toBeNull();
    expect(queue).toHaveLength(0);

    await page.show(detailOf(hero('header')));
    expect(layer()).toBeNull();
  });

  it('reads no box for a layout builder of the page that shows the Heroes', async () => {
    const { page } = await mounted(listOf(hero('item')));
    read = [];
    const built = new LayoutBuilder(() => new Text('one', 'label') as unknown as VisualNode);
    await page.show(listOf(hero('item'), built as never));

    expect(read).not.toContain('item');
  });

  it('flies from where it is now, whatever an earlier commit of its tag read', async () => {
    const { page } = await mounted(listOf(hero('item')));
    await page.show(listOf(hero('item'), hero('other')));
    await page.show(listOf(hero('item')));
    boxes.item = new Rect(16, 300, 40, 40);
    await page.show(detailOf(hero('header')));

    expect(flown()).toEqual(boxes.item);
  });

  it('flies when another tree is written in the frame that swaps the two', async () => {
    const swapped = (at: number) =>
      (at < 0.5 ? listOf(hero('item')) : detailOf(hero('header')))() as never;
    const line = new MotionSpec(400, LINEAR as never);
    const { page } = await mounted(listOf());
    await page.show(
      listOf(
        new AnimatedBuilder(1, swapped, line, 0),
        new AnimatedBuilder(1, (at) => new Text(`at ${at}`, 'label') as never, line, 0),
      ),
    );
    frame(100);
    await endOfTask();
    frame(300);
    await endOfTask();

    expect(flown()).toEqual(ITEM);
  });

  it('flies one that a component of its own began to show inside another', async () => {
    const { page } = await mounted(
      listOf(new Hero('card', new Loader() as never, FLIGHT) as never),
    );
    Loader.last!.arrive();
    await endOfTask();
    await page.show(detailOf(hero('header')));

    expect(flown()).toEqual(ITEM);
  });

  it('is found by a mark of the runtime’s, on its child’s element, and adds none of its own', async () => {
    const { container } = await mounted(
      listOf(new Hero('card', hero('item', 'photo') as VisualNode)),
    );
    const marked = container.querySelectorAll('[data-eq-hero]');

    expect(marked).toHaveLength(1);
    expect(marked[0].getAttribute('data-eq-hero')!.split(' ')).toHaveLength(2);
    expect(marked[0].textContent).toBe('item');
  });
});

/** A component that draws a line, or nothing. */
class Maybe extends StatelessComponent {
  constructor(private readonly shows: string | null) {
    super();
  }

  build(): VisualNodeValue {
    return (this.shows === null
      ? null
      : new Text(this.shows, 'label')) as unknown as VisualNodeValue;
  }
}

/** A component that says it is loading, and then shows a Hero. */
class Loader extends StatefulComponent {
  static last: Loader | null = null;
  private arrived = false;

  adoptConfig(): void {}

  onMount(): void {
    Loader.last = this;
  }

  arrive(): void {
    this.setState(() => {
      this.arrived = true;
    });
  }

  build(): VisualNodeValue {
    return (this.arrived
      ? hero('item')
      : new Text('loading', 'label')) as unknown as VisualNodeValue;
  }
}

/** The pages of an app, each a component of its own, as the router makes them. */
class ListPage extends StatelessComponent {
  build(): VisualNodeValue {
    return listOf(hero('item'))() as unknown as VisualNodeValue;
  }
}

class DetailPage extends StatelessComponent {
  build(): VisualNodeValue {
    return detailOf(hero('header'))() as unknown as VisualNodeValue;
  }
}

/** A page that draws nothing before its room is known. */
class RoomPage extends StatelessComponent {
  build(): VisualNodeValue {
    return new LayoutBuilder(
      () => drawnBy('header', { shuttle: (at) => at.from as never }) as unknown as VisualNode,
    ) as unknown as VisualNodeValue;
  }
}

/** A layout with a line of its own over the page. */
class Shell extends StatelessComponent {
  constructor(private readonly body: VisualNodeValue) {
    super();
  }

  build(): VisualNodeValue {
    return listOf(new Text('shell', 'label'), this.body as never)() as unknown as VisualNodeValue;
  }
}

describe('a Hero across a navigation', () => {
  const root = () => document.body.appendChild(document.createElement('div'));

  /** The flight at the start, half way, and once it is over. */
  async function fliesFromListToDetail(container: HTMLElement): Promise<void> {
    await endOfTask();
    expect(flown()).toEqual(ITEM);
    expect(opacityOf(container, 'header')).toBe(0);
    frame(100);
    expect(flown()).toEqual(Rect.lerp(ITEM, HEADER, 0.5));
    frame(200);
    expect(layer()).toBeNull();
    expect(opacityOf(container, 'header')).toBe(1);
  }

  it('flies when the layout shows the next page in its slot', async () => {
    const container = root();
    const host = new LayoutHost(Shell as never, new ListPage());
    host.mount(container);
    await endOfTask();

    host.show(new DetailPage());
    await fliesFromListToDetail(container);
  });

  it.each([[DetailPage], [RoomPage]])(
    'flies when the next page takes over the root of the one that leaves (%o)',
    async (Next) => {
      const container = root();
      const list = new ListPage();
      list.mount(container);
      await endOfTask();

      // The boot's order: the outgoing page is let go of once its elements have been written over.
      new Next().mountReconcile(container, list.getCurrentTree());
      list.disposeQuietly();
      await fliesFromListToDetail(container);
    },
  );

  it('hands a builder that a layout builder draws the picture of the Hero that left', async () => {
    const container = root();
    const host = new LayoutHost(Shell as never, new ListPage());
    host.mount(container);
    await endOfTask();

    host.show(new RoomPage());
    await endOfTask();
    expect(layer()!.textContent).toBe('item');
  });
});

/** What an app hands a Hero to draw its flights by. */
interface Builders {
  shuttle?: (shuttle: HeroShuttle) => VisualNode;
  placeholder?: (placeholder: HeroPlaceholder) => VisualNode;
}

const drawnBy = (shows: string, { shuttle, placeholder }: Builders) =>
  new Hero('photo-7', new Text(shows, 'label'), FLIGHT, null, shuttle ?? null, placeholder ?? null);

/** A component of an answer: it counts what it was told, and draws the count it keeps. */
class Kept extends StatefulComponent {
  static log: string[] = [];
  static last: Kept | null = null;
  count = 1;

  adoptConfig(): void {}

  onMount(): void {
    Kept.log.push('mounts');
    Kept.last = this;
  }

  onUnmount(): void {
    Kept.log.push('leaves');
  }

  more(): void {
    this.setState(() => {
      this.count++;
    });
  }

  build(): VisualNodeValue {
    return new Text(`kept ${this.count}`, 'label') as unknown as VisualNodeValue;
  }
}

describe('what an app draws of a Hero’s flight', () => {
  beforeEach(() => {
    Kept.log = [];
    Kept.last = null;
  });

  it('flies in the colours of the section it arrives in, and what its builders answer is drawn in it', async () => {
    const brand = { ...photonTheme, textPrimary: photonTheme.surface } as AppTheme;
    const inBrand = (node: unknown) => new Theme(brand as never, node as never) as never;
    const scopes = (root: Element) =>
      Array.from(root.querySelectorAll(`.${COLOR_SCOPE}`)).map((scope) =>
        scope.classList.contains(blockClass(colorsOf(brand).block)),
      );
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(detailOf(inBrand(new Box(new BoxStyle(), hero('header') as never))));
    expect(scopes(layer()!)).toEqual([true]);
    frame(200);

    // The section is in effect in the answer: one with the same colours in it says them no second time.
    const answers = () => inBrand(new Text('answered', 'label'));
    await page.show(listOf(hero('item')));
    frame(400);
    const built = drawnBy('header', { shuttle: answers, placeholder: answers });
    await page.show(detailOf(inBrand(new Box(new BoxStyle(), built as never))));
    expect(layer()!.textContent).toBe('answered');
    expect(scopes(layer()!)).toEqual([true]);
    expect(
      scopes(container),
      'the section, and the placeholder that stands beside the Hero',
    ).toEqual([true, true]);
  });

  it('flies as populated as its control is, which its element stands inside, and draws no answer so', async () => {
    const full = new BoxStyle({ populated: new StyleDiff({ opacity: 0.5 }) });
    const field = (shuttle: ((at: HeroShuttle) => VisualNode) | null = null) =>
      new Hero(
        'photo-7',
        new Control(new Box(full, new Text('header', 'label')), false, true),
        FLIGHT,
        null,
        shuttle,
      );
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(field()));
    expect(layer()!.querySelector('.eq-populated')!.textContent).toBe('header');
    frame(200);

    await page.show(listOf(hero('item')));
    frame(400);
    await page.show(detailOf(field(() => new Text('answered', 'label'))));
    expect(layer()!.textContent).toBe('answered');
    expect(layer()!.querySelector('.eq-populated')).toBeNull();
  });

  it('hands the shuttle’s builder how far the flight is and the size of the box in flight', async () => {
    const handed: [number, number, number][] = [];
    const shuttle = (at: HeroShuttle) => {
      handed.push([at.progress, at.size.width, at.size.height]);
      return new Text('flying', 'label');
    };
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { shuttle })));
    expect(layer()!.textContent).toBe('flying');
    expect(flown()).toEqual(ITEM);

    frame(100);
    expect(flown()).toEqual(Rect.lerp(ITEM, HEADER, 0.5));
    frame(200);
    expect(layer()).toBeNull();
    expect(handed).toEqual([
      [0, 40, 40],
      [0.5, 220, 120],
    ]);
  });

  it('asks the shuttle’s builder again on the way between two boxes of one size', async () => {
    boxes.header = new Rect(200, 0, 40, 40);
    const shuttle = (at: HeroShuttle) => new Text(`at ${at.progress}`, 'label');
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { shuttle })));

    frame(100);
    expect(layer()!.textContent).toBe('at 0.5');
  });

  it('draws each Hero’s picture where the builder puts it', async () => {
    const shuttle = (at: HeroShuttle) => {
      const both = new Stack();
      both.add(at.from as never);
      both.add(at.to as never);
      return both;
    };
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { shuttle })));

    const pictures = () =>
      Array.from(layer()!.querySelectorAll('picture'), (room) => room.textContent);
    expect(pictures()).toEqual(['item', 'header']);
    const drawn = layer()!.querySelector('picture')!.firstElementChild;
    frame(100);
    expect(pictures()).toEqual(['item', 'header']);
    expect(layer()!.querySelector('picture')!.firstElementChild).toBe(drawn);
  });

  it('covers the room the builder gives a picture, scaled the same both ways', async () => {
    const styleOf = globalThis.getComputedStyle;
    vi.spyOn(globalThis, 'getComputedStyle').mockImplementation((element) =>
      element.tagName === 'PICTURE'
        ? ({ width: '100px', height: '50px' } as CSSStyleDeclaration)
        : styleOf(element),
    );
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { shuttle: (at) => at.from as never })));

    // 40 by 40 over 100 by 50: two and a half times its size, and as much of its height out above and below.
    const picture = layer()!.querySelector('picture')!.firstElementChild!.firstElementChild;
    expect((picture as HTMLElement).style.transform).toBe('translate(0px, -25px) scale(2.5)');
  });

  it('asks the builder of the Hero that left when the one that arrives has none', async () => {
    const shuttle = (at: HeroShuttle) => {
      const both = new Stack();
      both.add(new Text('from the list: ', 'label') as never);
      both.add(at.from as never);
      return both;
    };
    const { page } = await mounted(listOf(drawnBy('item', { shuttle })));
    await page.show(detailOf(hero('header')));

    expect(layer()!.textContent).toBe('from the list: item');
  });

  it('flies the picture when the builder throws, and says so once', async () => {
    const said = vi.spyOn(console, 'error').mockImplementation(() => {});
    const shuttle = (at: HeroShuttle) => {
      if (at.progress > 0) throw new Error('no such colour');
      return new Text('flying', 'label');
    };
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { shuttle })));
    frame(100);
    frame(150);

    expect(layer()!.children).toHaveLength(1);
    expect(layer()!.textContent).toBe('header');
    expect(flown()).toEqual(Rect.lerp(ITEM, HEADER, 0.75));
    expect(said).toHaveBeenCalledTimes(1);
    frame(200);
    expect(opacityOf(container, 'header')).toBe(1);
  });

  it('keeps a component of the answer from one frame to the next, and takes it down with the flight', async () => {
    const shuttle = () => new Kept() as unknown as VisualNode;
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { shuttle })));
    expect(Kept.log).toEqual(['mounts']);

    // A frame at the time of the last one draws nothing again but what a component of the answer changed.
    Kept.last!.more();
    frame(0);
    expect(layer()!.textContent).toBe('kept 2');
    Kept.last!.more();
    frame(100);
    expect(layer()!.textContent).toBe('kept 3');
    frame(200);
    expect(Kept.log).toEqual(['mounts', 'leaves']);
  });

  it('draws the placeholder over the arriving Hero, answered once, until the flight lands', async () => {
    const handed: [number, number][] = [];
    const placeholder = (at: HeroPlaceholder) => {
      handed.push([at.size.width, at.size.height]);
      return new Text('waiting', 'label');
    };
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { placeholder })));

    const element = container.querySelector('[data-eq-hero]')!;
    const stands = () => element.nextElementSibling;
    expect(stands()!.textContent).toBe('waiting');
    expect(stands()!.getAttribute('aria-hidden')).toBe('true');
    expect(stands()!.hasAttribute('inert')).toBe(true);
    frame(100);
    frame(150);
    expect(stands()!.textContent).toBe('waiting');
    frame(200);
    expect(stands()).toBeNull();
    expect(handed).toEqual([[400, 200]]);
  });

  it('lands the flight without a placeholder that cannot be drawn', async () => {
    const said = vi.spyOn(console, 'error').mockImplementation(() => {});
    const placeholder = () => ({ nodeKind: 'nothing the page knows' }) as unknown as VisualNode;
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { placeholder })));

    expect(flown()).toEqual(ITEM);
    expect(container.querySelector('[inert]')).toBeNull();
    frame(100);
    expect(flown()).toEqual(Rect.lerp(ITEM, HEADER, 0.5));
    frame(200);
    expect(opacityOf(container, 'header')).toBe(1);
    expect(said).toHaveBeenCalledTimes(1);
  });

  it('gives the placeholder the size the Hero was laid out at, under a box that scales both', async () => {
    const handed: [number, number][] = [];
    const placeholder = (at: HeroPlaceholder) => {
      handed.push([at.size.width, at.size.height]);
      return new Text('waiting', 'label');
    };
    boxes.header = new Rect(100, 50, 200, 120);
    boxes[''] = boxes.waiting = new Rect(0, 0, 200, 120);
    laid.header = [400, 240];
    const { page, container } = await mounted(listOf(hero('item')));
    const scaled = new Box(
      { transform: { scaleX: 0.5, scaleY: 0.5 } } as never,
      drawnBy('header', { placeholder }) as never,
    );
    await page.show(detailOf(scaled));

    const stands = container.querySelector('[data-eq-hero]')!.nextElementSibling as HTMLElement;
    expect(handed).toEqual([[400, 240]]);
    expect([stands.style.width, stands.style.height]).toEqual(['400px', '240px']);
    // 100 by 50 on the screen are twice that in the box that halves it.
    expect(stands.style.transform).toBe('translate(200px, 100px)');
  });

  it('keeps the arriving Hero’s own component under its placeholder', async () => {
    const placeholder = () => new Text('waiting', 'label');
    const { page, container } = await mounted(listOf(hero('item')));
    const arriving = new Hero('photo-7', new Kept() as never, FLIGHT, null, null, placeholder);
    boxes['kept 1'] = HEADER;
    boxes['kept 2'] = HEADER;
    await page.show(detailOf(arriving));

    Kept.last!.more();
    await endOfTask();
    frame(100);
    frame(200);
    expect(container.textContent).toBe('kept 2');
    expect(Kept.log).toEqual(['mounts']);
  });

  it('stands the placeholder over the Hero wherever the page moves it', async () => {
    // Where the page would lay the placeholder before anything moved it, empty at first.
    boxes[''] = boxes.waiting = new Rect(5, 7, 400, 200);
    const placeholder = () => new Text('waiting', 'label');
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { placeholder })));
    const element = container.querySelector<HTMLElement>('[data-eq-hero]')!;
    const stands = element.nextElementSibling as HTMLElement;
    const at = () => stands.getBoundingClientRect();
    expect([at().x, at().y]).toEqual([0, 0]);

    boxes.header = new Rect(30, 60, 400, 200);
    frame(50);
    expect([at().x, at().y]).toEqual([30, 60]);
    frame(100);
    expect([at().x, at().y]).toEqual([30, 60]);
  });

  it('stands the placeholder in the box that cuts the Hero, which it leaves as it was', async () => {
    const placeholder = () => new Text('waiting', 'label');
    const cut = (...after: string[]) =>
      detailOf(
        new Box({ clip: true } as never, drawnBy('header', { placeholder }) as never),
        ...after.map((shows) => new Text(shows, 'label')),
      );
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(cut());
    const cuts = container.querySelector('[data-eq-hero]')!.parentElement!;
    const placed = () => cuts.style.position;
    expect(getComputedStyle(cuts).overflow).toBe('hidden');
    // What is placed against a box farther out is cut by none of those between them.
    expect(placed()).toBe('relative');

    frame(50);
    await page.show(cut('one'));
    expect(container.querySelector('[data-eq-hero]')!.parentElement).toBe(cuts);
    expect(placed()).toBe('relative');
    frame(200);
    expect(placed()).toBe('');
  });

  it('writes the page with the box that cuts a Hero as the page made it', async () => {
    const placeholder = () => new Text('waiting', 'label');
    const cut = (opacity: number) =>
      detailOf(
        new Box({ clip: true, opacity } as never, drawnBy('header', { placeholder }) as never),
      );
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(cut(1));
    const cuts = container.querySelector<HTMLElement>('[data-eq-hero]')!.parentElement!;
    const seen: string[] = [];
    const writes = vi.spyOn(cuts, 'setAttribute').mockImplementation(function (
      this: Element,
      name,
      value,
    ) {
      seen.push(cuts.style.position);
      Element.prototype.setAttribute.call(cuts, name, value);
    });
    await page.show(cut(0.5));
    expect(writes).toHaveBeenCalled();
    expect(seen.every((position) => position === '')).toBe(true);
  });

  it('stands the placeholder at the layer of the Hero it covers', async () => {
    const placeholder = () => new Text('waiting', 'label');
    const raised = new Box({ elevation: 3 } as never, new Text('header', 'label') as never);
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(
      detailOf(new Hero('photo-7', raised as never, FLIGHT, null, null, placeholder)),
    );

    const element = container.querySelector<HTMLElement>('[data-eq-hero]')!;
    expect(getComputedStyle(element).zIndex).toBe('3');
    expect((element.nextElementSibling as HTMLElement).style.zIndex).toBe('3');
  });

  it('draws a placeholder again when a component in it changes its state', async () => {
    const placeholder = () => new Kept() as unknown as VisualNode;
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { placeholder })));

    Kept.last!.more();
    frame(50);
    expect(container.querySelector('[inert]')!.textContent).toBe('kept 2');
    frame(200);
    expect(Kept.log).toEqual(['mounts', 'leaves']);
  });

  it('writes the page’s own elements where they are while a placeholder stands among them', async () => {
    const placeholder = () => new Text('waiting', 'label');
    const screen = (...after: string[]) =>
      detailOf(
        drawnBy('header', { placeholder }),
        ...after.map((shows) => new Text(shows, 'label')),
      );
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(screen('one'));
    const shows = () =>
      Array.from(container.firstElementChild!.children, (child) => child.textContent);
    expect(shows()).toEqual(['header', 'waiting', 'one']);
    const one = container.firstElementChild!.lastElementChild;

    frame(50);
    await page.show(screen('one', 'two'));
    expect(shows()).toEqual(['header', 'waiting', 'one', 'two']);
    expect(container.firstElementChild!.children[2]).toBe(one);
    frame(200);
    expect(shows()).toEqual(['header', 'one', 'two']);
  });

  it('flies no Hero an answer holds', async () => {
    const shuttle = () => hero('inside', 'photo-7') as unknown as VisualNode;
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { shuttle })));
    frame(100);

    expect(layer()!.children).toHaveLength(1);
    expect(layer()!.querySelector('[data-eq-hero]')).toBeNull();
    frame(200);
    expect(layer()).toBeNull();
    expect(opacityOf(container, 'header')).toBe(1);
  });

  it('answers no key for what is only drawn', async () => {
    const pressed = vi.fn();
    const chord = new Shortcut(
      new Text('flying', 'label') as never,
      new KeyChord('Escape'),
      pressed,
    );
    const { page } = await mounted(listOf(hero('item')));
    const screen = () =>
      detailOf(
        drawnBy('header', { shuttle: () => chord as never, placeholder: () => chord as never }),
      )();
    await page.show(screen);
    frame(100);
    await page.show(screen);

    expect(activeShortcuts()).toHaveLength(0);
  });

  it('paints the canvas an answer holds, before the frame that brings it is painted', async () => {
    boxes[''] = new Rect(0, 0, 40, 40);
    const painted = vi.fn();
    const canvas = () => new Canvas(painted) as unknown as VisualNode;
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { shuttle: canvas, placeholder: canvas })));
    expect(painted).toHaveBeenCalledTimes(2);

    frame(100);
    await endOfTask();
    expect(painted, 'the shuttle is asked again for the next frame').toHaveBeenCalledTimes(3);
  });

  it('draws what an answer builds for its room in the frame that brings it, its pictures too', async () => {
    const inTheRoom = (at: HeroShuttle) =>
      new LayoutBuilder(() => at.from as never) as unknown as VisualNode;
    const placeholder = () =>
      new LayoutBuilder(
        () => new Text('waiting', 'label') as unknown as VisualNode,
      ) as unknown as VisualNode;
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { shuttle: inTheRoom, placeholder })));

    expect(layer()!.querySelector('picture')?.textContent).toBe('item');
    expect(container.querySelector('[inert]')!.textContent).toBe('waiting');
  });

  it('draws the value that moves in a placeholder, frame by frame', async () => {
    const placeholder = () =>
      new AnimatedBuilder(
        1,
        (value) => new Text(`at ${value}`, 'label') as unknown as VisualNode,
        FLIGHT,
        0,
      ) as unknown as VisualNode;
    const { page, container } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { placeholder })));
    expect(container.querySelector('[inert]')!.textContent).toBe('at 0');

    frame(100);
    expect(container.querySelector('[inert]')!.textContent).toBe('at 0.5');
  });

  it('draws nothing more for a flight that ended before what it owed was done', async () => {
    const shuttle = () => new Kept() as unknown as VisualNode;
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { shuttle })));
    frame(100);
    Kept.last!.more();
    frame(200);
    await endOfTask();

    expect(Kept.log).toEqual(['mounts', 'leaves']);
  });

  it('takes nobody into a dialog that is only drawn', async () => {
    const dialog = () =>
      new Overlay(new Text('flying', 'label') as never, { label: 'Photo' } as never) as never;
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { shuttle: dialog })));

    expect(layer()!.querySelector('[data-eq-trap]')).not.toBeNull();
    await endOfTask();
    expect(layer()!.contains(document.activeElement)).toBe(false);
  });

  it('draws an answer in the look around the Hero, and not in the one its child sets', async () => {
    const ink = (red: number) => new ColorToken(Color.fromRgb(red, 0, 0));
    const child = new Box({ foreground: ink(9) } as never, new Text('header', 'label') as never);
    const answer = () => new Text('drawn', 'label');
    const { page, container } = await mounted(listOf(hero('item')));
    const arriving = new Hero(
      'photo-7',
      child as never,
      FLIGHT,
      null,
      answer as never,
      answer as never,
    );
    await page.show(() => new Box({ foreground: ink(3) } as never, arriving as never) as never);

    const element = container.querySelector('[data-eq-hero]')!;
    const around = getComputedStyle(element.parentElement!).color;
    expect(getComputedStyle(element).color).not.toBe(around);
    expect((layer()!.children[0] as HTMLElement).style.color).toBe(around);
    expect((element.nextElementSibling as HTMLElement).style.color).toBe(around);
  });

  it.each([['the picture'], ['a builder’s answer']])(
    'draws %s in no box that a curve empties on its way',
    async (drawn) => {
      boxes.item = new Rect(0, 0, 2, 2);
      // It starts back, past nothing, before it goes on.
      const back = new MotionSpec(200, { x1: 0.3, y1: -1, x2: 0.7, y2: 1 } as never);
      const sizes: number[] = [];
      const shuttle = (at: HeroShuttle) => {
        sizes.push(at.size.width, at.size.height);
        return new Text('flying', 'label');
      };
      const builder = drawn === 'the picture' ? null : shuttle;
      const { page } = await mounted(listOf(hero('item')));
      await page.show(
        detailOf(new Hero('photo-7', new Text('header', 'label'), back, null, builder as never)),
      );
      const shown = () => (layer()!.children[0] as HTMLElement).style.opacity !== '0';
      const seen = [shown()];
      for (let at = 10; at < 200; at += 10) {
        frame(at);
        if (shown() !== seen[seen.length - 1]) seen.push(shown());
      }

      expect(seen).toEqual([true, false, true]);
      expect(sizes.every((size) => size > 0)).toBe(true);
      expect(sizes.length > 0).toBe(builder !== null);
    },
  );

  it('asks no builder when the reader asks for less motion', async () => {
    motion = settledUnder(true);
    const asked = vi.fn(() => new Text('drawn', 'label'));
    const { page } = await mounted(listOf(hero('item')));
    await page.show(detailOf(drawnBy('header', { shuttle: asked, placeholder: asked })));
    frame(60);

    expect(asked).not.toHaveBeenCalled();
    expect(document.body.textContent).toBe('header');
  });
});
