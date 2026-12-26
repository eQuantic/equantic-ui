/**
 * A box that cuts what it holds (`BoxStyle.Clip`) stands at the start of its content, as it does on Photon. A browser
 * scrolls such a box all the same, and nothing a person does scrolls it back (#2681): to show a control the keyboard reaches
 * past its edge, which a person needs for as long as the keyboard is there, and to follow a selection the keyboard takes past
 * it. So a box that does not hold the focus goes back to its start, and one that does goes back when the focus leaves it, or
 * when a render takes the focused control away, which no event says.
 *
 * A browser scrolls to a control the box hides whole, and not to one it shows a part of, so the box is scrolled here to one
 * the keyboard reaches, with the room its ring takes. No box scrolls past what it holds, so a ring is cut on the side where
 * the control is the last of it.
 */

import { afterWrite } from '../shared/after-write';
import { LAYOUT_BOX } from '../shared/layout-box';
import { atomizeEntries } from '../shared/style-atomizer';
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

/** A layout box that cuts, by the class its lowering writes, so finding one reads no style. An app's own element that hides
 * its overflow keeps its scroll. The class is asked of the registry each time: the hash of a declaration only proposes its
 * name, which is the next one where the page's sheet already holds that for another (#1947), and the page writes its sheet
 * after this module can load. */
const cuts = (): string => `.${LAYOUT_BOX}.${atomizeEntries({ overflow: 'hidden' }).class}`;

/** Whether `box`, one the class says cuts, does. The box of an open panel that is taller than its room scrolls it, whatever
 * its class says (`anchor-panels.ts`), and a person reads it where they left it. */
const hides = (box: Element): boolean => getComputedStyle(box).overflowY !== 'auto';

/** What the keyboard's ring takes around a control (`--eq-ring`, `ThemeStylesheet`). */
const RING = 4;

/** How far a control that stands from `start` to `end` is from showing between `low` and `high`, its ring around it: nothing
 * where all of it does. A room that holds the control and not its whole ring has the control in its middle, and one the
 * control is larger than shows the control's own start, which is its `end` in a page read from the right. */
function hidden(
  start: number,
  end: number,
  low: number,
  high: number,
  ring: number,
  fromEnd = false,
): number {
  const spare = high - low - (end - start);
  const around = spare < 0 ? ring : Math.min(ring, spare / 2);
  const [first, last] = [start - around, end + around];
  if (first >= low && last <= high) return 0;
  return (spare < 0 ? fromEnd : first >= low) ? last - high : first - low;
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
  const across = hidden(rect.left, rect.right, edge.left, edge.right, ring, rightToLeft);
  const down = hidden(rect.top, rect.bottom, edge.top, edge.bottom, ring);
  if (across === 0 && down === 0) return;
  scrolled.add(box);
  box.scrollLeft += across / scale;
  box.scrollTop += down / scale;
}

function onFocusIn(event: FocusEvent): void {
  const control = event.target;
  if (!(control instanceof Element)) return;
  const cut = cuts();
  if (!control.parentElement?.closest(cut) || !control.matches(':focus-visible')) return;
  for (let box: HTMLElement | null = control.parentElement; box; box = box.parentElement) {
    // A panel leaves the boxes around it (`anchor-panels.ts`), and so does a dialog's layer.
    if (box.matches('.eq-anchor-panel') || getComputedStyle(box).position === 'fixed') return;
    if (box.matches(cut) && hides(box)) show(box, control);
  }
}

function onScroll(event: Event): void {
  const box = event.target;
  if (!(box instanceof Element) || !box.matches(cuts()) || !hides(box)) return;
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
  for (const box of document.querySelectorAll(cuts()))
    if (box.scrollLeft !== 0 || box.scrollTop !== 0) scrolled.add(box);
  document.addEventListener('scroll', onScroll, true);
  document.addEventListener('focusin', onFocusIn, true);
  document.addEventListener('focusout', onFocusOut, true);
}
