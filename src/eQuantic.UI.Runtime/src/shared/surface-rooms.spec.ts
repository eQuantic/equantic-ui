/**
 * The room a surface has for its list and its notes (#1024), measured in the page: jsdom lays nothing out, so each box says
 * where it is, and the browser's own specs prove the same numbers where they are laid out.
 */

import { afterEach, describe, expect, it, vi } from 'vitest';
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

afterEach(() => {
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
    declareSurfaceRoom('[data-eq-code="told"]', (room) => told.push(room), false);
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
    declareSurfaceRoom('[data-eq-code="told"]', (room) => next.push(room), false);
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
    declareSurfaceRoom('[data-eq-code="told"]', null, false);
    commitSurfaceRooms();
    declareSurfaceRoom('[data-eq-code="told"]', (room) => told.push(room), false);
    surface.remove();
    commitSurfaceRooms();
    document.body.appendChild(surface);
    commitSurfaceRooms();
    expect(told).toEqual([]);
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
    declareSurfaceRoom('[data-eq-code="told"]', tell, true);
    commitSurfaceRooms();
    commitSurfaceRooms();
    expect(frames).toHaveLength(1);
    surface.getBoundingClientRect = () => new DOMRect(100, 20, 200, 28);
    draw();
    expect(told.map((room) => room.window.y)).toEqual([-52, -12]);

    declareSurfaceRoom('[data-eq-code="told"]', tell, false);
    draw();
    expect(frames).toHaveLength(0);
  });
});
