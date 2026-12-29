/**
 * The room a surface has for its list and its notes (#1024), measured in the page: jsdom lays nothing out, so each box says
 * where it is, and the browser's own specs prove the same numbers where they are laid out.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { raiseLayers } from '../dom/top-layer';
import { commitSurfaceRooms, declareSurfaceRoom, surfaceRoomOf } from './surface-rooms';
import { Rect, type SurfaceRoom } from './value-types';

interface Laid {
  at: [x: number, y: number, width: number, height: number];
  overflow?: string;
  position?: string;
  /** The size it is laid out at, where a transform draws it another. */
  size?: [width: number, height: number];
}

/** An element that stands where `laid` says, in `parent`. */
function box(parent: Element, laid: Laid): HTMLElement {
  const [x, y, width, height] = laid.at;
  const [ownWidth, ownHeight] = laid.size ?? [width, height];
  const element = document.createElement('div');
  // Each axis by its name: the page these specs run in reads no longhand back from the shorthand.
  if (laid.overflow) {
    element.style.overflowX = laid.overflow;
    element.style.overflowY = laid.overflow;
  }
  if (laid.position) element.style.position = laid.position;
  element.getBoundingClientRect = () => new DOMRect(x, y, width, height);
  for (const [name, value] of Object.entries({
    offsetWidth: ownWidth,
    offsetHeight: ownHeight,
    clientWidth: ownWidth,
    clientHeight: ownHeight,
    clientLeft: 0,
    clientTop: 0,
  }))
    Object.defineProperty(element, name, { value });
  parent.appendChild(element);
  return element;
}

/** The window every case stands in. */
function windowOf(width: number, height: number): void {
  Object.defineProperty(document.documentElement, 'clientWidth', {
    value: width,
    configurable: true,
  });
  Object.defineProperty(document.documentElement, 'clientHeight', {
    value: height,
    configurable: true,
  });
}

/** The browser's top layer: the page these specs run in has none, and what is raised is told by this set. */
const topLayer = new Set<Element>();
const matches = Element.prototype.matches;

beforeEach(() => {
  topLayer.clear();
  HTMLElement.prototype.showPopover = function (this: HTMLElement): void {
    // Shown again, it goes on top.
    topLayer.delete(this);
    topLayer.add(this);
  };
  Element.prototype.matches = function (this: Element, selector: string): boolean {
    return selector === ':popover-open'
      ? topLayer.has(this) && this.hasAttribute('popover')
      : matches.call(this, selector);
  };
});

afterEach(() => {
  Element.prototype.matches = matches;
  delete (HTMLElement.prototype as Partial<HTMLElement>).showPopover;
  vi.unstubAllGlobals();
  document.body.innerHTML = '';
  Reflect.deleteProperty(document.documentElement, 'clientWidth');
  Reflect.deleteProperty(document.documentElement, 'clientHeight');
});

