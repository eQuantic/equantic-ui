/**
 * Which pinned headers are SCROLLED: the browser half of `Pinned.ScrolledStyle` (#506).
 *
 * A header is scrolled while the surface it pins to has scrolled past the threshold, and that
 * surface is the one `position: sticky` itself pins to: the nearest ancestor that scrolls, or the
 * page when there is none. Photon answers the same question from the nearest ScrollView, so the
 * same tree frosts its header at the same moment on both targets.
 *
 * The state rides the HEADER, as an attribute the lowering never writes: the reconciler diffs the
 * tree it lowered, so it never takes away what it never wrote, and a re-render keeps the state. It
 * lived on `<html>` as one class for the whole page, which a header inside a scrolling panel could
 * not use: the window does not move when the panel does, and the header never frosted.
 *
 * The same pass publishes how far a COLLAPSING header has collapsed (`--eq-collapse`, #1558), which the
 * boxes inside it blend their `Collapsed` look by: one property write on the header, with nothing built again.
 */

import { COLLAPSE_MARKER, PINNED_MARKER, SCROLLED_MARKER } from './markers';

/** `Pinned.ScrolledThreshold`, in dp: how far a header's surface scrolls before it is scrolled. */
export const SCROLLED_THRESHOLD = 8;

let installed = false;
let pending = false;

/**
 * Listens once per page. In the CAPTURE phase, since a scroll event does not bubble: one listener on
 * the document hears the page and every scrolling element alike, a code editor's and a sheet's among
 * them, so the work is coalesced to one sync per frame however many scroll events the frame brought.
 */
export function installScrolledController(): void {
  if (installed || typeof document === 'undefined') return;
  installed = true;
  document.addEventListener('scroll', onScroll, { capture: true, passive: true });
}

/** For a suite: forget the listener, as a new page would. */
export function resetScrolledController(): void {
  if (typeof document === 'undefined') return;
  installed = false;
  pending = false;
  document.removeEventListener('scroll', onScroll, { capture: true });
}

function onScroll(): void {
  if (pending) return;
  pending = true;
  const sync = (): void => {
    pending = false;
    syncScrolledPinned();
  };
  if (typeof requestAnimationFrame === 'function') requestAnimationFrame(sync);
  else sync();
}

/**
 * After the pass's DOM is written, every header is set from its surface: a header mounted on a page
 * that is already scrolled (a reload that restores the position, a navigation that keeps it) is
 * scrolled from its first frame, without waiting for the next scroll event.
 */
export function scheduleScrolledSync(): void {
  if (!installed) return;
  if (typeof queueMicrotask !== 'function') {
    syncScrolledPinned();
    return;
  }
  queueMicrotask(syncScrolledPinned);
}

/**
 * Sets every pinned header from the surface it pins to: scrolled or not, and, for a header that collapses, how far
 * it has. Writes only when an answer changed.
 *
 * Everything is READ before anything is written, so a frame with many headers measures layout once and never
 * dirties it between two reads.
 */
export function syncScrolledPinned(): void {
  if (typeof document === 'undefined') return;
  const headers = Array.from(document.querySelectorAll<HTMLElement>(`[${PINNED_MARKER}]`));
  const states = headers.map((header) => {
    const surface = surfaceOf(header);
    return { header, scrolled: surface.offset > SCROLLED_THRESHOLD, collapse: collapseOf(header, surface.element) };
  });
  for (const { header, scrolled, collapse } of states) {
    if (header.hasAttribute(SCROLLED_MARKER) !== scrolled) header.toggleAttribute(SCROLLED_MARKER, scrolled);
    // The property is the runtime's alone: the lowering never writes it, so the reconciler, which diffs the tree it
    // lowered, never takes it away and a render of the page keeps it. The runtime takes it away itself once the header
    // collapses nothing, or its boxes would keep a fraction nothing publishes instead of the one around them.
    const current = header.style.getPropertyValue(COLLAPSE_VARIABLE);
    if (collapse === null) {
      if (current !== '') header.style.removeProperty(COLLAPSE_VARIABLE);
    } else if (current !== collapse) header.style.setProperty(COLLAPSE_VARIABLE, collapse);
  }
}

/**
 * The property a collapsing header carries and the boxes inside it inherit: how far it has collapsed, 0 to 1 (C#
 * `StyleSink.CollapseVariable`). Only a COLLAPSING header writes it, so a box inherits its nearest collapsing
 * header's, and a header that collapses nothing, nested in one that does, passes it through (#1558).
 */
export const COLLAPSE_VARIABLE = '--eq-collapse';

/**
 * How far a header that collapses has collapsed, as the text the property carries, or null for a header that
 * collapses nothing: `clamp((Offset - drawnTop) / extent, 0, 1)`, with `drawnTop` where the header is drawn from the
 * start of its surface, and `Offset - extent` the `top` the lowering wrote, so a header at rest (drawn at its
 * Offset) is at 0, a pinned one (drawn at `Offset - extent`) is at 1, and one released past its parent's end stays
 * at 1. Photon computes the same number from the layout it just wrote.
 *
 * Four decimals, as the lowering writes a number: a sub-pixel the eye cannot read would otherwise write a frame.
 */
function collapseOf(header: HTMLElement, surface: HTMLElement | null): string | null {
  const extent = Number(header.getAttribute(COLLAPSE_MARKER));
  if (!(extent > 0)) return null;
  const pinned = parseFloat(getComputedStyle(header).top);
  if (Number.isNaN(pinned)) return null;
  // The scrollport's edge, which `position: sticky` measures its `top` from: inside the border, and the page's is the viewport's.
  const start = surface ? surface.getBoundingClientRect().top + surface.clientTop : 0;
  const drawnTop = header.getBoundingClientRect().top - start;
  const fraction = Math.min(1, Math.max(0, (pinned + extent - drawnTop) / extent));
  return String(Number(fraction.toFixed(4)));
}

/**
 * The surface a header pins to: the nearest ancestor that scrolls on EITHER axis, which is what a ScrollView lowers
 * to (`auto` on the axis it scrolls), or the page when there is none (`element` null). Its `offset` is how far it
 * has scrolled along the axis a header pins on. A horizontal one is a surface too, the one `position: sticky` pins
 * to and Photon's nearest scroll view, and it never scrolls vertically, so a header inside it is never scrolled,
 * whatever the page under it does (found by Copilot on #688). A box that only clips is hidden on both axes, and is
 * not one.
 */
function surfaceOf(header: HTMLElement): { element: HTMLElement | null; offset: number } {
  for (let element = header.parentElement; element; element = element.parentElement) {
    if (element === document.body || element === document.documentElement) break;
    const style = getComputedStyle(element);
    const vertical = scrolls(style.overflowY);
    if (vertical || scrolls(style.overflowX)) return { element, offset: vertical ? element.scrollTop : 0 };
  }
  return { element: null, offset: window.scrollY };
}

const scrolls = (overflow: string): boolean => overflow === 'auto' || overflow === 'scroll';
