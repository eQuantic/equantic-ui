/**
 * Two fingers over a node in the browser (#1663), from the events a browser sends to what the app hears, through the real
 * lowering: on a screen, on a trackpad and from the keyboard. `TwoFingersScaleHostTests` proves the same cases for Photon,
 * and `scale-gesture.fixture.json` what the gesture says for each movement.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import type { ScaleReading } from '../shared/components/ScaleReading';
import { photonTheme } from '../shared/design-system.generated';
import type { ScrollAxisValue } from '../shared/enums.generated';
import { setPhotonTheme } from '../shared/photon-context';
import { Scalable } from '../shared/scalable-node';
import { Box, BoxStyle, Pressable } from '../shared/vocabulary';
import { trackpadIsHeld, type SelfScrolling } from './arena-membership';
import { resetGestureArena } from './gesture-arena';
import { placeAt, wheelEvent, type WheelSays } from './listener-stage';
import { resetTrackpadArena } from './trackpad-arena';
import { resetWheelListener } from './wheel-listener';

setPhotonTheme(photonTheme);

let heard: string[];
let pressed: number;
let list: HTMLElement;
let stop: HTMLElement;
let detector: HTMLElement;
let press: HTMLElement;

const round = (value: number) => String(Math.round(value * 100) / 100 + 0);

function say(what: string) {
  return ({ focal, pan, scale }: ScaleReading) =>
    void heard.push(`${what} ${round(focal.x)},${round(focal.y)} moved ${round(pan.x)},${round(pan.y)} x${round(scale)}`);
}

class Page extends StatefulComponent {
  build(): never {
    const button = new Pressable(new Box(new BoxStyle({ width: 40, height: 40 })), () => pressed++);
    return new Scalable(button, say('update'), say('start'), say('end'), 'Map') as never;
  }
}

/** The node at (0, 0), 200 by 100, in a list that scrolls along `axis`, or in a page nothing scrolls. */
function place(axis: ScrollAxisValue | null = 'vertical'): void {
  list = document.createElement('div');
  if (axis) {
    list.style.setProperty(axis === 'vertical' ? 'overflow-y' : 'overflow-x', 'auto');
    const [whole, shown] = axis === 'vertical' ? ['scrollHeight', 'clientHeight'] : ['scrollWidth', 'clientWidth'];
    Object.defineProperty(list, whole, { value: 5000, configurable: true });
    Object.defineProperty(list, shown, { value: 200, configurable: true });
  }
  document.body.appendChild(list);
  new Page().mount(list);
  stop = list.querySelector('[role=group]') as HTMLElement;
  detector = stop.firstElementChild as HTMLElement;
  press = stop.querySelector('.eq-pressable') as HTMLElement;
  for (const element of [stop, detector]) placeAt(element, 0, 0);
  document.elementsFromPoint = () => [press, detector, stop, list, document.body, document.documentElement];
  document.elementFromPoint = () => press;
}

beforeEach(() => {
  vi.useFakeTimers();
  heard = [];
  pressed = 0;
});

afterEach(() => {
  vi.runOnlyPendingTimers();
  resetGestureArena();
  resetTrackpadArena();
  resetWheelListener();
  document.body.innerHTML = '';
  vi.useRealTimers();
});

function finger(id: number, type: string, x: number, y: number): void {
  (type === 'pointerdown' ? press : document).dispatchEvent(new PointerEvent(type, {
    bubbles: true, cancelable: true, clientX: x, clientY: y, pointerId: id, pointerType: 'touch', button: 0,
    buttons: type === 'pointerdown' || type === 'pointermove' ? 1 : 0,
  }));
}

/** Whether the page keeps the browser from panning with the finger. */
function held(): boolean {
  const event = new Event('touchmove', { bubbles: true, cancelable: true });
  document.body.dispatchEvent(event);
  return event.defaultPrevented;
}

/** What a browser sends, and whether the page kept it from acting on it. */
function send(says: WheelSays): boolean {
  const event = wheelEvent(says);
  press.dispatchEvent(event);
  return event.defaultPrevented;
}
const swipe = (down: number, says: WheelSays = {}) => send({ dy: down, wy: -down, ...says });
const across = (by: number) => send({ dx: by, wx: -by });
const pinch = (scale: number) => send({ dy: -100 * Math.log(scale), wy: scale > 1 ? 120 : -120, ctrl: true });
const quiet = () => vi.advanceTimersByTime(150);
const said = () => heard.splice(0);

describe('two fingers on a screen', () => {
  it('scale the node, and the browser neither pans nor zooms once both are down', () => {
    place();

    finger(1, 'pointerdown', 90, 50);
    expect(held()).toBe(false);
    finger(2, 'pointerdown', 110, 50);
    expect(held()).toBe(true);
    finger(2, 'pointermove', 130, 50);
    finger(2, 'pointermove', 170, 50);

    expect(said()).toEqual([
      'start 100,50 moved 0,0 x1', 'update 110,50 moved 10,0 x2', 'update 130,50 moved 30,0 x4',
    ]);
    expect(held()).toBe(true);

    finger(2, 'pointerup', 170, 50);
    expect(said()).toEqual(['end 130,50 moved 30,0 x4']);
    finger(1, 'pointerup', 90, 50);
    expect(held()).toBe(false);
    expect(pressed).toBe(0);
  });

  it('leave one finger to what it presses and to the list around it', () => {
    place();

    finger(1, 'pointerdown', 20, 20);
    expect(held()).toBe(false);
    finger(1, 'pointerup', 20, 20);
    press.click();
    expect(pressed).toBe(1);

    finger(2, 'pointerdown', 20, 20);
    finger(2, 'pointermove', 20, 60);
    expect(held()).toBe(false);
    finger(2, 'pointercancel', 20, 60);
    expect(heard).toEqual([]);
  });

  it('are told of a finger the browser took', () => {
    place();
    finger(1, 'pointerdown', 90, 50);
    finger(2, 'pointerdown', 110, 50);
    finger(2, 'pointermove', 130, 50);
    said();

    finger(1, 'pointercancel', 90, 50);

    expect(said()).toEqual(['end 110,50 moved 10,0 x2']);
  });
});

