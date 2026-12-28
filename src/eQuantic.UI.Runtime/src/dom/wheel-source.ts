/**
 * What made a wheel event (#1662): a mouse's wheel, two fingers that swiped a trackpad, or two that pinched it. A browser
 * sends all three as the same event and never says which.
 *
 * - **A pinch** comes with `ctrlKey`, and no one holds the Control key: the key's own events say when a person does.
 * - **A swipe** is told by `wheelDelta` beside the delta. A trackpad's is 1 or 3 times it, and a wheel's is a count of its
 *   notches, 120 each. Measured in Chrome 159 on Windows 11, with a touchpad Windows makes itself:
 *
 *   | | `deltaY` | `wheelDeltaY` | at 200% |
 *   |---|---|---|---|
 *   | swipe | 4 | -4 | 4.5 and -4 |
 *   | wheel | 100 | -120 | 50 and -60 |
 *   | pinch | -7.276 | 120 | -3.638 and 60 |
 *
 *   macOS answers 3 times the delta, and so does Firefox (`WheelEvent.cpp`, `web_input_event.cc`, `WebEventFactory.mm`).
 *   The page's zoom divides both numbers, so what tells the two apart is how one stands to the other, and never its size.
 * - **Firefox** answers a wheel in lines, when `deltaMode` is read before any delta.
 */
import { keyboardConvention } from './keyboard';
import { isFirefox } from './firefox';

export type WheelSource = 'wheel' | 'swipe' | 'pinch';

/** What `wheelDelta` counts a wheel's notch as. */
const NOTCH = 120;
/** How long after a swipe's event another is still its own, whatever its numbers: a swipe reaches a notch's by chance. */
const SAME_SWIPE_MS = 50;

/** Whether a person holds the Control key. */
let control = false;
/** The latest event asked about and its answer: several read each one, and the next depends on it. */
let latest: { event: WheelEvent; source: WheelSource } | null = null;
/** What one pinch's `wheelDeltaY` is at this page's zoom, whose pixels are `at` of the screen's: the smallest one seen. */
let notch = { at: 0, size: Infinity };

/** Follows the Control key, which every keyboard and pointer event says the state of. */
export function followControl(): void {
  for (const type of KEYED) document.addEventListener(type, readControl, { capture: true, passive: true });
  window.addEventListener('blur', letGoOfControl);
}

/** Test seam: forgets the key and the latest event. */
export function resetWheelSource(): void {
  control = false;
  latest = null;
  notch = { at: 0, size: Infinity };
  for (const type of KEYED) document.removeEventListener(type, readControl, { capture: true });
  window.removeEventListener('blur', letGoOfControl);
}

const KEYED = ['keydown', 'keyup', 'pointermove', 'pointerdown'] as const;

function readControl(event: Event): void {
  control = (event as KeyboardEvent | PointerEvent).ctrlKey;
}

function letGoOfControl(): void {
  control = false;
}

export function wheelSource(event: WheelEvent): WheelSource {
  if (latest?.event === event) return latest.source;
  const source = event.ctrlKey && !control ? 'pinch' : swiped(event) ? 'swipe' : 'wheel';
  latest = { event, source };
  return source;
}

function swiped(event: WheelEvent): boolean {
  // Read first: Firefox answers in pixels a page that read a delta before it.
  if (event.deltaMode !== 0) return false;
  const { wheelDeltaX: across, wheelDeltaY: down } = event as WheelEvent & { wheelDeltaX?: number; wheelDeltaY?: number };
  if (across === undefined || down === undefined) return false;
  if (!follows(across, event.deltaX) || !follows(down, event.deltaY)) return false;
  // Whole notches are a wheel's (on Linux a notch is 120 pixels), unless a swipe is going on.
  if (across % NOTCH !== 0 || down % NOTCH !== 0) return true;
  return latest?.source === 'swipe' && event.timeStamp - latest.event.timeStamp < SAME_SWIPE_MS;
}

/** Whether `wheelDelta` is what a trackpad's is of its `delta`: 3 times it, or all of it but the fraction it lost. A fine
 * wheel's is more than its delta, however little. */
function follows(wheelDelta: number, delta: number): boolean {
  const lost = Math.abs(delta) - Math.abs(wheelDelta);
  return (lost > -0.01 && lost < 1 && wheelDelta * delta <= 0) || Math.abs(wheelDelta + 3 * delta) < 1;
}

/**
 * How many times larger a pinch's event made the content, where the gesture had made it `soFar` times larger.
 *
 * Chromium writes `-100 * ln(scale)`, divided by the page's zoom as its notch of 120 is, so the notch says the zoom. While the
 * page is busy it adds up those that wait, their notches too, so the notch is the smallest one seen. Firefox writes how much
 * the whole gesture's scale grew, in hundredths, and on a Mac the logarithm to the base 2 AppKit gives it.
 */
export function pinchScale(event: WheelEvent, soFar: number): number {
  const { deltaY } = event;
  if (!isFirefox()) {
    const told = Math.abs((event as WheelEvent & { wheelDeltaY?: number }).wheelDeltaY ?? 0) || Infinity;
    const at = window.devicePixelRatio;
    notch = { at, size: Math.min(told, notch.at === at ? notch.size : Infinity) };
    const zoom = Number.isFinite(notch.size) ? NOTCH / notch.size : 1;
    return Math.exp((-deltaY * zoom) / 100);
  }
  if (keyboardConvention() === 'apple') return 2 ** (-deltaY / 100);
  return Math.max(0.01, 1 - deltaY / 100 / soFar);
}
