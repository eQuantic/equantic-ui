/**
 * Brings a node into view in the browser (#676): every scroll view and every table around it moves, the innermost first, and
 * then the page. Where each one goes is the vocabulary's (`ScrollReveal`), which Photon's realizer runs too. This reads the
 * boxes, takes what is pinned out of the room, and scrolls.
 *
 * Not `scrollIntoView`: it takes one `scroll-margin` for every scroller it moves, and a page with a floating header and a
 * panel with a pinned one need two.
 *
 * The moves glide together, so no box is where it will be until they are over: the node's is carried by hand, moved by what
 * each view will scroll and cut to what that view will show.
 *
 * Each view is worked out in its own space, as it was laid out and in its own points (`drawn-box.ts`): a box around it can
 * draw it smaller, turned or mirrored, and it scrolls by none of that.
 */

import type { RevealRequest } from '../shared/components/RevealRequest';
import { ScrollReveal$distance } from '../shared/components/ScrollReveal$distance';
import { ScrollReveal$headerTop } from '../shared/components/ScrollReveal$headerTop';
import { ScrollReveal$standsOver } from '../shared/components/ScrollReveal$standsOver';
import { ScrollReveal$untilPinned } from '../shared/components/ScrollReveal$untilPinned';
import { KEY_MARKER, wordOf } from '../shared/key-marks';
import { PINNED_MARKER } from '../shared/markers';
import type { AdoptedScrollElement } from '../shared/scroll-viewports';
import { reducedMotion } from '../utils/reduced-motion';
import type { Edges } from './box-edges';
import { type DrawnBox, drawnBox, edgesIn, isFlat, outOf, WINDOW } from './drawn-box';
import { glide } from './glide';
import { noteScrolled } from './kept-scroll';
import type { ModelledView, ScrollSurface } from './modelled-view';

/** Where the asks of one turn leave a view, and whether the last of them to move it glides. */
interface Place {
  surface: ScrollSurface;
  left: number;
  top: number;
  animated: boolean;
}

/**
 * Brings the node of each of `requests` into view, in order. Each ask finds the views where the ones before it leave them,
 * and each view sets off once, for where the last leaves it: sent at every ask, one whose node is in view already ended the
 * glide the ask before it began.
 */
export function bringIntoView(requests: readonly RevealRequest[]): void {
  const places = new Map<Element, Place>();
  for (const request of requests) {
    // One element, or one for each arm of an adaptive layout, of which one is drawn.
    for (const element of document.querySelectorAll(`[${KEY_MARKER}~="${wordOf(request.key)}"]`)) {
      const node = drawnBox(element);
      if (node === null) continue;
      reveal(element, node, request, places);
      break;
    }
  }
  for (const [element, { surface, left, top, animated }] of places) {
    const moves = left !== surface.scrollLeft || top !== surface.scrollTop;
    const glides = moves && animated && !reducedMotion();
    const view = element as AdoptedScrollElement;
    view.__eqScroll?.shows();
    // No reorder moves the page, and a view is known to be scrolled before its event says so, a frame later.
    if (element !== document.scrollingElement) noteScrolled(element);
    // Only a scroll view is moved by what changes its size inside it.
    if (glides && view.hasAttribute('data-eq-scroll')) {
      glide(view, { left, top });
      continue;
    }
    view.__eqGlide?.end();
    // Sent there though it stands there, and then at once: an earlier turn's glide would carry the node away.
    surface.scrollTo({ left, top, behavior: glides ? 'smooth' : 'instant' });
  }
}

/** A view around the node, and which way a person can scroll it. */
interface View {
  element: Element;
  surface: ScrollSurface;
  /** Its own box, whose space everything about it is measured in. */
  box: DrawnBox;
  /** The part of its box it shows its content in. */
  room: Edges;
  /** What the pinned bands of a table take of it. */
  pinned: { left: number; top: number };
  down: boolean;
  along: boolean;
}

