/**
 * A trackpad's gesture reaches a listener in the browser (#1662), from the events a browser sends to what the listener hears.
 * `PanZoomHostTests` proves the same cases for Photon, where a shell says when the fingers lift.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { controlKey, filled, listener, placeAt, under, wheelEvent, type Heard, type WheelSays } from './listener-stage';
import { installPointerListener, resetPointerListener } from './pointer-listener';
import { installWheelListener, keepPageZoom, resetWheelListener } from './wheel-listener';

let heard: Heard[];
let element: HTMLElement;
let child: HTMLElement;

/** A listener at (0, 0) that hears the gesture, unless a case says it does not. */
function place(panZooms: boolean): void {
  child = filled();
  element = listener('L', 'defer', heard, child);
  if (panZooms) {
    element.setAttribute('data-eq-pan-zoom', 'true');
    for (const type of ['wheel', 'gesturestart', 'gesturechange']) element.addEventListener(type, keepPageZoom);
  }
  document.body.appendChild(element);
  placeAt(element, 0, 0);
  under(child, element);
}

beforeEach(() => {
  vi.useFakeTimers();
  heard = [];
  installPointerListener();
  installWheelListener();
});

afterEach(() => {
  resetWheelListener();
  resetPointerListener();
  document.body.innerHTML = '';
  vi.useRealTimers();
});

const send = (says: WheelSays, to: Element = child) => {
  const event = wheelEvent(says);
  to.dispatchEvent(event);
  return event;
};
const swipe = (dy: number, says: WheelSays = {}) => send({ dy, wy: -dy, ...says });
const pinch = (scale: number, says: WheelSays = {}) =>
  send({ dy: -100 * Math.log(scale), wy: scale > 1 ? 120 : -120, ctrl: true, ...says });
const quiet = () => vi.advanceTimersByTime(150);
const phases = () => heard.map((h) => h.event.phase);
const last = () => heard[heard.length - 1].event;

describe('a Listener, hearing a trackpad in the browser', () => {
  it('hears a swipe as one gesture that carries the content, and no scroll', () => {
    place(true);

    swipe(30, { dx: 4, wx: -4, at: 110 });
    swipe(20, { at: 120 });
    quiet();

    expect(phases()).toEqual(['panZoomStart', 'panZoomUpdate', 'panZoomUpdate', 'panZoomEnd']);
    const read = heard.map(({ event: e }) => [e.kind, e.position.x, e.position.y, e.panZoom.pan.x, e.panZoom.pan.y, e.panZoom.panDelta.y]);
    expect(read).toEqual([
      ['trackpad', 50, 20, 0, 0, 0],
      ['trackpad', 50, 20, -4, -30, -30],
      ['trackpad', 50, 20, -4, -50, -20],
      ['trackpad', 50, 20, -4, -50, 0],
    ]);
    expect(heard.every((h) => h.event.scrollDelta.y === 0)).toBe(true);
    expect(heard.slice(0, 3).map((h) => h.event.timeMs)).toEqual([110, 110, 120]);
  });

  it('hears a swipe that goes on as one gesture, and the next as another', () => {
    place(true);

    swipe(10);
    vi.advanceTimersByTime(149);
    swipe(10);
    vi.advanceTimersByTime(149);
    expect(phases()).toEqual(['panZoomStart', 'panZoomUpdate', 'panZoomUpdate']);
    vi.advanceTimersByTime(1);
    swipe(10);

    expect(phases().slice(3)).toEqual(['panZoomEnd', 'panZoomStart', 'panZoomUpdate']);
    expect(last().panZoom.pan.y).toBe(-10);
  });

  it('hears a pinch that accumulates since the start, with no Control key held', () => {
    place(true);

    pinch(2);
    pinch(1.5, { shift: true });

    expect(phases()).toEqual(['panZoomStart', 'panZoomUpdate', 'panZoomUpdate']);
    expect(last().panZoom.scale).toBeCloseTo(3, 5);
    expect(heard.map((h) => h.event.modifiers)).toEqual([0, 0, 1]);
  });

  it('hears a swipe as a scroll of a trackpad where it hears no gesture, and a pinch not at all', () => {
    place(false);

    swipe(30);
    pinch(2);
    quiet();

    expect(heard.map((h) => [h.event.phase, h.event.kind, h.event.scrollDelta.y])).toEqual([['scroll', 'trackpad', 30]]);
    expect(last().panZoom.scale).toBe(1);
  });

  it('hears a wheel as a scroll of a mouse, its delta in dp, and no gesture', () => {
    place(true);

    send({ dy: 100, wy: -120 });
    send({ dy: 3, wy: -120, mode: 1 });

    expect(heard.map((h) => [h.event.phase, h.event.kind, h.event.scrollDelta.y])).toEqual([
      ['scroll', 'mouse', 100],
      ['scroll', 'mouse', 48],
    ]);
  });

  it('hears nothing of a gesture that began beside it, and all of one that began on it', () => {
    place(true);

    under();
    swipe(10);
    under(child, element);
    swipe(10);
    quiet();
    expect(heard).toEqual([]);

    swipe(10);
    under();
    swipe(10, { x: 250 });
    quiet();
    expect(heard.map((h) => [h.event.phase, h.event.position.x])).toEqual([
      ['panZoomStart', 50],
      ['panZoomUpdate', 50],
      ['panZoomUpdate', 250],
      ['panZoomEnd', 250],
    ]);
  });

  it('hears nothing of an event that moved nothing', () => {
    place(true);
    swipe(0);
    expect(heard).toEqual([]);
  });
});

