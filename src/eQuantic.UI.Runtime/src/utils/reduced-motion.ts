/**
 * Whether the person asked their system for less motion, as the page's FRAME answers it (#499): the one
 * place in the runtime that asks the browser. Every component's context (`photonComponentContext`, the
 * page's own), an animated builder, a table's glides and a carried row's lean read `reducedMotion()`, and
 * nothing else names the media query: a guard reads the runtime's source for it
 * (`reduced-motion-guard.spec.ts`).
 *
 * The frame answers false until the page SETTLES, because the server built the page with motion as written
 * (it cannot know the browser's answer before the browser asks for the page) and hydration has to build
 * what the server wrote to adopt it. `settleReducedMotion` is the boot's, once the page has mounted: from
 * then on the frame answers the browser, and the page renders once more when that answer is not the one it
 * was built with, as `settleDensity` does for the density, and again on every change the browser reports.
 *
 * The query is asked once, when the page settles, and the list it answers is kept: its `change` event
 * carries each new answer (MDN, `MediaQueryList: change event`).
 *
 * A LEAF module: `core/`, `dom/` and `shared/` all read it, so it imports nothing.
 */

/** The media query the browser answers the setting through. */
export const REDUCED_MOTION_QUERY = '(prefers-reduced-motion: reduce)';

/** The list the browser answered, once asked; null where nothing can be asked. */
let asked: MediaQueryList | null = null;
/** The browser's answer, as its list last reported it. */
let browserAnswer = false;
/** Whether the page settled, after which the frame answers the browser. */
let settled = false;
/** What renders the page again: the boot's, handed when the page settles. */
let renderPage: (() => void) | null = null;

/** The answer the frame hands every build and every motion of the runtime. */
export function reducedMotion(): boolean {
  return settled && browserAnswer;
}

/**
 * The page has mounted: from now on the frame answers the browser. Asks the browser once, renders the page
 * when its answer is not the one the page was built with, and renders it again whenever the browser reports
 * another. Answers whether it rendered.
 */
export function settleReducedMotion(render: () => void): boolean {
  renderPage = render;
  const before = reducedMotion();
  if (!settled) {
    settled = true;
    ask();
  }
  if (reducedMotion() === before) return false;
  render();
  return true;
}

function ask(): void {
  if (typeof matchMedia !== 'function') return;
  asked = matchMedia(REDUCED_MOTION_QUERY);
  browserAnswer = asked.matches;
  asked.addEventListener('change', changed);
}

function changed(event: MediaQueryListEvent): void {
  if (event.matches === browserAnswer) return;
  browserAnswer = event.matches;
  renderPage?.();
}

/**
 * Forgets the browser's answer and the page, as a fresh load of the runtime starts: the frame answers false
 * until a page settles again. A spec's start, which loads one runtime for many pages.
 */
export function forgetReducedMotion(): void {
  asked?.removeEventListener('change', changed);
  asked = null;
  browserAnswer = false;
  settled = false;
  renderPage = null;
}
