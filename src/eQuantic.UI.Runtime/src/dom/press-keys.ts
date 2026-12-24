/**
 * Enter and Space on a control that is a button to a person and no `<button>` to the browser (#2844): a pressable that
 * yielded its element to a control it holds, and an input shape of a drawing (#674). The browser turns those keys into a
 * click on a `<button>` alone, so here they become the same click: Enter on the way down, again at every repeat while it
 * is held, and Space on the way up, where it began, with no scroll of the page.
 *
 * It answers as the browser's own default does: at the window, after every listener under it, and only for a key nobody
 * took (`preventDefault`), so a composite that runs its item at Enter, or an item the keyboard carries, keeps the key.
 * Only the control that HAS the keyboard hears it: a key typed in a field inside it, or on a link inside it, is theirs.
 *
 * A screen reader sends no key: it clicks the element it reads, which of a pressable around one link is the pressable, and
 * asks for the link there too (#2747).
 */

import { clickOn, theLinkIn } from './press-owner';

/** What the lowering writes for such a control. One that lent itself to the control it holds takes no role and no focus,
 * one that is disabled carries no `eq-pressable`, and a tree's item is a `div`, whose keyboard is the tree's. */
const KEYED = 'span.eq-pressable[role], .eq-shape';

let installed = false;
/** The control Space went down on, until it comes up. */
let held: Element | null = null;

/** Listens, once, from the first such control that is lowered. */
export function installPressKeys(): void {
  if (installed || typeof window === 'undefined') return;
  installed = true;
  window.addEventListener('keydown', onKeyDown);
  window.addEventListener('keyup', onKeyUp);
  window.addEventListener('click', onReaderClick, true);
}

/** Test seam: as if no such control had been lowered. */
export function resetPressKeys(): void {
  if (installed) {
    window.removeEventListener('keydown', onKeyDown);
    window.removeEventListener('keyup', onKeyUp);
    window.removeEventListener('click', onReaderClick, true);
  }
  installed = false;
  held = null;
}

function keyed(event: KeyboardEvent): Element | null {
  const { target } = event;
  return !event.defaultPrevented && target instanceof Element && target.matches(KEYED) ? target : null;
}

function onKeyDown(event: KeyboardEvent): void {
  if (event.key === ' ') {
    const control = keyed(event);
    if (!control) return;
    // The page scrolls by a screen at a Space nobody took.
    event.preventDefault();
    held = control;
    return;
  }
  // A chord is a command, as it is on a `<button>` in Chromium.
  if (event.key !== 'Enter' || event.ctrlKey || event.altKey || event.metaKey) return;
  const control = keyed(event);
  if (!control) return;
  event.preventDefault();
  clickOn(control, event);
}

function onKeyUp(event: KeyboardEvent): void {
  if (event.key !== ' ') return;
  const control = held;
  held = null;
  if (control && keyed(event) === control) clickOn(control, event);
}

/** The click a reader sends, and the one a key makes here, which count none and are on the pressable itself: where all it holds
 * is one link (#2747), it becomes the click on that link before anything hears it, which runs the pressable's press and
 * follows it. A pressable with nothing to run, which hears no click, follows its link as well. */
function onReaderClick(event: MouseEvent): void {
  const { target } = event;
  if (event.detail !== 0 || !(target instanceof Element) || !target.matches(KEYED)) return;
  const link = theLinkIn(target);
  if (!link) return;
  event.preventDefault();
  event.stopImmediatePropagation();
  clickOn(link, event);
}
