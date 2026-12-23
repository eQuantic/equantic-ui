/**
 * What in a lowered tree takes the keyboard, read where the lowering decides around it (C# twin: `Focusables`): a
 * button, a field, a link that goes somewhere, an element given a place in the Tab order, or one a person types into.
 */

import type { HtmlNode } from '../../core/types';

const CONTROLS = ['button', 'input', 'select', 'textarea'];

/** Whether `node` itself is a Tab stop. */
function takesFocus(node: HtmlNode): boolean {
  const control = CONTROLS.includes(node.tag);
  // A disabled control takes no focus in a browser, whatever its tabindex says, so a scroll view of them needs a stop
  // of its own (#2433).
  if (control && node.attributes['disabled'] !== undefined) return false;
  const index = node.attributes['tabindex'];
  if (index !== undefined) return Number(index) >= 0;
  return (
    control ||
    (node.tag === 'a' && node.attributes['href'] !== undefined) ||
    node.attributes['contenteditable'] === 'true'
  );
}

/** Whether anything inside `node`, or `node` itself, is a Tab stop (#2433). */
export function holdsFocusable(node: HtmlNode): boolean {
  return takesFocus(node) || node.children.some(holdsFocusable);
}

/**
 * Takes every Tab stop inside `node` out of the Tab order, leaving each a target for a pointer (#2434): what a reader
 * is told is not there is no stop either.
 */
export function untabbable(node: HtmlNode): void {
  for (const child of node.children) {
    if (takesFocus(child)) child.attributes['tabindex'] = '-1';
    untabbable(child);
  }
}

/** What the browser gives the keyboard on a press: a field, a button, a link, a stop of the Tab order. */
const TAKES_THE_KEYBOARD =
  'input, textarea, select, button, a[href], summary, [contenteditable="true"], [contenteditable=""], [tabindex]';

/**
 * The `mousedown` of an element that moves no keyboard: the press is cancelled before the browser moves the focus to it,
 * or to nothing. A control inside it takes the keyboard it takes, and only what lies inside counts: a stop of the page
 * around it is not a control of the element.
 */
export function keepTheKeyboard(event: MouseEvent): void {
  const kept = event.currentTarget as Element | null;
  for (let at = event.target as Element | null; at && at !== kept; at = at.parentElement)
    if (at.matches?.(TAKES_THE_KEYBOARD)) return;
  event.preventDefault();
}