describe('the room of a surface', () => {
  it('is the window less its inset, and the whole surface, both from the surface itself', () => {
    windowOf(600, 400);
    const room = surfaceRoomOf(box(document.body, { at: [100, 60, 200, 28] }))!;
    expect(room.window).toEqual(new Rect(-92, -52, 584, 384));
    expect(room.shown).toEqual(new Rect(0, 0, 200, 28));
  });

  it('shows no more than every scroller and every box that cuts leaves, and the window stays the window', () => {
    windowOf(600, 400);
    const card = box(document.body, { at: [100, 50, 300, 100], overflow: 'hidden' });
    const scroller = box(card, { at: [100, 60, 300, 200], overflow: 'auto' });
    const room = surfaceRoomOf(box(scroller, { at: [100, 40, 200, 300] }))!;
    expect(room.shown).toEqual(new Rect(0, 20, 200, 90));
    expect(room.window).toEqual(new Rect(-92, -32, 584, 384));
  });

  it('is empty of a surface scrolled out of sight', () => {
    windowOf(600, 400);
    const scroller = box(document.body, { at: [0, 0, 600, 100], overflow: 'auto' });
    expect(surfaceRoomOf(box(scroller, { at: [0, 140, 200, 28] }))!.shown.height).toBe(0);
  });

  it('is empty both ways of a surface scrolled out to the side, whose lines are out of sight too', () => {
    windowOf(600, 400);
    const board = box(document.body, { at: [0, 0, 300, 100], overflow: 'auto' });
    for (const x of [320, -220]) {
      const { width, height } = surfaceRoomOf(box(board, { at: [x, 20, 200, 28] }))!.shown;
      expect([width, height]).toEqual([0, 0]);
    }
  });

  it('is not cut by a box that shows what leaves it, nor by one a fixed layer is out of', () => {
    windowOf(600, 400);
    const cutting = box(document.body, { at: [0, 0, 10, 10], overflow: 'hidden' });
    const layer = box(cutting, { at: [50, 50, 300, 200], position: 'fixed' });
    const plain = box(layer, { at: [50, 50, 20, 20] });
    expect(surfaceRoomOf(box(plain, { at: [60, 60, 200, 28] }))!.shown).toEqual(
      new Rect(0, 0, 200, 28),
    );
  });

  it('is in the size the surface is laid out at, under a scale', () => {
    windowOf(600, 400);
    const room = surfaceRoomOf(box(document.body, { at: [100, 60, 100, 14], size: [200, 28] }))!;
    expect(room.window).toEqual(new Rect(-184, -104, 1168, 768));
    expect(room.shown).toEqual(new Rect(0, 0, 200, 28));
  });

  it('is said by nothing of a surface with no extent', () => {
    windowOf(600, 400);
    expect(surfaceRoomOf(box(document.body, { at: [0, 0, 0, 0] }))).toBeNull();
  });
});

