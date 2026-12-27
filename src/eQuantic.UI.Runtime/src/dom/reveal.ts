/**
 * Brings a node into view in the browser (#676): every scroll view around it moves, the innermost first, and then the page.
 * Where each one goes is the vocabulary's (`ScrollReveal`), which Photon's realizer runs too. This reads the boxes, takes
 * what is pinned out of the room, and scrolls.
 *
 * Not `scrollIntoView`: it takes one `scroll-margin` for every scroller it moves, and a page with a floating header and a
 * panel with a pinned one need two.
 *
 * The moves glide together, so no box is where it will be until they are over: the node's is carried by hand, moved by what
 * each view will scroll and cut to what that view will show.
 */

import type { RevealRequest } from '../shared/components/RevealRequest';
import { ScrollReveal$distance } from '../shared/components/ScrollReveal$distance';
import { KEY_MARKER, wordOf } from '../shared/key-marks';
import { PINNED_MARKER } from '../shared/markers';
import { reducedMotion } from '../utils/reduced-motion';

/** The edges of a box, in the window's coordinates. */
interface Edges {
  left: number;
  top: number;
  right: number;
  bottom: number;
}

/** Brings the node of `request` into view, or does nothing where no element of it has a box. */
export function bringIntoView(request: RevealRequest): void {
  // One element, or one for each arm of an adaptive layout, of which one is drawn.
  for (const element of document.querySelectorAll(`[${KEY_MARKER}~="${wordOf(request.key)}"]`)) {
    const box = boxOf(element);
    if (box === null) continue;
    reveal(element, box, request);
    return;
  }
}

function reveal(element: Element, node: Edges, request: RevealRequest): void {
  const behavior: ScrollBehavior = request.animated && !reducedMotion() ? 'smooth' : 'instant';
  let box = node;
  let at: Element | null = element;
  while (at !== null) {
    // Fixed to the window: no view above this one moves it.
    if (getComputedStyle(at).position === 'fixed') return;
    const view: Element | null = at.parentElement;
    if (view === null || isPage(view)) break;
    if (scrolls(view)) box = move(view, insideOf(view), element, box, request, behavior);
    at = view;
  }
  const page = document.scrollingElement;
  if (page === null) return;
  const { clientWidth, clientHeight } = document.documentElement;
  move(
    page,
    { left: 0, top: 0, right: clientWidth, bottom: clientHeight },
    element,
    box,
    request,
    behavior,
  );
}

/** Scrolls `view`, whose inside is `room`, for `box`, and answers the part of `box` it will show, where it will be. */
function move(
  view: Element,
  room: Edges,
  element: Element,
  box: Edges,
  request: RevealRequest,
  behavior: ScrollBehavior,
): Edges {
  const covered = pinnedOver(view, element);
  const down = ScrollReveal$distance(
    box.top,
    box.bottom,
    room.top + covered,
    room.bottom,
    request.vertical,
  );
  const top = reach(view.scrollTop, down, 0, view.scrollHeight - view.clientHeight);

  // In reading order: from right to left, the line runs from the right edge and the offset is negative.
  const width = view.scrollWidth - view.clientWidth;
  const rightToLeft = getComputedStyle(view).direction === 'rtl';
  const along = rightToLeft
    ? -ScrollReveal$distance(-box.right, -box.left, -room.right, -room.left, request.horizontal)
    : ScrollReveal$distance(box.left, box.right, room.left, room.right, request.horizontal);
  const left = reach(view.scrollLeft, along, rightToLeft ? -width : 0, rightToLeft ? 0 : width);

  const x = left - view.scrollLeft;
  const y = top - view.scrollTop;
  if (x !== 0 || y !== 0) view.scrollTo({ left, top, behavior });
  return {
    left: clamp(box.left - x, room.left, room.right),
    top: clamp(box.top - y, room.top, room.bottom),
    right: clamp(box.right - x, room.left, room.right),
    bottom: clamp(box.bottom - y, room.top, room.bottom),
  };
}

/**
 * How much of `view`'s top the headers pinned over `element` cover once they are pinned. A header that sticks covers what
 * comes after it in its own section and nothing else, at its pinned offset and the extent it keeps there. A floating one is
 * fixed to the window, over the whole page.
 */
function pinnedOver(view: Element, element: Element): number {
  let covered = 0;
  for (const header of view.querySelectorAll(`[${PINNED_MARKER}]`)) {
    if (header.contains(element) || header.getClientRects().length === 0) continue;
    const { position, top } = getComputedStyle(header);
    const over =
      position === 'fixed'
        ? isPage(view)
        : viewAround(header) === view &&
          (sectionOf(header)?.contains(element) ?? false) &&
          (header.compareDocumentPosition(element) & Node.DOCUMENT_POSITION_FOLLOWING) !== 0;
    if (over)
      covered = Math.max(covered, (parseFloat(top) || 0) + header.getBoundingClientRect().height);
  }
  return covered;
}

/** The element whose box a sticky header stays inside: its parent, past the ones that make no box. */
function sectionOf(header: Element): Element | null {
  let section = header.parentElement;
  while (section !== null && getComputedStyle(section).display === 'contents')
    section = section.parentElement;
  return section;
}

/** The view that scrolls `element`: the nearest one around it, or the page. */
function viewAround(element: Element): Element | null {
  let view = element.parentElement;
  while (view !== null && !isPage(view) && !scrolls(view)) view = view.parentElement;
  return view === null || isPage(view) ? document.scrollingElement : view;
}

/** Whether `element` scrolls as the page: the overflow the two roots declare is the window's. */
function isPage(element: Element): boolean {
  return element === document.documentElement || element === document.body;
}

/** Whether a person can scroll `element`. A box that only cuts its content (`hidden`) stays where it is. */
function scrolls(element: Element): boolean {
  const { overflowX, overflowY } = getComputedStyle(element);
  return /auto|scroll/.test(overflowX + overflowY);
}

/** The box a view shows its content in: inside its borders and its scrollbars. */
function insideOf(view: Element): Edges {
  const { left, top } = view.getBoundingClientRect();
  const x = left + view.clientLeft;
  const y = top + view.clientTop;
  return { left: x, top: y, right: x + view.clientWidth, bottom: y + view.clientHeight };
}

/** The box `element` is drawn in, its content's where it makes none of its own, or null where nothing is drawn. */
function boxOf(element: Element): Edges | null {
  if (getComputedStyle(element).display !== 'contents') {
    return element.getClientRects().length > 0 ? element.getBoundingClientRect() : null;
  }
  let around: Edges | null = null;
  for (const child of element.children) {
    const box = boxOf(child);
    if (box === null) continue;
    around =
      around === null
        ? box
        : {
            left: Math.min(around.left, box.left),
            top: Math.min(around.top, box.top),
            right: Math.max(around.right, box.right),
            bottom: Math.max(around.bottom, box.bottom),
          };
  }
  return around;
}

/** Where a view at `offset` goes when it moves by `distance`, as far as its content reaches; one that moves nothing stays. */
function reach(offset: number, distance: number, least: number, most: number): number {
  return distance === 0 ? offset : clamp(offset + distance, least, most);
}

function clamp(value: number, least: number, most: number): number {
  return Math.min(Math.max(value, least), most);
}
