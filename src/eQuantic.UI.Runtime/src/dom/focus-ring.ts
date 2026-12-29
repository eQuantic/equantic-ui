/**
 * Where a control's focus ring is drawn (#2807). The theme draws a pressable's outside it, two lines of two units, and the
 * browser draws its own around a link, a row of tabs, a table or a list. A box that clips cuts what stands outside its
 * content: a control that fills the box, a header's picture, a card's row, a table in a card, showed no ring at all.
 *
 * CSS cannot ask what clips an element, so the ring's room is measured here, when the focus reaches the control: with none,
 * the control is marked, and the theme's stylesheet draws the ring inside it, over what it holds. The rule is Photon's
 * `ClipRoom`: a control has no room when what clips it cuts it on two opposite sides. Cut at one side, or at two that meet
 * in a corner, the ring still goes around it on the rest, and a ring inside a text would be drawn over its first letter.
 *
 * Whether the ring shows at all is `:focus-visible`'s, which the stylesheet asks: a pressable or a link focused by a click
 * is measured too, since the next key can make its focus one that shows.
 */

import { STATE_SLOT } from '../shared/layout-box';
import { isInTopLayer } from './top-layer';

const PRESSABLE = 'eq-pressable';
const LINK = 'eq-link';
/** On a control that draws its ring itself: `over` what it holds, or as an outline of its own (`edge`) when what is placed
 * in it would scroll away, or it can hold nothing. One with room outside draws it `around` the box in it that has none of
 * its own. */
export const RING = 'data-eq-ring';
const INSET = '--eq-ring-inset';
/** How far outside a control the ring reaches. */
const REACH = 4;
/** Layout rounds, so a side short by less than half a unit has the room. */
const TOLERANCE = 0.5;

const FIELDS = new Set(['INPUT', 'TEXTAREA', 'SELECT']);
/** The browser's own controls that are no field, stops with no `tabindex`. */
const CONTROLS = new Set(['BUTTON', 'A']);
/** What can hold no layer of the page's. */
const REPLACED = new Set(['IMG', 'VIDEO', 'CANVAS', 'IFRAME']);

type Four = [top: number, right: number, bottom: number, left: number];

/** What a clip leaves: how far each side of the control stands from the clip's, and the clip's corners. */
interface Clip {
  readonly box: { top: number; right: number; bottom: number; left: number };
  readonly across: boolean;
  readonly down: boolean;
  /** Top left, top right, bottom right, bottom left. */
  readonly corners: Four;
}

let installed = false;
/** The control that has the focus and draws its own ring. */
let ringed: HTMLElement | null = null;

/** Installs the page's one listener, called from the commit path, and measures the control a person had reached in the
 * server's page by then. A render that writes the control's style again takes what was measured with it, and it is measured
 * again. */
export function installFocusRing(): void {
  if (ringed && ringed === document.activeElement && !ringed.style.getPropertyValue(INSET)) ring(ringed);
  if (installed || typeof document === 'undefined') return;
  installed = true;
  document.addEventListener('focusin', onFocusIn);
  const { activeElement } = document;
  if (activeElement !== document.body && activeElement instanceof HTMLElement) ring(activeElement);
}

/** Measures the ring of a control in `box` again, once what is around `box` cuts it no more, or does again: a panel that goes
 * up over the page (#2806) can have been given the focus before it was there. */
export function measureRingIn(box: Element): void {
  const { activeElement } = document;
  if (installed && activeElement instanceof HTMLElement && box.contains(activeElement)) ring(activeElement);
}

/** Test seam: uninstall and forget, for a spec that counts what else reads the page. */
export function resetFocusRing(): void {
  if (installed) document.removeEventListener('focusin', onFocusIn);
  installed = false;
  ringed = null;
}

/** Heard after what holds the control: a table brings the cell of a focused control into view as it hears of the focus, and
 * can hand the focus to another control of its own. */
function onFocusIn({ target }: FocusEvent): void {
  // Handed on: the one that has it now was heard before this one, and measured.
  if (target !== document.activeElement) return;
  ringed = null;
  if (target instanceof HTMLElement) ring(target);
}

