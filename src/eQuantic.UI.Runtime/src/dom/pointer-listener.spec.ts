/**
 * The pointer controller (#1562): every pointer event is hit-tested against the listeners under it, by the rule
 * Photon runs too, and each one that hears it is told in its own box. The browser's hit test is stubbed with the
 * elements a real page would stack under the point (`elementsFromPoint`, topmost first), and each case is one
 * `ListenerHostTests` proves for Photon.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import { photonTheme } from '../shared/design-system.generated';
import { setPhotonTheme } from '../shared/photon-context';
import { Box, BoxStyle } from '../shared/vocabulary';
import { Listener } from '../shared/listener-node';
import type { PointerEvent as HeardPointer } from '../shared/value-types';
import { filled, listener, placeAt, under, wheelEvent, type Heard } from './listener-stage';
import { installPointerListener, resetPointerListener } from './pointer-listener';
import { isSolid } from './solid';
import { resetWheelListener } from './wheel-listener';

setPhotonTheme(photonTheme);

/** A box that paints nothing: a layout's empty space. */
function empty(): HTMLElement {
  return document.createElement('div');
}

function pointer(
  type: string,
  x: number,
  y: number,
  init: {
    buttons?: number;
    pointerType?: string;
    pointerId?: number;
    timeStamp?: number;
    movementX?: number;
    movementY?: number;
    pressure?: number;
    tiltX?: number;
    tiltY?: number;
    twist?: number;
  } = {},
): MouseEvent {
  const event = new MouseEvent(type, { bubbles: true, cancelable: true, clientX: x, clientY: y, buttons: init.buttons ?? 0 });
  Object.defineProperty(event, 'pointerType', { value: init.pointerType ?? 'mouse' });
  Object.defineProperty(event, 'pointerId', { value: init.pointerId ?? 1 });
  if (init.timeStamp !== undefined) Object.defineProperty(event, 'timeStamp', { value: init.timeStamp });
  Object.defineProperty(event, 'movementX', { value: init.movementX ?? 0 });
  Object.defineProperty(event, 'movementY', { value: init.movementY ?? 0 });
  for (const read of ['pressure', 'tiltX', 'tiltY', 'twist'] as const)
    if (init[read] !== undefined) Object.defineProperty(event, read, { value: init[read] });
  document.body.dispatchEvent(event);
  return event;
}

