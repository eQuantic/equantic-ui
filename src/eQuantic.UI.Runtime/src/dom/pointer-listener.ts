/**
 * The web half of the C# `Listener` (#1562): every pointer event is hit-tested against the listeners under it, and
 * each one that hears it is told as `eq-pointer`, which the lowering turns into the C# callback.
 *
 * - The browser's own hit test says what is under the point (`elementsFromPoint`), and `listenerHits` decides,
 *   by each listener's behaviour, which of them hear: the rule Photon runs too, over the same cases.
 * - A pointer that went down on listeners is followed to its up or its cancel, by `pointerId`, wherever it goes.
 * - A mouse or a pen moving with nothing followed hovers the listeners under it; a finger never hovers.
 * - A wheel and a trackpad are told by `wheel-listener.ts`, which asks this one who is under them and tells them.
 * - Every event carries its `timeStamp`, the milliseconds the browser saw it at on the document's monotonic clock
 *   (#1563), so a recognizer measures a velocity by the difference of two, and its `delta`, how far the pointer went
 *   since its previous event (#1664), read once for every reader (`held-pointer.ts`).
 * - A mouse press that went down on a listener marked `data-eq-holds-pointer` holds the pointer once it travels past
 *   `Touch.PressCancelSlop` (#1664): the browser's lock is asked on the innermost such listener and released at the
 *   press's up or cancel. The browser leaving the lock by itself (Escape, the page losing the pointer) is a cancel
 *   for every listener that followed the press, which hears nothing more of it.
 *
 * It only listens: the document's handlers are passive and capture-phase, prevent nothing and stop nothing, so a
 * button inside a listener still presses and a scroll view still scrolls. One thing it does hold off, the browser's own
 * drag of a picture or a link, which would cancel the pointer in the middle of a press an opaque listener follows.
 *
 * A `RawGestureDetector` carries the listener's mark too (#1563): it is hit by the same rule, so an opaque detector
 * hides the listeners behind it as an opaque listener does, but it is told nothing here. Its recognizers hear the
 * pointer through the gesture arena (`gesture-arena.ts`).
 */
import { modifiersOf } from '../shared/css-values';
import type { HitTestBehaviorValue, PointerKindValue, PointerPhaseValue } from '../shared/enums.generated';
import { Touch } from '../shared/design-system.generated';
import { Point, PointerEvent as HeardPointer } from '../shared/value-types';
import { holdNativeDrag } from './pointer-gesture';
import { holdPointer, readPointer, releasePointer, resetHeldPointer, type PointerRead } from './held-pointer';
import { listenerHits, type UnderEntry } from './listener-hits';
import { NO_STYLUS, stylusOf } from './stylus';
import type { StylusReading } from '../shared/components/StylusReading';
import { PanZoomReading } from '../shared/components/PanZoomReading';

const LISTENER = '[data-eq-listener]';
/** What a listener that holds the pointer for a drag carries beside its mark (#1664). */
const HOLDS = 'data-eq-holds-pointer';
/** What a detector carries beside the listener's mark. */
const DETECTOR = 'data-eq-gestures';
/**
 * What answers the pointer whatever it paints: a control, a field, an editable, an element Tab reaches. An element
 * taken out of the Tab order (`tabindex="-1"`, a modal layer, a roving item) answers only as what it is: the
 * pressable among them carries `eq-pressable`, and a layer that holds nothing answers nothing, as on Photon. An open
 * anchored panel answers it over its whole box, its padding included, so the listeners and detectors of the page under
 * it hear nothing there, as on Photon (#2321).
 */
const ANSWERS =
  'button, a[href], input, textarea, select, [contenteditable=""], [contenteditable="true"], ' +
  '[tabindex]:not([tabindex="-1"]), .eq-pressable, .eq-anchor-panel';
/** What draws by being what it is: an image, a vector (and what it holds), a canvas, a video, a frame. */
const DRAWS = 'img, picture, svg, svg *, canvas, video, iframe';

