/**
 * The room a surface has for what it offers and explains (C# `SurfaceRoom`, #1024): the window around it and the part of it
 * in sight, both in its own coordinates. Only layout knows either, so the lowering DECLARES who is told and the
 * commit tells it once the pass is written, as a scroll view is told its viewport
 * (`scroll-viewports.ts`). Photon tells it in every frame that draws the surface (`EmitVisitor.Offers.cs`).
 *
 * Told only when it changed: a list placed in a room that stayed as it was asks for no build. While a surface shows
 * something it is measured in every frame as well: a scroller around it, a window made smaller or an animation moves it
 * with no pass.
 */

import { ANCHOR_VIEWPORT_INSET } from '../dom/anchor-inset';
import { Rect, SurfaceRoom } from './value-types';

type Told = (room: SurfaceRoom) => void;

/**
 * The surfaces that asked, by the selector that finds the element each is drawn as, which its position's id names: who the
 * latest pass said is told, whether it shows something, and what it was told last. One leaves as it stops asking or its
 * element leaves the document.
 */
const asked = new Map<string, { told: Told; showing: boolean; room: SurfaceRoom | null }>();

/** The frame that measures next, while a surface shows something. */
let frame: number | null = null;

/**
 * Declares who is told the room of the surface drawn as the element `selector` finds, or nobody, and whether the surface
 * shows a list or a note now.
 */
export function declareSurfaceRoom(
  selector: string,
  told: Told | null | undefined,
  showing: boolean,
): void {
  const known = asked.get(selector);
  if (!told) asked.delete(selector);
  else if (known) Object.assign(known, { told, showing });
  else asked.set(selector, { told, showing, room: null });
}

/** Lets go of every surface that left the document: a root unmounts with no pass, so no commit follows to notice. */
export function releaseDetachedSurfaceRooms(): void {
  for (const selector of [...asked.keys()])
    if (!document.querySelector(selector)) asked.delete(selector);
}

interface Edges {
  left: number;
  top: number;
  right: number;
  bottom: number;
}

const within = (a: Edges, b: Edges): Edges => ({
  left: Math.max(a.left, b.left),
  top: Math.max(a.top, b.top),
  right: Math.min(a.right, b.right),
  bottom: Math.min(a.bottom, b.bottom),
});

/**
 * The part of `element` in sight, in the window's coordinates: inside the window, and inside the padding box of every
 * ancestor that cuts or scrolls what it holds, a transform on the way included, since each box is read where it is drawn.
 * What is `fixed` leaves the boxes around it, so the walk ends there.
 */
function inSight(element: Element, viewport: Edges): Edges {
  let shown = within(viewport, element.getBoundingClientRect());
  for (let at: Element | null = element; at !== null; at = at.parentElement) {
    const style = getComputedStyle(at);
    // The page's own scroller is the window, whose edges are counted already.
    if (at !== element && at !== document.documentElement && at !== document.body) {
      const box = at.getBoundingClientRect();
      const html = at as HTMLElement;
      const acrossScale = html.offsetWidth > 0 ? box.width / html.offsetWidth : 1;
      const downScale = html.offsetHeight > 0 ? box.height / html.offsetHeight : 1;
      const left = box.left + at.clientLeft * acrossScale;
      const top = box.top + at.clientTop * downScale;
      if (cuts(style.overflowX))
        shown = within(shown, { ...shown, left, right: left + at.clientWidth * acrossScale });
      if (cuts(style.overflowY))
        shown = within(shown, { ...shown, top, bottom: top + at.clientHeight * downScale });
    }
    if (style.position === 'fixed') break;
  }
  return shown;
}

const cuts = (overflow: string): boolean => overflow !== '' && overflow !== 'visible';

/**
 * The room of the surface drawn as `element`, or null while it has no extent to say it in. A surface drawn scaled is told in
 * the size it is laid out at, which is the one its model's rectangles are in.
 */
export function surfaceRoomOf(element: HTMLElement): SurfaceRoom | null {
  const box = element.getBoundingClientRect();
  if (box.width <= 0 || box.height <= 0) return null;
  const across = element.offsetWidth > 0 ? box.width / element.offsetWidth : 1;
  const down = element.offsetHeight > 0 ? box.height / element.offsetHeight : 1;
  const viewport: Edges = {
    left: 0,
    top: 0,
    right: document.documentElement.clientWidth || window.innerWidth,
    bottom: document.documentElement.clientHeight || window.innerHeight,
  };
  const inOwn = (edges: Edges): Rect =>
    new Rect(
      (edges.left - box.left) / across,
      (edges.top - box.top) / down,
      Math.max(0, edges.right - edges.left) / across,
      Math.max(0, edges.bottom - edges.top) / down,
    );
  const inset = ANCHOR_VIEWPORT_INSET;
  return new SurfaceRoom(
    inOwn({
      left: viewport.left + inset,
      top: viewport.top + inset,
      right: viewport.right - inset,
      bottom: viewport.bottom - inset,
    }),
    inOwn(inSight(element, viewport)),
  );
}

const sameRect = (a: Rect, b: Rect): boolean =>
  a.x === b.x && a.y === b.y && a.width === b.width && a.height === b.height;

/** Tells every surface that asked the room it has, when it is another than it was told last. */
export function commitSurfaceRooms(): void {
  if (typeof document === 'undefined') {
    asked.clear();
    return;
  }
  // What is told may build again and declare in turn, so the surfaces of this commit are read first.
  for (const [selector, surface] of [...asked]) {
    const element = document.querySelector<HTMLElement>(selector);
    if (!element) {
      asked.delete(selector);
      continue;
    }
    const room = surfaceRoomOf(element);
    if (!room) continue;
    const last = surface.room;
    if (last && sameRect(last.window, room.window) && sameRect(last.shown, room.shown)) continue;
    surface.room = room;
    surface.told(room);
  }
  followNext();
}

/** Asks for the next frame's measure, while a surface shows something. */
function followNext(): void {
  if (frame !== null || typeof requestAnimationFrame !== 'function') return;
  if (![...asked.values()].some((surface) => surface.showing)) return;
  frame = requestAnimationFrame(() => {
    frame = null;
    commitSurfaceRooms();
  });
}
