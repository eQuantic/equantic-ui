/**
 * How far the scrollers in what the runtime moves were scrolled (#2853): the items of a list that is reordered, what a
 * heading written at another level held, and a layer that leaves, which fades out at the end of the page. A browser forgets how far a scroller is when the scroller, or anything
 * around it, is taken out of its place and put in another: every one of them after an `insertBefore`, and Firefox after a
 * `moveBefore` too, which keeps the focus and forgets the offsets. No scroll event says so, so a windowed list went on
 * holding the rows of an offset it no longer stood at, and drew nothing.
 *
 * The scrollers are known by their scroll events, whatever they are: a `ScrollView`, a table's window, a field of many
 * lines or an element of the app's own. Looking for them at the move would lay the page out once for every element in it.
 */

/** The elements of the page that were scrolled, by the reader, by the app or by the runtime. */
const scrolled = new Set<Element>();

/** What a scroller was at, on each axis as the browser counts it: the direction of the page is the same after the move. */
type Kept = readonly [scroller: Element, left: number, top: number];

/** Takes in an element that was scrolled. One the runtime scrolls says so itself, since its event comes a frame later. */
export function noteScrolled(scroller: Element): void {
  if (scrolled.has(scroller)) return;
  forgetGone();
  scrolled.add(scroller);
}

/** Lets go of what left the page. */
function forgetGone(): void {
  for (const scroller of scrolled) if (!scroller.isConnected) scrolled.delete(scroller);
}

/**
 * Where every scroller inside `parent` is, to be read before anything in it moves: the page is laid out once for all of
 * them, and not at all where nothing was scrolled.
 */
export function scrolledIn(parent: Element): Kept[] {
  if (scrolled.size === 0) return [];
  forgetGone();
  const kept: Kept[] = [];
  for (const scroller of scrolled)
    if (scroller !== parent && parent.contains(scroller))
      kept.push([scroller, scroller.scrollLeft, scroller.scrollTop]);
  return kept;
}

/** Puts each scroller back where it was, once everything stands in its new place, and at once: one the app's own CSS scrolls
 * smoothly would glide there from its start. */
export function standAgain(kept: readonly Kept[]): void {
  for (const [scroller, left, top] of kept)
    if (scroller.scrollLeft !== left || scroller.scrollTop !== top)
      scroller.scrollTo({ left, top, behavior: 'instant' });
}

let installed = false;

/** Called as a pass settles: hears every scroll of the page from the first one on. */
export function followScrolls(): void {
  if (installed || typeof document === 'undefined') return;
  installed = true;
  // Captured, since a scroll event does not bubble. The window's own scroll names the document, which no reorder moves.
  document.addEventListener(
    'scroll',
    (event) => {
      if (event.target instanceof Element) noteScrolled(event.target);
    },
    { capture: true, passive: true },
  );
}
