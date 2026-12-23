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

/** Shows `element` over everything the top layer holds. The browser gives a shown popover's `autofocus` field the
 * keyboard, each time it is shown, and the SDK has said who has it already: the attribute is out while it is shown. */
function show(element: HTMLElement): void {
  const asking = [element, ...element.querySelectorAll('[autofocus]')].filter((field) => field.hasAttribute('autofocus'));
  for (const field of asking) field.removeAttribute('autofocus');
  leaveTopLayer(element);
  element.setAttribute(RAISED, '');
  element.setAttribute('popover', 'manual');
  element.showPopover();
  for (const field of asking) field.setAttribute('autofocus', '');
}

/** Raises `element` over the page and every panel raised before it. False where the browser has no top layer: it stays in
 * the page. */
export function toTopLayer(element: HTMLElement): boolean {
  if (typeof element.showPopover !== 'function') return false;
  show(element);
  for (const over of topmost) {
    if (over.isConnected) show(over);
    else topmost.delete(over);
  }
  return true;
}

/** Raises `element`, and keeps it over what is raised after it for as long as it is in the page. */
export function keepOnTop(element: HTMLElement): void {
  topmost.add(element);
  toTopLayer(element);
}

/** Puts `element` back in the page. */
export function leaveTopLayer(element: HTMLElement): void {
  element.removeAttribute('popover');
  element.removeAttribute(RAISED);
}
