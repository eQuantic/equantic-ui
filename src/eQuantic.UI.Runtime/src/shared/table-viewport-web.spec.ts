/**
 * The table viewport's WEB half, end to end: the lowered boxes, and the after-pass half that measures
 * the window, hands the wheel and a finger to the SAME transpiled scroll model Photon's host drives,
 * moves each band's layer by transform, and reports what it found. Real DOM events, a real model.
 */

import { wheelEvent } from '../dom/listener-stage';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { lowerVisualNode, type LoweringContext } from './lowering';
import { effectiveStyle } from './style-atomizer';
import { photonTheme } from './design-system.generated';
import { commitTableViewports, releaseDetachedTableViewports, scheduleTableViewportCommit } from './table-viewports';
import { bringIntoView } from '../dom/reveal';
import { GlobalKey } from './components/GlobalKey';
import { RevealRequest } from './components/RevealRequest';
import { TableScroll } from './components/TableScroll';
import { UniformTableSpans } from './components/UniformTableSpans';
import { Border, Point, TableRange, TableScrollRequest } from './value-types';
import { Size, TableOffset } from './runtime-exports';
import { Box, BoxStyle, Pressable, Text } from './vocabulary';
import { TableViewCell, TableViewport } from './table-nodes';
import { TableView } from './components/TableView';
import fixture from './component-parity.fixture.json';
import type { HtmlNode } from '../core/types';
import { KEY_MARKER, wordOf } from './key-marks';
import { rendersOfOnePage } from './test-positions';
import { settledUnder, type StubbedMotionQuery } from '../utils/test-reduced-motion';
import { withPatch } from '../eq';

const context = { textPrimary: photonTheme.textPrimary } as LoweringContext;

interface Built {
  scroll: TableScroll;
  view: HTMLElement;
  lowered: HtmlNode;
  scrolled: { across: number; down: number }[];
  viewports: { width: number; height: number }[];
}

/** The lowered tree as DOM, attributes and children, as the reconciler would write it. */
function toDom(node: HtmlNode | string): Node {
  if (typeof node === 'string') return document.createTextNode(node);
  const element = document.createElement(node.tag);
  for (const [name, value] of Object.entries(node.attributes ?? {})) element.setAttribute(name, String(value));
  for (const child of (node.children ?? []) as (HtmlNode | string)[]) {
    if (child === null || child === undefined) continue;
    if (typeof child === 'string' || 'tag' in child) element.appendChild(toDom(child));
  }
  return element;
}

function build(options: {
  rows?: number;
  width?: number;
  height?: number;
  request?: TableScrollRequest;
  parent?: HTMLElement;
  /** Where the viewport's box stands in the window, as the browser would measure it. */
  top?: number;
  left?: number;
} = {}): Built {
  const scroll = new TableScroll();
  const scrolled: { across: number; down: number }[] = [];
  const viewports: { width: number; height: number }[] = [];
  const node = new TableViewport(
    new UniformTableSpans(options.rows ?? 1_048_576, 28),
    new UniformTableSpans(16_384, 96),
    scroll,
    1,
    1,
    undefined,
    undefined,
    options.request ?? null,
    (offset: { across: number; down: number }) => scrolled.push({ across: offset.across, down: offset.down }),
    (size: { width: number; height: number }) => viewports.push({ width: size.width, height: size.height }),
  );
  for (let row = 0; row < 4; row++)
    for (let column = 0; column < 4; column++) node.add(new TableViewCell(row, column, new Text(`${row}:${column}`)));
  const lowered = lowerVisualNode(node as never, context);
  const view = toDom(lowered) as HTMLElement;
  Object.defineProperty(view, 'clientWidth', { value: options.width ?? 900, configurable: true });
  Object.defineProperty(view, 'clientHeight', { value: options.height ?? 600, configurable: true });
  const top = options.top ?? 0;
  const left = options.left ?? 0;
  view.getBoundingClientRect = () => ({ top, left, right: left, bottom: top, width: 0, height: 0, x: left, y: top }) as DOMRect;
  (options.parent ?? document.body).appendChild(view);
  commitTableViewports();
  return { scroll, view, lowered, scrolled, viewports };
}

const layer = (view: HTMLElement, band: number) => view.children[band].firstElementChild as HTMLElement;

function wheel(view: HTMLElement, init: WheelEventInit): WheelEvent {
  const event = new WheelEvent('wheel', { bubbles: true, cancelable: true, ...init });
  // happy-dom's WheelEvent drops the modifiers its init carries (measured: shiftKey is undefined while
  // a MouseEvent's is true); a browser's carries them, so the spec puts it where the browser would.
  Object.defineProperty(event, 'shiftKey', { value: init.shiftKey ?? false });
  view.dispatchEvent(event);
  return event;
}

function pointer(view: HTMLElement, type: string, x: number, y: number, pointerType = 'touch'): PointerEvent {
  const event = new PointerEvent(type, { bubbles: true, cancelable: true, clientX: x, clientY: y, pointerId: 7, pointerType });
  view.dispatchEvent(event);
  return event;
}

