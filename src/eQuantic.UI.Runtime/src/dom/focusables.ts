/**
 * What the keyboard's Tab reaches in the document, read ONE way (#1897): the focus manager's driver builds its
 * snapshot of stops from it (`dom/focus-manager.ts`), and the modal layer's focus into a layer and its return read it
 * too (`dom/focus-trap.ts`, until slice 3 folds them). Before, the trap, the table viewport and the sortable each
 * queried the DOM with a selector of their own.
 *
 * A LEAF: the trap is reached from the pass's end (`shared/element-roots.ts`), which the component base imports, so
 * nothing here may reach the runtime's export barrel.
 */

import { adaptiveGateOpen, isAdaptiveGate } from '../shared/style-atomizer';

/**
 * The HTML standard's focusable areas the SDK writes or an escape hatch can hold: a link, a form control, an
 * `iframe` (whose document Tab walks after the frame's place), a `summary`, a media element with its controls, an
 * editable region, and anything with a `tabindex`. A negative `tabindex` takes an element out of Tab's walk, which
 * `sequential` reads, as the browser does.
 */
export const FOCUSABLE =
  'a[href], area[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), ' +
  'select:not([disabled]), textarea:not([disabled]), iframe, summary, audio[controls], video[controls], ' +
  '[contenteditable]:not([contenteditable="false"]), [tabindex]';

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

/** Whether a `tabindex` keeps the element out of Tab's walk (a negative one does). */
function outOfTheWalk(element: Element): boolean {
  const written = element.getAttribute('tabindex');
  if (written === null) return false;
  const index = Number.parseInt(written, 10);
  return !Number.isNaN(index) && index < 0;
}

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

/** Whether `element` is a stop of Tab's walk as the document stands: focusable, in the walk, not left out, on screen. */
export function isStop(element: Element, seen?: Map<Element, boolean>): boolean {
  return element.matches(FOCUSABLE) && !outOfTheWalk(element) && element.closest(LEFT_OUT) === null && onScreen(element, seen);
}

/** The stops under `scope`, in document order, which is the order Tab walks when no `tabindex` is positive. */
export function focusablesUnder(scope: ParentNode, seen: Map<Element, boolean> = new Map()): HTMLElement[] {
  return Array.from(scope.querySelectorAll<HTMLElement>(FOCUSABLE)).filter(
    (element) => !outOfTheWalk(element) && element.closest(LEFT_OUT) === null && onScreen(element, seen),
  );
}

/** Every element the BROWSER's own Tab could land on under `scope`, the ones the walk leaves out included. */
export function browserFocusablesUnder(scope: ParentNode): HTMLElement[] {
  return Array.from(scope.querySelectorAll<HTMLElement>(FOCUSABLE)).filter((element) => !outOfTheWalk(element));
}