describe('a Listener, hearing the pointer in the browser', () => {
  let heard: Heard[];

  beforeEach(() => {
    heard = [];
    document.body.innerHTML = '';
    installPointerListener();
  });

  afterEach(() => {
    resetPointerListener();
  });

  it('follows a press dragged outside and released, in its own box', () => {
    const child = filled();
    const l = listener('L', 'defer', heard, child);
    document.body.appendChild(l);
    placeAt(l, 50, 100);
    under(child, l);

    pointer('pointerdown', 60, 106, { buttons: 1 });
    under(document.body);
    pointer('pointermove', 260, 106, { buttons: 1 });
    pointer('pointerup', 260, 106, { buttons: 0 });

    expect(heard.map((h) => [h.event.phase, h.event.position.x, h.event.position.y, h.event.buttons])).toEqual([
      ['down', 10, 6, 1],
      ['move', 210, 6, 1],
      ['up', 210, 6, 0],
    ]);
    expect(heard.every((h) => h.event.kind === 'mouse' && h.event.pointer === 1)).toBe(true);
  });

  it("holds the browser's own drag of a picture while an opaque listener follows the press, and no other listener (#2871)", () => {
    const dragged = (behavior: string, holds = false): boolean[] => {
      const picture = document.createElement('img');
      const l = listener('L', behavior, heard, picture);
      if (holds) l.setAttribute('data-eq-holds-pointer', 'true');
      document.body.replaceChildren(l);
      placeAt(l, 0, 0);
      under(picture, l);
      const starts = (): boolean => picture.dispatchEvent(new Event('dragstart', { bubbles: true, cancelable: true }));

      pointer('pointerdown', 10, 10, { buttons: 1 });
      const pressed = starts();
      pointer('pointerup', 10, 10);
      return [pressed, starts()];
    };

    expect(dragged('opaque'), 'the press is the listener\'s, and after it the picture is the browser\'s').toEqual([false, true]);
    expect(dragged('defer', true), 'so is one that a listener holds').toEqual([false, true]);
    expect(dragged('defer'), 'an app may stand one around its whole page').toEqual([true, true]);
    expect(dragged('translucent')).toEqual([true, true]);
  });

  it('tells each event the time the browser saw it, so two moves 16 ms apart read 16 apart (#1563)', () => {
    const child = filled();
    const l = listener('L', 'defer', heard, child);
    document.body.appendChild(l);
    placeAt(l, 0, 0);
    under(child, l);

    pointer('pointerdown', 10, 10, { buttons: 1, timeStamp: 1000.25 });
    pointer('pointermove', 20, 10, { buttons: 1, timeStamp: 1016.5 });
    pointer('pointermove', 30, 10, { buttons: 1, timeStamp: 1032.5 });
    pointer('pointerup', 30, 10, { timeStamp: 1040 });

    expect(heard.map((h) => [h.event.phase, h.event.timeMs])).toEqual([
      ['down', 1000.25],
      ['move', 1016.5],
      ['move', 1032.5],
      ['up', 1040],
    ]);
    expect(heard[2].event.timeMs - heard[1].event.timeMs).toBe(16);
  });

  it("reads the browser's own clock, which never runs backwards (#1563)", () => {
    const child = filled();
    const l = listener('L', 'defer', heard, child);
    document.body.appendChild(l);
    placeAt(l, 0, 0);
    under(child, l);

    pointer('pointerdown', 10, 10, { buttons: 1 });
    pointer('pointermove', 20, 10, { buttons: 1 });
    pointer('pointermove', 30, 10, { buttons: 1 });
    pointer('pointerup', 30, 10);

    const times = heard.map((h) => h.event.timeMs);
    expect(times).toHaveLength(4);
    expect(times.every((time) => Number.isFinite(time) && time > 0)).toBe(true);
    for (let i = 1; i < times.length; i++) expect(times[i]).toBeGreaterThanOrEqual(times[i - 1]);
  });

  it("carries what a pen reads of itself, and nothing of a cancelled one or a mouse's made-up pressure (#1669)", () => {
    const child = filled();
    const l = listener('L', 'defer', heard, child);
    document.body.appendChild(l);
    placeAt(l, 0, 0);
    under(child, l);
    const pen = { pointerType: 'pen', pointerId: 7, tiltX: 0, tiltY: 45, twist: 90 };

    pointer('pointermove', 5, 10, { ...pen, pressure: 0 });
    pointer('pointerdown', 10, 10, { ...pen, buttons: 1, pressure: 0.25 });
    pointer('pointermove', 20, 10, { ...pen, buttons: 1, pressure: 0.75 });
    pointer('pointerup', 20, 10, { ...pen, pressure: 0 });
    pointer('pointerdown', 10, 10, { ...pen, buttons: 1, pressure: 0.5 });
    pointer('pointercancel', 10, 10, { ...pen, pressure: 0 });
    pointer('pointerdown', 10, 10, { buttons: 1, pressure: 0.5, tiltX: 0, tiltY: 0, twist: 0 });

    expect(heard.map((h) => [h.event.phase, h.event.stylus.pressure])).toEqual([
      ['hover', 0],
      ['down', 0.25],
      ['move', 0.75],
      ['up', 0],
      ['down', 0.5],
      ['cancel', null],
      ['down', null],
    ]);
    expect(heard[2].event.stylus.tilt).toBeCloseTo(Math.PI / 4, 5);
    expect(heard[2].event.stylus.azimuth).toBeCloseTo(Math.PI / 2, 5);
    expect(heard[2].event.stylus.twist).toBeCloseTo(Math.PI / 2, 5);
    expect(heard[6].event.stylus.tilt).toBeNull();
  });

  it('takes nothing from a button inside it', () => {
    const button = document.createElement('button');
    const l = listener('L', 'defer', heard, button);
    document.body.appendChild(l);
    placeAt(l, 0, 0);
    under(button, l);
    let clicked = 0;
    button.addEventListener('click', () => clicked++);

    const down = pointer('pointerdown', 20, 20, { buttons: 1 });
    pointer('pointerup', 20, 20);
    button.click();

    expect(heard.map((h) => h.event.phase)).toEqual(['down', 'up']);
    expect(down.defaultPrevented).toBe(false);
    expect(clicked).toBe(1);
  });

  for (const [behavior, phases] of [
    ['defer', []],
    ['opaque', ['down', 'up']],
    ['translucent', ['down', 'up']],
  ] as const) {
    it(`hears the gap of a column only when it is not deferring (${behavior})`, () => {
      const column = empty();
      column.append(filled(), filled());
      const l = listener('L', behavior, heard, column);
      document.body.appendChild(l);
      placeAt(l, 0, 0);
      under(column, l);

      pointer('pointerdown', 50, 50, { buttons: 1 });
      pointer('pointerup', 50, 50);

      expect(heard.map((h) => h.event.phase)).toEqual(phases);
    });
  }

  for (const [behavior, who] of [
    ['translucent', ['upper', 'lower']],
    ['opaque', ['upper']],
    ['defer', ['lower']],
  ] as const) {
    it(`two listeners in a stack hear as the upper one's behaviour says (${behavior})`, () => {
      const stack = empty();
      const lowerChild = filled();
      const upperChild = empty();
      const lower = listener('lower', 'defer', heard, lowerChild);
      const upper = listener('upper', behavior, heard, upperChild);
      stack.append(lower, upper);
      document.body.appendChild(stack);
      placeAt(lower, 0, 0);
      placeAt(upper, 0, 0);
      under(upperChild, upper, lowerChild, lower, stack);

      pointer('pointerdown', 30, 30, { buttons: 1 });

      expect(heard.map((h) => h.who)).toEqual(who);
    });
  }

  it('hovers for a mouse and never for a finger', () => {
    const child = filled();
    const l = listener('L', 'defer', heard, child);
    document.body.appendChild(l);
    placeAt(l, 0, 0);
    under(child, l);

    pointer('pointermove', 5, 5, { pointerType: 'touch', pointerId: 9 });
    pointer('pointermove', 7, 8);

    expect(heard.map((h) => [h.event.phase, h.event.position.x, h.event.position.y, h.event.buttons])).toEqual([
      ['hover', 7, 8, 0],
    ]);
  });

  it('hears no hover from a press that went down outside it and is dragged over it', () => {
    const child = filled();
    const l = listener('L', 'defer', heard, child);
    document.body.appendChild(l);
    placeAt(l, 100, 0);
    under(document.body);
    pointer('pointerdown', 5, 5, { buttons: 1 });
    under(child, l);

    pointer('pointermove', 110, 5, { buttons: 1 });
    pointer('pointerup', 110, 5);

    expect(heard).toEqual([]);
  });

  it('hears nothing under an open anchored panel, which answers the pointer over its whole box (#2321)', () => {
    // The page's listener, and a panel hung over it that paints nothing at the point: its padding, a clear panel.
    const page = filled();
    const pageListener = listener('page', 'deferToChild', heard, page);
    const panel = empty();
    panel.className = 'eq-anchor-panel';
    document.body.append(pageListener, panel);
    placeAt(pageListener, 0, 40, 400, 300);
    placeAt(page, 0, 40, 400, 300);
    placeAt(panel, 0, 40, 260, 60);

    // Below the panel, the page hears the press.
    under(page, pageListener);
    pointer('pointerdown', 200, 300, { buttons: 1 });
    pointer('pointerup', 200, 300);
    expect(heard.map((h) => h.event.phase)).toEqual(['down', 'up']);

    // On the panel's padding, the panel takes it.
    heard.length = 0;
    under(panel, page, pageListener);
    pointer('pointerdown', 200, 52, { buttons: 1 });
    pointer('pointerup', 200, 52);
    expect(heard).toEqual([]);
  });

  it('hears nothing on an open anchored panel when it wraps the anchor the panel hangs from, as on Photon (#2321)', () => {
    // The lowering hangs the panel inside the anchor's wrapper, so a listener around the anchor holds the panel in
    // the page's tree. On Photon the panel is a layer over the page, as Flutter's overlay child is outside the hit
    // path of the widgets around its portal: a listener there hears the page, never the panel.
    const anchor = filled();
    const panel = empty();
    panel.className = 'eq-anchor-panel';
    const wrapper = empty();
    wrapper.append(anchor, panel);
    const around = listener('around', 'deferToChild', heard, wrapper);
    document.body.append(around);
    placeAt(around, 0, 0, 400, 300);
    placeAt(wrapper, 0, 0, 400, 300);
    placeAt(anchor, 0, 0, 100, 40);
    placeAt(panel, 0, 40, 260, 60);

    // On the anchor, the listener around it hears the press.
    under(anchor, wrapper, around);
    pointer('pointerdown', 20, 20, { buttons: 1 });
    pointer('pointerup', 20, 20);
    expect(heard.map((h) => h.event.phase)).toEqual(['down', 'up']);

    // On the panel's padding, it hears nothing.
    heard.length = 0;
    under(panel, wrapper, around);
    pointer('pointerdown', 200, 52, { buttons: 1 });
    pointer('pointerup', 200, 52);
    expect(heard).toEqual([]);
  });

  it('hears over the header it holds past a box that only lays out, and not past another listener between the two', () => {
    // A header fixed to the window is the listener's, and is painted after what the page writes after the listener.
    const header = filled();
    const page = filled();
    const content = empty();
    content.append(page, header);
    const l = listener('page', 'deferToChild', heard, content);
    const layout = empty();
    const between = listener('between', 'translucent', heard, empty());
    document.body.append(l, layout, between);
    placeAt(l, 0, 0, 400, 300);
    placeAt(between, 0, 0, 400, 300);

    under(header, layout, page, content, l);
    pointer('pointerdown', 200, 20, { buttons: 1 });
    pointer('pointerup', 200, 20);
    expect(heard.map((h) => `${h.who} ${h.event.phase}`)).toEqual(['page down', 'page up']);

    heard.length = 0;
    under(header, between, page, content, l);
    pointer('pointerdown', 200, 20, { buttons: 1 });
    expect(heard.map((h) => h.who)).toEqual([]);
  });

  it('hears a cancelled press as a cancel, and nothing after it', () => {
    const child = filled();
    const l = listener('L', 'defer', heard, child);
    document.body.appendChild(l);
    placeAt(l, 0, 0);
    under(child, l);

    pointer('pointerdown', 10, 6, { buttons: 1, pointerType: 'touch', pointerId: 4 });
    pointer('pointermove', 15, 9, { buttons: 1, pointerType: 'touch', pointerId: 4 });
    pointer('pointercancel', 15, 9, { pointerType: 'touch', pointerId: 4 });
    pointer('pointermove', 20, 9, { buttons: 1, pointerType: 'touch', pointerId: 4 });

    expect(heard.map((h) => [h.event.phase, h.event.kind])).toEqual([
      ['down', 'touch'],
      ['move', 'touch'],
      ['cancel', 'touch'],
    ]);
  });
});