describe('TableViewport on the web', () => {
  // A table a case leaves in the page goes with the case, and so does what it armed: a pan's click guard and
  // its timer, which fired after the suite's teardown when nothing let it go (#1876).
  afterEach(() => {
    document.body.innerHTML = '';
    releaseDetachedTableViewports();
  });

  beforeEach(() => {
    document.body.innerHTML = '';
    // Reduced motion, so a wheel's notch lands at once instead of gliding over frames the spec does
    // not run: the glide itself is the model's, pinned in table-scroll.spec.ts.
    settledUnder(true);
  });

  /** A grid of 28-point rows and 96-point columns, one of each pinned, scrolled to (`across`, `down`), with a
   * cell and a mark keyed `cursor` over (`row`, 2): the two wrappers' styles, and the mark's wrapper. */
  const cursorLowered = (row: number, across: number, down: number, glide: typeof cursorGlide | null) => {
    const scroll = new TableScroll();
    const rows = new UniformTableSpans(1_048_576, 28);
    const columns = new UniformTableSpans(40, 96);
    scroll.arrange(new Size(900, 600), columns.total, rows.total, 96, 28, true);
    if (across || down) scroll.apply(withPatch(new TableScrollRequest(1), { offset: new TableOffset(across, down) }), rows, columns, 1, 1);
    const node = new TableViewport(rows, columns, scroll, 1, 1);
    node.add(new TableViewCell(row, 2, new Box(new BoxStyle({}))));
    const cursor = new TableViewCell(row, 2, new Box(new BoxStyle({})), true);
    cursor.key = 'cursor';
    cursor.glide = glide;
    node.add(cursor);
    const lowered = lowerVisualNode(node as never, context);
    // The cells' band is the first, and the bands' marks come after the four bands of cells.
    const cell = (lowered.children[0] as HtmlNode).children[0].children[0] as HtmlNode;
    const mark = (lowered.children[4] as HtmlNode).children[0].children[0] as HtmlNode;
    return { cell: effectiveStyle(cell), mark: effectiveStyle(mark), wrapper: mark };
  };
  const cursorGlide = { durationMs: 200, curve: { x1: 0.2, y1: 0, x2: 0, y2: 1 } };

  it('places a mark over its cell\'s very pixels, the scroll in its left and top, at the far rows too', () => {
    // Review of #1102: a mark took the scroll in a transform of its own, rounded apart from its place, so at
    // row 1 000 001 scrolled 28 000 001 points down its cell stood at -1px and the mark at 0.
    const near = cursorLowered(2, 96, 0, cursorGlide);
    expect(near.mark).toBe(near.cell);
    expect(near.cell).toContain('left: 0;');
    expect(near.mark).not.toContain('transform');
    expect(near.mark).not.toContain('transition');

    const far = cursorLowered(1_000_001, 0, 28_000_001, cursorGlide);
    expect(far.cell).toContain('top: -1px');
    expect(far.mark).toBe(far.cell);
  });

  it('names a gliding mark\'s key for the after-pass, and only a gliding one\'s (#984)', () => {
    expect(cursorLowered(2, 0, 0, cursorGlide).wrapper.attributes['data-eq-glide']).toBe('cursor');
    expect(cursorLowered(2, 0, 0, null).wrapper.attributes['data-eq-glide']).toBeUndefined();
  });

  it('is a group of four bands, four bands of marks and two scrollbars, taking every gesture itself', () => {
    const { lowered, view } = build();
    expect((lowered as { attributes: Record<string, string> }).attributes['role']).toBe('group');
    expect(effectiveStyle(lowered)).toContain('touch-action: none');
    expect(effectiveStyle(lowered)).toContain('overflow: hidden');
    // The eight bands and two scrollbars, and last the box that owns the cells in reading order (#1331).
    expect(view.children).toHaveLength(11);
    // The body's first cell sits at the band's corner; a pinned row cell keeps its own top.
    const body = lowered.children[0] as HtmlNode;
    const bodyCell = ((body.children[0] as HtmlNode).children[0] as HtmlNode);
    expect(effectiveStyle(bodyCell)).toContain('left: 0');
    expect(effectiveStyle(bodyCell)).toContain('width: 96px');
  });

  it('arranges the window, reports it once, and shows both scrollbars', () => {
    const { scroll, view, viewports, scrolled } = build();
    expect([scroll.viewport.width, scroll.viewport.height]).toEqual([888, 588]);
    expect(viewports).toEqual([{ width: 888, height: 588 }]);
    expect(scrolled).toEqual([{ across: 0, down: 0 }]);
    expect((view.children[8] as HTMLElement).style.display).toBe('block');
    expect((view.children[9] as HTMLElement).style.display).toBe('block');

    commitTableViewports();
    expect(viewports).toHaveLength(1);
  });

  it('takes the wheel, moving the cells by transform, and Shift turns it across', () => {
    const { scroll, view, scrolled } = build();
    const down = wheel(view, { deltaY: 84 });
    expect(down.defaultPrevented).toBe(true);
    expect([scroll.offset.across, scroll.offset.down]).toEqual([0, 84]);
    expect(layer(view, 0).style.transform).toBe('translate(0px, -84px)');
    expect(layer(view, 2).style.transform).toBe('');
    expect(layer(view, 1).style.transform).toBe('translate(0px, -84px)');

    wheel(view, { deltaY: 48, shiftKey: true });
    expect([scroll.offset.across, scroll.offset.down]).toEqual([48, 84]);
    expect(layer(view, 2).style.transform).toBe('translate(-48px, 0px)');
    expect(scrolled[scrolled.length - 1]).toEqual({ across: 48, down: 84 });
  });

  it('lets the page have what it cannot take at the end of the grid', () => {
    const { scroll, view } = build({ rows: 30 });
    const end = 30 * 28 - scroll.viewport.height;
    wheel(view, { deltaY: end });
    const past = wheel(view, { deltaY: 100 });
    expect(scroll.offset.down).toBe(end);
    expect(past.defaultPrevented).toBe(false);
  });

  it('pans with a finger past the slop, and swallows the click its lift sends', () => {
    const { scroll, view } = build();
    const pressed = vi.fn();
    view.addEventListener('click', pressed);

    pointer(view, 'pointerdown', 400, 400);
    pointer(view, 'pointermove', 400, 395);
    expect(scroll.offset.down).toBe(0);
    pointer(view, 'pointermove', 400, 340);
    pointer(view, 'pointerup', 400, 340);
    expect(scroll.offset.down).toBe(60);

    view.dispatchEvent(new MouseEvent('click', { bubbles: true }));
    expect(pressed).not.toHaveBeenCalled();
  });

  it('lets go of the click guard with the click it swallowed, so no timer of its waits (#1876)', () => {
    vi.useFakeTimers();
    try {
      const { view } = build();
      pointer(view, 'pointerdown', 400, 400);
      pointer(view, 'pointermove', 400, 340);
      pointer(view, 'pointerup', 400, 340);
      const armed = vi.getTimerCount();
      view.dispatchEvent(new MouseEvent('click', { bubbles: true }));

      expect(vi.getTimerCount(), 'the guard and its timer went with the click it stopped').toBe(armed - 1);
    } finally {
      vi.useRealTimers();
    }
  });

  it("moves with a trackpad's two fingers as they go, and glides on a wheel's notch (#1662)", () => {
    settledUnder(false);
    const { scroll, view } = build({ rows: 200, height: 300 });

    // As fast as two notches and a half, in whole pixels.
    view.dispatchEvent(wheelEvent({ dy: 251, wy: -251 }));
    expect(scroll.offset.down).toBe(251);
    view.dispatchEvent(wheelEvent({ dy: 100, wy: -120, at: 1000 }));
    expect(scroll.offset.down).toBe(251);
  });

  it('leaves a pinch, and the Control key with the wheel, to the page they zoom (#1662)', () => {
    const { scroll, view } = build({ rows: 200, height: 300 });

    const zooms = [wheelEvent({ dy: 7, wy: -120, ctrl: true }), wheelEvent({ dy: 100, wy: -120, ctrl: true })];
    for (const zoom of zooms) view.dispatchEvent(zoom);

    expect(zooms.map((zoom) => zoom.defaultPrevented)).toEqual([false, false]);
    expect(scroll.offset.down).toBe(0);
  });

  // #1007: what a finger's pan cannot follow passes to the page around the table.
  const pageAround = (scrollTop: number) => {
    const page = document.createElement('div');
    page.style.overflowY = 'auto';
    let top = scrollTop;
    Object.defineProperty(page, 'scrollTop', { get: () => top, set: (value: number) => (top = value), configurable: true });
    document.body.appendChild(page);
    return page;
  };
  const toItsEnd = (view: HTMLElement, scroll: { offset: { down: number } }, less = 0) => {
    wheel(view, { deltaY: 100_000, deltaMode: 0 });
    const end = scroll.offset.down;
    if (less) wheel(view, { deltaY: -less, deltaMode: 0 });
    return end;
  };

  it("passes a finger's pan to the page around it when the table is at its last row", () => {
    const page = pageAround(500);
    const { scroll, view } = build({ rows: 20, height: 300, parent: page });
    const end = toItsEnd(view, scroll);

    pointer(view, 'pointerdown', 300, 200);
    pointer(view, 'pointermove', 300, 150);
    pointer(view, 'pointermove', 300, 100);
    pointer(view, 'pointerup', 300, 100);

    expect(scroll.offset.down).toBe(end);
    expect(page.scrollTop).toBe(600);
    // The lift's click is the pan's, and swallowed, as in any pan.
    view.dispatchEvent(new MouseEvent('click', { bubbles: true }));
  });

  it("gives a finger's pan to the table while it can follow, and the rest to the page", () => {
    const page = pageAround(500);
    const { scroll, view } = build({ rows: 20, height: 300, parent: page });
    const end = toItsEnd(view, scroll, 56);
    expect(scroll.offset.down).toBe(end - 56);

    pointer(view, 'pointerdown', 300, 200);
    pointer(view, 'pointermove', 300, 150);
    pointer(view, 'pointermove', 300, 100);
    pointer(view, 'pointerup', 300, 100);

    expect(scroll.offset.down).toBe(end);
    expect(page.scrollTop).toBe(544);
    view.dispatchEvent(new MouseEvent('click', { bubbles: true }));
  });

  // A box around the table draws it at half its size: a pixel of the finger's is two of the grid's.
  const drawnAtHalf = (view: HTMLElement) => {
    const { clientWidth: width, clientHeight: height } = view;
    Object.defineProperty(view, 'offsetWidth', { value: width, configurable: true });
    view.getBoundingClientRect = () => new DOMRect(0, 0, width / 2, height / 2);
  };

  it('follows the finger in a table drawn at another size, and passes on what it could not take as the page has it', () => {
    const page = pageAround(500);
    const { scroll, view } = build({ rows: 20, height: 300, parent: page });
    const end = toItsEnd(view, scroll, 56);
    drawnAtHalf(view);

    pointer(view, 'pointerdown', 150, 140);
    pointer(view, 'pointermove', 150, 120);
    expect(scroll.offset.down).toBe(end - 16);
    pointer(view, 'pointermove', 150, 80);
    pointer(view, 'pointerup', 150, 80);

    expect(scroll.offset.down).toBe(end);
    expect(page.scrollTop, 'the 60 the finger moved, less the 28 the grid took of them on screen').toBe(532);
    view.dispatchEvent(new MouseEvent('click', { bubbles: true }));
  });

  it('drags the thumb where it is drawn, in a table drawn at another size', () => {
    const { scroll, view } = build({ rows: 100 });
    const thumb = scroll.thumbOf('vertical')!;
    drawnAtHalf(view);
    const [x, y] = [(thumb.x + 4) / 2, (thumb.y + 4) / 2];
    pointer(view, 'pointerdown', x, y, 'mouse');
    pointer(view, 'pointermove', x, y + 10, 'mouse');
    expect(scroll.thumbOf('vertical')!.y - thumb.y).toBeCloseTo(20, 0);
    pointer(view, 'pointerup', x, y + 10, 'mouse');
  });

  it('leaves a drag surface inside a cell its gesture', () => {
    const { scroll, view } = build();
    const grip = document.createElement('div');
    grip.setAttribute('data-eq-drag', '');
    view.appendChild(grip);

    grip.dispatchEvent(new PointerEvent('pointerdown', { bubbles: true, cancelable: true, clientX: 400, clientY: 400, pointerId: 7, pointerType: 'touch' }));
    pointer(view, 'pointermove', 400, 340);
    pointer(view, 'pointerup', 400, 340);

    expect(scroll.offset.down).toBe(0);
  });

  it('leaves a tap to the cell under it', () => {
    const { scroll, view } = build();
    const pressed = vi.fn();
    view.addEventListener('click', pressed);

    pointer(view, 'pointerdown', 400, 400);
    pointer(view, 'pointerup', 400, 400);
    view.dispatchEvent(new MouseEvent('click', { bubbles: true }));

    expect(pressed).toHaveBeenCalledTimes(1);
    expect(scroll.offset.down).toBe(0);
  });

  it('drags the vertical thumb to the end of the grid', () => {
    const { scroll, view } = build();
    const thumb = scroll.thumbOf('vertical')!;
    pointer(view, 'pointerdown', thumb.x + 4, thumb.y + 4, 'mouse');
    pointer(view, 'pointermove', thumb.x + 4, 5000, 'mouse');
    pointer(view, 'pointerup', thumb.x + 4, 5000, 'mouse');
    expect(scroll.offset.down + scroll.viewport.height).toBe(1_048_576 * 28);
  });

  it('reveals a requested row, once per version', () => {
    const { scroll } = build({ request: withPatch(new TableScrollRequest(1), { reveal: new TableRange(40, 3) }) });
    expect(scroll.offset.down + scroll.viewport.height).toBe(41 * 28);
  });

  it('takes the visible height of the scroller around it when its own came out empty', () => {
    const page = document.createElement('div');
    page.style.overflowY = 'auto';
    Object.defineProperty(page, 'clientHeight', { value: 844, configurable: true });
    document.body.appendChild(page);

    const { view, scroll } = build({ height: 0, parent: page });

    expect(view.style.height).toBe('844px');
    expect(scroll.viewport.height).toBeGreaterThan(0);
  });

  // #1006: a table below the top of its page ends where the page's visible part ends.
  const scrollingPage = (scrollTop = 0) => {
    const page = document.createElement('div');
    page.style.overflowY = 'auto';
    Object.defineProperty(page, 'clientHeight', { value: 844, configurable: true });
    Object.defineProperty(page, 'scrollTop', { value: scrollTop, configurable: true });
    document.body.appendChild(page);
    return page;
  };

  it('takes what is left of the scroller from where it starts, when its own height came out empty', () => {
    const { view } = build({ height: 0, parent: scrollingPage(), top: 36 });

    expect(view.style.height).toBe('808px');
  });

  it('takes what is left from where it starts in the content, however far the scroller is scrolled', () => {
    // Scrolled 100 down, the box that starts 36 into the page's content stands 64 above its top.
    const { view } = build({ height: 0, parent: scrollingPage(100), top: -64 });

    expect(view.style.height).toBe('808px');
  });

  it('takes what is left of a sideways scroller from where it starts, when its own width came out empty', () => {
    const strip = document.createElement('div');
    strip.style.overflowX = 'auto';
    Object.defineProperty(strip, 'clientWidth', { value: 700, configurable: true });
    document.body.appendChild(strip);
    const { view } = build({ width: 0, height: 300, parent: strip, left: 120 });

    expect(view.style.width).toBe('580px');
  });

  it('takes the whole extent the scroller shows when what is left from where it starts is a sliver', () => {
    // 244 left of 844, under half: a table far down a long page scrolls into view whole.
    const { view } = build({ height: 0, parent: scrollingPage(), top: 600 });

    expect(view.style.height).toBe('844px');
  });

  it("adopts the server's boxes at hydration, then scrolls them", async () => {
    // The markup the C# server writes for the parity case `table-view`, which the parity spec pins
    // against this side's lowering, hydrated by the same component.
    interface Written {
      tag: string;
      text?: string;
      attrs: Record<string, string>;
      children: Written[];
    }
    const write = (node: Written): Node => {
      if (node.tag === '#text') return document.createTextNode(node.text ?? '');
      const element = document.createElement(node.tag);
      for (const [name, value] of Object.entries(node.attrs)) element.setAttribute(name, value);
      for (const child of node.children) element.appendChild(write(child));
      return element;
    };
    const container = document.createElement('div');
    container.appendChild(write((fixture as unknown as Record<string, Written[]>)['table-view'][0]));
    document.body.appendChild(container);
    const view = container.firstElementChild as HTMLElement;
    Object.defineProperty(view, 'clientWidth', { value: 300, configurable: true });
    Object.defineProperty(view, 'clientHeight', { value: 120, configurable: true });
    const server = [...view.querySelectorAll('span')].find((span) => span.textContent === '2:2')!;
    expect(view.hasAttribute('data-eq-table')).toBe(false);

    const scrolled: number[] = [];
    const table = new TableView(
      new UniformTableSpans(6, 28),
      new UniformTableSpans(4, 96),
      (row: number, column: number) => new Text(`${row}:${column}`, 'caption', photonTheme.textPrimary),
      1,
      1,
      3,
      undefined,
      undefined,
      [
        new TableViewCell(0, 0, new Box(new BoxStyle({ border: new Border(2, photonTheme.focusRing) })), true, 2, 2),
      ],
      null,
      (offset: { down: number }) => scrolled.push(offset.down),
      null,
      'grid',
    );
    table.hydrate(container);
    await Promise.resolve();

    // Adopted, not drawn again: the server's cell is the one in the document, and the after-pass
    // found the element by the marker hydration gave it.
    expect(view.isConnected).toBe(true);
    expect(view.getAttribute('data-eq-table')).not.toBeNull();
    expect(server.isConnected).toBe(true);
    expect(scrolled).toEqual([0]);

    wheel(view, { deltaY: 40 });
    expect(scrolled[scrolled.length - 1]).toBe(40);
    expect(layer(view, 0).style.transform).toBe('translate(0px, -40px)');
    expect(server.isConnected).toBe(true);
  });

  // #1876: the click guard a pan arms is the table's, and leaves with it. Its 400 ms timer outlived the table and
  // fired after a spec's teardown, against a page that was gone, failing the runtime suite now and then.
  // Where nothing observes a table's size, the table is still the one it leaves with: it was watched only
  // through its ResizeObserver, so without one an unmount never reached the guard.
  it.each([
    ['a ResizeObserver', true],
    ['no ResizeObserver', false],
  ])("lets go of a pan's click guard when its table leaves, with %s, and its timer touches nothing after", async (_, observed) => {
    const original = globalThis.ResizeObserver;
    if (!observed) (globalThis as { ResizeObserver?: unknown }).ResizeObserver = undefined;
    vi.useFakeTimers();
    try {
      const { view } = build();
      pointer(view, 'pointerdown', 400, 400);
      pointer(view, 'pointermove', 400, 340);

      // The table leaves before the lift's click: a rerender dropped it.
      view.remove();
      scheduleTableViewportCommit();
      await Promise.resolve();

      const heard = vi.fn();
      document.body.addEventListener('click', heard);
      document.body.dispatchEvent(new MouseEvent('click', { bubbles: true }));
      expect(heard, 'a click on the page after the table left is the page\'s').toHaveBeenCalledTimes(1);

      expect(vi.getTimerCount(), 'no timer of the table is left to fire against a page that may be gone').toBe(0);
    } finally {
      vi.useRealTimers();
      globalThis.ResizeObserver = original;
    }
  });

  it('lets go of the observer of a table a pass removed, though the pass declared no other', async () => {
    const observers: { disconnected: boolean }[] = [];
    const original = globalThis.ResizeObserver;
    globalThis.ResizeObserver = class {
      readonly record = { disconnected: false };
      constructor() {
        observers.push(this.record);
      }
      observe() {}
      disconnect() {
        this.record.disconnected = true;
      }
    } as never;
    try {
      const { view } = build();
      expect(observers).toHaveLength(1);

      // A rerender that dropped the table: nothing is declared, and the commit still sweeps.
      view.remove();
      scheduleTableViewportCommit();
      await Promise.resolve();

      expect(observers[0].disconnected).toBe(true);
    } finally {
      globalThis.ResizeObserver = original;
    }
  });

  it('brings a focused control in a cell past the window into view, and undoes a box the browser scrolled', () => {
    const { scroll, view } = build();
    const body = view.children[0] as HTMLElement;
    const target = body.querySelector('span') as HTMLElement;
    // Laid below the 588 points the cells scroll in.
    target.getBoundingClientRect = () => ({ left: 200, top: 700, width: 96, height: 28, right: 296, bottom: 728, x: 200, y: 700, toJSON: () => ({}) }) as DOMRect;

    target.dispatchEvent(new FocusEvent('focusin', { bubbles: true }));

    expect([scroll.offset.across, scroll.offset.down]).toEqual([0, 140]);
    expect(layer(view, 0).style.transform).toBe('translate(0px, -140px)');

    body.scrollTop = 40;
    body.dispatchEvent(new Event('scroll'));
    expect(body.scrollTop).toBe(0);
  });

  /** Asks for the cell's node to the start of its room on both axes, where a browser would draw it at `at`. */
  const ask = (view: HTMLElement, cell: string, at: DOMRect) => {
    const key = new GlobalKey();
    const node = view.querySelector(`[data-eq-cell="${cell}"]`)!.firstElementChild!;
    node.setAttribute(KEY_MARKER, wordOf(key));
    node.getBoundingClientRect = () => at;
    node.getClientRects = () => [at] as unknown as DOMRectList;
    bringIntoView([new RevealRequest(key, 'start', 'start', true, 0)]);
  };

  it('brings a cell a component asked for clear of the pinned bands, and tells the owner', () => {
    const { scroll, view, scrolled } = build({ top: 50, left: 20 });
    ask(view, '3:3', new DOMRect(20 + 1000, 50 + 900, 96, 28));

    expect([scroll.offset.across, scroll.offset.down]).toEqual([1000 - 96, 900 - 28]);
    expect(layer(view, 0).style.transform).toBe('translate(-904px, -872px)');
    expect(scrolled[scrolled.length - 1]).toEqual({ across: 904, down: 872 });
  });

  it('brings a cell of a pinned row along, and leaves the rows where they are', () => {
    const { scroll, view } = build();
    ask(view, '0:3', new DOMRect(1000, 0, 96, 28));
    expect([scroll.offset.across, scroll.offset.down]).toEqual([1000 - 96, 0]);
  });

  it('brings a focused control in by the size the table is laid out at, whatever it is drawn at', () => {
    const { scroll, view } = build();
    const target = view.children[0].querySelector('span') as HTMLElement;
    drawnAtHalf(view);
    target.getBoundingClientRect = () => new DOMRect(100, 350, 48, 14);

    target.dispatchEvent(new FocusEvent('focusin', { bubbles: true }));

    expect([scroll.offset.across, scroll.offset.down]).toEqual([0, 140]);
  });

  it('is a stop of the Tab order, and the keys it takes scroll it', () => {
    const { scroll, view } = build();
    expect(view.getAttribute('tabindex')).toBe('0');
    view.focus();

    const key = (name: string, init: KeyboardEventInit = {}) => {
      const event = new KeyboardEvent('keydown', { key: name, bubbles: true, cancelable: true, ...init });
      view.dispatchEvent(event);
      return event;
    };
    expect(key('PageDown').defaultPrevented).toBe(true);
    expect(scroll.offset.down).toBe(588 - 28);
    key('End', { metaKey: true });
    expect(scroll.offset.down + scroll.viewport.height).toBe(1_048_576 * 28);
    expect(scroll.offset.across + scroll.viewport.width).toBe(16_384 * 96);
    key('Home');
    expect(scroll.offset.down).toBe(0);
    expect(key('ArrowUp').defaultPrevented).toBe(false);
  });

  it("walks its cells' controls row by row across the bands they are painted in", () => {
    const node = new TableViewport(new UniformTableSpans(2, 28), new UniformTableSpans(2, 96), new TableScroll(), 1, 1);
    for (let row = 0; row < 2; row++)
      for (let column = 0; column < 2; column++)
        node.add(new TableViewCell(row, column, new Pressable(new Text(`${row}:${column}`), () => {}, `${row}:${column}`)));
    const view = toDom(lowerVisualNode(node as never, context)) as HTMLElement;
    Object.defineProperty(view, 'clientWidth', { value: 400, configurable: true });
    Object.defineProperty(view, 'clientHeight', { value: 200, configurable: true });
    document.body.appendChild(view);
    commitTableViewports();

    const tab = (shiftKey = false) => {
      const event = new KeyboardEvent('keydown', { key: 'Tab', shiftKey, bubbles: true, cancelable: true });
      (document.activeElement ?? view).dispatchEvent(event);
      return event;
    };
    const cellOf = () => (document.activeElement as HTMLElement).closest('[data-eq-cell]')?.getAttribute('data-eq-cell');

    view.focus();
    const visited: (string | null | undefined)[] = [];
    for (let i = 0; i < 4; i++) {
      expect(tab().defaultPrevented).toBe(true);
      visited.push(cellOf());
    }
    // Painted body first, read from the corner.
    expect(visited).toEqual(['0:0', '0:1', '1:0', '1:1']);

    tab(true);
    expect(cellOf()).toBe('1:0');
    tab(true);
    tab(true);
    tab(true);
    expect(document.activeElement).toBe(view);

    // Past the last, the browser's own Tab goes on from the last control the document holds here.
    view.focus();
    for (let i = 0; i < 4; i++) tab();
    const leaving = tab();
    expect(leaving.defaultPrevented).toBe(false);
    expect(cellOf()).toBe('0:0');
  });

  it('leaves the keyboard to what composes it when it declines the focus', () => {
    const node = new TableViewport(
      new UniformTableSpans(2, 28),
      new UniformTableSpans(2, 96),
      new TableScroll(),
      1,
      1,
      undefined,
      undefined,
      null,
      null,
      null,
      null,
      false,
    );
    for (let row = 0; row < 2; row++)
      for (let column = 0; column < 2; column++)
        node.add(new TableViewCell(row, column, new Pressable(new Text(`${row}:${column}`), () => {}, `${row}:${column}`)));
    const view = toDom(lowerVisualNode(node as never, context)) as HTMLElement;
    Object.defineProperty(view, 'clientWidth', { value: 400, configurable: true });
    Object.defineProperty(view, 'clientHeight', { value: 200, configurable: true });
    document.body.appendChild(view);
    commitTableViewports();

    expect(view.hasAttribute('tabindex')).toBe(false);
    const tab = (shiftKey = false) => {
      const event = new KeyboardEvent('keydown', { key: 'Tab', shiftKey, bubbles: true, cancelable: true });
      (document.activeElement ?? view).dispatchEvent(event);
      return event;
    };
    const cellOf = () => (document.activeElement as HTMLElement).closest('[data-eq-cell]')?.getAttribute('data-eq-cell');

    // Into the cells from the corner, still in reading order; back past the first, out of the table.
    (view.querySelector('[data-eq-cell="0:0"] [tabindex], [data-eq-cell="0:0"] button') as HTMLElement).focus();
    expect(tab().defaultPrevented).toBe(true);
    expect(cellOf()).toBe('0:1');
    tab(true);
    expect(cellOf()).toBe('0:0');
    expect(tab(true).defaultPrevented).toBe(false);
  });

  it('keeps scrolling while a drag the composing component holds is past the cells', () => {
    // The test moves the clock: on the machine's own, a busy one read the offset after the frame that starts the
    // clock and before the first that scrolls (#2668).
    vi.useFakeTimers();
    try {
      const { scroll, view } = build();
      scroll.autoScroll(new Point(400, scroll.viewport.height + 60));
      // A pass, as the composing component's rebuild brings, starts the clock.
      commitTableViewports();
      vi.advanceTimersByTime(120);

      const reached = scroll.offset.down;
      expect(reached).toBeGreaterThan(0);
      expect(layer(view, 0).style.transform).toContain(`-${reached}px`);

      vi.advanceTimersByTime(120);
      expect(scroll.offset.down, 'the drag is still held').toBeGreaterThan(reached);

      const left = scroll.offset.down;
      scroll.autoScroll(null);
      vi.advanceTimersByTime(120);
      expect(scroll.offset.down, 'the drag was let go').toBe(left);
      expect(vi.getTimerCount(), 'and no frame is asked for').toBe(0);
    } finally {
      vi.useRealTimers();
    }
  });
});

