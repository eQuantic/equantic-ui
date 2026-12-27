/**
 * What in a lowered tree takes the keyboard, read where the lowering decides around it (C# twin: `Focusables`): one
 * element is read as `tab-stops.ts` reads it, which is how the browser does.
 */

import type { HtmlNode } from '../../core/types';
import { reachOf } from '../tab-stops';

/** Whether `node` itself is a Tab stop. */
const takesFocus = (node: HtmlNode, disabledAround: boolean): boolean =>
  reachOf(node.tag, (name) => node.attributes?.[name], disabledAround) === 'tab';

/** Whether anything inside `node`, or `node` itself, is a Tab stop (#2433). */
export function holdsFocusable(node: HtmlNode, disabledAround = false): boolean {
  if (takesFocus(node, disabledAround)) return true;
  // A disabled fieldset disables the controls in it, but for the ones in its first legend.
  const disables = node.tag === 'fieldset' && node.attributes?.['disabled'] != null;
  const legend = disables ? node.children?.find((child) => child.tag === 'legend') : undefined;
  return node.children?.some((child) => holdsFocusable(child, disabledAround || (disables && child !== legend))) ?? false;
}

/**
 * Takes every Tab stop inside `node` out of the Tab order, leaving each a target for a pointer (#2434): what a reader
 * is told is not there is no stop either.
 */
export function untabbable(node: HtmlNode): void {
  for (const child of node.children) {
    if (takesFocus(child, false)) child.attributes['tabindex'] = '-1';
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