let installed = false;
/** A pressed pointer: the listeners it went down on, what its down held, and the hold it may ask for (#1664). */
interface Followed {
  listeners: Element[];
  buttons: number;
  kind: PointerKindValue;
  /** Where it went down, in the document's coordinates: the travel past the slop is measured from here. */
  downAt: PointerRead;
  /** The innermost listener that holds the pointer for a drag, when the press is a mouse's; null otherwise. */
  holds: Element | null;
  /** Whether the hold was asked: once, past the slop. */
  asked: boolean;
  /** Where it was last, which a cancel reports, and its modifiers. */
  at: PointerRead;
  modifiers: number;
}

/** The listeners each pressed pointer went down on, and what its down held. */
const followed = new Map<number, Followed>();
let mouse = 1;

/** The mouse's pointer, which a wheel and a trackpad (that carry none) are reported as. */
export function mousePointer(): number {
  return mouse;
}

export function installPointerListener(): void {
  if (installed || typeof document === 'undefined') return;
  installed = true;
  const passive = { capture: true, passive: true } as const;
  document.addEventListener('pointerdown', onDown, passive);
  document.addEventListener('pointermove', onMove, passive);
  document.addEventListener('pointerup', onUp, passive);
  document.addEventListener('pointercancel', onCancel, passive);
  document.addEventListener('dragstart', onNativeDrag, true);
}

/** Test seam: removes the controller's listeners and forgets every followed pointer. */
export function resetPointerListener(): void {
  if (typeof document === 'undefined') return;
  installed = false;
  followed.clear();
  mouse = 1;
  resetHeldPointer();
  const capture = { capture: true } as const;
  document.removeEventListener('pointerdown', onDown, capture);
  document.removeEventListener('pointermove', onMove, capture);
  document.removeEventListener('pointerup', onUp, capture);
  document.removeEventListener('pointercancel', onCancel, capture);
  document.removeEventListener('dragstart', onNativeDrag, capture);
}

function onDown(event: PointerEvent): void {
  if (event.pointerType === 'mouse') mouse = event.pointerId;
  const at = readPointer(event);
  const listeners = listenersAt(event.clientX, event.clientY);
  followed.delete(event.pointerId);
  if (listeners.length === 0) return;
  const kind = kindOf(event);
  // The latest painted first: the innermost holding listener is the first one found.
  const holds = kind === 'mouse' ? (listeners.find((element) => element.hasAttribute(HOLDS)) ?? null) : null;
  const modifiers = modifiersOf(event);
  followed.set(event.pointerId, { listeners, buttons: event.buttons, kind, downAt: at, holds, asked: false, at, modifiers });
  tell(listeners, 'down', pointed(event, at), kind, { buttons: event.buttons, stylus: stylusOf(event) });
}

function onMove(event: PointerEvent): void {
  const at = readPointer(event);
  const pressed = followed.get(event.pointerId);
  if (pressed) {
    pressed.at = at;
    pressed.modifiers = modifiersOf(event);
    const says = { delta: new Point(at.dx, at.dy), buttons: event.buttons, stylus: stylusOf(event) };
    tell(pressed.listeners, 'move', pointed(event, at), pressed.kind, says);
    if (pressed.holds && !pressed.asked && travelled(pressed.downAt, at)) {
      pressed.asked = true;
      holdPointer(event.pointerId, pressed.holds, () => lost(event.pointerId));
    }
    return;
  }
  // A hover is a pointer passing over with nothing pressed: a finger never hovers, and a press that went down
  // outside every listener is followed by none of them.
  if (event.pointerType === 'touch' || event.buttons !== 0) return;
  const listeners = listenersAt(event.clientX, event.clientY);
  tell(listeners, 'hover', pointed(event, at), kindOf(event), { delta: new Point(at.dx, at.dy), stylus: stylusOf(event) });
}

function onUp(event: PointerEvent): void {
  const at = readPointer(event);
  const pressed = followed.get(event.pointerId);
  if (!pressed) return;
  followed.delete(event.pointerId);
  tell(pressed.listeners, 'up', pointed(event, at), pressed.kind, { buttons: event.buttons, stylus: stylusOf(event) });
  releasePointer(event.pointerId);
}