describe('telling a surface its room', () => {
  /** A surface the lowering declared, found by the attribute it stamps. */
  function declaredSurface(told: SurfaceRoom[]): HTMLElement {
    const surface = box(document.body, { at: [100, 60, 200, 28] });
    surface.setAttribute('data-eq-code', 'told');
    declareSurfaceRoom('[data-eq-code="told"]', (room) => told.push(room), []);
    return surface;
  }

  it('says it once, and again when it is another', () => {
    windowOf(600, 400);
    const told: SurfaceRoom[] = [];
    const surface = declaredSurface(told);
    commitSurfaceRooms();
    commitSurfaceRooms();
    expect(told).toHaveLength(1);
    surface.getBoundingClientRect = () => new DOMRect(100, 30, 200, 28);
    commitSurfaceRooms();
    expect(told.map((room) => room.window.y)).toEqual([-52, -22]);
  });

  it('says it to whoever the latest pass named', () => {
    windowOf(600, 400);
    const first: SurfaceRoom[] = [];
    const next: SurfaceRoom[] = [];
    const surface = declaredSurface(first);
    commitSurfaceRooms();
    declareSurfaceRoom('[data-eq-code="told"]', (room) => next.push(room), []);
    commitSurfaceRooms();
    expect(next).toEqual([]);
    surface.getBoundingClientRect = () => new DOMRect(100, 30, 200, 28);
    commitSurfaceRooms();
    expect([first.length, next.length]).toEqual([1, 1]);
  });

  it('says nothing to one that stopped asking, nor to one that left the page', () => {
    windowOf(600, 400);
    const told: SurfaceRoom[] = [];
    const surface = declaredSurface(told);
    declareSurfaceRoom('[data-eq-code="told"]', null, []);
    commitSurfaceRooms();
    declareSurfaceRoom('[data-eq-code="told"]', (room) => told.push(room), []);
    surface.remove();
    commitSurfaceRooms();
    document.body.appendChild(surface);
    commitSurfaceRooms();
    expect(told).toEqual([]);
  });

  it('costs a surface whose handler throws its own room alone', () => {
    windowOf(600, 400);
    const frames: FrameRequestCallback[] = [];
    vi.stubGlobal('requestAnimationFrame', (next: FrameRequestCallback) => frames.push(next));
    const reported: unknown[] = [];
    vi.stubGlobal('reportError', (error: unknown) => reported.push(error));
    const failing = box(document.body, { at: [0, 0, 200, 28] });
    failing.setAttribute('data-eq-code', 'throws');
    const wrong = new Error('the app threw');
    declareSurfaceRoom(
      '[data-eq-code="throws"]',
      () => {
        throw wrong;
      },
      [],
    );
    const told: SurfaceRoom[] = [];
    const surface = box(document.body, { at: [100, 60, 200, 28] });
    surface.setAttribute('data-eq-code', 'after');
    declareSurfaceRoom('[data-eq-code="after"]', (room) => told.push(room), [{ x: 4, y: 28 }]);

    commitSurfaceRooms();

    expect(reported).toEqual([wrong]);
    expect(told).toHaveLength(1);
    // The surface after it still shows something, so it is measured in the next frame.
    expect(frames).toHaveLength(1);
    declareSurfaceRoom('[data-eq-code="throws"]', null, []);
    declareSurfaceRoom('[data-eq-code="after"]', null, []);
    frames.splice(0).forEach((next) => next(0));
    expect(frames).toHaveLength(0);
  });

  it('is measured in every frame while something shows, and in none after', () => {
    windowOf(600, 400);
    const frames: FrameRequestCallback[] = [];
    vi.stubGlobal('requestAnimationFrame', (next: FrameRequestCallback) => frames.push(next));
    const draw = () => frames.splice(0).forEach((next) => next(0));
    const told: SurfaceRoom[] = [];
    const surface = declaredSurface(told);
    commitSurfaceRooms();
    expect(frames).toHaveLength(0);

    const tell = (room: SurfaceRoom) => told.push(room);
    declareSurfaceRoom('[data-eq-code="told"]', tell, [{ x: 4, y: 28 }]);
    commitSurfaceRooms();
    commitSurfaceRooms();
    expect(frames).toHaveLength(1);
    surface.getBoundingClientRect = () => new DOMRect(100, 20, 200, 28);
    draw();
    expect(told.map((room) => room.window.y)).toEqual([-52, -12]);

    declareSurfaceRoom('[data-eq-code="told"]', tell, []);
    draw();
    expect(frames).toHaveLength(0);
  });

  it('is measured after a scroll and a resize while it shows nothing, so what left with its line comes back', () => {
    windowOf(600, 400);
    const frames: FrameRequestCallback[] = [];
    vi.stubGlobal('requestAnimationFrame', (next: FrameRequestCallback) => frames.push(next));
    const draw = () => frames.splice(0).forEach((next) => next(0));
    const told: SurfaceRoom[] = [];
    const surface = declaredSurface(told);
    commitSurfaceRooms();

    // A scroll of any box reaches the page on its way down, and bubbles from none.
    surface.getBoundingClientRect = () => new DOMRect(100, 20, 200, 28);
    surface.dispatchEvent(new Event('scroll'));
    surface.dispatchEvent(new Event('scroll'));
    expect(frames).toHaveLength(1);
    draw();
    surface.getBoundingClientRect = () => new DOMRect(100, 30, 200, 28);
    window.dispatchEvent(new Event('resize'));
    draw();
    expect(told.map((room) => room.window.y)).toEqual([-52, -12, -22]);

    declareSurfaceRoom('[data-eq-code="told"]', null, []);
    commitSurfaceRooms();
    surface.dispatchEvent(new Event('scroll'));
    window.dispatchEvent(new Event('resize'));
    expect(frames).toHaveLength(0);
  });
});

