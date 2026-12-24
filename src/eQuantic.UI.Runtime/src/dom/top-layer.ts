/**
 * The browser's top layer, where an open panel is drawn (#2806): over the whole page and outside every box around it, a
 * scroller and a transform included, while the element stays where it is in the document, so its styles, its listeners, its
 * place in the order of Tab and what a reader hears around it are the ones it had. It is what `popover` gives an element,
 * and it is what Flutter's `OverlayPortal` and Photon's layer are: built in place, drawn on top.
 *
 * `manual`, because the SDK already says when a panel closes: the browser's own popover would close on Escape and on a press
 * outside with nothing told to the app.
 */

/** What the stylesheet finds a raised element by, to take back what a browser's own sheet gives a popover. */
const RAISED = 'data-eq-raised';

/** What stays over every panel, whenever one is raised: a carried copy, and the dev loop's error card. */
const topmost = new Set<HTMLElement>();

/** Whether `element` is drawn there now. The browser puts back in the page one a render moves in the document. */
export function isInTopLayer(element: Element): boolean {
  return element.hasAttribute(RAISED) && element.matches(':popover-open');
}

/** Shows `element` over everything the top layer holds. The browser gives a shown popover's `autofocus` field the
 * keyboard, each time it is shown, and the SDK has said who has it already: the attribute is out while it is shown. */
function show(element: HTMLElement): void {
  const asking = [element, ...element.querySelectorAll('[autofocus]')].filter((field) =>
    field.hasAttribute('autofocus'),
  );
  for (const field of asking) field.removeAttribute('autofocus');
  leaveTopLayer(element);
  // First: until it is shown, a popover is laid out by the stylesheet's rule for this mark alone, and an element that is laid
  // out in no moment of the way keeps its transitions.
  element.setAttribute(RAISED, '');
  element.setAttribute('popover', 'manual');
  element.showPopover();
  for (const field of asking) field.setAttribute('autofocus', '');
}

/** Raises `element` over the page and every panel raised before it, once: one that is there keeps its place. False where the
 * browser has no top layer, and then it stays in the page. */
export function toTopLayer(element: HTMLElement): boolean {
  if (typeof element.showPopover !== 'function') return false;
  if (isInTopLayer(element)) return true;
  show(element);
  for (const over of topmost) {
    if (over.isConnected) show(over);
    else topmost.delete(over);
  }
  return true;
}

/** Raises `element`, and keeps it over what is raised after it for as long as it is in the page. */
export function keepOnTop(element: HTMLElement): void {
  if (typeof element.showPopover !== 'function') return;
  topmost.add(element);
  show(element);
}

/** Puts `element` back in the page. */
export function leaveTopLayer(element: HTMLElement): void {
  element.removeAttribute('popover');
  element.removeAttribute(RAISED);
}
