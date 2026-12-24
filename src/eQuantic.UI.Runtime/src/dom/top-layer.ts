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

/** Every other raised element, in the order they were opened, which is the order they are drawn in. One that is out of sight
 * with its anchor keeps its place among them. */
const raised = new Set<HTMLElement>();

/** The dialogs and the toasts a pass has seen in the page, which are under what was raised after them. */
const seen = new WeakSet<HTMLElement>();

/** Whether the layer that holds `element` is on its way out: the page has it no more, and it is drawn for as long as it takes
 * to fade (`reconciler.ts`). */
export const isLeaving = (element: Element): boolean => element.closest('[data-eq-exiting]') !== null;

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
  hide(element);
  // First: until it is shown, a popover is laid out by the stylesheet's rule for this mark alone, and an element that is laid
  // out in no moment of the way keeps its transitions.
  element.setAttribute(RAISED, '');
  element.setAttribute('popover', 'manual');
  element.showPopover();
  for (const field of asking) field.setAttribute('autofocus', '');
}

/** Raises `element` over the page and everything opened before it, once: one that is there keeps its place, and one that comes
 * back goes to the place it had, under what was opened after it. False where the browser has no top layer, and then it stays
 * in the page. */
export function toTopLayer(element: HTMLElement): boolean {
  if (typeof element.showPopover !== 'function') return false;
  if (isInTopLayer(element)) return true;
  raised.add(element);
  const all = [...raised];
  show(element);
  for (const after of all.slice(all.indexOf(element) + 1)) if (isInTopLayer(after)) show(after);
  for (const over of stayingOnTop()) show(over);
  return true;
}

/** The elements that stay over every panel, and are still in the page. */
function stayingOnTop(): Set<HTMLElement> {
  for (const over of topmost) if (!over.isConnected) topmost.delete(over);
  return topmost;
}

/**
 * Raises the dialogs and the toasts a pass opened over the panels that are open already, as Photon's layers and Flutter's
 * overlays go: the last one opened is on top. With no panel open they stay in the page, where the stylesheet has them, and so
 * do those that were there before the panel. One the pass moved in the document, as a layer on its way out is, goes back up.
 */
export function raiseLayers(): void {
  for (const each of raised) if (!each.isConnected) raised.delete(each);
  for (const layer of document.querySelectorAll<HTMLElement>('.eq-overlay')) {
    if (raised.has(layer) || (raised.size > 0 && !seen.has(layer))) toTopLayer(layer);
    seen.add(layer);
  }
}

/** Raises `element`, and keeps it over what is raised after it for as long as it is in the page. */
export function keepOnTop(element: HTMLElement): void {
  if (typeof element.showPopover !== 'function') return;
  stayingOnTop().add(element);
  show(element);
}

/** Puts `element` back in the page for as long as its anchor is out of sight. */
export const stepDown = hide;

/** Puts `element` back in the page. */
export function leaveTopLayer(element: HTMLElement): void {
  raised.delete(element);
  hide(element);
}

function hide(element: HTMLElement): void {
  element.removeAttribute('popover');
  element.removeAttribute(RAISED);
}