/** What the spec's `animate` hands back: what it was asked, and the progress a test sets. */
interface FakeMotion {
  keyframes: Keyframe[];
  options: KeyframeAnimationOptions;
  playState: string;
  progress: number;
  cancel: ReturnType<typeof vi.fn>;
  effect: { getComputedTiming(): { progress: number } };
}

describe('A table and a grid on the web (#1081)', () => {
  type CellRole = 'cell' | 'columnHeader' | 'rowHeader';

  /** A viewport of Excel's extent, its first row and column pinned, holding the cells of rows 0 to 30 and
   * columns 0 to 12: row 0's the headers of their columns, the corner among them, column 0's of their rows,
   * and the cells of rows 2 to 4 of column 2 selected with the one of row 3 current. */
  function lowered(role?: 'group' | 'table' | 'grid'): HtmlNode {
    const scroll = new TableScroll();
    const rows = new UniformTableSpans(1_048_577, 28);
    const columns = new UniformTableSpans(16_385, 96);
    scroll.arrange(new Size(900, 600), columns.total, rows.total, 96, 28, true);
    const node = new TableViewport(
      rows,
      columns,
      scroll,
      1,
      1,
      undefined,
      undefined,
      null,
      null,
      null,
      'Ledger',
      true,
      role,
    );
    for (let row = 0; row <= 30; row++)
      for (let column = 0; column <= 12; column++) {
        const cellRole: CellRole = row === 0 ? 'columnHeader' : column === 0 ? 'rowHeader' : 'cell';
        const selected = column === 2 && row >= 2 && row <= 4;
        const current = column === 2 && row === 3;
        node.add(new TableViewCell(row, column, new Text(`${row}:${column}`), false, 1, 1, cellRole, selected, current));
      }
    return lowerVisualNode(node as never, context);
  }

  /** Every element of a lowered tree, depth first. */
  function* walk(node: HtmlNode): Generator<HtmlNode> {
    yield node;
    for (const child of (node.children ?? []) as (HtmlNode | string)[])
      if (child && typeof child !== 'string' && 'tag' in child) yield* walk(child);
  }

  const byId = (root: HtmlNode, id: string) => [...walk(root)].find((node) => node.attributes?.['id'] === id);
  const cellAt = (root: HtmlNode, row: number, column: number) =>
    [...walk(root)].find((node) => node.attributes?.['data-eq-cell'] === `${row}:${column}`)!;

  it('reads a grid of Excel\'s extent as rows owning their cells across the bands', () => {
    const grid = lowered('grid');
    expect(grid.attributes['role']).toBe('grid');
    expect(grid.attributes['aria-rowcount']).toBe('1048577');
    expect(grid.attributes['aria-colcount']).toBe('16385');
    expect(grid.attributes['aria-multiselectable']).toBe('true');
    // Four bands of cells, four of marks and two scrollbars come first, where the after-pass counts them.
    const rowgroup = grid.children[10] as HtmlNode;
    expect(rowgroup.attributes['role']).toBe('rowgroup');
    expect(rowgroup.children).toHaveLength(31);
    const row3 = rowgroup.children[3] as HtmlNode;
    expect(row3.attributes['role']).toBe('row');
    expect(row3.attributes['aria-rowindex']).toBe('4');
    const owned = String(row3.attributes['aria-owns']).split(' ');
    expect(owned).toHaveLength(13);
    expect(owned[0]).toMatch(/-3-0$/);
    const cell = byId(grid, owned[2])!;
    expect(cell).toBe(cellAt(grid, 3, 2));
    expect(cell.attributes['role']).toBe('gridcell');
    expect(cell.attributes['aria-colindex']).toBe('3');
    for (let band = 0; band < 8; band++) expect((grid.children[band] as HtmlNode).attributes['role']).toBe('none');
  });

  it('says which cells are headers, the corner among the headers of the columns', () => {
    const grid = lowered('grid');
    expect(cellAt(grid, 0, 2).attributes['role']).toBe('columnheader');
    expect(cellAt(grid, 3, 0).attributes['role']).toBe('rowheader');
    const corner = cellAt(grid, 0, 0);
    expect(corner.attributes['role']).toBe('columnheader');
    expect(corner.attributes['aria-hidden']).toBeUndefined();
    const row0 = (grid.children[10] as HtmlNode).children[0] as HtmlNode;
    expect(String(row0.attributes['aria-owns']).split(' ')[0]).toBe(corner.attributes['id']);
  });

  it("stands each header at its column's place in every row, where a browser counts it", () => {
    // A browser places a cell by its order among the cells its row owns, not by its aria-colindex: Safari
    // read the header of column H over column G while the corner was left out of the headers' row.
    const grid = lowered('grid');
    const rows = (grid.children[10] as HtmlNode).children as HtmlNode[];
    const columnsOf = (row: HtmlNode) =>
      String(row.attributes['aria-owns']).split(' ').map((id) => byId(grid, id)!.attributes['aria-colindex']);
    const headers = columnsOf(rows[0]);
    expect(headers).toHaveLength(13);
    for (const row of rows) expect(columnsOf(row)).toEqual(headers);
  });

  it('marks the selected cells and the current one in a grid, and no other', () => {
    const grid = lowered('grid');
    for (const row of [2, 3, 4]) expect(cellAt(grid, row, 2).attributes['aria-selected']).toBe('true');
    expect(cellAt(grid, 3, 2).attributes['aria-current']).toBe('true');
    expect(cellAt(grid, 5, 2).attributes['aria-selected']).toBe('false');
    expect(cellAt(grid, 2, 2).attributes['aria-current']).toBeUndefined();
    expect([...walk(grid)].filter((node) => node.attributes?.['aria-current'])).toHaveLength(1);
  });

  it('says a selected header is selected in a grid, and nothing of one that is not, as Photon does', () => {
    const scroll = new TableScroll();
    const rows = new UniformTableSpans(2, 28);
    const columns = new UniformTableSpans(3, 96);
    scroll.arrange(new Size(900, 600), columns.total, rows.total, 96, 28, true);
    const node = new TableViewport(
      rows,
      columns,
      scroll,
      0,
      0,
      undefined,
      undefined,
      null,
      null,
      null,
      'Ledger',
      true,
      'grid',
    );
    node.add(new TableViewCell(0, 1, new Text('A'), false, 1, 1, 'columnHeader', true));
    node.add(new TableViewCell(0, 2, new Text('B'), false, 1, 1, 'columnHeader'));
    node.add(new TableViewCell(1, 0, new Text('1'), false, 1, 1, 'rowHeader', true));
    const grid = lowerVisualNode(node as never, context);
    expect(cellAt(grid, 0, 1).attributes['aria-selected']).toBe('true');
    expect(cellAt(grid, 0, 2).attributes['aria-selected']).toBeUndefined();
    expect(cellAt(grid, 1, 0).attributes['aria-selected']).toBe('true');
  });

  it('reads a table as rows of cells, with no selection', () => {
    const table = lowered('table');
    expect(table.attributes['role']).toBe('table');
    expect(table.attributes['aria-multiselectable']).toBeUndefined();
    expect(cellAt(table, 3, 2).attributes['role']).toBe('cell');
    expect(cellAt(table, 3, 2).attributes['aria-selected']).toBeUndefined();
    expect((table.children[10] as HtmlNode).attributes['role']).toBe('rowgroup');
  });

  it('says what a cell spans, as Photon does', () => {
    const scroll = new TableScroll();
    const rows = new UniformTableSpans(3, 28);
    const columns = new UniformTableSpans(4, 96);
    scroll.arrange(new Size(900, 600), columns.total, rows.total, 96, 28, true);
    const node = new TableViewport(
      rows,
      columns,
      scroll,
      0,
      0,
      undefined,
      undefined,
      null,
      null,
      null,
      'Totals',
      true,
      'table',
    );
    node.add(new TableViewCell(0, 0, new Text('Quarter'), false, 1, 2, 'columnHeader'));
    node.add(new TableViewCell(1, 0, new Text('Q1'), false, 2));
    node.add(new TableViewCell(1, 1, new Text('14,02')));
    const table = lowerVisualNode(node as never, context);
    expect(cellAt(table, 0, 0).attributes['aria-colspan']).toBe('2');
    expect(cellAt(table, 0, 0).attributes['aria-rowspan']).toBeUndefined();
    expect(cellAt(table, 1, 0).attributes['aria-rowspan']).toBe('2');
    expect(cellAt(table, 1, 1).attributes['aria-colspan']).toBeUndefined();
  });

  it('stays a group by default, its cells saying nothing of rows or columns', () => {
    const group = lowered();
    expect(group.attributes['role']).toBe('group');
    expect(group.attributes['aria-rowcount']).toBeUndefined();
    expect(group.children).toHaveLength(11);
    const cell = cellAt(group, 3, 2);
    expect(cell.attributes['role']).toBeUndefined();
    expect(cell.attributes['aria-colindex']).toBeUndefined();
  });

  it('reads a group row by row, whichever band draws a cell, as Photon does (#1331)', () => {
    const group = lowered();
    const cell = cellAt(group, 3, 2);
    const owner = group.children[group.children.length - 1] as HtmlNode;
    expect(owner.attributes['role']).toBeUndefined();
    const owned = owner.attributes['aria-owns']!.split(' ');
    // The pinned row's cells first, column by column, then row 1's, never band by band.
    expect(owned.indexOf(cell.attributes['id']!)).toBeGreaterThan(owned.indexOf(cellAt(group, 3, 0).attributes['id']!));
    expect(owned.indexOf(cellAt(group, 1, 0).attributes['id']!)).toBeGreaterThan(owned.indexOf(cellAt(group, 0, 3).attributes['id']!));
    const ids = owned.map((id) => id.split('-').slice(-2).map(Number));
    const rowMajor = ids.slice().sort((a, b) => a[0]! - b[0]! || a[1]! - b[1]!);
    expect(ids).toEqual(rowMajor);
  });
});

