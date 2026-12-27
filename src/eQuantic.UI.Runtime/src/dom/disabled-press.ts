/**
 * A click on a disabled button is nobody's: a browser sends none, to it or to anything around it. A pressable that may
 * not take the keyboard says it is disabled and is no disabled button, or nobody could cancel the press that takes the
 * keyboard (#1122), so its click is stopped here. The window hears it first, before the app's router follows a link
 * around it. Inside a pressable that is not disabled the pointer goes through it, as the stylesheet has it go through
 * every disabled control there, and the click is that pressable's.
 */

/** What the lowering writes for such a control. */
const INERT = 'button.eq-press[aria-disabled="true"]';
/** The primary button's click, and the middle one's, at which a browser opens a link in another tab. */
const CLICKS = ['click', 'auxclick'];

let installed = false;

/** Listens, once, from the first such control that is lowered. */
export function installDisabledPress(): void {
  if (installed || typeof window === 'undefined') return;
  installed = true;
  for (const click of CLICKS) window.addEventListener(click, stop, true);
}

/** Test seam: as if no such control had been lowered. */
export function resetDisabledPress(): void {
  if (installed) for (const click of CLICKS) window.removeEventListener(click, stop, true);
  installed = false;
}

function stop(event: Event): void {
  if (!(event.target instanceof Element) || !event.target.closest(INERT)) return;
  event.stopPropagation();
  event.preventDefault();
}