function onCancel(event: PointerEvent): void {
  const at = readPointer(event);
  const pressed = followed.get(event.pointerId);
  if (!pressed) return;
  followed.delete(event.pointerId);
  tell(pressed.listeners, 'cancel', pointed(event, at), pressed.kind);
  releasePointer(event.pointerId);
}

/**
 * An opaque listener, and one that holds the pointer, take a press as theirs and hear it to its up, on a picture or a
 * link they hold too. One that defers or lets the pointer through only overhears: an app may stand one around its whole
 * page, whose links and pictures stay the browser's to drag.
 */
function onNativeDrag(event: Event): void {
  for (const { listeners } of followed.values())
    if (listeners.some((element) => element.hasAttribute(HOLDS) || behaviorOf(element) === 'opaque')) return holdNativeDrag(event);
}

/** Whether a press went past the slop from where it went down: a drag, which a holding listener holds. */
function travelled(from: PointerRead, to: PointerRead): boolean {
  return Math.hypot(to.x - from.x, to.y - from.y) > Touch.pressCancelSlop;
}

/** The browser left the lock of a held press by itself (Escape, the page losing the pointer): a cancel, where it
 * was last, after which the listeners hear nothing more of the press. */
function lost(pointerId: number): void {
  const pressed = followed.get(pointerId);
  if (!pressed) return;
  followed.delete(pointerId);
  const { at, modifiers } = pressed;
  tell(pressed.listeners, 'cancel', { pointerId, x: at.x, y: at.y, modifiers, timeStamp: performance.now() }, pressed.kind);
}

const ORIGIN = new Point(0, 0);

/** Where a pointer is, in the document's coordinates, and what is held with it. */
export interface Pointed {
  readonly pointerId: number;
  readonly x: number;
  readonly y: number;
  readonly modifiers: number;
  /** When the browser saw it, in milliseconds since the document's time origin: monotonic. */
  readonly timeStamp: number;
}

function pointed(event: PointerEvent, at: PointerRead): Pointed {
  return { pointerId: event.pointerId, x: at.x, y: at.y, modifiers: modifiersOf(event), timeStamp: event.timeStamp };
}

/** What an event says beside where it is: what it leaves out is nothing. */
interface Says {
  readonly delta?: Point;
  readonly buttons?: number;
  readonly scrollDelta?: Point;
  readonly stylus?: StylusReading;
  readonly panZoom?: PanZoomReading;
}

/** Tells each listener still in the document, at the point in its own box. */
export function tell(
  listeners: readonly Element[],
  phase: PointerPhaseValue,
  at: Pointed,
  kind: PointerKindValue,
  says: Says = {},
): void {
  for (const listener of listeners) {
    if (!listener.isConnected) continue;
    const detail = heardIn(listener, phase, at, kind, says);
    listener.dispatchEvent(new CustomEvent('eq-pointer', { detail }));
  }
}

/** The event as it is heard in `element`'s box, or in the document's coordinates with none. */
export function heardIn(
  element: Element | null,
  phase: PointerPhaseValue,
  at: Pointed,
  kind: PointerKindValue,
  { delta = ORIGIN, buttons = 0, scrollDelta = ORIGIN, stylus = NO_STYLUS, panZoom = PanZoomReading.none }: Says = {},
): HeardPointer {
  const box = element?.getBoundingClientRect();
  return new HeardPointer(
    phase,
    new Point(at.x - (box?.left ?? 0), at.y - (box?.top ?? 0)),
    delta,
    kind,
    buttons,
    at.modifiers,
    at.pointerId,
    scrollDelta,
    at.timeStamp,
    stylus,
    panZoom,
  );
}

function kindOf(event: PointerEvent): PointerKindValue {
  return event.pointerType === 'touch' ? 'touch' : event.pointerType === 'pen' ? 'stylus' : 'mouse';
}

/** The listeners told about a pointer at (`x`, `y`): those that hear it, the detectors among them left out. */
export function listenersAt(x: number, y: number): Element[] {
  return heardAt(x, y).filter((element) => !element.hasAttribute(DETECTOR));
}

