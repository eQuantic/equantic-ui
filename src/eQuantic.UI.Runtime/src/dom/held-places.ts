/**
 * Where a page is scrolled to, held while a box in it is measured (#3420). A `LayoutBuilder` and a custom layout read their
 * room with their box emptied (`layout-builders.ts`), so for those reads what stands after the box moves up, the view around it
 * is shorter than where the reader is, and the browser cuts its offset to what is left, for good: near the end of a form the
 * page jumped, and a press whose pointer went down before the jump and came up after it reached no control.
 *
 * HELD, NOT GIVEN BACK. An offset set again after the measure is a scroll of its own, which the browser reports, so a view whose
 * `onScrolled` builds the page again would build it for ever, and a glide on its way would end there. So the view is never
 * shorter: while the box is measured an element stands past the end of what the view scrolls over, out of the flow, where it
 * takes no room from anything.
 *
 * Every scroller around the box that is away from its start is held, on the axes it is away on, the page's own included. One at
 * its start has nothing to lose. They are asked where they stand, never remembered: the scroll event of a field the keyboard
 * just reached comes a frame after the build its focus asked for.
 */

/** Runs `measure`, which may empty any of `boxes`, with every scroller around them held where it stands. */
export function holdingPlaces(boxes: readonly (Element | null)[], measure: () => void): void {
  const holds = scrolledAround(boxes).map(holdOf);
  const releases = holds.map((hold) => hold());
  try {
    measure();
  } finally {
    for (const release of releases) release();
  }
}

/** The scrollers around `boxes` that are away from their start, each once. */
function scrolledAround(boxes: readonly (Element | null)[]): HTMLElement[] {
  const seen = new Set<Element>();
  const scrolled: HTMLElement[] = [];
  for (const box of boxes)
    for (let at = box?.parentElement ?? null; at !== null && !seen.has(at); at = at.parentElement) {
      seen.add(at);
      if (at.scrollTop !== 0 || at.scrollLeft !== 0) scrolled.push(at);
    }
  return scrolled;
}

/**
 * Reads how far `scroller` scrolls, and answers what holds it there, which answers what lets it go: every scroller is read before
 * the first is written to. An offset counted from the other end, as a view that reads from the right counts it, is held at that end.
 */
function holdOf(scroller: HTMLElement): () => () => void {
  const end = document.createElement('div');
  // Read by the focus manager (`focusables.ts`), for which what comes and goes here is no change of the page.
  end.setAttribute('data-eq-hold', '');
  const { style } = end;
  // A pixel each way: one with no area is no part of what a browser scrolls over.
  style.cssText = 'position:absolute;width:1px;height:1px;visibility:hidden';
  const { scrollTop: top, scrollLeft: left } = scroller;
  style.setProperty(top < 0 ? 'bottom' : 'top', `${top === 0 ? 0 : scroller.scrollHeight}px`);
  style.setProperty(left < 0 ? 'right' : 'left', `${left === 0 ? 0 : scroller.scrollWidth}px`);
  // What is out of the flow belongs to the nearest positioned box. The page scrolls over what belongs to none.
  const positions = scroller !== document.documentElement && getComputedStyle(scroller).position === 'static';
  return () => {
    const before = scroller.style.position;
    if (positions) scroller.style.position = 'relative';
    scroller.append(end);
    return () => {
      end.remove();
      if (positions) scroller.style.position = before;
    };
  };
}