describe("the page's zoom", () => {
  it('stays as it is on a pinch over a listener that hears it, and nowhere else', () => {
    place(true);
    expect(pinch(2).defaultPrevented).toBe(true);
    const beside = document.body.appendChild(filled());
    under(beside);
    expect(send({ dy: -7, wy: 120, ctrl: true }, beside).defaultPrevented).toBe(false);
  });

  it('is left to a pinch that began beside the listener, to its end', () => {
    place(true);
    under();
    pinch(1.5);
    under(child, element);

    expect(pinch(1.5).defaultPrevented).toBe(false);
    quiet();
    expect(pinch(1.5).defaultPrevented).toBe(true);
  });

  it('is left to a pinch over a listener that does not hear it', () => {
    place(false);
    expect(pinch(2).defaultPrevented).toBe(false);
  });

  it('is left to a person who holds the Control key and turns the wheel, over the listener too', () => {
    place(true);
    controlKey(true);

    expect(send({ dy: 100, wy: -120, ctrl: true }).defaultPrevented).toBe(false);

    expect(heard.map((h) => [h.event.phase, h.event.modifiers])).toEqual([['scroll', 4]]);
  });

  it('takes no scroll from the page', () => {
    place(true);
    expect(swipe(30).defaultPrevented).toBe(false);
  });

  it('has no handler of the document that a scroll waits for', () => {
    resetWheelListener();
    const add = vi.spyOn(document, 'addEventListener');
    installWheelListener();
    const waits = add.mock.calls.filter(([, , options]) => (options as AddEventListenerOptions).passive !== true);
    add.mockRestore();
    expect(waits).toEqual([]);
  });
});

/** Safari tells a pinch and a turn by events of its own, which count from the start. */
describe('two fingers in Safari', () => {
  const touchPoints = (count: number) => Object.defineProperty(navigator, 'maxTouchPoints', { value: count, configurable: true });
  beforeEach(() => touchPoints(0));
  afterEach(() => touchPoints(0));

  function safari(type: string, scale: number, rotation: number): Event {
    const event = new MouseEvent(type, { bubbles: true, cancelable: true, clientX: 50, clientY: 20 });
    Object.defineProperty(event, 'scale', { value: scale });
    Object.defineProperty(event, 'rotation', { value: rotation });
    child.dispatchEvent(event);
    return event;
  }

  it('are one gesture that scales and turns, and ends when they lift', () => {
    place(true);

    const began = safari('gesturestart', 1, 0);
    safari('gesturechange', 1.5, 0);
    vi.advanceTimersByTime(1000);
    const turned = safari('gesturechange', 3, 90);
    safari('gestureend', 3, 90);
    quiet();

    expect(phases()).toEqual(['panZoomStart', 'panZoomUpdate', 'panZoomUpdate', 'panZoomEnd']);
    expect(last().panZoom.scale).toBeCloseTo(3, 5);
    expect(last().panZoom.rotation).toBeCloseTo(Math.PI / 2, 5);
    expect([began.defaultPrevented, turned.defaultPrevented]).toEqual([true, true]);
  });

  it('go on as the swipe they were, which waits for them to lift', () => {
    place(true);

    swipe(10);
    safari('gesturestart', 1, 0);
    swipe(10);
    vi.advanceTimersByTime(1000);
    safari('gesturechange', 2, 0);
    safari('gestureend', 2, 0);

    expect(phases()).toEqual(['panZoomStart', 'panZoomUpdate', 'panZoomUpdate', 'panZoomUpdate', 'panZoomEnd']);
    expect([last().panZoom.pan.y, last().panZoom.scale]).toEqual([-20, 2]);
  });

  it('end with the element they began on, which takes their end with it', () => {
    place(true);
    safari('gesturestart', 1, 0);
    element.remove();
    heard.length = 0;
    place(true);

    swipe(10);
    quiet();

    expect(phases()).toEqual(['panZoomStart', 'panZoomUpdate', 'panZoomEnd']);
    expect(last().panZoom.pan.y).toBe(-10);
  });

  it('end as the next two begin, where their own end was lost', () => {
    place(true);
    safari('gesturestart', 1, 0);
    safari('gesturechange', 2, 0);
    safari('gesturestart', 1, 0);
    safari('gesturechange', 3, 0);

    expect(phases()).toEqual(['panZoomStart', 'panZoomUpdate', 'panZoomEnd', 'panZoomStart', 'panZoomUpdate']);
    expect(last().panZoom.scale).toBeCloseTo(3, 5);
  });

  it('on a touch screen are touches, which zoom the page as they did', () => {
    touchPoints(5);
    place(true);

    const began = safari('gesturestart', 1, 0);
    safari('gesturechange', 2, 0);
    safari('gestureend', 2, 0);

    expect(heard).toEqual([]);
    expect(began.defaultPrevented).toBe(false);
  });
});
