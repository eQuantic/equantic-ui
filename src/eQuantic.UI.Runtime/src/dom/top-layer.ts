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
export const RAISED = 'data-eq-raised';

/** What stays over every panel, whenever one is raised: a carried copy, and the dev loop's error card. */
const topmost = new Set<HTMLElement>();

/** A dialog, a toast or an app's own layer (`Overlay`). */
export const LAYER = '.eq-overlay';

/** What is known of an open layer or panel: the scrim that goes up under it, and whether it is drawn over the page. */
interface Opened {
  readonly scrim: HTMLElement | null;
  up: boolean;
}

/** Every open layer and panel, in the order they were opened. A panel that is out of sight with its anchor keeps its place. */
const opened = new Map<HTMLElement, Opened>();

/** What the top layer was given last, from the bottom up. */
let drawn: HTMLElement[] = [];

/** The layers the last pass left in the page, each as it was then. */
const layers = new Map<HTMLElement, string>();

const CLOSED = 'closed';
const isDialog = (layer: Element): boolean => !layer.matches('.eq-overlay-passthrough');

/** What a layer is now: one that stays mounted, to fade both ways, is in the page while it is closed (`lowering/overlay.ts`),
 * and a toast is another one when it announces something else. */
function stateOf(layer: Element): string {
  if (layer.hasAttribute('inert')) return CLOSED;
  return isDialog(layer)
    ? 'dialog'
    : `toast ${layer.querySelector('[aria-live]')?.textContent ?? ''}`;
}

/** Whether a layer keeps the focus in it: an open dialog (`focus-manager.ts`), where the window shows the arm it is in. */
const holdsTheFocus = (layer: HTMLElement): boolean =>
  layer.hasAttribute('data-eq-trap') && layer.offsetWidth > 0;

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

/** Draws an open panel over the page, with `scrim` under it, in its place among what is open (`inOrder`). False where the
 * browser has no top layer, and then it stays in the page. */
export function raisePanel(panel: HTMLElement, scrim: HTMLElement | null): boolean {
  if (typeof panel.showPopover !== 'function') return false;
  const was = opened.get(panel);
  if (was?.up && was.scrim === scrim && [scrim, panel].every((each) => !each || isInTopLayer(each)))
    return true;
  if (was?.scrim && was.scrim !== scrim) hide(was.scrim);
  opened.set(panel, { scrim, up: true });
  arrange();
  return true;
}

/**
 * Every open layer and panel, from the bottom up: what the page holds, and then each dialog with what is in it, in the order
 * of the document, as on Photon and as with no panel open. The later dialog is the one that has the focus and hears Escape
 * first. So a panel is never over a dialog it is not in, whichever was drawn first and whichever a render wrote anew. A toast
 * is with the open dialog it comes after, or with the page. Beside each other, panels and toasts are in the order they opened.
 */
function inOrder(): HTMLElement[] {
  const places = new Map<Element, number>();
  let front = -1;
  document.querySelectorAll<HTMLElement>(LAYER).forEach((layer, at) => {
    places.set(layer, isDialog(layer) ? at : front);
    if (holdsTheFocus(layer)) front = at;
  });
  const placeOf = (each: HTMLElement): number => places.get(each.closest(LAYER)!) ?? -1;
  const isHeld = (each: HTMLElement): number => Number(!each.matches(LAYER) || !isDialog(each));
  return [...opened.keys()].sort((a, b) => placeOf(a) - placeOf(b) || isHeld(a) - isHeld(b));
}

/**
 * Draws what is open in its order, and moves no more than that takes: the top layer takes an element on top alone, so what is
 * in its place from the bottom up is left as it is, and the rest goes up again, one after the other. A layer goes up once
 * something open under it is: with no panel open it stays in the page, where the stylesheet has it.
 */
function arrange(): void {
  letGo();
  const all: HTMLElement[] = [];
  let covers = false;
  for (const each of inOrder()) {
    const is = opened.get(each)!;
    if (each.matches(LAYER)) is.up ||= covers;
    if (is.up) all.push(...(is.scrim ? [is.scrim] : []), each);
    else hide(each);
    covers ||= is.up && layers.get(each) !== CLOSED;
  }
  let kept = 0;
  for (const each of drawn) if (each === all[kept] && isInTopLayer(each)) kept++;
  drawn = all;
  if (kept === all.length) return;
  all.slice(kept).forEach(show);
  stayingOnTop().forEach(show);
}

/** Lets go of what left the page, some of it with no pass, once its fade was over, and of what is no layer any more: a
 * keyless element is written again in place, so what stands after a layer that closed takes its element. */
function letGo(): void {
  for (const layer of layers.keys())
    if (!layer.isConnected || !layer.matches(LAYER)) {
      layers.delete(layer);
      leaveTopLayer(layer);
    }
  for (const each of opened.keys()) if (!each.isConnected) opened.delete(each);
}

/** The elements that stay over every panel, and are still in the page. */
function stayingOnTop(): Set<HTMLElement> {
  for (const over of topmost) if (!over.isConnected) topmost.delete(over);
  return topmost;
}

/**
 * Takes in the layers a pass opened and closed, and draws everything in its order. One that opened is the last one opened,
 * with what it holds, and so is a dialog that took the element of the toast which stood there. One on its way out, which the
 * pass may have moved in the document, is drawn where it was, and so is one that stays mounted as it closes.
 */
export function raiseLayers(): void {
  if (typeof document.body.showPopover !== 'function') return;
  for (const layer of document.querySelectorAll<HTMLElement>(LAYER)) {
    const is = stateOf(layer);
    if (is === layers.get(layer)) continue;
    layers.set(layer, is);
    if (is !== CLOSED) reopen(layer);
    else if (!opened.get(layer)?.up) opened.delete(layer);
  }
  arrange();
}

/** Makes a layer the last one opened, with every panel in it. */
function reopen(layer: HTMLElement): void {
  opened.set(layer, { scrim: null, up: false });
  for (const [each, is] of [...opened])
    if (layer.contains(each)) {
      opened.delete(each);
      opened.set(each, is);
    }
}

/** Whether `element` is in something that stays over every panel, which is a picture or the dev loop's own. */
export const isOverEveryPanel = (element: Element): boolean =>
  [...topmost].some((over) => over.contains(element));

/** Raises `element`, and keeps it over what is raised after it for as long as it is in the page. */
export function keepOnTop(element: HTMLElement): void {
  if (typeof element.showPopover !== 'function') return;
  stayingOnTop().add(element);
  show(element);
}

/** Puts a panel back in the page for as long as its anchor is out of sight. */
export function stepDown(panel: HTMLElement): void {
  const is = opened.get(panel);
  if (is) is.up = false;
  if (is?.scrim) hide(is.scrim);
  hide(panel);
}

/** Puts a panel or a layer back in the page. */
export function leaveTopLayer(element: HTMLElement): void {
  stepDown(element);
  opened.delete(element);
}

/** Puts `element` back in the page, whatever drew it over it. */
export function hide(element: HTMLElement): void {
  element.removeAttribute('popover');
  element.removeAttribute(RAISED);
}
