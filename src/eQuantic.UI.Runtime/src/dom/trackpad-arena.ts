/**
 * Two fingers on a trackpad in the gesture arena (#1663), the web half of the host's `PanZoomStart` and `Carry`.
 *
 * `wheel-listener.ts` says when a gesture begins, what it did and when it ends. The recognizers of the detectors under the
 * cursor that want one compete for it with what scrolls there, the page included, in an arena of its own:
 *
 * - What scrolls takes it at the first movement along an axis it scrolls, whatever its position, and the browser goes on.
 * - Until then, and once a recognizer took it, the browser neither scrolls nor zooms: each detector prevents its own events
 *   (`keepTrackpad`). A browser decides at a gesture's first event whether the rest can be prevented, so waiting for the
 *   recognizer to win would be too late.
 */
import { GestureRouter } from '../shared/components/GestureRouter';
import type { GestureArenaEntry } from '../shared/components/GestureArenaEntry';
import type { GestureRecognizer } from '../shared/components/GestureRecognizer';
import type { PanZoomReading } from '../shared/components/PanZoomReading';
import type { PointerPhaseValue, ScrollAxisValue } from '../shared/enums.generated';
import { holdTrackpad, type SelfScrolling } from './arena-membership';
import { detectorsAt, forgetLeft, recognizersOf, settle, theRouter } from './gesture-arena';
import { heardIn, type Pointed } from './pointer-listener';
import { installWheelListener, isTrackpadGesture, setTrackpadArena } from './wheel-listener';

const POINTER = GestureRouter.trackpad;

/** What scrolls under the gesture, as its arena sees it. */
class Scroll {
  entry: GestureArenaEntry | null = null;

  acceptGesture(): void {
    holdTrackpad(false);
  }

  /** What scrolls stays still, as it was from the gesture's start. */
  rejectGesture(): void {}
}

/** The recognizers that joined the gesture's arena. */
let recognizers: GestureRecognizer[] = [];
let detectors: Element[] = [];
/** What competes with them, or null where nothing under the cursor scrolls. */
let scroll: Scroll | null = null;
/** What the cursor is on, which what scrolls is around. */
let under: Element | null = null;

export function installTrackpadArena(): void {
  installWheelListener();
  setTrackpadArena({ start, move, end });
}

/** Test seam: forgets the gesture. */
export function resetTrackpadArena(): void {
  setTrackpadArena(null);
  forget();
}

/** Keeps the browser from scrolling and zooming with a gesture a recognizer has or may still take: a handler of every
 * detector's own events. A wheel turned with the Control key held is no gesture, and zooms the page. */
export function keepTrackpad(event: Event): void {
  if (isTrackpadGesture(event) && recognizers.some((recognizer) => recognizer.tracks(POINTER))) event.preventDefault();
}

function start(at: Pointed, panZoom: PanZoomReading): void {
  detectors = detectorsAt(at.x, at.y);
  if (detectors.length === 0) return;
  under = document.elementFromPoint(at.x, at.y);
  const members: (GestureRecognizer | Scroll)[] = detectors.flatMap(recognizersOf);
  const recognizing = members.length;
  if (scrollsAlong('vertical') || scrollsAlong('horizontal')) {
    members.push((scroll = new Scroll()));
    holdTrackpad(true);
  }
  const phase = 'panZoomStart';
  const entries = theRouter().down(heard(phase, at, panZoom, null), members, inBox(phase, at, panZoom));
  if (scroll) scroll.entry = entries[recognizing] ?? null;
  recognizers = (members as GestureRecognizer[]).slice(0, recognizing).filter((_, i) => entries[i] !== null);
  settle();
}

/** The gesture carried its content by (`across`, `down`), or scaled and turned it by none. */
function move(at: Pointed, panZoom: PanZoomReading, across: number, down: number): void {
  if (recognizers.length === 0) return;
  if (scroll && theRouter().arena.isOpen(POINTER) && (across !== 0 || down !== 0)
    && scrollsAlong(Math.abs(across) > Math.abs(down) ? 'horizontal' : 'vertical')) {
    scroll.entry?.resolve('accepted');
  }
  route('panZoomUpdate', at, panZoom);
}

function end(at: Pointed, panZoom: PanZoomReading): void {
  if (recognizers.length > 0) route('panZoomEnd', at, panZoom);
  forget();
}

function forget(): void {
  recognizers = [];
  detectors = [];
  scroll = null;
  under = null;
  holdTrackpad(false);
}

function route(phase: PointerPhaseValue, at: Pointed, panZoom: PanZoomReading): void {
  forgetLeft();
  for (const detector of detectors) if (detector.isConnected) recognizersOf(detector);
  theRouter().route(heard(phase, at, panZoom, null), inBox(phase, at, panZoom));
  settle();
}

function heard(phase: PointerPhaseValue, at: Pointed, panZoom: PanZoomReading, box: Element | null) {
  return heardIn(box, phase, { ...at, pointerId: POINTER }, 'trackpad', { panZoom });
}

/** The event in the box of the detector a recognizer is kept for. */
function inBox(phase: PointerPhaseValue, at: Pointed, panZoom: PanZoomReading) {
  return (position: unknown) => heard(phase, at, panZoom, position instanceof Element ? position : null);
}

/** Whether something around what the cursor is on has more than it shows along `axis`, at its end included. */
function scrollsAlong(axis: ScrollAxisValue): boolean {
  for (let at = under; at; at = at.parentElement) {
    if ((at as Element & SelfScrolling).__eqScrollsAlong?.(axis)) return true;
    if (overflows(at, axis) && scrolls(at, axis)) return true;
  }
  return false;
}

function overflows(element: Element, axis: ScrollAxisValue): boolean {
  return axis === 'horizontal' ? element.scrollWidth > element.clientWidth : element.scrollHeight > element.clientHeight;
}

/** Whether a person scrolls what `element` holds past its box: the page unless it says otherwise, and anything else only
 * where it says so. */
function scrolls(element: Element, axis: ScrollAxisValue): boolean {
  const page = document.scrollingElement ?? document.documentElement;
  if (element !== page) return element !== document.body && ['auto', 'scroll'].includes(overflowOf(element, axis));
  // The page takes the body's where it says nothing itself.
  const own = overflowOf(element, axis);
  return !['hidden', 'clip'].includes(own === 'visible' ? overflowOf(document.body, axis) : own);
}

function overflowOf(element: Element, axis: ScrollAxisValue): string {
  const { overflowX, overflowY } = getComputedStyle(element);
  return axis === 'horizontal' ? overflowX : overflowY;
}
