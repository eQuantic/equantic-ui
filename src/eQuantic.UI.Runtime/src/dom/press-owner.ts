/**
 * Whose press a click is (#2747): the innermost control's under it. A click bubbles from where it lands through every
 * element around it, so a "Pin" button in a row that opens a file pressed the row as well, and the link of a card was
 * followed and the card pressed. The gesture arena of Flutter gives a tap to one recognizer, and Photon gives a press to
 * the innermost region: here the first control the click reaches takes it, and the ones around it leave it alone.
 *
 * A control that takes no press, disabled or with nothing to run, hears no click, and leaves it to what is around it. A
 * pressable that lent itself to the one control it holds is that control (#2319): both presses run, the control's first.
 * So is one whose content is one link: its press runs and the link is followed, which is how a menu closes with its link.
 */

/** What the lowering writes on what a click presses: an enabled pressable and an input shape of a drawing. */
const PRESSED = '.eq-pressable,.eq-shape';
/** What keeps a press and is neither a pressable nor a link: a field, a surface of code or of cells, and what stands over
 * the page from inside the control's element, an anchored panel or an overlay. */
const KEEPS =
  'input,textarea,select,[contenteditable="true"],[contenteditable=""],[data-eq-code],[data-eq-sheet],.eq-anchor-panel,.eq-overlay';
const LINK = 'a[href]';
/** Whatever takes a press from the control around it, which then neither runs nor looks pressed: the rule of the pressed
 * look names the same ones (`stateSelector`, C# `StyleSink.TakesThePress`). */
export const TAKES_THE_PRESS = `${PRESSED},${LINK},${KEEPS}`;
/** The fields whose click a browser answers by itself, ticking a box or opening a chooser, which its default does: only a
 * page's own HTML has one that shows. It then follows no link around, but for Firefox around a chooser's. */
const ACTS_ITSELF = 'input:is([type="checkbox"], [type="radio"], [type="file"], [type="color"])';

/** The controls each click presses, found as it reaches the first of them, before any of their presses redraws the page: the
 * innermost one, and the pressables that lent themselves to it. */
const pressed = new WeakMap<Event, Set<Element>>();

/**
 * Whether the click the element of a listener hears is a press of that element, which then has taken it. An element that is
 * no control, an escape hatch's with a click of its own, hears every click as the DOM sends it.
 */
export function takesThePress(event: Event): boolean {
  const control = event.currentTarget as Element;
  if (!control.matches(PRESSED)) return true;
  const controls = pressed.get(event);
  if (controls) return controls.has(control);

  const target = event.target as Element;
  const taker = target.closest(`${LINK},${KEEPS}`);
  if (taker && taker !== control && control.contains(taker) && taker !== theLinkIn(control)) return false;
  pressed.set(event, withThoseLentTo(control));
  // The link the control stands in is around it: the browser follows it by default, and so does the router.
  if (target.closest(LINK)?.contains(control)) event.preventDefault();
  return true;
}

/** A control and the pressables that are one with it, one around another: those that lent themselves to it, the nearest
 * control inside them, whether it has something to run or not, and those whose whole content is the same link. */
function withThoseLentTo(control: Element): Set<Element> {
  const controls = new Set([control]);
  const link = theLinkIn(control);
  for (let at = around(control); at && (isLent(at) || (link && theLinkIn(at) === link)); at = around(at)) controls.add(at);
  return controls;
}

/** One that lent itself is a `span` with no role. One that holds a control beside other content says it is a button, and a
 * `<button>` held none when it was drawn: a component inside it drew the control later, by itself. */
function isLent(pressable: Element): boolean {
  return pressable.localName === 'span' && !pressable.hasAttribute('role');
}

function around(control: Element): Element | null | undefined {
  return control.parentElement?.closest(PRESSED);
}

/** The `Link` that is all `control` holds, through whatever holds nothing else, or null. A tooltip's words or a menu hang
 * from what they are anchored to, the first child of their host, and are no part of what the control holds. */
export function theLinkIn(control: Element): Element | null {
  let at: Element | null = control;
  while (at && (at.childNodes.length === 1 || at.matches('.eq-anchorhost'))) {
    at = at.firstElementChild;
    if (at?.matches('.eq-link[href]')) return at;
  }
  return null;
}

/** Clicks an element as the browser does for a key on a `<button>` or a link: it counts none, bubbles, and says whether Shift
 * was held, which opens a link in a window of its own. */
export function clickOn(element: Element, { shiftKey }: { shiftKey: boolean }): void {
  element.dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true, composed: true, view: window, shiftKey }));
}

/** The link the browser follows for a click on `target`, or null where none is around it or a field in it acts by itself. */
export function linkAt(target: Element | null): HTMLAnchorElement | null {
  const nearest = target?.closest?.(`${LINK}, ${ACTS_ITSELF}`);
  return nearest?.matches(LINK) ? (nearest as HTMLAnchorElement) : null;
}

let installed = false;

/** Listens, once, from the first `Link` that is lowered, for the clicks on what a link holds. */
export function installLinkGuard(): void {
  if (installed || typeof window === 'undefined') return;
  installed = true;
  window.addEventListener('click', keepsFromTheLink, true);
  // The middle button's click, which opens the link in a tab.
  window.addEventListener('auxclick', keepsFromTheLink, true);
}

/**
 * The browser and the router follow a link whatever of it was clicked, and a click on a field, a surface or a panel the link
 * holds is no press of it. It is asked before either, at the click, since what a link holds changes with no drawing of the
 * link. A field that acts by itself keeps that default.
 */
function keepsFromTheLink(event: MouseEvent): void {
  if (!(event.target instanceof Element)) return;
  const taker = event.target.closest(`${LINK},${KEEPS}`);
  if (taker?.matches(KEEPS) && !taker.matches(ACTS_ITSELF) && taker.closest(LINK)?.matches('.eq-link')) event.preventDefault();
}

/** The control a pointer that lands on `target` presses, a pressable's element, a shape's or a link's, or null: a field, a
 * surface or a panel that stands in one keeps the press from it. */
export function pressedAt(target: Element | null): Element | null {
  const nearest = target?.closest(TAKES_THE_PRESS);
  return nearest && !nearest.matches(KEEPS) ? nearest : null;
}
