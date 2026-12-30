/**
 * How much of an InView's child has to show, which is less than its threshold where the child is larger than what it scrolls
 * in, and is asked again whenever a size it is measured by changes (#3351).
 *
 * jsdom lays nothing out, so each box is given its size here, and the observers are stubs that keep what they were asked: the
 * part of the child, and the boxes whose size is heard. A real browser is asked in `tests/e2e/tests/in-view.spec.ts`.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { Element as Position } from './components/Element';
import { commitInViewObservers, declareInView, resetInViewForTests } from './in-view';
import { positionsOf } from './test-positions';
import { Text } from './vocabulary';

/** The observers that still watch something, oldest first. */
let watching: ViewObserver[] = [];
let sizes: SizeObserver[] = [];

class ViewObserver {
  constructor(
    private readonly callback: (entries: unknown[]) => void,
    private readonly options: { threshold: number },
  ) {}
  observe(): void {
    watching.push(this);
  }
  disconnect(): void {
    watching = watching.filter((other) => other !== this);
  }
  get needed(): number {
    return this.options.threshold;
  }
  /** Says how much of the child shows, as the browser does: compared with the part it was given. */
  shows(part: number): void {
    this.callback([{ intersectionRatio: part, isIntersecting: part >= this.needed }]);
  }
}

class SizeObserver {
  readonly boxes = new Set<Element>();
  constructor(private readonly callback: () => void) {
    sizes.push(this);
  }
  observe(box: Element): void {
    this.boxes.add(box);
  }
  disconnect(): void {
    this.boxes.clear();
  }
  hear(): void {
    this.callback();
  }
}

/** A box laid out at a size, which the case may change. */
function sized(element: HTMLElement, width: number, height: number): HTMLElement {
  element.getBoundingClientRect = () => new DOMRect(0, 0, width, height);
  for (const [name, value] of Object.entries({
    clientWidth: width,
    clientHeight: height,
    offsetWidth: width,
    offsetHeight: height,
  }))
    Object.defineProperty(element, name, { value, configurable: true });
  return element;
}

/** Says that `box` has another size, as the browser does, to whoever follows it. */
function resize(box: HTMLElement, width: number, height: number): void {
  sized(box, width, height);
  for (const observer of sizes) if (observer.boxes.has(box)) observer.hear();
}

