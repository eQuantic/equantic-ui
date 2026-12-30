/**
 * The room a surface has for what it offers and explains (C# `SurfaceRoom`, #1024): the window around it and the part of it
 * in sight, both in its own coordinates. Only layout knows either, so the lowering DECLARES who is told and the
 * commit tells it once the pass is written, as a scroll view is told its viewport
 * (`scroll-viewports.ts`). Photon tells it in every frame that draws the surface (`EmitVisitor.Offers.cs`).
 *
 * Told only when it changed: a list placed in a room that stayed as it was asks for no build. While a surface shows
 * something it is measured in every frame as well: a scroller around it, a window made smaller or an animation moves it
 * with no pass, and what it shows is drawn over the page (`raised-notes.ts`) and follows it. While it shows nothing a scroll
 * and a resize measure it, since what stopped showing as its line left the view comes back with the line, and nothing else
 * would say so. In a browser with no top layer nothing is told and nothing is raised: the list and the notes stay in the
 * surface, placed in its own view.
 */

import { cutEdgeOf, scaleOf } from '../dom/box-edges';
import { lowerNotesBut, raiseNotes } from '../dom/raised-notes';
import { isInTopLayer } from '../dom/top-layer';
import { PanelPlacement$inset } from './components/PanelPlacement$inset';
import { afterWrite, reportUncaught } from './after-write';
import { registerSurface } from './surfaces';
import { Rect, SurfaceRoom } from './value-types';

type Told = (room: SurfaceRoom) => void;
type Places = readonly { x: number; y: number }[];

/**
 * The surfaces that asked, by the selector that finds the element each is drawn as, which its position's id names: who the
 * latest pass said is told, where its notes and its list stand in it, and what it was told last. One leaves as it stops
 * asking or its element leaves the document.
 */
const asked = new Map<string, { told: Told; places: Places; room: SurfaceRoom | null }>();

/** The frame that measures next. */
let frame: number | null = null;

/** Whether scrolls and resizes are heard, which they are while a surface asks. */
let heard = false;

/**
 * Declares who is told the room of the surface drawn as the element `selector` finds, or nobody, and where each note and
 * the list it shows stand in it, none while it shows nothing.
 */
export function declareSurfaceRoom(
  selector: string,
  told: Told | null | undefined,
  places: Places,
): void {
  const known = asked.get(selector);
  if (!told) asked.delete(selector);
  else if (known) Object.assign(known, { told, places });
  else asked.set(selector, { told, places, room: null });
}

/** Lets go of every surface that left the document: a root unmounts with no pass, so no commit follows to notice. */
export function releaseDetachedSurfaceRooms(): void {
  for (const selector of [...asked.keys()])
    if (!document.querySelector(selector)) asked.delete(selector);
  if (asked.size === 0) lowerNotesBut(new Set());
  hearWhatMoves();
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
 * The part of `element` in sight, in the window's coordinates: inside the window, and inside every ancestor that cuts or
 * scrolls what it holds, each read where it is drawn. A box fixed to the window and a panel of the top layer leave the boxes
 * around them, so the walk ends there. Nothing of it in sight one way is nothing in sight, and is empty both ways, as
 * `Rect.intersect` answers.
 */
function inSight(element: Element, viewport: Edges): Edges {
  let shown = within(viewport, element.getBoundingClientRect());
  // The page's own scroller is the window, whose edges are counted already.
  for (let at = element.parentElement; at && at !== document.body; at = at.parentElement) {
    const style = getComputedStyle(at);
    const edge = cutEdgeOf(at, style);
    if (cuts(style.overflowX))
      shown = within(shown, { ...shown, left: edge.left, right: edge.right });
    if (cuts(style.overflowY))
      shown = within(shown, { ...shown, top: edge.top, bottom: edge.bottom });
    if (style.position === 'fixed' || isInTopLayer(at)) break;
  }
  const { left, top, right, bottom } = shown;
  return right > left && bottom > top ? shown : { left, top, right: left, bottom: top };
}

const cuts = (overflow: string): boolean => overflow !== '' && overflow !== 'visible';

/**
 * The room of the surface drawn as `element`, or null while it has no extent to say it in. A surface drawn scaled is told in
 * the size it is laid out at, which is the one its model's rectangles are in.
 */
export function surfaceRoomOf(element: HTMLElement): SurfaceRoom | null {
  const box = element.getBoundingClientRect();
  if (box.width <= 0 || box.height <= 0) return null;
  const scale = scaleOf(element, box);
  const viewport: Edges = {
    left: 0,
    top: 0,
    right: document.documentElement.clientWidth || window.innerWidth,
    bottom: document.documentElement.clientHeight || window.innerHeight,
  };
  const inOwn = (edges: Edges): Rect =>
    new Rect(
      (edges.left - box.left) / scale,
      (edges.top - box.top) / scale,
      Math.max(0, edges.right - edges.left) / scale,
      Math.max(0, edges.bottom - edges.top) / scale,
    );
  const inset = PanelPlacement$inset;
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

/** Tells every surface that asked the room it has, when it is another than it was told last, and draws what each shows over
 * the page. */
export function commitSurfaceRooms(): void {
  if (typeof document === 'undefined') {
    asked.clear();
    return;
  }
  const raised = new Set<HTMLElement>();
  // What is told may build again and declare in turn, so the surfaces of this commit are read first.
  for (const [selector, surface] of [...asked]) {
    const element = document.querySelector<HTMLElement>(selector);
    if (!element) {
      asked.delete(selector);
      continue;
    }
    if (typeof element.showPopover !== 'function') continue;
    const room = surfaceRoomOf(element);
    if (!room) continue;
    raiseNotes(element, surface.places).forEach((note) => raised.add(note));
    const last = surface.room;
    if (last && sameRect(last.window, room.window) && sameRect(last.shown, room.shown)) continue;
    surface.room = room;
    // Told to the app's code, and one that throws costs its own surface alone: thrown out of this loop, it left the notes of
    // every other surface where they stood while the page moved under them.
    try {
      surface.told(room);
    } catch (error) {
      reportUncaught(error);
    }
  }
  lowerNotesBut(raised);
  hearWhatMoves();
  if ([...asked.values()].some((surface) => surface.places.length > 0)) measureNext();
}

/** Hears every scroll of the page and the window's resizes while a surface asks, and none after the last one left. */
function hearWhatMoves(): void {
  if (heard === asked.size > 0) return;
  heard = !heard;
  if (heard) {
    document.addEventListener('scroll', measureNext, { capture: true, passive: true });
    window.addEventListener('resize', measureNext);
  } else {
    document.removeEventListener('scroll', measureNext, { capture: true });
    window.removeEventListener('resize', measureNext);
  }
}

/** Measures in the next frame, once however often it is asked: a browser scrolls before a frame's callbacks run, so what a
 * scroll moved is placed in the frame that shows it moved. */
function measureNext(): void {
  if (frame !== null || typeof requestAnimationFrame !== 'function') return;
  frame = requestAnimationFrame(() => {
    frame = null;
    commitSurfaceRooms();
  });
}

registerSurface('surfaceRoom', {
  settle: () => afterWrite(commitSurfaceRooms),
  release: releaseDetachedSurfaceRooms,
});
