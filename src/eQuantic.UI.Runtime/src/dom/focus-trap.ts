/**
 * §10 — focus management for modal overlay layers (Dialog · BottomSheet · Drawer).
 *
 * The contract: `role=dialog` + `aria-modal` (emitted by both realizers), **Tab cycles inside**,
 * nothing behind is reachable, **initial focus** lands inside when the layer opens, and closing
 * **restores focus to the invoker — always, on every close path**. When the invoker is gone (the row
 * a dialog deleted is what opened it), the focus goes to the control that now stands at its place
 * among the controls Tab reaches, as WAI-ARIA's dialog pattern asks for a logical element (#1811).
 *
 * Traps are discovered from the DOM (`[data-eq-trap]`) after every reconciler pass, not declared
 * with a path: the marker attribute is byte-identical in the SSR and client lowerings, so
 * hydration compares equal and no path plumbing has to agree across the two producers. Identity
 * is the ELEMENT — a layer that survives a pass keeps its trap and its recorded invoker; a layer
 * that stops being marked (closed, unmounted, or reparented for its exit animation) is a close.
 *
 * The layer's Tab walk is not this module's (#1897): a modal, open layer is a closed-loop scope of the one focus
 * walk, which the focus manager's driver runs (`dom/focus-manager.ts`), and the controls it counts are read the one
 * way the driver reads them (`dom/focusables.ts`). What stays here until slice 3 folds it into the scope (#1899) is
 * the focus into a layer, the return, and a capture-phase `focusin` guard that pulls focus back when it escapes by
 * any route Tab does not take — a click on the page behind, a return from browser chrome, a programmatic focus.
 */

import { cancelAfterWrite } from '../shared/after-write';
import { focusablesUnder, onScreen } from './focusables';
import { installFocusDriver } from './focus-commit';

/** The layers trapped as of the last committed pass, in DOM order (topmost last). */
let active: Element[] = [];
/** Where focus was when each layer opened, and its place among the controls Tab reached then:
 * restored on its close, whatever caused the close. */
const invokers = new WeakMap<Element, { invoker: Element; place: number }>();
/**
 * The invoker the last close gave the focus back to, while it holds it: when it leaves the page in a
 * later pass (the confirm closed first, and the row went when the server answered), the control now
 * at its place takes the focus, as it would have had the row left in the closing pass.
 */
let returned: { invoker: Element; place: number } | null = null;
let installed = false;

/** The layer that owns the keyboard right now: the last marked layer in the document that is on screen. */
function topmost(): Element | null {
  for (let i = active.length - 1; i >= 0; i--) {
    if (onScreen(active[i])) return active[i];
  }
  return null;
}

/** The controls of a layer Tab reaches, read as the focus walk reads them; a CLOSED layer never reaches here at all,
 * because closing removes the marker. */
function focusablesIn(layer: Element): HTMLElement[] {
  return focusablesUnder(layer);
}

/** Initial focus (§10): the marked PREFERRED target first — a confirm dialog marks its SAFE
 * action, so Enter pressed on reflex cancels instead of destroying — then the first focusable,
 * then the layer itself (it carries tabindex=-1 for exactly this reason). An explicit Autofocus
 * inside WINS over all of it: it already moved focus by the time this runs, and stealing it back
 * would defeat the field the app asked for. */
function focusInto(layer: Element): void {
  if (layer.contains(document.activeElement)) return;
  const preferred = layer.querySelector<HTMLElement>('[data-eq-initial-focus]');
  const first = focusablesIn(layer)[0];
  (preferred ?? first ?? (layer as HTMLElement)).focus();
}

/**
 * The controls Tab reaches beneath the layers in `above`: those of the topmost marked layer that is
 * not one of them, or the page's when none is, never a control inside another marked layer. The
 * order is the document's, which is the order Tab walks and the order Photon lists its stops in.
 */
function focusablesBeneath(marked: Element[], above: readonly Element[]): HTMLElement[] {
  const holder = [...marked].reverse().find((layer) => !above.includes(layer) && onScreen(layer)) ?? null;
  const scope: ParentNode = holder ?? document;
  return focusablesUnder(scope).filter((el) => el.closest('[data-eq-trap]') === holder);
}

function restore(layer: Element, closing: readonly Element[]): void {
  const recorded = invokers.get(layer);
  invokers.delete(layer);
  if (!recorded) return;
  // A layer that closed while its arm was hidden let the page have the keyboard, and the focus may be on
  // a control the user chose since: it stays there. The focus is given back only from a layer closing in
  // this pass, a confirm closing over its settings dialog included, or from nowhere, which is where a
  // removed layer's focus goes (#1185).
  const focused = document.activeElement;
  if (focused && focused !== document.body && !closing.some((closed) => closed.contains(focused))) return;
  // An invoker in an arm the window hides is as gone as a removed one: its place takes the focus.
  if (recorded.invoker.isConnected && onScreen(recorded.invoker)) {
    (recorded.invoker as HTMLElement).focus?.();
    returned = recorded;
    return;
  }
  focusPlace(recorded.place);
}

