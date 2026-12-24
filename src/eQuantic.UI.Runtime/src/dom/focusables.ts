/**
 * What the keyboard's Tab reaches in the document, read ONE way (#1897): the focus manager's driver builds its
 * snapshot of stops from it (`dom/focus-manager.ts`). Before, the modal layers, the table viewport and the sortable
 * each queried the DOM with a selector of their own.
 *
 * A LEAF: nothing here may reach the runtime's export barrel.
 */

import { adaptiveGateOpen, atomizeEntries, isAdaptiveGate } from '../shared/style-atomizer';
import { CONTROLS, reachOf, type Reach } from '../shared/tab-stops';

/**
 * What MAY take the keyboard, by the HTML standard's focusable areas the SDK writes or an escape hatch can hold: a link,
 * a form control, an `iframe` (whose document Tab walks after the frame's place), a `summary`, a media element with its
 * controls, an editable region, and anything with a `tabindex`. Whether one does is `reach`'s to say, which reads the
 * attributes a selector can't: a `tabindex` that holds no value, a control its fieldset disables.
 */
const CANDIDATES =
  'a[href], area[href], button, input, select, textarea, iframe, summary, audio[controls], video[controls], ' +
  '[contenteditable], [tabindex]';

/** Whether a fieldset around `element` disables the controls in it: any disabled one whose first legend it is not in. */
function inDisabledFieldset(element: Element): boolean {
  let fieldset = element.closest('fieldset[disabled]');
  while (fieldset) {
    const legend = Array.from(fieldset.children).find((child) => child.localName === 'legend');
    if (!legend?.contains(element)) return true;
    fieldset = fieldset.parentElement?.closest('fieldset[disabled]') ?? null;
  }
  return false;
}

/** What the keyboard makes of `element` as the document stands. */
function reach(element: Element): Reach {
  const tag = element.localName;
  return reachOf(tag, (name) => element.getAttribute(name), CONTROLS.includes(tag) && inDisabledFieldset(element));
}

/**
 * A subtree left out of the walk by attribute: hidden, inert, or leaving with its exit animation. Deliberately NOT a
 * geometry test: `offsetParent`/`getClientRects` would force a layout flush on every Tab, and they answer "no" for
 * everything outside a real browser.
 *
 * `aria-hidden` is NOT one of them, because the browser's own Tab walks into it (measured in Chromium, #1897: a code
 * surface draws its lines, and the buttons that unfold its unchanged runs, under `aria-hidden`, since its text is the
 * door's): hiding a subtree from a reader leaves its controls where Tab reaches them, so the walk keeps them too.
 */
const LEFT_OUT = '[hidden], [inert], [data-eq-exiting]';

/**
 * Whether every adaptive arm around `element` is on screen NOW. The web mounts every arm of an adaptive node and its
 * CSS shows one, so a control in an arm the window has just hidden is still in the document: asked when the Tab or the
 * focus arrives, never when the pass ran, as the shortcut dispatcher asks the gates around a binding when its key
 * comes (#363), and from the gates' own media conditions, never the layout (#1185, #1833). `seen` memoizes the
 * answer of each ancestor for one snapshot.
 */
export function onScreen(element: Element, seen?: Map<Element, boolean>): boolean {
  const at = element.parentElement;
  if (!at) return true;
  const known = seen?.get(at);
  if (known !== undefined) return known;
  let open = true;
  for (const name of Array.from(at.classList)) {
    if (isAdaptiveGate(name) && !adaptiveGateOpen(name)) {
      open = false;
      break;
    }
  }
  const answer = open && onScreen(at, seen);
  seen?.set(at, answer);
  return answer;
}

/** Whether `element`, one the selector of candidates matched, is a stop of Tab's walk as the document stands:
 * in the walk, not left out, on screen. */
function isStop(element: Element, seen: Map<Element, boolean>): boolean {
  return reach(element) === 'tab' && element.closest(LEFT_OUT) === null && onScreen(element, seen);
}

/** The stops under `scope`, in document order, which is the order Tab walks when no `tabindex` is positive. */
export function focusablesUnder(scope: ParentNode, seen: Map<Element, boolean> = new Map()): HTMLElement[] {
  return Array.from(scope.querySelectorAll<HTMLElement>(CANDIDATES)).filter((element) => isStop(element, seen));
}

