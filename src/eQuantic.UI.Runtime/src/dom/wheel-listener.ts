/**
 * What a wheel and a trackpad tell the listeners under them (#1562, #1662), the web half of the host's `ScrollBy` and
 * `PanZoomStart`.
 *
 * - A mouse's wheel is a scroll, for every listener under it, its delta in dp toward the content's end.
 * - Two fingers on a trackpad are one gesture (`wheel-source.ts` tells them): a start, updates with what the gesture did since
 *   then, and an end, told to the listeners it began on that hear one (`data-eq-pan-zoom`). A listener that hears none hears
 *   a swipe as a scroll, and a pinch not at all.
 * - A browser never says that the fingers lifted, so a gesture ends once nothing came of it for `Touch.PanZoomQuietMs`: what a
 *   flick leaves is part of it. Safari says it of a pinch and a turn, which it alone tells (`gesturestart`).
 *
 * The document's handlers are passive, so no scroll of any page waits for them. A browser zooms the page on a pinch unless a
 * handler that is not takes it, and that one is on the listener's own element (`keepPageZoom`), where there is a listener that
 * hears the pinch.
 */
import { modifiersOf } from '../shared/css-values';
import { Touch } from '../shared/design-system.generated';
import { PanZoomReading } from '../shared/components/PanZoomReading';
import { Point } from '../shared/value-types';
import { listenersAt, mousePointer, tell, type Pointed } from './pointer-listener';
import { followControl, pinchScale, resetWheelSource, wheelSource } from './wheel-source';

/** What a listener that hears a trackpad's gesture carries beside its mark. */
const HEARS = 'data-eq-pan-zoom';
/** `ScrollView.WheelLine`'s web twin: how many dp a wheel's line is (table-viewports.ts measures the same). */
const WHEEL_LINE = 16;

/** Safari's own event of two fingers, which counts from the gesture's start, its rotation in degrees clockwise. */
interface SafariGesture extends UIEvent {
  readonly scale: number;
  readonly rotation: number;
  readonly clientX: number;
  readonly clientY: number;
  readonly shiftKey: boolean;
  readonly altKey: boolean;
  readonly metaKey: boolean;
  readonly ctrlKey: boolean;
}

interface Gesture {
  /** Those it began on that hear it. */
  readonly listeners: Element[];
  reading: PanZoomReading;
  /** Its latest event, which its end is told at. */
  last: Pointed;
  /** Where Safari's own gesture was at its latest event, while one goes on: it says itself when the fingers lift, to the
   * element it began on. */
  safari: { scale: number; rotation: number; on: Node } | null;
  quiet?: ReturnType<typeof setTimeout>;
}

let installed = false;
let gesture: Gesture | null = null;

export function installWheelListener(): void {
  if (installed || typeof document === 'undefined') return;
  installed = true;
  followControl();
  for (const [type, handler] of HANDLERS) document.addEventListener(type, handler as EventListener, { capture: true, passive: true });
}

/** Test seam: removes the handlers and forgets the gesture. */
export function resetWheelListener(): void {
  if (typeof document === 'undefined') return;
  installed = false;
  clearTimeout(gesture?.quiet);
  gesture = null;
  resetWheelSource();
  for (const [type, handler] of HANDLERS) document.removeEventListener(type, handler as EventListener, { capture: true });
}

const HANDLERS = [
  ['wheel', onWheel],
  ['gesturestart', onSafariStart],
  ['gesturechange', onSafariChange],
  ['gestureend', end],
] as const;

/** Keeps the browser from zooming its page on a pinch the listener this is a handler of hears: one that began beside it is
 * the page's to its end. A wheel turned with the Control key held zooms it all the same: people who need a larger page do
 * that. */
export function keepPageZoom(event: Event): void {
  if (!gesture?.listeners.includes(event.currentTarget as Element)) return;
  if (event instanceof WheelEvent ? wheelSource(event) === 'pinch' : isTrackpads()) event.preventDefault();
}

