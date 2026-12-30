/**
 * How far the scrollers in what the runtime moves were scrolled (#2853): the items of a list that is reordered, what a
 * heading written at another level held, and a layer that leaves, which fades out at the end of the page. A browser forgets
 * how far a scroller is when the scroller, or anything around it, is taken out of its place and put in another: every one of
 * them after an `insertBefore`, and Firefox after a `moveBefore` too, which keeps the focus and forgets the offsets. No
 * scroll event says so, so a windowed list went on holding the rows of an offset it no longer stood at, and drew nothing.
 *
 * READ BEFORE THE FIRST WRITE, GIVEN BACK AFTER THE LAST. An offset read in the middle of a write lays the page out as it is
 * then, with the items that leave gone and the ones that come not there yet, and the browser cuts every scroller around the
 * list to what it holds at that moment, for good.
 *
 * The scrollers are known by their scroll events, whatever they are: a `ScrollView`, a table's window, a field of many
 * lines or an element of the app's own. Looking for them at every write would ask the whole page each time.
 */

import { afterWrite } from '../shared/after-write';
import type { GlidingView } from './glide';

/** The elements of the page that were scrolled, by the reader, by the app or by the runtime. */
const scrolled = new Set<Element>();

/** What a scroller was at, on each axis as the browser counts it: the direction of the page is the same after the move. */
type Kept = readonly [scroller: Element, left: number, top: number];

/** Where each of them was before the first write since the last time they were given back, or null before one. */
let kept: Kept[] | null = null;
/** Whether one of those writes moved an element of the page. */
let moved = false;

/** Takes in an element that was scrolled. One the runtime scrolls says so itself, since its event comes a frame later. */
export function noteScrolled(scroller: Element): void {
  scrolled.add(scroller);
}

/** Lets go of what left the page. */
function forgetGone(): void {
  for (const scroller of scrolled) if (!scroller.isConnected) scrolled.delete(scroller);
}

/** Before a write: reads where every scroller stands. Every patch asks, and the first of the task alone reads. What a pass
 * writes is given back in the turn its settling took (`settle-after-write.ts`), and what an unmount writes in one of its own. */
export function keepScrolls(): void {
  if (kept !== null || scrolled.size === 0) return;
  forgetGone();
  // One at its start has nothing to lose, and so has one with no box, which says 0 wherever it stands and is given its offset
  // back by the browser as it is shown.
  kept = Array.from(scrolled, (scroller): Kept => [scroller, scroller.scrollLeft, scroller.scrollTop]).filter(
    ([, left, top]) => left !== 0 || top !== 0,
  );
  afterWrite(giveScrollsBack);
}

/** An element of the page was moved, and the browser may have forgotten how far what is in it was scrolled. Where nothing was,
 * there is nothing to give back, and no write to come is told of it. */
export function noteMoved(): void {
  moved = kept !== null;
}

/** Once the page is written: puts each scroller the browser forgot back where it was, and at once, since one the app's own CSS
 * scrolls smoothly would glide there from its start. A browser that forgets leaves a scroller at its start: one that stands
 * anywhere else was cut to what it holds now, or was kept on the lines a reader looks at as others came above them, and is
 * where it belongs. A glide of the runtime's own ended where the browser forgot it, and goes on from there. A page nothing
 * moved in is asked nothing. */
export function giveScrollsBack(): void {
  const before = moved ? kept : null;
  kept = null;
  moved = false;
  forgetGone();
  for (const [scroller, left, top] of before ?? [])
    if (scroller.isConnected && scroller.scrollLeft === 0 && scroller.scrollTop === 0) {
      scroller.scrollTo({ left, top, behavior: 'instant' });
      (scroller as GlidingView).__eqGlide?.goOn(0, false);
    }
}

let installed = false;

/** Called as a pass settles: takes in what a reader scrolled of the server's page before this listened, and hears every
 * scroll from there on. */
export function followScrolls(): void {
  if (installed || typeof document === 'undefined') return;
  installed = true;
  for (const element of document.body.querySelectorAll('*'))
    if (element.scrollTop !== 0 || element.scrollLeft !== 0) noteScrolled(element);
  // Captured, since a scroll event does not bubble. The window's own scroll names the document, which no reorder moves.
  document.addEventListener(
    'scroll',
    (event) => {
      if (event.target instanceof Element) noteScrolled(event.target);
    },
    { capture: true, passive: true },
  );
}
