/**
 * A box that cuts what it holds (`BoxStyle.Clip`) stands at the start of its content, as it does on Photon. The browser
 * scrolls such a box to show a control the keyboard reaches past its edge, which a person needs, and leaves it there once
 * the keyboard has gone: a table's cell then showed the end of its content, and nothing a person does scrolls it back
 * (#2681). So a box the focus leaves goes back to its start.
 */

/** The class a layout box carries (`LAYOUT_BOX`): an app's own element that hides its overflow keeps its scroll. */
const LAYOUT_BOX = 'eq-box';

let installed = false;

function onFocusOut(event: FocusEvent): void {
  // A window that loses the keyboard keeps its focused element, and the box what it shows of it.
  const to = (event.relatedTarget as Element | null) ?? document.activeElement;
  let box = (event.target as Element | null)?.parentElement ?? null;
  for (; box && !(to && to !== document.body && box.contains(to)); box = box.parentElement) {
    if (box.scrollLeft === 0 && box.scrollTop === 0) continue;
    if (box.classList.contains(LAYOUT_BOX) && getComputedStyle(box).overflowX === 'hidden')
      box.scrollTo(0, 0);
  }
}

/** Installs the page-wide listener once, called from the commit path. */
export function installCutBoxReturn(): void {
  if (installed || typeof document === 'undefined') return;
  installed = true;
  document.addEventListener('focusout', onFocusOut, true);
}
