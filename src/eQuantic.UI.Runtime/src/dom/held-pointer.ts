/**
 * Where a pointer is and how far it went, read once per DOM event for every reader (#1664), and the pointer a
 * holding `Listener` holds for a drag.
 *
 * - The listener controller (`pointer-listener.ts`) and the gesture arena (`gesture-arena.ts`) hear the same event,
 *   and a pointer's `Delta` is the difference of its consecutive positions, so the read is kept by the event: the
 *   second reader gets the first one's answer, not a zero.
 * - `holdPointer` asks the browser for its pointer lock on the listener's element. While the lock is the pointer's,
 *   its `clientX`/`clientY` stand still and its `movementX`/`movementY` are its travel, so the position read is where
 *   the pointer would be had the screen no edge: where the hold began, plus every movement since. The cursor shows
 *   again where the lock began when it ends, as Photon's shells put it back.
 * - The browser leaves the lock by itself on Escape and when the page loses the pointer: a hold that ends without
 *   `releasePointer` is lost, and its `lost` callback tells the listeners a cancel.
 * - A browser that refuses the lock (a frame not allowed to lock, a request right after the person left a lock)
 *   leaves the drag unheld: its positions stop at the edge, and its deltas still come.
 */

/** A pointer's position in the document's coordinates, and how far it went since its previous event. */
export interface PointerRead {
  readonly x: number;
  readonly y: number;
  readonly dx: number;
  readonly dy: number;
}

/** The DOM events a read comes from: a pointer's, or a test's mouse event typed as one. */
type PointerDomEvent = MouseEvent & { readonly pointerId: number; readonly pointerType?: string };

/** The hold of one pointer: asked, then granted by the browser's lock change, until it is released or lost. */
interface Hold {
  readonly pointerId: number;
  readonly element: Element;
  readonly lost: () => void;
  /** Where the pointer would be: the hold's start plus every movement since. */
  x: number;
  y: number;
  granted: boolean;
  released: boolean;
}

const reads = new WeakMap<Event, PointerRead>();
/** Each pointer's last position, which the next read measures its delta from, and when the browser saw it. */
const last = new Map<number, { x: number; y: number; t: number }>();
let hold: Hold | null = null;
/** A hold released before the browser granted its lock, which is let go when it is. */
let pending: Hold | null = null;
let listening = false;

/** The read of `event`: computed by its first reader and kept for every other. */
export function readPointer(event: PointerDomEvent): PointerRead {
  const kept = reads.get(event);
  if (kept) return kept;
  const previous = last.get(event.pointerId);
  let x = event.clientX;
  let y = event.clientY;
  if (hold && hold.granted && hold.pointerId === event.pointerId && isLocked(hold.element)) {
    hold.x += event.movementX ?? 0;
    hold.y += event.movementY ?? 0;
    x = hold.x;
    y = hold.y;
  }
  const moves = event.type === 'pointermove';
  const read = { x, y, dx: moves && previous ? x - previous.x : 0, dy: moves && previous ? y - previous.y : 0 };
  // An event read late (the arena reads its press's down when it closes) is older than the position kept, which it
  // leaves alone. A finger's and a pen's ids are not reused after their up, so they are forgotten there; the mouse's is.
  const ends = event.type === 'pointerup' || event.type === 'pointercancel';
  const stale = previous !== undefined && event.timeStamp < previous.t;
  if (!stale && ends && event.pointerType !== 'mouse') last.delete(event.pointerId);
  else if (!stale) last.set(event.pointerId, { x, y, t: event.timeStamp });
  reads.set(event, read);
  return read;
}

/**
 * Asks the browser to hold pointer `pointerId` on `element` from where it was last read. `lost` hears the browser
 * leaving the lock before `releasePointer` (Escape, the page losing the pointer). A refusal leaves the drag unheld.
 */
export function holdPointer(pointerId: number, element: Element, lost: () => void): void {
  if (hold || typeof document === 'undefined' || typeof element.requestPointerLock !== 'function') return;
  listen();
  // A late grant for a hold released on this element is this hold's grant now, not one to give back.
  if (pending?.element === element) pending = null;
  const at = last.get(pointerId) ?? { x: 0, y: 0 };
  const ask: Hold = { pointerId, element, lost, x: at.x, y: at.y, granted: false, released: false };
  hold = ask;
  try {
    // A promise where the browser answers with one, nothing where it answers through `pointerlockerror`. A refusal
    // that arrives late is this ask's alone, never a later hold's.
    const asked = element.requestPointerLock() as unknown;
    if (asked instanceof Promise) asked.catch(() => refused(ask));
  } catch {
    refused(ask);
  }
}

/** Ends the hold of pointer `pointerId`, if it has one: the press it held ended. */
export function releasePointer(pointerId: number): void {
  if (!hold || hold.pointerId !== pointerId) return;
  const ended = hold;
  hold = null;
  ended.released = true;
  forget(pointerId);
  if (ended.granted && isLocked(ended.element)) document.exitPointerLock();
  // A lock asked and not yet granted is let go as soon as the browser grants it (`changed`).
  else if (!ended.granted) pending = ended;
}

/** Whether pointer `pointerId` is held now. */
export function isHeld(pointerId: number): boolean {
  return hold !== null && hold.granted && hold.pointerId === pointerId;
}

/** Test seam: forgets every read position and the hold, and stops listening to the browser's lock. */
export function resetHeldPointer(): void {
  last.clear();
  hold = null;
  pending = null;
  if (listening && typeof document !== 'undefined') {
    document.removeEventListener('pointerlockchange', changed);
    document.removeEventListener('pointerlockerror', errored);
  }
  listening = false;
}

function listen(): void {
  if (listening) return;
  listening = true;
  document.addEventListener('pointerlockchange', changed);
  document.addEventListener('pointerlockerror', errored);
}

function isLocked(element: Element): boolean {
  return document.pointerLockElement === element;
}

function changed(): void {
  if (pending && isLocked(pending.element)) {
    pending = null;
    document.exitPointerLock();
    return;
  }
  if (!hold) return;
  if (isLocked(hold.element)) {
    if (!hold.granted) {
      // The moves read between the ask and the grant went where they went: the hold begins where the pointer is now,
      // not where it was asked.
      const at = last.get(hold.pointerId);
      if (at) {
        hold.x = at.x;
        hold.y = at.y;
      }
      hold.granted = true;
    }
    return;
  }
  // The browser left the lock by itself: Escape, or the page lost the pointer.
  if (hold.granted && !hold.released) {
    const ended = hold;
    hold = null;
    forget(ended.pointerId);
    ended.lost();
  }
}

/** A hold ended: where the pointer was held is forgotten, so the first move after it, where the cursor shows again,
 * reads no travel from the held position. */
function forget(pointerId: number): void {
  last.delete(pointerId);
}

/** The browser refused `ask`: its drag goes on unheld, its positions stopping at the edge and its deltas still
 * coming. A later hold is left alone. */
function refused(ask: Hold | null): void {
  if (!ask) return;
  if (hold === ask && !ask.granted) hold = null;
  if (pending === ask) pending = null;
}

/** The browser's `pointerlockerror`, which names no request: the oldest one still waiting, a released one first. */
function errored(): void {
  refused(pending ?? hold);
}