describe('A gliding mark on the web, glided by the after-pass (#984)', () => {
  const glide = { durationMs: 200, curve: { x1: 0.2, y1: 0, x2: 0, y2: 1 } };
  const prototype = HTMLElement.prototype as { animate?: unknown };
  const original = prototype.animate;
  let motions: FakeMotion[];
  let motion: StubbedMotionQuery;

  beforeEach(() => {
    document.body.innerHTML = '';
    motions = [];
    motion = settledUnder(false);
    prototype.animate = function (keyframes: Keyframe[], options: KeyframeAnimationOptions) {
      const motion: FakeMotion = {
        keyframes,
        options,
        playState: 'running',
        progress: 0,
        cancel: vi.fn(() => {
          motion.playState = 'idle';
        }),
        effect: { getComputedTiming: () => ({ progress: motion.progress }) },
      };
      motions.push(motion);
      return motion;
    };
  });

  afterEach(() => {
    prototype.animate = original;
  });

  /** A grid whose passes each hold a mark keyed `cursor`: a pass lowers it, writes the mark's glide attribute
   * onto the element the first pass mounted, as the reconciler keeps a keyed element and patches it, and
   * commits. */
  function grid() {
    const scroll = new TableScroll();
    const rows = new UniformTableSpans(200, 28);
    const columns = new UniformTableSpans(40, 96);
    let view: HTMLElement | null = null;
    // One page's passes: the viewport keeps its position, and the id the first pass stamped.
    const render = rendersOfOnePage();
    const mark = () => view!.children[4].firstElementChild!.firstElementChild as HTMLElement;
    const pass = (row: number, column: number, options: { columns?: number; glide?: typeof glide | null } = {}) => {
      const node = new TableViewport(rows, columns, scroll, 1, 1);
      const cursor = new TableViewCell(row, column, new Box(new BoxStyle({})), true);
      cursor.key = 'cursor';
      cursor.columns = options.columns ?? 1;
      cursor.glide = options.glide === undefined ? glide : options.glide;
      node.add(cursor);
      const lowered = render(() => lowerVisualNode(node as never, context));
      if (!view) {
        view = toDom(lowered) as HTMLElement;
        Object.defineProperty(view, 'clientWidth', { value: 900, configurable: true });
        Object.defineProperty(view, 'clientHeight', { value: 600, configurable: true });
        document.body.appendChild(view);
      } else {
        const written = ((lowered.children[4] as HtmlNode).children[0].children[0] as HtmlNode).attributes['data-eq-glide'];
        if (written) mark().setAttribute('data-eq-glide', String(written));
        else mark().removeAttribute('data-eq-glide');
      }
      commitTableViewports();
    };
    return { pass, scroll, rows, columns };
  }

  it('glides a mark moved to other cells from where it stood, its size laid out on the way', () => {
    const { pass } = grid();
    pass(2, 2);
    expect(motions).toHaveLength(0);

    pass(3, 4, { columns: 2 });
    expect(motions).toHaveLength(1);
    expect(motions[0].keyframes).toEqual([
      { translate: '-192px -28px', width: '96px', height: '28px' },
      { translate: '0px 0px', width: '192px', height: '28px' },
    ]);
    expect(motions[0].options).toEqual({ duration: 200, easing: 'cubic-bezier(0.2, 0, 0, 1)' });
  });

  it('never glides a mark the grid scrolls under, though the scroll rebuilt the cells', () => {
    const { pass, scroll, rows, columns } = grid();
    pass(2, 4);
    scroll.apply(withPatch(new TableScrollRequest(1), { offset: new TableOffset(96, 28) }), rows, columns, 1, 1);
    pass(2, 4);
    expect(motions).toHaveLength(0);
  });

  it('stands a mark where it is at once under reduced motion', () => {
    const { pass } = grid();
    pass(2, 2);
    motion.report(true);
    pass(2, 3);
    expect(motions).toHaveLength(0);
    // The frame's answer, asked of the browser when the page settled and never again (#499).
    expect(motion.asked).toBe(1);
  });

  it('stops a glide turned off, and turned on again starts it where the mark stands', () => {
    const { pass } = grid();
    pass(2, 2);
    pass(2, 3);
    expect(motions).toHaveLength(1);

    pass(2, 5, { glide: null });
    expect(motions[0].cancel).toHaveBeenCalled();
    pass(2, 5);
    expect(motions).toHaveLength(1);

    pass(2, 6);
    expect(motions).toHaveLength(2);
    expect(motions[1].keyframes[0].translate).toBe('-96px 0px');
  });

  it('retargeted in flight, glides on from where the glide had carried it', () => {
    const { pass } = grid();
    pass(2, 2);
    pass(2, 3);
    motions[0].progress = 0.5;

    pass(2, 5);
    expect(motions[0].cancel).toHaveBeenCalled();
    expect(motions[1].keyframes[0].translate).toBe('-240px 0px');
  });
});