/** Works out where each view around `element` goes to show the box `node`, from where `places` leaves them. */
function reveal(
  element: Element,
  node: DrawnBox,
  request: RevealRequest,
  places: Map<Element, Place>,
): void {
  const layer = layerOf(element);
  const views = viewsAround(element, layer);
  // The outermost view that moves down is the page, whether the window scrolls or a view that fills it does.
  const outermost = views.filter((view) => view.down && reachDown(view.surface) > 0).pop();
  let shows = node;
  for (const view of views) {
    const { surface, room, pinned } = view;
    const box = edgesIn(view.box, shows);
    const place = places.get(view.element) ?? {
      surface,
      left: surface.scrollLeft,
      top: surface.scrollTop,
      animated: false,
    };
    places.set(view.element, place);
    const header = headerAround(element, view);
    const stands = moved(box, view, place, header);
    const { left, top } = place;
    if (view.down) {
      const covered = room.top + pinned.top + pinnedOver(view, element, box);
      const [from, to] =
        view === outermost
          ? inTheWindow(view, (stands.left + stands.right) / 2, covered, layer)
          : [covered, room.bottom];
      let distance = ScrollReveal$distance(stands.top, stands.bottom, from, to, request.vertical);
      if (header) {
        distance = ScrollReveal$untilPinned(distance, topOf(header, view, place), header.line);
      }
      place.top = reach(top, distance, 0, reachDown(surface));
    }
    if (view.along) {
      const width = surface.scrollWidth - surface.clientWidth;
      const from = room.left + pinned.left;
      // In reading order: from right to left, the line runs from the right edge and the offset is negative.
      if (getComputedStyle(view.element).direction === 'rtl') {
        const distance = ScrollReveal$distance(
          -stands.right,
          -stands.left,
          -room.right,
          -from,
          request.horizontal,
        );
        place.left = reach(left, -distance, -width, 0);
      } else {
        const distance = ScrollReveal$distance(
          stands.left,
          stands.right,
          from,
          room.right,
          request.horizontal,
        );
        place.left = reach(left, distance, 0, width);
      }
    }
    if (place.left !== left || place.top !== top) place.animated = request.animated;
    // The part of the node the view will show, where it will be.
    const shown = moved(box, view, place, header);
    shows = outOf(view.box, {
      left: clamp(shown.left, room.left, room.right),
      top: clamp(shown.top, room.top, room.bottom),
      right: clamp(shown.right, room.left, room.right),
      bottom: clamp(shown.bottom, room.top, room.bottom),
    });
  }
}

/** How far down `view` scrolls to `place` from where it stands. */
function shiftOf({ surface }: View, place: Place): number {
  return place.top - surface.scrollTop;
}

/** Where `box`, which stands in `view` now, is once the view is at `place`: with the pinned header it stands in, if any, and
 * where it was on an axis the view moves only other nodes on, as a table does its pinned bands' cells. */
function moved(box: Edges, view: View, place: Place, header: Header | null): Edges {
  const x = view.along ? place.left - view.surface.scrollLeft : 0;
  let y = 0;
  if (view.down) y = header ? header.top - topOf(header, view, place) : shiftOf(view, place);
  return { left: box.left - x, top: box.top - y, right: box.right - x, bottom: box.bottom - y };
}

/** A header pinned in a view: where its top is, where it pins, and where the end of its section leaves it no
 * room to. */
interface Header {
  top: number;
  line: number;
  last: number;
}

/** Where the top of `header` is once `view` is at `place`. */
function topOf(header: Header, view: View, place: Place): number {
  return ScrollReveal$headerTop(header.top, header.line, header.last, shiftOf(view, place));
}

/** The header pinned in `view` that `element` stands in, itself included, or null: the view moves it no further than that. */
function headerAround(element: Element, view: View): Header | null {
  let header: Element | null = null;
  for (
    let at: Element | null = element;
    at !== null && at !== view.element;
    at = at.parentElement
  ) {
    if (at.hasAttribute(PINNED_MARKER) && sticksIn(at, view.element)) header = at;
  }
  if (header === null) return null;
  const { surface, room } = view;
  const { top, bottom } = placeIn(view, header);
  const line = room.top + offsetOf(header);
  const section = sectionOf(header);
  // A header that stands in the view itself has all it scrolls for a section, and the view's own box is only what it shows.
  const end =
    section === view.element
      ? room.top + surface.scrollHeight - surface.scrollTop
      : section === null
        ? bottom
        : placeIn(view, section).bottom;
  return { top, line, last: end - (bottom - top) };
}

/** Where `element` was laid out in `view`, as the view stands. */
function placeIn(view: View, element: Element): Edges {
  return edgesIn(view.box, drawnBox(element) ?? view.box);
}

/**
 * The top and the bottom of the page's room, which starts at `covered`, down the node's column of it, `x`: below what floats
 * over the window, and above the keyboard on screen, which leaves the layout as it is and covers its end. A person who has
 * zoomed in sees a part of the page they chose. A page drawn upside down ends where the window starts, and one on its side
 * meets neither.
 */
function inTheWindow(
  { box, room }: View,
  x: number,
  covered: number,
  layer: Element | null,
): [number, number] {
  const seen = window.visualViewport;
  const keyboard = seen?.scale === 1 ? seen : null;
  const top = Math.max(floatingOver(layer), keyboard?.offsetTop ?? 0);
  const bottom = keyboard ? keyboard.offsetTop + keyboard.height : Infinity;
  const { b, d } = box.shape ?? WINDOW_SHAPE;
  // Its down is the window's across.
  if (Math.abs(d) < 1e-3) return [covered, room.bottom];
  const [from, to] = [(top - box.y - b * x) / d, (bottom - box.y - b * x) / d];
  return [Math.max(covered, Math.min(from, to)), Math.min(room.bottom, Math.max(from, to))];
}