describe('what the browser counts as hit', () => {
  it('is what draws or answers, and never a layout box that paints nothing', () => {
    const text = document.createElement('span');
    text.textContent = 'words';
    const bordered = empty();
    bordered.style.border = '1px solid rgb(0, 0, 0)';
    const black = empty();
    black.style.backgroundColor = 'rgb(0, 0, 0)';
    const clear = empty();
    clear.style.backgroundColor = 'rgba(0, 0, 0, 0)';
    const scroller = empty();
    scroller.style.overflowY = 'auto';
    const layout = empty();
    // A blur of what is behind it, which jsdom's sheet does not know: its computed style says it as a browser's does.
    const blurred = empty();
    const computed = window.getComputedStyle.bind(window);
    vi.spyOn(window, 'getComputedStyle').mockImplementation((element) => {
      const style = computed(element);
      if (element !== blurred) return style;
      return new Proxy(style, {
        get: (at, name) => {
          if (name === 'getPropertyValue') return (asked: string) => (asked === 'backdrop-filter' ? 'blur(12px)' : at.getPropertyValue(asked));
          return Reflect.get(at, name, at);
        },
      });
    });
    // In the document, as everything the browser's hit test returns is: a computed style is read from there.
    document.body.append(text, bordered, black, clear, scroller, layout, blurred);

    expect([text, bordered, black, blurred, scroller, document.createElement('button')].map(isSolid)).toEqual([
      true,
      true,
      true,
      true,
      true,
      true,
    ]);
    const layer = empty();
    layer.setAttribute('tabindex', '-1');
    document.body.append(layer);
    expect([layout, clear, layer].map(isSolid)).toEqual([false, false, false]);
    vi.restoreAllMocks();
  });
});

