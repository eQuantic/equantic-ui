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

/** A view around the node, and which way a person can scroll it. */
interface View {
  element: Element;
  /** The box it shows its content in. */
  room: Edges;
  down: boolean;
  along: boolean;
}

function reveal(element: Element, node: Edges, request: RevealRequest): void {
  const behavior: ScrollBehavior = request.animated && !reducedMotion() ? 'smooth' : 'instant';
  const layer = layerOf(element);
  const views = viewsAround(element, layer);
  // The outermost view that moves down is the page, whether the window scrolls or a view that fills it does.
  const outermost = views.filter((view) => view.down && reachDown(view.element) > 0).pop();
  let box = node;
  for (const view of views) {
    const covered = view.room.top + pinnedOver(view.element, element);
    const top = view === outermost ? Math.max(covered, floatingOver(layer)) : covered;
    box = move(view, { ...view.room, top }, box, request, behavior);
  }
}

/** The views around `element`, the innermost first, up to the layer fixed to the window it stands in, which none above it
 * moves, or the page. */
function viewsAround(element: Element, layer: Element | null): View[] {
  const views: View[] = [];
  if (element === layer) return views;
  for (let at = element.parentElement; at !== null && !isPage(at); at = at.parentElement) {
    const { overflowX, overflowY } = getComputedStyle(at);
    const [down, along] = [scrolls(overflowY), scrolls(overflowX)];
    if (down || along) views.push({ element: at, room: insideOf(at), down, along });
    if (at === layer) return views;
  }
  const page = document.scrollingElement;
  if (page === null) return views;
  const { clientWidth: right, clientHeight: bottom } = document.documentElement;
  // The window scrolls unless a root says it is cut.
  const cut = (axis: 'overflowX' | 'overflowY') =>
    [document.documentElement, document.body].some((root) =>
      /hidden|clip/.test(getComputedStyle(root)[axis]),
    );
  views.push({
    element: page,
    room: { left: 0, top: 0, right, bottom },
    down: !cut('overflowY'),
    along: !cut('overflowX'),
  });
  return views;
}

/** Scrolls `view` for `box`, which it brings into `room`, and answers the part of `box` it will show, where it will be. */
function move(
  { element: view, room: shown, down, along }: View,
  room: Edges,
  box: Edges,
  request: RevealRequest,
  behavior: ScrollBehavior,
): Edges {
  let { scrollTop: top, scrollLeft: left } = view;
  if (down) {
    const distance = ScrollReveal$distance(
      box.top,
      box.bottom,
      room.top,
      room.bottom,
      request.vertical,
    );
    top = reach(top, distance, 0, reachDown(view));
  }
  if (along) {
    // In reading order: from right to left, the line runs from the right edge and the offset is negative.
    const width = view.scrollWidth - view.clientWidth;
    left =
      getComputedStyle(view).direction === 'rtl'
        ? reach(
            left,
            -ScrollReveal$distance(
              -box.right,
              -box.left,
              -room.right,
              -room.left,
              request.horizontal,
            ),
            -width,
            0,
          )
        : reach(
            left,
            ScrollReveal$distance(box.left, box.right, room.left, room.right, request.horizontal),
            0,
            width,
          );
  }

  const x = left - view.scrollLeft;
  const y = top - view.scrollTop;
  // Sent there though it stands there, and then at once: an earlier ask's glide would carry the node away.
  view.scrollTo({ left, top, behavior: x === 0 && y === 0 ? 'instant' : behavior });
  return {
    left: clamp(box.left - x, shown.left, shown.right),
    top: clamp(box.top - y, shown.top, shown.bottom),
    right: clamp(box.right - x, shown.left, shown.right),
    bottom: clamp(box.bottom - y, shown.top, shown.bottom),
  };
}

/**
 * How much of `view`'s top the headers pinned over `element` cover once they are pinned. A header that sticks covers what
 * comes after it in its own section and nothing else, at its pinned offset and the extent it keeps there.
 */
function pinnedOver(view: Element, element: Element): number {
  let covered = 0;
  for (const header of view.querySelectorAll(`[${PINNED_MARKER}]`)) {
    if (
      getComputedStyle(header).position === 'sticky' &&
      viewAround(header) === view &&
      sectionOf(header)?.contains(element) &&
      header.compareDocumentPosition(element) === Node.DOCUMENT_POSITION_FOLLOWING
    )
      covered = Math.max(covered, endOf(header));
  }
  return covered;
}

/** Where the headers that float over the window end, from its top: those of the layer the node stands in, or the page's. */
function floatingOver(layer: Element | null): number {
  let covered = 0;
  for (const header of (layer ?? document).querySelectorAll(`[${PINNED_MARKER}]`)) {
    if (getComputedStyle(header).position === 'fixed' && layerOf(header.parentElement) === layer)
      covered = Math.max(covered, endOf(header));
  }
  return covered;
}

/** Where a pinned header ends below the top it is pinned at, or 0 where it is not drawn. */
function endOf(header: Element): number {
  if (header.getClientRects().length === 0) return 0;
  return (parseFloat(getComputedStyle(header).top) || 0) + header.getBoundingClientRect().height;
}

/** What `element` stands in that is fixed to the window, itself included, or null in the page. */
function layerOf(element: Element | null): Element | null {
  let at = element;
  while (at !== null && getComputedStyle(at).position !== 'fixed') at = at.parentElement;
  return at;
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
  while (view !== null && !isPage(view)) {
    const { overflowX, overflowY } = getComputedStyle(view);
    if (scrolls(overflowX) || scrolls(overflowY)) break;
    view = view.parentElement;
  }
  return view === null || isPage(view) ? document.scrollingElement : view;
}

/** Whether `element` scrolls as the page: the overflow the two roots declare is the window's. */
function isPage(element: Element): boolean {
  return element === document.documentElement || element === document.body;
}

/** Whether a person can scroll a box on the axis of this `overflow`. One that only cuts its content (`hidden`) stays. */
function scrolls(overflow: string): boolean {
  return overflow === 'auto' || overflow === 'scroll';
}

/** How far down `view` scrolls. */
function reachDown(view: Element): number {
  return view.scrollHeight - view.clientHeight;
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