describe('drawing what a surface shows over the page', () => {
  const place = (note: HTMLElement) =>
    ['position', 'left', 'top', 'transform'].map((property) =>
      note.style.getPropertyValue(property),
    );

  /** A surface that shows a note and a list, each a wrapper of its own as the lowering writes them. */
  function showing(laid: Laid): {
    surface: HTMLElement;
    note: HTMLElement;
    list: HTMLElement;
    declare: () => void;
  } {
    const surface = box(document.body, laid);
    surface.setAttribute('data-eq-code', 'shows');
    const note = document.createElement('div');
    note.className = 'eq-code-note';
    const list = document.createElement('div');
    list.setAttribute('role', 'listbox');
    surface.append(document.createElement('textarea'), note, list);
    const declare = () =>
      declareSurfaceRoom('[data-eq-code="shows"]', () => {}, [
        { x: 10, y: -40 },
        { x: 4, y: 28 },
      ]);
    declare();
    return { surface, note, list, declare };
  }

  it('raises each where it stands, inside the surface it belongs to', () => {
    windowOf(600, 400);
    const { surface, note, list } = showing({ at: [100, 60, 200, 28] });
    commitSurfaceRooms();
    expect([...topLayer]).toEqual([note, list]);
    expect(place(note)).toEqual(['absolute', '110px', '20px', '']);
    expect(place(list)).toEqual(['absolute', '104px', '88px', '']);
    expect([note.parentElement, list.parentElement]).toEqual([surface, surface]);
  });

  it('draws each at the size the surface is drawn', () => {
    windowOf(600, 400);
    const { list } = showing({ at: [100, 60, 100, 14], size: [200, 28] });
    commitSurfaceRooms();
    expect(place(list)).toEqual(['absolute', '102px', '74px', 'scale(0.5)']);
  });

  it('draws each as strongly as what holds the surface is, which fades it no more there', () => {
    windowOf(600, 400);
    const { surface, list } = showing({ at: [100, 60, 200, 28] });
    const leaving = document.createElement('div');
    leaving.setAttribute('data-eq-exit', '');
    leaving.style.opacity = '0.25';
    document.body.append(leaving);
    leaving.append(surface);
    commitSurfaceRooms();
    expect(list.style.filter).toBe('opacity(0.25)');
    leaving.style.opacity = '1';
    commitSurfaceRooms();
    expect(list.style.filter).toBe('');
  });

  it('comes back under a dialog opened after it, when its line does', () => {
    windowOf(600, 400);
    const { surface, note, list, declare } = showing({ at: [100, 60, 200, 28] });
    commitSurfaceRooms();
    const dialog = document.createElement('div');
    dialog.className = 'eq-overlay';
    document.body.append(dialog);
    const tell = (): void => declareSurfaceRoom('[data-eq-code="shows"]', () => {}, []);

    // The line leaves the view, and what it held with it.
    note.remove();
    list.remove();
    tell();
    commitSurfaceRooms();
    raiseLayers();
    topLayer.clear();
    surface.append(note, list);
    declare();
    commitSurfaceRooms();

    expect([...topLayer]).toEqual([note, list, dialog]);
  });

  it('stands in the window itself where the surface does not scroll with the page', () => {
    windowOf(600, 400);
    const { surface, list } = showing({ at: [100, 60, 200, 28], position: 'fixed' });
    vi.stubGlobal('scrollY', 500);
    commitSurfaceRooms();
    expect(place(list)[0]).toBe('fixed');
    expect(place(list)[2]).toBe('88px');
    surface.style.position = 'static';
    commitSurfaceRooms();
    expect(place(list)[2]).toBe('588px');
  });

  it('puts back an element a render gave to something else', () => {
    windowOf(600, 400);
    const { surface, note, list, declare } = showing({ at: [100, 60, 200, 28] });
    surface.setAttribute('data-eq-exit', '');
    surface.style.opacity = '0.5';
    commitSurfaceRooms();
    expect(note.style.filter).toBe('opacity(0.5)');
    note.className = 'eq-code-caret';
    list.removeAttribute('role');
    declare();
    commitSurfaceRooms();
    for (const element of [note, list]) {
      expect(element.hasAttribute('popover')).toBe(false);
      expect([...place(element), element.style.filter]).toEqual(['', '', '', '', '']);
    }
  });

  it('tells and raises nothing in a browser with no top layer', () => {
    windowOf(600, 400);
    delete (HTMLElement.prototype as Partial<HTMLElement>).showPopover;
    const { note } = showing({ at: [100, 60, 200, 28] });
    const told: SurfaceRoom[] = [];
    declareSurfaceRoom('[data-eq-code="shows"]', (room) => told.push(room), [{ x: 10, y: -40 }]);
    commitSurfaceRooms();
    expect(told).toEqual([]);
    expect(place(note)).toEqual(['', '', '', '']);
  });
});