function ring(control: HTMLElement): void {
  ringed = null;
  // Before anything is asked: the mark takes the browser's own ring away.
  control.removeAttribute(RING);
  const pressable = control.classList.contains(PRESSABLE);
  const themed = pressable || control.classList.contains(LINK);
  // The markup before the styles, which cost a layout, and a person who holds a key down moves the focus at every repeat.
  if (!themed && !mayBeAStop(control)) return;
  const style = getComputedStyle(control);
  const scroller = scrolls(style.overflowX, control.scrollWidth, control.clientWidth)
    || scrolls(style.overflowY, control.scrollHeight, control.clientHeight);
  if (!themed && !(style.outlineStyle === 'auto' && (scroller || control.hasAttribute('tabindex')))) return;
  const own = control.getBoundingClientRect();
  // A ring is drawn in the control's own units, and a transform makes them larger or smaller on screen.
  const scale = scaleOf(control);
  const held = (pressable && boxOf(control)) || control;
  // A box a state resizes stands in a slot of its resting size, and the ring is around the box as it is drawn (#2569).
  const around = (held.classList.contains(STATE_SLOT) && held.firstElementChild) || held;
  const reach = REACH * scale;
  const inside = insideFor(around, clipsAround(control), reach, scale);
  // The theme's ring is a shadow of the pressable's child, and a child that has no box has no shadow either.
  if (!inside && (!pressable || held === (control.firstElementChild ?? control))) return;
  control.setAttribute(RING, !inside ? 'around' : scroller || REPLACED.has(control.tagName) ? 'edge' : 'over');
  const { box, corners } = inside ?? { box: around.getBoundingClientRect(), corners: cornersOf(around, scale) };
  // Placed in the control, the ring is measured from inside its border, and stands on it, but for one that clips itself:
  // the ring is in what it clips.
  const place: Four = [
    (box.top - own.top) / scale - (parseFloat(style.borderTopWidth) || 0),
    (own.right - box.right) / scale - (parseFloat(style.borderRightWidth) || 0),
    (own.bottom - box.bottom) / scale - (parseFloat(style.borderBottomWidth) || 0),
    (box.left - own.left) / scale - (parseFloat(style.borderLeftWidth) || 0),
  ];
  const [top, right, bottom, left] = place.map((side) => (clips(style) ? Math.max(0, -side) : 0));
  control.style.setProperty(INSET, px([place[0] + top, place[1] + right, place[2] + bottom, place[3] + left]));
  control.style.setProperty('--eq-ring-radius', px([
    Math.max(0, corners[0] / scale - Math.max(top, left)),
    Math.max(0, corners[1] / scale - Math.max(top, right)),
    Math.max(0, corners[2] / scale - Math.max(bottom, right)),
    Math.max(0, corners[3] / scale - Math.max(bottom, left)),
  ]));
  ringed = control;
}

/** The first box a pressable holds, through what draws none: a picture that follows the theme's mode, or what watches
 * whether it is in view, is a `display: contents` around it. */
function boxOf(holder: Element): Element | null {
  for (const child of Array.from(holder.children)) {
    const display = getComputedStyle(child).display;
    const found = display === 'contents' ? boxOf(child) : display === 'none' ? null : child;
    if (found) return found;
  }
  return null;
}

/**
 * Whether the browser may draw its own ring around `control`, a stop that is no control of the browser's: a row of tabs, a
 * table, a list, an item that is sorted by the keyboard, or a box that scrolls, which a browser makes a stop with no
 * `tabindex`. One whose styles say how its focus looks, or that it shows none, keeps what they say, and so does a field. A
 * layer that takes the focus when it opens (`tabindex="-1"`) is no stop, and fills the window.
 */
function mayBeAStop(control: HTMLElement): boolean {
  if (FIELDS.has(control.tagName)) return false;
  const tabindex = control.getAttribute('tabindex');
  return tabindex === null ? !CONTROLS.has(control.tagName) : tabindex === '0';
}

const px = (values: Four): string => values.map((value) => `${Math.round(value * 100) / 100}px`).join(' ');

/** The part of `ringed` the clips leave and the corners of a ring inside it, or null when a ring outside has room. */
function insideFor(ringed: Element, clips: Clip[], reach: number, scale: number): Pick<Clip, 'box' | 'corners'> | null {
  const box = ringed.getBoundingClientRect();
  if (box.width === 0 || box.height === 0) return null;
  let [top, right, bottom, left]: Four = [Infinity, Infinity, Infinity, Infinity];
  for (const clip of clips) {
    if (clip.across) {
      left = Math.min(left, box.left - clip.box.left);
      right = Math.min(right, clip.box.right - box.right);
    }
    if (clip.down) {
      top = Math.min(top, box.top - clip.box.top);
      bottom = Math.min(bottom, clip.box.bottom - box.bottom);
    }
  }
  const needed = reach - TOLERANCE;
  if (!(left < needed && right < needed) && !(top < needed && bottom < needed)) return null;

  const shown = {
    top: box.top - Math.min(0, top),
    right: box.right + Math.min(0, right),
    bottom: box.bottom + Math.min(0, bottom),
    left: box.left - Math.min(0, left),
  };
  let corners = cornersOf(ringed, scale);
  for (const clip of clips) {
    const [t, r, b, l] = [shown.top - clip.box.top, clip.box.right - shown.right, clip.box.bottom - shown.bottom,
      shown.left - clip.box.left];
    // A corner that a clip of radius R rounds stands this far from the clip's, and follows it at that distance.
    corners = [
      Math.max(corners[0], clip.corners[0] - Math.max(l, t)),
      Math.max(corners[1], clip.corners[1] - Math.max(r, t)),
      Math.max(corners[2], clip.corners[2] - Math.max(r, b)),
      Math.max(corners[3], clip.corners[3] - Math.max(l, b)),
    ];
  }
  return { box: shown, corners };
}