describe('a Listener through the real lowering', () => {
  class Page extends StatefulComponent {
    constructor(private readonly node: unknown) {
      super();
    }

    build(): never {
      return this.node as never;
    }
  }

  afterEach(() => resetPointerListener());

  it('is a div marked with its behaviour, whose event reaches the callback of its phase', () => {
    const events: string[] = [];
    const host = document.createElement('div');
    document.body.appendChild(host);
    const node = new Listener(new Box(new BoxStyle({ width: 100, height: 40 })), {
      onPointerDown: (e: HeardPointer) => events.push(`down ${e.position.x},${e.position.y}`),
      onPointerUp: (e: HeardPointer) => events.push(`up ${e.buttons}`),
      behavior: 'opaque',
    });
    new Page(node).mount(host);
    const element = host.querySelector('[data-eq-listener]') as HTMLElement;
    placeAt(element, 10, 20);
    under(element.firstElementChild!, element);

    pointer('pointerdown', 15, 30, { buttons: 1 });
    pointer('pointerup', 15, 30);

    expect(element.getAttribute('data-eq-listener')).toBe('opaque');
    expect(element.hasAttribute('data-eq-pan-zoom')).toBe(false);
    expect(events).toEqual(['down 5,10', 'up 0']);
  });

  it('is marked where it hears a trackpad, whose gesture reaches the callback of its phase and zooms no page (#1662)', () => {
    const events: string[] = [];
    const host = document.createElement('div');
    document.body.appendChild(host);
    const hears = (e: HeardPointer) => events.push(`${e.phase} ${e.panZoom.scale.toFixed(2)}`);
    const node = new Listener(new Box(new BoxStyle({ width: 100, height: 40 })), {
      onPointerPanZoomStart: hears,
      onPointerPanZoomUpdate: hears,
      onPointerPanZoomEnd: hears,
      behavior: 'opaque',
    });
    new Page(node).mount(host);
    const element = host.querySelector('[data-eq-listener]') as HTMLElement;
    placeAt(element, 0, 0);
    under(element.firstElementChild!, element);
    vi.useFakeTimers();

    const pinch = wheelEvent({ dy: -100 * Math.log(2), wy: 120, ctrl: true });
    element.firstElementChild!.dispatchEvent(pinch);
    vi.advanceTimersByTime(150);
    vi.useRealTimers();
    resetWheelListener();

    expect(element.getAttribute('data-eq-pan-zoom')).toBe('true');
    expect(events).toEqual(['panZoomStart 1.00', 'panZoomUpdate 2.00', 'panZoomEnd 2.00']);
    expect(pinch.defaultPrevented).toBe(true);
  });
});

