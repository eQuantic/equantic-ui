/**
 * What the keyboard's Tab reaches in the document, read ONE way (#1897): the focus manager's driver builds its
 * snapshot of stops from it (`dom/focus-manager.ts`). Before, the modal layers, the table viewport and the sortable
 * each queried the DOM with a selector of their own.
 *
 * A LEAF: nothing here may reach the runtime's export barrel.
 */

import { adaptiveGateOpen, adaptiveGatesIn, atomizeEntries } from '../shared/style-atomizer';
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
 * What one read of the document learned of its adaptive arms: whether each gate is open, asked of the window once, and
 * from it the answer of each list of classes and of each element something stands in. It holds while the document's
 * classes and tree do and the window answers every gate as it did (`hold`).
 */
export class Arms {
  private readonly gates = new Map<string, boolean>();
  private readonly lists = new Map<string, boolean>();
  private readonly elements = new Map<Element, boolean>();

  /** Whether the window still opens and closes the arms it did: it may have been resized with nothing written. */
  hold(): boolean {
    for (const [gate, open] of this.gates) if (adaptiveGateOpen(gate) !== open) return false;
    return true;
  }

  /** Whether `at` and everything around it is in an arm the window shows. */
  show(at: Element): boolean {
    const known = this.elements.get(at);
    if (known !== undefined) return known;
    const answer = this.open(at.getAttribute('class') ?? '') && (at.parentElement === null || this.show(at.parentElement));
    this.elements.set(at, answer);
    return answer;
  }

  /** Whether no gate among `classes` is closed. A page writes few lists many times over, so each is read once. */
  private open(classes: string): boolean {
    let answer = this.lists.get(classes);
    if (answer === undefined) {
      answer = adaptiveGatesIn(classes).every((gate) => {
        const open = this.gates.get(gate) ?? adaptiveGateOpen(gate);
        this.gates.set(gate, open);
        return open;
      });
      this.lists.set(classes, answer);
    }
    return answer;
  }
}

/**
 * Whether every adaptive arm around `element` is on screen NOW. The web mounts every arm of an adaptive node and its
 * CSS shows one, so a control in an arm the window has just hidden is still in the document: asked when the Tab or the
 * focus arrives, never when the pass ran, as the shortcut dispatcher asks the gates around a binding when its key
 * comes (#363), and from the gates' own media conditions, never the layout (#1185, #1833).
 */
export function onScreen(element: Element, arms: Arms = new Arms()): boolean {
  return element.parentElement === null || arms.show(element.parentElement);
}

/**
 * The attributes what this module reads of an element is written in: what `reachOf` asks for, what leaves a subtree out,
 * and the class list, for its gates.
 */
export const READ_FROM = [
  'class', 'contenteditable', 'controls', 'data-eq-exiting', 'disabled', 'hidden', 'href', 'inert', 'tabindex', 'type',
];

/**
 * Whether a change the browser recorded may make a stop, end one, or move one in the walk: an element came or went, or an
 * attribute a stop is read from was written, a class only when it names a gate. A text that changes moves nothing.
 */
export function movesAStop(record: MutationRecord): boolean {
  if (record.type === 'childList') {
    return [record.addedNodes, record.removedNodes].some((nodes) =>
      Array.from(nodes).some((node) => node.nodeType === Node.ELEMENT_NODE));
  }
  if (record.attributeName !== 'class') return true;
  const now = (record.target as Element).getAttribute('class');
  return [record.oldValue, now].some((classes) => adaptiveGatesIn(classes ?? '').length > 0);
}

/** Whether `element`, one the selector of candidates matched, is a stop of Tab's walk as the document stands:
 * in the walk, not left out, on screen. */
function isStop(element: Element, arms: Arms): boolean {
  return reach(element) === 'tab' && element.closest(LEFT_OUT) === null && onScreen(element, arms);
}

/** The stops under `scope`, in document order, which is the order Tab walks when no `tabindex` is positive. */
export function focusablesUnder(scope: ParentNode, arms: Arms = new Arms()): HTMLElement[] {
  return Array.from(scope.querySelectorAll<HTMLElement>(CANDIDATES)).filter((element) => isStop(element, arms));
}

