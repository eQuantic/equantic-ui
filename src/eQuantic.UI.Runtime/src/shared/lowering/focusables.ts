/**
 * What in a lowered tree takes the keyboard, read where the lowering decides around it (C# twin: `Focusables`): one
 * element is read as `tab-stops.ts` reads it, which is how the browser does.
 */

import type { HtmlNode } from '../../core/types';
import { ask, writesBelow } from '../lowered-records';
import { reachOf } from '../tab-stops';

/** Whether `node` itself is a Tab stop. */
const takesFocus = (node: HtmlNode, disabledAround: boolean): boolean =>
  reachOf(node.tag, (name) => node.attributes?.[name], disabledAround) === 'tab';

/** Whether anything inside `node`, or `node` itself, is a Tab stop (#2433), asked of each component on the way down. */
export function holdsFocusable(node: HtmlNode, disabledAround = false): boolean {
  return ask(disabledAround ? isStopWhereDisabled : isStop, node);
}

const isStop = (node: HtmlNode): boolean => stopIn(node, false);
const isStopWhereDisabled = (node: HtmlNode): boolean => stopIn(node, true);

function stopIn(node: HtmlNode, disabledAround: boolean): boolean {
  if (takesFocus(node, disabledAround)) return true;
  // A disabled fieldset disables the controls in it, but for the ones in its first legend.
  const disables = node.tag === 'fieldset' && node.attributes?.['disabled'] != null;
  const legend = disables ? node.children?.find((child) => child.tag === 'legend') : undefined;
  return node.children?.some((child) => holdsFocusable(child, disabledAround || (disables && child !== legend))) ?? false;
}

/**
 * Whether anything inside `node`, or `node` itself, is a control nobody can use now (#1900): one the browser disables, or
 * one that says it is, where its element cannot be disabled (a tree's row).
 */
export function holdsDisabled(node: HtmlNode): boolean {
  return ask(isDisabled, node);
}

function isDisabled(node: HtmlNode): boolean {
  if (node.attributes?.['disabled'] != null || node.attributes?.['aria-disabled'] === 'true') return true;
  return node.children?.some(holdsDisabled) ?? false;
}

/**
 * Takes every Tab stop inside `node` out of the Tab order, leaving each a target for a pointer (#2434): what a reader
 * is told is not there is no stop either.
 */
export function untabbable(node: HtmlNode): void {
  // What holds no stop is written nothing, and asked again when a component in it changes.
  if (ask(firstStop, node) === 'none') return;
  writesBelow(node);
  for (const child of node.children) {
    untabbable(child);
    if (takesFocus(child, false)) child.attributes['tabindex'] = '-1';
  }
}

/** The types a `TextEntry`'s input is written with: text, a phone's, and a value that hides what is typed. */
const TYPED: ReadonlySet<unknown> = new Set(['text', 'tel', 'password']);

/**
 * Writes `autofocus` on the first Tab stop inside `node`, or on `node` itself, when it is a field a person types into
 * (#1900). Any other first stop is left alone, and so is what follows it: the focus is the first stop's, and the focus
 * manager's driver gives it there. What stands before the field is asked (`firstStop`), so a stop that comes there is
 * seen, and what holds it is written into. The field itself is no component's own element: a `TextEntry` draws it in a box.
 */
export function autofocusText(node: HtmlNode): void {
  if (ask(firstStop, node) !== 'field') return;
  let at = node;
  while (!takesFocus(at, false)) {
    writesBelow(at);
    at = at.children.find((child) => ask(firstStop, child) !== 'none')!;
  }
  at.attributes['autofocus'] = '';
}

/** What the first Tab stop in `node`, itself included, is in document order: a field a person types into, or another. */
function firstStop(node: HtmlNode): 'field' | 'other' | 'none' {
  if (takesFocus(node, false))
    return node.tag === 'textarea' || (node.tag === 'input' && TYPED.has(node.attributes['type'])) ? 'field' : 'other';
  for (const child of node.children ?? []) {
    const stop = ask(firstStop, child);
    if (stop !== 'none') return stop;
  }
  return 'none';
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
