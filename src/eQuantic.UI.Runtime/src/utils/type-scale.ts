/**
 * The person's text size, as the page's FRAME answers it: the one place in the runtime that reads it from the
 * browser. A component that computes geometry from a style (a code block's row) needs the text size as a value,
 * and every component's context reads `typeFactor()` through `photon-context`; nothing else names the length it
 * is read from: a guard reads the runtime's source for it (`type-scale-guard.spec.ts`).
 *
 * The type itself needs none of this. Every size a style sets is written as a function of `var(--eq-rem)`, the
 * length 16dp of type becomes at the person's text size, which the browser resolves with no script, so a page
 * whose script never runs still sets every text at the person's size. This module is only for what is COMPUTED.
 *
 * The factor is the length `var(--eq-rem)` computes to on the page over 16px, which a hidden probe that wide
 * reports (the browser's font size, `<meta name="text-scale">` where it sets the root's, and the Body keyword
 * where the page asks for it), followed by a `ResizeObserver`: it calls once for each change of the root's font
 * size, with no timer. It answers 1 until the page SETTLES, because the server built the page at 1 (it cannot
 * know the browser's answer before the browser asks for the page) and hydration has to build what the server
 * wrote to adopt it. `settleTypeScale` is the boot's, once the page has mounted: from then on the frame answers
 * the browser, and the page renders once more when that answer is not the one it was built with, and again
 * whenever the answer changes, as `settleReducedMotion` does for the motion setting.
 *
 * A LEAF module: `core/`, `dom/` and `shared/` all read it, so it imports nothing.
 */

/** The probe, once made; null where there is no document to hold one. */
let probe: HTMLElement | null = null;
let observer: ResizeObserver | null = null;
/** The browser's answer, as the probe last reported it, in single precision as the C# factor is. */
let browserAnswer = 1;
/** Whether the page settled, after which the frame answers the browser. */
let settled = false;
/** What renders the page again: the boot's, handed when the page settles. */
let renderPage: (() => void) | null = null;

/** The factor every build and every measure of the runtime reads: the browser's text size over 16px. */
export function typeFactor(): number {
  return settled ? browserAnswer : 1;
}

/**
 * The page has mounted: from now on the frame answers the browser. Reads it once, renders the page when its
 * answer is not the one the page was built with, and renders it again whenever the browser reports another.
 * Answers whether it rendered.
 */
export function settleTypeScale(render: () => void): boolean {
  renderPage = render;
  const before = typeFactor();
  if (!settled) {
    settled = true;
    observe();
  }
  if (typeFactor() === before) return false;
  render();
  return true;
}

function observe(): void {
  if (typeof document === 'undefined' || typeof ResizeObserver !== 'function') return;
  probe = document.createElement('div');
  probe.setAttribute('aria-hidden', 'true');
  probe.style.cssText =
    'position:absolute;visibility:hidden;pointer-events:none;overflow:hidden;height:0;width:var(--eq-rem, 1rem)';
  (document.body ?? document.documentElement).appendChild(probe);
  browserAnswer = read();
  observer = new ResizeObserver(changed);
  observer.observe(probe);
}

function read(): number {
  const width = probe?.getBoundingClientRect().width ?? 16;
  return width > 0 ? Math.fround(width / 16) : 1;
}

function changed(): void {
  const answer = read();
  if (answer === browserAnswer) return;
  browserAnswer = answer;
  renderPage?.();
}

/**
 * Forgets the browser's answer and the page, as a fresh load of the runtime starts: the frame answers 1 until a
 * page settles again. A spec's start, which loads one runtime for many pages.
 */
export function forgetTypeScale(): void {
  observer?.disconnect();
  observer = null;
  probe?.remove();
  probe = null;
  browserAnswer = 1;
  settled = false;
  renderPage = null;
}