/**
 * Whether `element`, which had the focus once, may take it again as the document stands, Tab reaching it or not: a cell of
 * a roving grid opens a dialog and gets the focus back from it (#1899). One that left, is disabled, hidden, inert, leaving
 * or in an arm the window hides may not. An element whose attributes say nothing of the keyboard may: Chromium and
 * Firefox focus a scroller by themselves, and a custom element that delegates its focus to its shadow root. The browser
 * has the last word: one it refuses is no stop (`commitFocusNodes`).
 */
export function mayTakeFocusBack(element: Element, arms: Arms = new Arms()): boolean {
  const disabled = CONTROLS.includes(element.localName) && reach(element) === 'none';
  return element.isConnected && !disabled && element.closest(LEFT_OUT) === null && onScreen(element, arms);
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
 * The scrollers the browser's own Tab stops at, so the keyboard can scroll them, by each engine's own rule (measured in
 * Chromium 145 and Firefox 146, #1897, #2823):
 *
 * - CHROMIUM stops at a box that holds more than it shows on an axis it scrolls, and nothing Tab stops at: no control,
 *   and no such box either. A control Tab passes by (`tabindex="-1"`) leaves the box a stop, and so does one the browser
 *   does not count: hidden, inert, leaving, in an arm the window hides. Another engine is taken to do the same.
 * - FIREFOX stops at every box that scrolls on an axis and holds more than it shows on any, whatever it holds.
 *
 * Neither stops at one that says `tabindex="-1"` itself.
 *
 * A box is a candidate only when its markup says it may scroll: the atomic class of a scrolling overflow, which the
 * lowering writes for a `ScrollView`, or an overflow in its inline style, which is how an escape hatch writes one. That
 * reads no style at all, and only a candidate's scroll sizes are read, to know whether it has anything to scroll; a
 * scroller an app's own stylesheet makes is not seen. Asked only when a Tab arrives, never for a report or a write. The
 * answer is in no order: the snapshot puts each box in its place.
 */
export function scrollersUnder(scope: ParentNode, arms: Arms = new Arms()): HTMLElement[] {
  const firefox = isFirefox();
  const found: HTMLElement[] = [];
  const scrollsAcross = scrollingClasses('overflow-x');
  const scrollsDown = scrollingClasses('overflow-y');
  // A box that may scroll: one the lowering wrote as a scroller, or an escape hatch's with its overflow inline.
  const mayScroll = `${scrollsAcross}, ${scrollsDown}, [style*="overflow"]`;
  // From the last to the first, so a box is read after the ones it holds.
  for (const element of Array.from(scope.querySelectorAll<HTMLElement>(mayScroll)).reverse()) {
    if (reach(element) !== 'none') continue;
    if (!firefox && holdsAStop(element, found, arms)) continue;
    if (element.closest(LEFT_OUT) !== null || !onScreen(element, arms)) continue;
    const inline = element.style;
    const across = element.matches(scrollsAcross) || SCROLLS.includes(inline.overflowX);
    const down = element.matches(scrollsDown) || SCROLLS.includes(inline.overflowY);
    if (!across && !down) continue;
    const wider = element.scrollWidth > element.clientWidth;
    const taller = element.scrollHeight > element.clientHeight;
    if (firefox ? wider || taller : (across && wider) || (down && taller)) found.push(element);
  }
  return found;
}

/** Whether Tab stops inside `box`: at a control, or at one of the `scrollers` found so far. */
function holdsAStop(box: Element, scrollers: Element[], arms: Arms): boolean {
  return (
    scrollers.some((scroller) => box.contains(scroller)) ||
    Array.from(box.querySelectorAll(CANDIDATES)).some((inner) => isStop(inner, arms))
  );
}

/**
 * Whether the page runs in Firefox, told by a member of its window no other engine has. No script can ask a browser
 * where its Tab would stop, so the rule is chosen by the engine: `focus.spec.ts` walks every screen in both, and fails
 * the day either changes its rule or Firefox drops the member.
 */
function isFirefox(): boolean {
  return typeof window !== 'undefined' && 'mozInnerScreenX' in window;
}