/** Whether `layer` recorded an invoker still in the document and on screen, the one a restore gives the focus. */
function standsOnScreen(layer: Element): boolean {
  const recorded = invokers.get(layer);
  return recorded !== undefined && recorded.invoker.isConnected && onScreen(recorded.invoker);
}

/** The invoker is gone (a row that removed itself is what opened the dialog): the control now at its
 * place takes the focus, the next row's, or the last one when it was the last. */
function focusPlace(place: number): void {
  if (place < 0) return;
  const beneath = focusablesBeneath(active, []);
  beneath[Math.min(place, beneath.length - 1)]?.focus();
}

/** The invoker given the focus back that left in a later pass, with nothing else focused since: the
 * control at its place takes it. Any other move of the focus ends the watch. */
function followReturned(): void {
  if (!returned) return;
  const focused = document.activeElement;
  if (focused === returned.invoker && returned.invoker.isConnected) return;
  const watched = returned;
  returned = null;
  if (!watched.invoker.isConnected && (focused === null || focused === document.body)) focusPlace(watched.place);
}

function onFocusIn(event: FocusEvent): void {
  const layer = topmost();
  if (!layer) return;
  const target = event.target as Element | null;
  if (target && !layer.contains(target)) focusInto(layer);
}

function install(): void {
  if (installed || typeof window === 'undefined') return;
  installed = true;
  window.addEventListener('focusin', onFocusIn, true);
}

/**
 * Reconciles the trap set with the DOM — called right after a reconciler pass commits (the moment
 * `commitShortcuts` promotes its bindings). Newly marked layers record their invoker and take
 * focus; layers that stopped being marked restore it.
 */
export function commitFocusTraps(): void {
  if (typeof document === 'undefined') return;
  // One in a part of the page that is only drawn takes nobody in.
  const marked = Array.from(document.querySelectorAll('[data-eq-trap]')).filter(
    (layer) => !layer.closest('[inert]'),
  );
  const opened = marked.filter((layer) => !active.includes(layer));
  const closed = active.filter((layer) => !marked.includes(layer));

  // The invoker is whatever had focus when the layer appeared — read BEFORE anything moves focus,
  // which is why the recording happens here and not inside focusInto.
  for (const layer of opened) {
    const invoker = document.activeElement;
    if (invoker && invoker !== document.body && !layer.contains(invoker)) {
      const place = focusablesBeneath(marked, opened).indexOf(invoker as HTMLElement);
      invokers.set(layer, { invoker, place });
    }
  }

  active = marked;
  if (opened.length > 0) {
    install();
    // The layer's Tab walk is the focus manager's closed-loop scope (#1897), whatever wrote its marker: the browser's
    // lowering, the server's, or markup the SDK does not own.
    installFocusDriver();
  }

  // Restore before focusing into anything new: closing one dialog to open another must not leave
  // focus on the old invoker. Of layers that closed together, the bottommost's invoker is the one
  // still standing, as Photon gives back the outermost's: the others are only forgotten. A layer whose
  // invoker an arm the window hides holds is passed over for one whose invoker is on screen: a drawer
  // left open in a hidden arm does not take the focus from the dialog the user was in (#1185).
  followReturned();
  if (closed.length > 0) returned = null;
  const giver = closed.find(standsOnScreen) ?? closed[0];
  for (const layer of closed) if (layer !== giver) invokers.delete(layer);
  if (giver) restore(giver, closed);
  const layer = topmost();
  if (layer && opened.includes(layer)) {
    // After the next frame, for the same reason the mount hook waits: a layer transitioning out of
    // `visibility:hidden` is not focusable until the style lands, and focus() on it does nothing.
    if (typeof requestAnimationFrame === 'function') requestAnimationFrame(() => focusInto(layer));
    else focusInto(layer);
  }
}

/** Test seam: the layers a Tab would currently be trapped inside (topmost last). */
export function activeFocusTraps(): readonly Element[] {
  return active;
}

/** Test seam: forget every trap (jsdom re-mounts between specs). */
export function resetFocusTraps(): void {
  active = [];
  returned = null;
  // A reconciliation the end of a pass queued before the reset sees nothing after it (shared/after-write.ts).
  cancelAfterWrite(commitFocusTraps);
}