/** Safari tells two fingers on a touch screen by the same events, which are touches and no trackpad's. A Mac has none. */
function isTrackpads(): boolean {
  return navigator.maxTouchPoints === 0;
}

function onWheel(event: WheelEvent): void {
  // An element the app took out of the page takes the end of its gesture with it.
  if (gesture?.safari && !gesture.safari.on.isConnected) end();
  const source = wheelSource(event);
  const unit = event.deltaMode === 1 ? WHEEL_LINE : event.deltaMode === 2 ? window.innerHeight : 1;
  const [across, down] = [event.deltaX * unit, event.deltaY * unit];
  if (across === 0 && down === 0) return;
  const pointed = pointedAt(event, source !== 'pinch');
  const under = source === 'pinch' && gesture ? [] : listenersAt(event.clientX, event.clientY);
  if (source === 'pinch') {
    begin(under, pointed);
    advance(pointed, 0, 0, pinchScale(event, gesture!.reading.scale), 0);
    return waitForQuiet();
  }

  const scrollDelta = new Point(across, down);
  if (source === 'wheel') return tell(under, 'scroll', pointed, 'mouse', { scrollDelta });
  tell(
    under.filter((element) => !element.hasAttribute(HEARS)),
    'scroll',
    pointed,
    'trackpad',
    { scrollDelta },
  );
  begin(under, pointed);
  advance(pointed, -across, -down, 1, 0);
  waitForQuiet();
}

function onSafariStart(event: SafariGesture): void {
  if (!isTrackpads()) return;
  if (gesture?.safari) end();
  const pointed = pointedAt(event);
  begin(gesture ? [] : listenersAt(event.clientX, event.clientY), pointed);
  clearTimeout(gesture!.quiet);
  gesture!.safari = { scale: 1, rotation: 0, on: event.target as Node };
}

function onSafariChange(event: SafariGesture): void {
  const was = gesture?.safari;
  if (!was) return;
  gesture!.safari = { ...was, scale: event.scale, rotation: event.rotation };
  advance(pointedAt(event), 0, 0, event.scale / was.scale, ((event.rotation - was.rotation) * Math.PI) / 180);
}

/** Begins a gesture on those of `under` that hear one, or lets the one that goes on go on. */
function begin(under: readonly Element[], at: Pointed): void {
  if (gesture) return;
  gesture = { listeners: under.filter((element) => element.hasAttribute(HEARS)), reading: PanZoomReading.none, last: at, safari: null };
  tell(gesture.listeners, 'panZoomStart', at, 'trackpad', { panZoom: gesture.reading });
}

/** The gesture did one step more. */
function advance(at: Pointed, across: number, down: number, scale: number, rotation: number): void {
  if (!gesture) return;
  gesture.last = at;
  // C#'s floats, as every number the browser hands it.
  gesture.reading = gesture.reading.next(Math.fround(across), Math.fround(down), Math.fround(scale), Math.fround(rotation));
  tell(gesture.listeners, 'panZoomUpdate', at, 'trackpad', { panZoom: gesture.reading });
}

function waitForQuiet(): void {
  if (!gesture || gesture.safari) return;
  clearTimeout(gesture.quiet);
  gesture.quiet = setTimeout(end, Touch.panZoomQuietMs);
}

function end(): void {
  if (!gesture) return;
  const { listeners, reading, last, quiet } = gesture;
  clearTimeout(quiet);
  gesture = null;
  // The whole gesture, and no step of its own.
  const panZoom = reading.with({ panDelta: Point.zero });
  tell(listeners, 'panZoomEnd', { ...last, timeStamp: performance.now() }, 'trackpad', { panZoom });
}

/** Where an event is and what is held with it. A pinch's says the Control key is, and no one is `holding` it. */
function pointedAt(event: WheelEvent | SafariGesture, holding = true): Pointed {
  const { clientX: x, clientY: y, shiftKey, altKey, metaKey, ctrlKey, timeStamp } = event;
  const modifiers = modifiersOf({ shiftKey, altKey, metaKey, ctrlKey: ctrlKey && holding });
  return { pointerId: mousePointer(), x, y, modifiers, timeStamp };
}
