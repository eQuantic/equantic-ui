/**
 * A box that cuts what it holds (`BoxStyle.Clip`) stands at the start of its content, as it does on Photon. A browser
 * scrolls such a box all the same, and nothing a person does scrolls it back (#2681): to show a control the keyboard reaches
 * past its edge, which a person needs for as long as the keyboard is there, and to follow a selection the keyboard takes past
 * it. So a box that does not hold the focus goes back to its start, and one that does goes back when the focus leaves it, or
 * when a render takes the focused control away, which no event says.
 */

import { afterWrite } from '../shared/after-write';

/** The class a layout box carries (`LAYOUT_BOX`): an app's own element that hides its overflow keeps its scroll. */
const LAYOUT_BOX = 'eq-box';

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

const cuts = (box: Element) =>
  box.classList.contains(LAYOUT_BOX) && getComputedStyle(box).overflowX === 'hidden';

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
  document.addEventListener('focusout', onFocusOut, true);
}