describe('two fingers on a trackpad', () => {
  it('pinch the node about the cursor, and the page neither zooms nor scrolls until they rest', () => {
    place();

    expect(pinch(1.5)).toBe(true);
    expect(pinch(2)).toBe(true);
    expect(said()).toEqual([
      'start 50,20 moved 0,0 x1', 'update 50,20 moved 0,0 x1.5', 'update 50,20 moved 0,0 x3',
    ]);
    expect(trackpadIsHeld()).toBe(true);

    expect(swipe(30)).toBe(true);
    quiet();
    expect(said()).toEqual(['update 50,-10 moved 0,-30 x3', 'end 50,-10 moved 0,-30 x3']);
    expect(trackpadIsHeld()).toBe(false);

    expect(swipe(30)).toBe(false);
    expect(said()).toEqual([]);
  });

  it('swipe the list around the node, and a pinch after it is not the node\'s', () => {
    place();

    expect(swipe(30)).toBe(false);
    expect(pinch(2)).toBe(false);
    quiet();

    expect(said()).toEqual([]);
  });

  it('carry the node along the axis nothing scrolls', () => {
    place('vertical');
    expect(across(20)).toBe(true);
    expect(across(60)).toBe(true);
    expect(said()).toEqual([
      'start 50,20 moved 0,0 x1', 'update 30,20 moved -20,0 x1', 'update -30,20 moved -80,0 x1',
    ]);
    quiet();
    said();

    document.body.innerHTML = '';
    place('horizontal');
    expect(across(20)).toBe(false);
    expect(across(60)).toBe(false);
    expect(said()).toEqual([]);
  });

  it('carry the node where nothing scrolls, from the first movement', () => {
    place(null);

    expect(swipe(30)).toBe(true);

    expect(said()).toEqual(['start 50,20 moved 0,0 x1', 'update 50,-10 moved 0,-30 x1']);
  });

  it('scroll a page that is longer than the window, and none its style keeps still', () => {
    const page = document.documentElement;
    Object.defineProperty(page, 'scrollHeight', { value: 5000, configurable: true });
    Object.defineProperty(page, 'clientHeight', { value: 600, configurable: true });
    try {
      place(null);
      expect(swipe(30)).toBe(false);
      quiet();
      // What a browser computes for a page that says nothing, and happy-dom leaves empty.
      page.style.overflowY = 'visible';
      document.body.style.overflowY = 'hidden';
      expect(swipe(30)).toBe(true);
      quiet();
      page.style.overflowY = 'scroll';
      expect(swipe(30)).toBe(false);
    } finally {
      page.style.overflowY = '';
      document.body.style.overflowY = '';
      delete (page as { scrollHeight?: number }).scrollHeight;
      delete (page as { clientHeight?: number }).clientHeight;
    }
  });

  it('scroll what moves its own content, as a table does', () => {
    place(null);
    (list as Element & SelfScrolling).__eqScrollsAlong = (axis) => axis === 'vertical';

    expect(swipe(30)).toBe(false);
    expect(trackpadIsHeld()).toBe(false);
    quiet();
    // It moves its content itself, so it is told to stay still while whose the gesture is is not known.
    expect(across(8)).toBe(true);
    expect(trackpadIsHeld()).toBe(true);
    expect(across(20)).toBe(true);
    expect(trackpadIsHeld()).toBe(true);
    quiet();
    expect(trackpadIsHeld()).toBe(false);
  });

  it('are not a wheel, with the Control key or without it', () => {
    place();

    expect(send({ dy: 100, wy: -120 })).toBe(false);
    quiet();

    expect(said()).toEqual([]);
  });
});

describe('the keyboard', () => {
  const key = (on: Element, name: string, held: KeyboardEventInit = {}) => {
    const event = new KeyboardEvent('keydown', { key: name, bubbles: true, cancelable: true, ...held });
    on.dispatchEvent(event);
    return event.defaultPrevented;
  };

  it('zooms the node about its middle, a step a key', () => {
    place();

    expect(key(stop, '+', { shiftKey: true })).toBe(true);
    expect(said()).toEqual(['start 100,50 moved 0,0 x1', 'update 100,50 moved 0,0 x1.25', 'end 100,50 moved 0,0 x1.25']);
    expect(key(stop, '=')).toBe(true);
    expect(said()[1]).toBe('update 100,50 moved 0,0 x1.25');
    expect(key(stop, '-')).toBe(true);
    expect(said()[1]).toBe('update 100,50 moved 0,0 x0.8');
  });

  it("leaves the browser's own zoom, and a key of something inside the node", () => {
    place();

    expect(key(stop, '+', { ctrlKey: true })).toBe(false);
    expect(key(stop, '-', { metaKey: true })).toBe(false);
    expect(key(press, '+')).toBe(false);
    expect(key(stop, 'a')).toBe(false);
    expect(said()).toEqual([]);
  });

  it('reaches it as a group with a name, one stop of its own', () => {
    place();

    expect([stop.getAttribute('aria-label'), stop.getAttribute('tabindex'), stop.getAttribute('aria-keyshortcuts')])
      .toEqual(['Map', '0', 'Plus -']);
  });
});