describe('an InView larger than what it scrolls in', () => {
  let position: Position;
  let seen: boolean[];
  let child: HTMLElement;

  /** A pass that declares the InView, and its commit. */
  const pass = (threshold = 0.5) => {
    child.setAttribute(
      'data-eq-inview',
      declareInView(position, { threshold, onChanged: (visible) => seen.push(visible) }),
    );
    commitInViewObservers();
  };
  /** The one observer that watches the child. */
  const view = () => {
    expect(watching).toHaveLength(1);
    return watching[0];
  };

  beforeEach(() => {
    vi.stubGlobal('IntersectionObserver', ViewObserver);
    vi.stubGlobal('ResizeObserver', SizeObserver);
    [watching, sizes, seen] = [[], [], []];
    [position] = positionsOf(new Text('watched', 'bodyM'));
    sized(document.documentElement, 1001, 801);
    document.body.innerHTML = '<div id="around"><div id="child"></div></div>';
    child = sized(document.getElementById('child')!, 600, 200);
  });

  afterEach(() => {
    resetInViewForTests();
    vi.unstubAllGlobals();
    for (const name of [
      'clientWidth',
      'clientHeight',
      'offsetWidth',
      'offsetHeight',
      'getBoundingClientRect',
    ])
      delete (document.documentElement as unknown as Record<string, unknown>)[name];
  });

  it("is asked for the threshold itself where it fits, at the window's own size included", () => {
    pass();
    expect(view().needed).toBe(0.5);

    resize(child, 1001, 801);
    expect(view().needed).toBe(0.5);
  });

  it('is asked for that part of the height it can take, and of the width', () => {
    sized(child, 600, 1600);
    pass();
    expect(view().needed).toBeCloseTo(0.25, 6);

    resize(child, 4000, 200);
    expect(view().needed).toBeCloseTo(0.125, 6);

    resize(child, 4000, 1600);
    expect(view().needed).toBeCloseTo(0.0625, 6);
  });

  it('is measured by the smallest box that scrolls it, at the size each is laid out at', () => {
    const around = sized(document.getElementById('around')!, 700, 401);
    around.style.overflowY = 'auto';
    sized(child, 600, 1600);
    pass();
    expect(view().needed).toBeCloseTo(0.125, 6);

    // Drawn at half that, by an entrance around the two of them: it ends, and no size is heard then.
    around.getBoundingClientRect = () => new DOMRect(0, 0, 350, 200.5);
    child.getBoundingClientRect = () => new DOMRect(0, 0, 300, 800);
    window.dispatchEvent(new Event('resize'));
    expect(view().needed).toBeCloseTo(0.125, 6);
  });

  it.each([
    ['drawn at nothing', new DOMRect(0, 0, 0, 0)],
    ['turned a quarter', new DOMRect(0, 0, 1600, 600)],
    ['flattened', new DOMRect(0, 0, 600, 16)],
  ])('is measured as it is laid out when it is %s', (_, drawn) => {
    sized(child, 600, 1600).getBoundingClientRect = () => drawn;
    pass();
    expect(view().needed).toBeCloseTo(0.25, 6);
  });

  it('is not measured by a box that only clips it', () => {
    sized(document.getElementById('around')!, 700, 100).style.overflow = 'hidden';
    pass();
    expect(view().needed).toBe(0.5);
  });

  it('is asked again as it grows on the screen, and says nothing while the answer is the same', () => {
    pass();
    view().shows(1);
    const before = view();

    resize(child, 600, 1600);
    expect(view()).not.toBe(before);
    view().shows(0.4);
    expect(seen).toEqual([true]);

    view().shows(0.2);
    expect(seen).toEqual([true, false]);

    // And as it shrinks: it fits again, and is asked for half of itself.
    resize(child, 600, 500);
    expect(view().needed).toBe(0.5);
    view().shows(0.4);
    expect(seen).toEqual([true, false]);
  });

  it('is asked again when the window has another size, and when the box that scrolls it does', () => {
    const around = sized(document.getElementById('around')!, 700, 2000);
    around.style.overflowY = 'scroll';
    sized(child, 600, 1600);
    pass();
    expect(view().needed).toBeCloseTo(0.25, 6);

    sized(document.documentElement, 1001, 401);
    window.dispatchEvent(new Event('resize'));
    expect(view().needed).toBeCloseTo(0.125, 6);

    resize(around, 700, 201);
    expect(view().needed).toBeCloseTo(0.0625, 6);
  });

  it('keeps its observer when a size changes nothing it is asked', () => {
    pass();
    const before = view();
    resize(child, 500, 300);
    window.dispatchEvent(new Event('resize'));
    pass();
    expect(view()).toBe(before);
  });

  it('is asked for another threshold when a pass declares one, and what it reported stands', () => {
    pass(0.5);
    view().shows(0.6);
    pass(0.9);
    expect(view().needed).toBeCloseTo(0.9, 6);
    expect(sizes).toHaveLength(1);

    view().shows(0.95);
    expect(seen).toEqual([true]);
    view().shows(0.6);
    expect(seen).toEqual([true, false]);
  });

  it('hears nothing from an observer it let go of', () => {
    pass();
    const before = view();
    resize(child, 600, 1600);
    before.shows(1);
    expect(seen).toEqual([]);
  });

  it('follows no size where any sliver counts', () => {
    sized(child, 600, 1600);
    pass(0);
    // More than none of it: asked for none, a browser counts a child that only touches the window (#3353).
    expect(view().needed).toBeGreaterThan(0);
    expect(view().needed).toBeLessThan(1e-9);
    expect(sizes).toEqual([]);

    // Nor any longer, where a pass asks for a part no more.
    pass(0.5);
    expect(sizes[0].boxes.size).toBeGreaterThan(0);
    pass(0);
    expect(sizes[0].boxes.size).toBe(0);
  });

  it('follows nothing once it is let go', () => {
    pass();
    resetInViewForTests();
    expect(watching).toEqual([]);
    expect([...sizes[0].boxes]).toEqual([]);

    sized(document.documentElement, 1001, 101);
    window.dispatchEvent(new Event('resize'));
    expect(watching).toEqual([]);
  });
});