/** What clips `control`: the boxes around it whose overflow is not visible, and the window. */
function clipsAround(control: Element): Clip[] {
  const found: Clip[] = [];
  const page = document.documentElement;
  let position = getComputedStyle(control).position;
  // An edge the content scrolls under is no edge of the content, and neither is one around the scroller, which the content
  // passes in the same move: a row half scrolled out keeps the ring it had, in a list that fills its card or the window too.
  let [movesAcross, movesDown] = [false, false];
  // Nothing around an open panel reaches it over the page, where it is drawn (#2806).
  let over = false;
  for (let at = control.parentElement; at && !over && at !== page && at !== document.body; at = at.parentElement) {
    over = isInTopLayer(at);
    const style = getComputedStyle(at);
    // An absolute box is held, and clipped, by the nearest positioned one around it, and by what holds that. A fixed one is
    // the window's. One that is transformed or filtered holds both.
    const holds = position === 'fixed' ? false : position !== 'absolute' || style.position !== 'static';
    if (!holds && !holdsAll(style)) continue;
    position = style.position;
    if (!clips(style)) continue;
    const outer = at.getBoundingClientRect();
    // The box is on screen, and what its border and its scrollbar take of it is said in its own units.
    const scale = scaleOf(at);
    movesAcross ||= scrolls(style.overflowX, at.scrollWidth, at.clientWidth);
    movesDown ||= scrolls(style.overflowY, at.scrollHeight, at.clientHeight);
    found.push({
      box: {
        top: outer.top + at.clientTop * scale,
        right: outer.right - (at.offsetWidth - at.clientLeft - at.clientWidth) * scale,
        bottom: outer.bottom - (at.offsetHeight - at.clientTop - at.clientHeight) * scale,
        left: outer.left + at.clientLeft * scale,
      },
      across: style.overflowX !== 'visible' && !movesAcross,
      down: style.overflowY !== 'visible' && !movesDown,
      corners: cornersOf(at, scale),
    });
  }
  const fixed = position === 'fixed';
  found.push({
    box: { top: 0, left: 0, right: page.clientWidth, bottom: page.clientHeight },
    across: !movesAcross && (fixed || page.scrollWidth <= page.clientWidth),
    down: !movesDown && (fixed || page.scrollHeight <= page.clientHeight),
    corners: [0, 0, 0, 0],
  });
  return found;
}

/** Whether a box holds, and clips, every box in it, a fixed one and an absolute one included. */
const holdsAll = (style: CSSStyleDeclaration): boolean =>
  [style.transform, style.filter, style.backdropFilter].some((value) => !!value && value !== 'none');

const clips = (style: CSSStyleDeclaration): boolean => style.overflowX !== 'visible' || style.overflowY !== 'visible';

const scrolls = (overflow: string, content: number, shown: number): boolean =>
  (overflow === 'auto' || overflow === 'scroll') && content > shown;

/** How much larger than its layout an element is drawn. */
const scaleOf = (element: HTMLElement): number =>
  element.offsetWidth ? element.getBoundingClientRect().width / element.offsetWidth : 1;

/** An element's corners as they are drawn, `scale` times what its styles say: a percentage is of its width, the first of the
 * two a corner can have, and two that share a side are no longer than that side, so a pill's are half its height. */
function cornersOf(element: Element, scale: number): Four {
  const style = getComputedStyle(element);
  const { width, height } = element.getBoundingClientRect();
  const corner = (value: string): number =>
    value.includes('%') ? (parseFloat(value) * width) / 100 : (parseFloat(value) || 0) * scale;
  const [a, b, c, d] = [corner(style.borderTopLeftRadius), corner(style.borderTopRightRadius),
    corner(style.borderBottomRightRadius), corner(style.borderBottomLeftRadius)];
  const fit = Math.min(1, width / (a + b || 1), width / (c + d || 1), height / (a + d || 1), height / (b + c || 1));
  return [a * fit, b * fit, c * fit, d * fit];
}