/**
 * Whether `element`, which had the focus once, may take it again as the document stands, Tab reaching it or not: a cell of
 * a roving grid opens a dialog and gets the focus back from it (#1899). One that left, is disabled, hidden, inert, leaving
 * or in an arm the window hides may not. An element whose attributes say nothing of the keyboard may: Chromium and
 * Firefox focus a scroller by themselves, and a custom element that delegates its focus to its shadow root. The browser
 * has the last word: one it refuses is no stop (`commitFocusNodes`).
 */
export function mayTakeFocusBack(element: Element, seen: Map<Element, boolean> = new Map()): boolean {
  const disabled = CONTROLS.includes(element.localName) && reach(element) === 'none';
  return element.isConnected && !disabled && element.closest(LEFT_OUT) === null && onScreen(element, seen);
}

/** Every element the BROWSER's own Tab could land on under `scope`, the ones the walk leaves out included. */
export function browserFocusablesUnder(scope: ParentNode): HTMLElement[] {
  return Array.from(scope.querySelectorAll<HTMLElement>(CANDIDATES)).filter((element) => reach(element) === 'tab');
}

/** The overflow that makes a box a scroller a person scrolls. */
const SCROLLS = ['auto', 'scroll'];

/** The atomic classes a lowering writes for a box that scrolls on an axis (a `ScrollView`): the markup names its
 * scrollers by class, so finding them reads no style. Each declaration's class is the one the registry names it by,
 * which is not always the hash of its text: a class belongs to one declaration, and a name another one took is the
 * next of its probe sequence (#1947). */
function scrollingClasses(axis: 'overflow-x' | 'overflow-y'): string {
  return [axis, 'overflow']
    .flatMap((name) => SCROLLS.map((value) => `.${atomizeEntries({ [name]: value }).class}`))
    .join(', ');
}

/**
 * The scrollers the browser's own Tab stops at: a box that scrolls and holds nothing focusable is a stop of Chromium's
 * walk (its keyboard-focusable scrollers), so the keyboard can scroll it. Measured on the dashboard (#1897): `/rows`'s
 * list, `/i18n`'s strip and the content of five screens with no control of their own were stops the browser walked
 * and the driver did not.
 *
 * A box is a candidate only when its markup says it may scroll: the atomic class of a scrolling overflow, which the
 * lowering writes for a `ScrollView`, or an overflow in its inline style, which is how an escape hatch writes one. That
 * reads no style at all, and only a candidate's scroll sizes are read, to know whether it has anything to scroll; a
 * scroller an app's own stylesheet makes is not seen. Asked only when a Tab arrives, never for a report or a write.
 */
export function scrollersUnder(scope: ParentNode, seen: Map<Element, boolean> = new Map()): HTMLElement[] {
  const found: HTMLElement[] = [];
  const scrollsAcross = scrollingClasses('overflow-x');
  const scrollsDown = scrollingClasses('overflow-y');
  // A box that may scroll: one the lowering wrote as a scroller, or an escape hatch's with its overflow inline.
  const mayScroll = `${scrollsAcross}, ${scrollsDown}, [style*="overflow"]`;
  for (const element of Array.from(scope.querySelectorAll<HTMLElement>(mayScroll))) {
    if (reach(element) !== 'none') continue;
    // Anything focusable inside, a roving cell's `tabindex="-1"` included, takes the keyboard instead; what the browser
    // does not count (hidden, inert, leaving, in an arm the window hides) leaves the scroller a stop.
    const counted = Array.from(element.querySelectorAll(CANDIDATES)).some(
      (inner) => reach(inner) !== 'none' && inner.closest(LEFT_OUT) === null && onScreen(inner, seen),
    );
    if (counted) continue;
    if (element.closest(LEFT_OUT) !== null || !onScreen(element, seen)) continue;
    const inline = element.style;
    const across =
      (element.matches(scrollsAcross) || SCROLLS.includes(inline.overflowX)) && element.scrollWidth > element.clientWidth;
    const down =
      (element.matches(scrollsDown) || SCROLLS.includes(inline.overflowY)) && element.scrollHeight > element.clientHeight;
    if (across || down) found.push(element);
  }
  return found;
}