/**
 * A drag held past the screen's edge (#1664), each case one `ListenerHostTests` proves for Photon. The browser's pointer
 * lock is stubbed as a browser runs it: `requestPointerLock` grants the lock and says so with `pointerlockchange`,
 * `exitPointerLock` and Escape take it away and say so too, and while it holds, `clientX` stands still and
 * `movementX` is the travel.
 */
describe('a Listener that holds the pointer, in the browser', () => {
  let heard: Heard[];
  let locked: Element | null;
  let asked: Element[];
  let exits: number;

  function lockChanged(): void {
    document.dispatchEvent(new Event('pointerlockchange'));
  }

  beforeEach(() => {
    heard = [];
    locked = null;
    asked = [];
    exits = 0;
    document.body.innerHTML = '';
    Object.defineProperty(document, 'pointerLockElement', { configurable: true, get: () => locked });
    document.exitPointerLock = () => {
      exits++;
      locked = null;
      lockChanged();
    };
    installPointerListener();
  });

  afterEach(() => {
    resetPointerListener();
    delete (document as { pointerLockElement?: unknown }).pointerLockElement;
  });

  /** A listener that holds the pointer, whose lock the browser grants when asked. */
  function holding(child: Element): HTMLElement {
    const l = listener('L', 'defer', heard, child);
    l.setAttribute('data-eq-holds-pointer', 'true');
    l.requestPointerLock = (() => {
      asked.push(l);
      locked = l;
      lockChanged();
      return Promise.resolve();
    }) as typeof l.requestPointerLock;
    document.body.appendChild(l);
    placeAt(l, 50, 100);
    under(child, l);
    return l;
  }

  it('tells each move how far it went since the previous event, and the down and the up nothing', () => {
    const child = filled();
    document.body.appendChild(listener('L', 'defer', heard, child));
    placeAt(child.parentElement!, 0, 0);
    under(child, child.parentElement!);

    pointer('pointerdown', 10, 6, { buttons: 1 });
    pointer('pointermove', 14, 6, { buttons: 1 });
    pointer('pointermove', 14, 1, { buttons: 1 });
    pointer('pointerup', 14, 1);

    expect(heard.map((h) => [h.event.phase, h.event.delta.x, h.event.delta.y])).toEqual([
      ['down', 0, 0],
      ['move', 4, 0],
      ['move', 0, -5],
      ['up', 0, 0],
    ]);
  });

  it('asks for the lock once the press travels past the slop, not before, and gives it back at the up', () => {
    holding(filled());

    pointer('pointerdown', 100, 150, { buttons: 1 });
    pointer('pointermove', 112, 150, { buttons: 1 });
    expect(asked).toHaveLength(0);
    pointer('pointermove', 113, 150, { buttons: 1 });
    expect(asked).toHaveLength(1);
    pointer('pointerup', 113, 150);

    expect(locked).toBeNull();
    expect(exits).toBe(1);
  });

  it('never asks for a click, for a finger or for a listener that does not hold', () => {
    holding(filled());
    pointer('pointerdown', 100, 150, { buttons: 1 });
    pointer('pointermove', 105, 150, { buttons: 1 });
    pointer('pointerup', 105, 150);
    pointer('pointerdown', 100, 150, { buttons: 1, pointerType: 'touch', pointerId: 7 });
    pointer('pointermove', 180, 150, { buttons: 1, pointerType: 'touch', pointerId: 7 });
    pointer('pointerup', 180, 150, { pointerType: 'touch', pointerId: 7 });
    document.body.innerHTML = '';
    const child = filled();
    const plain = listener('P', 'defer', heard, child);
    plain.requestPointerLock = (() => asked.push(plain)) as unknown as typeof plain.requestPointerLock;
    document.body.appendChild(plain);
    placeAt(plain, 0, 0);
    under(child, plain);
    pointer('pointerdown', 10, 10, { buttons: 1 });
    pointer('pointermove', 90, 10, { buttons: 1 });
    pointer('pointerup', 90, 10);

    expect(asked).toHaveLength(0);
  });

  it('while held, moves the pointer where it would be had the screen no edge', () => {
    holding(filled());

    pointer('pointerdown', 100, 150, { buttons: 1 });
    pointer('pointermove', 80, 150, { buttons: 1 });
    // Locked: the browser's client point stands still, and the movement is the travel, far past the left edge.
    pointer('pointermove', 80, 150, { buttons: 1, movementX: -500 });
    pointer('pointermove', 80, 150, { buttons: 1, movementX: -1000, movementY: 4 });
    pointer('pointerup', 80, 150);

    expect(heard.map((h) => [h.event.phase, h.event.position.x, h.event.position.y, h.event.delta.x])).toEqual([
      ['down', 50, 50, 0],
      ['move', 30, 50, -20],
      ['move', -470, 50, -500],
      ['move', -1470, 54, -1000],
      ['up', -1470, 54, 0],
    ]);

    // The cursor shows again where the lock began: the first hover there reads no travel from the held position.
    pointer('pointermove', 80, 150);
    expect(heard[heard.length - 1].event.phase).toBe('hover');
    expect([heard[heard.length - 1].event.delta.x, heard[heard.length - 1].event.delta.y]).toEqual([0, 0]);
  });

  it('hears the browser leaving the lock by itself (Escape) as a cancel, and nothing more of the press', () => {
    holding(filled());

    pointer('pointerdown', 100, 150, { buttons: 1 });
    pointer('pointermove', 70, 150, { buttons: 1 });
    pointer('pointermove', 70, 150, { buttons: 1, movementX: -30 });
    locked = null;
    lockChanged();
    pointer('pointermove', 60, 150, { buttons: 1 });
    pointer('pointerup', 60, 150);

    expect(heard.map((h) => [h.event.phase, h.event.position.x])).toEqual([
      ['down', 50],
      ['move', 20],
      ['move', -10],
      ['cancel', -10],
    ]);
    expect(exits).toBe(0);
  });

  it('begins the hold where the pointer is when the browser grants it, the moves before the grant counted once', () => {
    const l = holding(filled());
    // A browser grants the lock in a later task: the ask returns at once, and moves arrive before the grant.
    l.requestPointerLock = (() => {
      asked.push(l);
      return new Promise<void>(() => undefined);
    }) as typeof l.requestPointerLock;

    pointer('pointerdown', 100, 150, { buttons: 1 });
    pointer('pointermove', 80, 150, { buttons: 1 });
    pointer('pointermove', 60, 150, { buttons: 1 });
    locked = l;
    lockChanged();
    pointer('pointermove', 60, 150, { buttons: 1, movementX: -5 });

    expect(heard.map((h) => [h.event.phase, h.event.position.x, h.event.delta.x])).toEqual([
      ['down', 50, 0],
      ['move', 30, -20],
      ['move', 10, -20],
      ['move', 5, -5],
    ]);
  });

  it("keeps a new drag's hold when an older ask is refused late", async () => {
    const l = holding(filled());
    const refusals: Array<() => void> = [];
    l.requestPointerLock = (() => {
      asked.push(l);
      return new Promise<void>((_, reject) => refusals.push(() => reject(new Error('refused'))));
    }) as typeof l.requestPointerLock;

    // The first drag asks, and is released before the browser answers.
    pointer('pointerdown', 100, 150, { buttons: 1 });
    pointer('pointermove', 70, 150, { buttons: 1 });
    pointer('pointerup', 70, 150);
    // The second drag asks, then the first ask's refusal arrives, then the second's grant.
    pointer('pointerdown', 100, 150, { buttons: 1 });
    pointer('pointermove', 70, 150, { buttons: 1 });
    refusals[0]();
    await Promise.resolve();
    await Promise.resolve();
    locked = l;
    lockChanged();
    heard.length = 0;
    pointer('pointermove', 70, 150, { buttons: 1, movementX: -400 });
    pointer('pointerup', 70, 150);

    expect(asked).toHaveLength(2);
    expect(heard.map((h) => [h.event.phase, h.event.position.x])).toEqual([
      ['move', -380],
      ['up', -380],
    ]);
    expect(locked).toBeNull();
  });

  it('leaves a drag the browser refuses to hold unheld, its deltas still coming', () => {
    const l = holding(filled());
    l.requestPointerLock = (() => {
      asked.push(l);
      document.dispatchEvent(new Event('pointerlockerror'));
      return Promise.reject(new Error('refused'));
    }) as typeof l.requestPointerLock;

    pointer('pointerdown', 100, 150, { buttons: 1 });
    pointer('pointermove', 70, 150, { buttons: 1 });
    pointer('pointermove', 0, 150, { buttons: 1 });
    pointer('pointerup', 0, 150);

    expect(asked).toHaveLength(1);
    expect(heard.map((h) => [h.event.phase, h.event.position.x, h.event.delta.x])).toEqual([
      ['down', 50, 0],
      ['move', 20, -30],
      ['move', -50, -70],
      ['up', -50, 0],
    ]);
  });
});