/** How a view nothing turns goes down the window. */
const WINDOW_SHAPE = { b: 0, d: 1 };

/** The views around `element`, the innermost first, up to the layer fixed to the window it stands in, which none above it
 * moves, or the page. */
function viewsAround(element: Element, layer: Element | null): View[] {
  const views: View[] = [];
  if (element === layer) return views;
  for (let at = element.parentElement; at !== null && !isPage(at); at = at.parentElement) {
    const view = viewOf(at, element);
    if (view && (view.down || view.along)) views.push(view);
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
    surface: page,
    box: WINDOW,
    room: { left: 0, top: 0, right, bottom },
    pinned: { left: 0, top: 0 },
    down: !cut('overflowY'),
    along: !cut('overflowX'),
  });
  return views;
}

/** How `at`, a box around `element`, moves it, by its own scrolling or by the model of a table, or null where it draws none of it. */
function viewOf(at: ModelledView, element: Element): View | null {
  const model = at.__eqSurfaceOf?.(element);
  const { overflowX, overflowY } = getComputedStyle(at);
  const down = model?.down ?? scrolls(overflowY);
  const along = model?.along ?? scrolls(overflowX);
  const box = down || along ? drawnBox(at) : null;
  if (box === null || isFlat(box)) return null;
  const surface = model ?? at;
  // Inside its borders and its scrollbars.
  const own = edgesIn(box, box);
  const left = own.left + at.clientLeft;
  const top = own.top + at.clientTop;
  const room = { left, top, right: left + surface.clientWidth, bottom: top + surface.clientHeight };
  return {
    element: at,
    surface,
    box,
    room,
    pinned: model?.pinned ?? { left: 0, top: 0 },
    down,
    along,
  };
}

/**
 * How much of `view`'s top the headers pinned over `element`, which it shows at `box`, cover once they are pinned. A header
 * that sticks covers what comes after it in its own section, in the columns it stands in, and nothing else, at its pinned
 * offset and the extent it keeps there.
 */
function pinnedOver(view: View, element: Element, box: Edges): number {
  let covered = 0;
  for (const header of view.element.querySelectorAll(`[${PINNED_MARKER}]`)) {
    if (
      sticksIn(header, view.element) &&
      header.getClientRects().length > 0 &&
      sectionOf(header)?.contains(element) &&
      header.compareDocumentPosition(element) === Node.DOCUMENT_POSITION_FOLLOWING
    ) {
      const { left, right, top, bottom } = placeIn(view, header);
      if (ScrollReveal$standsOver(left, right, box.left, box.right))
        covered = Math.max(covered, offsetOf(header) + bottom - top);
    }
  }
  return covered;
}

/** Where the headers that float over the window end, from its top: those of the layer the node stands in, or the page's. */
function floatingOver(layer: Element | null): number {
  let covered = 0;
  for (const header of (layer ?? document).querySelectorAll(`[${PINNED_MARKER}]`)) {
    if (
      getComputedStyle(header).position === 'fixed' &&
      header.getClientRects().length > 0 &&
      layerOf(header.parentElement) === layer
    )
      covered = Math.max(covered, offsetOf(header) + header.getBoundingClientRect().height);
  }
  return covered;
}

/** The offset a header is pinned at, in its own points: negative for one that keeps a part of itself. */
function offsetOf(header: Element): number {
  return parseFloat(getComputedStyle(header).top) || 0;
}

/** Whether `header` pins in `view` as it scrolls, and is not fixed to the window. */
function sticksIn(header: Element, view: Element): boolean {
  return getComputedStyle(header).position === 'sticky' && boxOfSticky(header) === view;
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

/** What `header` sticks in: the nearest box around it that scrolls, or that cuts what overflows it, which CSS holds a sticky
 * box in though nobody can scroll it. Otherwise the page. */
function boxOfSticky(header: Element): Element | null {
  let view = header.parentElement;
  while (view !== null && !isPage(view)) {
    const { overflowX, overflowY } = getComputedStyle(view);
    if ([overflowX, overflowY].some((overflow) => scrolls(overflow) || overflow === 'hidden'))
      break;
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
function reachDown(view: ScrollSurface): number {
  return view.scrollHeight - view.clientHeight;
}

/** Where a view at `offset` goes when it moves by `distance`, as far as its content reaches; one that moves nothing stays. */
function reach(offset: number, distance: number, least: number, most: number): number {
  return Math.abs(distance) < LEAST_MOVE ? offset : clamp(offset + distance, least, most);
}

/** What a view moves by at the least: under it is what taking a box in and out of its space rounds. */
const LEAST_MOVE = 0.01;

function clamp(value: number, least: number, most: number): number {
  return Math.min(Math.max(value, least), most);
}
