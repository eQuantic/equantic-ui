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
import { StatefulComponent } from '../core/component';
import { getRootServiceProvider } from '../core/service-provider';
import { settledUnder, type StubbedMotionQuery } from '../utils/test-reduced-motion';
import { FlightPath } from './components/FlightPath';
import { WebFrameTicker } from './devices/frame-ticker';
import { Hero } from './hero-node';
import type { VisualNodeValue } from './nodes';
import { Column, MotionSpec, Rect, Row, Text, type VisualNode } from './runtime-exports';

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
/** The texts whose box was read, in order. */
let read: string[] = [];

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
    const box = this.isConnected ? boxes[shows] : undefined;
    return new DOMRect(box?.x ?? 0, box?.y ?? 0, box?.width ?? 0, box?.height ?? 0);
  });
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

const listOf = (...heroes: VisualNode[]): Screen => () => {
  const column = new Column(0);
  for (const hero of heroes) column.add(hero as never);
  return column;
};
const detailOf = (...heroes: VisualNode[]): Screen => () => {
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

const layer = () => document.querySelector<HTMLElement>('body > [inert]');
/** The box a flight is drawn at, as the layer writes it. */
function flown(index = 0): Rect | null {
  const root = layer()?.children[index] as HTMLElement | undefined;
  if (!root) return null;
  const at = /translate\(([-0-9.e]+)px, ([-0-9.e]+)px\)/.exec(root.style.transform)!;
  return new Rect(Number(at[1]), Number(at[2]), Number.parseFloat(root.style.width), Number.parseFloat(root.style.height));
}
/** How much of its own opacity the page's element shows, by the animation that holds it. */
function opacityOf(container: HTMLElement, shows: string): number {
  const element = Array.from(container.querySelectorAll('[data-eq-hero]')).find((at) => at.textContent === shows)!;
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
    const picture = layer()!.children[0].children[0] as HTMLElement;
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

  it('is found by a mark of the runtime’s, on its child’s element, and adds none of its own', async () => {
    const { container } = await mounted(listOf(new Hero('card', hero('item', 'photo') as VisualNode)));
    const marked = container.querySelectorAll('[data-eq-hero]');

    expect(marked).toHaveLength(1);
    expect(marked[0].getAttribute('data-eq-hero')!.split(' ')).toHaveLength(2);
    expect(marked[0].textContent).toBe('item');
  });
});
