/**
 * A box that cuts what it holds (`BoxStyle.Clip`) stands at the start of its content, as it does on Photon. A browser
 * scrolls such a box all the same, and nothing a person does scrolls it back (#2681): to show a control the keyboard reaches
 * past its edge, which a person needs for as long as the keyboard is there, and to follow a selection the keyboard takes past
 * it. So a box that does not hold the focus goes back to its start, and one that does goes back when the focus leaves it, or
 * when a render takes the focused control away, which no event says.
 *
 * A browser scrolls to a control the box hides whole, and not to one it shows a part of, so the box is scrolled here to one
 * the keyboard reaches, its ring included.
 */

import { afterWrite } from '../shared/after-write';
import { LAYOUT_BOX } from '../shared/layout-box';
import { cutEdgeOf, scaleOf } from './box-edges';

/** The boxes that cut and that the browser scrolled for what holds the focus in them. */
const scrolled = new Set<Element>();

/** Puts back every one of them that does not hold `focused`. */
function putBack(focused: Element | null): void {
  for (const box of scrolled) {
    if (box.contains(focused)) continue;
    scrolled.delete(box);
    box.scrollTo(0, 0);
  }
}

/** An app's own element that hides its overflow keeps its scroll. */
const cuts = (box: Element) =>
  box.classList.contains(LAYOUT_BOX) && getComputedStyle(box).overflowX === 'hidden';

/** What the keyboard's ring takes around a control (`--eq-ring`, `ThemeStylesheet`). */
const RING = 4;

/** How far what stands from `start` to `end` is from showing between `low` and `high`: nothing where all of it does. Where it
 * is larger than that room its own start shows, which is its `end` in a page read from the right. */
function hidden(start: number, end: number, low: number, high: number, fromEnd = false): number {
  if (start >= low && end <= high) return 0;
  const larger = end - start > high - low;
  return (larger ? fromEnd : start >= low) ? end - high : start - low;
}

function show(box: HTMLElement, control: Element): void {
  const style = getComputedStyle(box);
  const edge = cutEdgeOf(box, style);
  const rect = control.getBoundingClientRect();
  // One that lays out nothing has nothing to show.
  if (rect.width === 0 && rect.height === 0) return;
  const scale = scaleOf(box, box.getBoundingClientRect());
  const ring = RING * scale;
  const rightToLeft = style.direction === 'rtl';
  const across = hidden(rect.left - ring, rect.right + ring, edge.left, edge.right, rightToLeft);
  const down = hidden(rect.top - ring, rect.bottom + ring, edge.top, edge.bottom);
  if (across === 0 && down === 0) return;
  scrolled.add(box);
  box.scrollLeft += across / scale;
  box.scrollTop += down / scale;
}

function onFocusIn(event: FocusEvent): void {
  const control = event.target;
  if (!(control instanceof Element) || !control.matches(':focus-visible')) return;
  for (let box = control.parentElement; box; box = box.parentElement) {
    // A panel leaves the boxes around it (`anchor-inset.ts`), and so does a dialog's layer.
    if (box.matches('.eq-anchor-panel') || getComputedStyle(box).position === 'fixed') return;
    if (cuts(box)) show(box, control);
  }
}

function onScroll(event: Event): void {
  const box = event.target;
  if (!(box instanceof Element) || !cuts(box)) return;
  scrolled.add(box);
  putBack(document.activeElement);
}

function onFocusOut(event: FocusEvent): void {
  // A window that loses the keyboard keeps its focused element, and the box what it shows of it.
  putBack((event.relatedTarget as Element | null) ?? document.activeElement);
}

function commitCutBoxes(): void {
  putBack(document.activeElement);
}

let installed = false;

/** Called from the commit path: the boxes a render took the focus out of are put back once it is written, and the page-wide
 * listeners are installed once. */
export function scheduleCutBoxReturn(): void {
  if (typeof document === 'undefined') return;
  afterWrite(commitCutBoxes);
  if (installed) return;
  installed = true;
  // A page the server wrote may have been scrolled before this listened, and what the focus was in may have lost it since.
  for (const box of document.getElementsByClassName(LAYOUT_BOX))
    if ((box.scrollLeft !== 0 || box.scrollTop !== 0) && cuts(box)) scrolled.add(box);
  document.addEventListener('scroll', onScroll, true);
  document.addEventListener('focusin', onFocusIn, true);
  document.addEventListener('focusout', onFocusOut, true);
}
