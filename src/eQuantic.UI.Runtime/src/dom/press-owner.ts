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
const PRESSED = '.eq-pressable, .eq-shape';
/** What takes a press and is no pressable: a link, a field, a surface of code or of cells, and what stands over the page
 * from inside the control's element, an anchored panel or an overlay. */
const TAKES =
  'a[href], input, textarea, select, [contenteditable="true"], [contenteditable=""], [data-eq-code], [data-eq-sheet], .eq-anchor-panel, .eq-overlay';

/** The control each click pressed last, which is the innermost one but for the pressables that lent themselves to it. */
const pressed = new WeakMap<Event, Element>();

/**
 * Whether the click the element of a listener hears is a press of that element, which then has taken it. An element that is
 * no control, an escape hatch's with a click of its own, hears every click as the DOM sends it.
 */
export function takesThePress(event: Event): boolean {
  const control = event.currentTarget as Element;
  if (!control.matches(PRESSED)) return true;
  const inner = pressed.get(event);
  if (inner) {
    // One that lent itself took no role, and the control it is lent to is the nearest one inside it.
    if (control.localName !== 'span' || control.hasAttribute('role') || inner.parentElement?.closest(PRESSED) !== control) return false;
  } else {
    const taker = (event.target as Element).closest(TAKES);
    if (taker && taker !== control && control.contains(taker) && !isTheLinkOf(taker, control)) return false;
  }
  pressed.set(event, control);
  // The link the control stands in is around it: the browser follows it by default, and so does the router.
  if (control.closest('a[href]')) event.preventDefault();
  return true;
}

/** Whether `taker` is a `Link` and all that `control` holds, through the boxes that hold only it. */
function isTheLinkOf(taker: Element, control: Element): boolean {
  if (!taker.classList.contains('eq-link')) return false;
  for (let at = taker; at !== control; at = at.parentElement!) if (at.parentElement!.childNodes.length > 1) return false;
  return true;
}