/**
 * The listeners and detectors that hear a pointer at (`x`, `y`), the latest painted first: the browser's hit test, read in paint
 * order (the bottom first), each element marked a listener with its behaviour or a solid when it draws or answers.
 */
export function heardAt(x: number, y: number): Element[] {
  if (typeof document.elementsFromPoint !== 'function' || !document.querySelector(LISTENER)) return [];
  const painted = document.elementsFromPoint(x, y).reverse();
  // An open anchored panel at the point is a layer over the page, as it is on Photon and as Flutter's overlay child
  // is outside the hit path of the widgets around its portal: a listener or a detector the panel does not hold hears
  // nothing there, the ones around the anchor it hangs from included, though the panel lies inside them (#2321).
  const panel = painted[painted.length - 1]?.closest('.eq-anchor-panel') ?? null;
  const under: UnderEntry[] = [];
  for (let i = 0; i < painted.length; i++) {
    const element = painted[i];
    let end = i + 1;
    while (end < painted.length && element.contains(painted[end])) end++;
    const listener = element.matches(LISTENER) && (panel === null || panel.contains(element));
    under.push({
      start: i,
      end,
      solid: !listener && isSolid(element),
      behavior: listener ? behaviorOf(element) : null,
    });
  }
  return listenerHits(under).map((index) => painted[index]);
}

function behaviorOf(element: Element): HitTestBehaviorValue {
  const mark = element.getAttribute('data-eq-listener');
  return mark === 'opaque' ? 'opaque' : mark === 'translucent' ? 'translucent' : 'deferToChild';
}

/**
 * Whether `element` is hit, as Flutter counts a hit: it draws (a fill, a background image, a visible border, a
 * shadow, its own text, an image, a vector, a canvas) or it answers (a control, a field, a scroll container). A
 * layout's box that paints nothing, a column's gap or a padding, is not. A fill that paints nothing draws nothing:
 * an explicit transparent fill cannot be told from none, which is why `opaque` exists.
 */
export function isSolid(element: Element): boolean {
  if (element.matches(ANSWERS) || element.matches(DRAWS)) return true;
  for (const node of Array.from(element.childNodes)) {
    if (node.nodeType === 3 && (node.textContent ?? '').trim() !== '') return true;
  }
  const style = getComputedStyle(element);
  if (scrolls(style.overflowX) || scrolls(style.overflowY)) return true;
  if (visible(style.backgroundColor) || (style.backgroundImage && style.backgroundImage !== 'none')) return true;
  if (style.boxShadow && style.boxShadow !== 'none') return true;
  return borders(style);
}

function scrolls(overflow: string): boolean {
  return overflow === 'auto' || overflow === 'scroll';
}

function borders(style: CSSStyleDeclaration): boolean {
  for (const side of ['Top', 'Right', 'Bottom', 'Left'] as const) {
    const width = parseFloat(style.getPropertyValue(`border-${side.toLowerCase()}-width`));
    const kind = style.getPropertyValue(`border-${side.toLowerCase()}-style`);
    const color = style.getPropertyValue(`border-${side.toLowerCase()}-color`);
    if (width > 0 && kind !== '' && kind !== 'none' && kind !== 'hidden' && visible(color)) return true;
  }
  return false;
}

/** Whether a computed colour paints anything: not empty, not `transparent`, and not at zero alpha. */
function visible(color: string | null | undefined): boolean {
  if (!color || color === 'transparent') return false;
  const channels = /^rgba?\(([^)]*)\)$/.exec(color.trim());
  if (!channels) return true;
  // `rgb(r, g, b)` has no alpha; `rgba(r, g, b, a)` and `rgb(r g b / a)` carry it last.
  const parts = channels[1].split(/[\s,/]+/).filter((part) => part !== '');
  if (parts.length < 4) return true;
  const alpha = parts[3];
  return (alpha.endsWith('%') ? parseFloat(alpha) / 100 : parseFloat(alpha)) > 0;
}
