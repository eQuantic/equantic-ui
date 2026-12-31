/**
 * What the specs of the pointer's listeners stand on: elements marked as the lowering marks them, and the browser's hit test,
 * stubbed with the elements a real page would stack under the point (`elementsFromPoint`, topmost first).
 */
import type { PointerEvent as HeardPointer } from '../shared/value-types';

export type Heard = { who: string; event: HeardPointer };

/** A listener element, as the lowering marks one, telling `heard` what it hears. */
export function listener(who: string, behavior: string, heard: Heard[], child: Element): HTMLElement {
  const element = document.createElement('div');
  element.setAttribute('data-eq-listener', behavior);
  element.addEventListener('eq-pointer', (ev) => heard.push({ who, event: (ev as CustomEvent<HeardPointer>).detail }));
  element.appendChild(child);
  return element;
}

/** A box that paints, as a filled `Box` lowers. */
export function filled(): HTMLElement {
  const element = document.createElement('div');
  element.style.backgroundColor = 'rgb(16, 32, 48)';
  return element;
}

export function placeAt(element: Element, left: number, top: number, width = 200, height = 100): void {
  element.getBoundingClientRect = () =>
    ({ left, top, right: left + width, bottom: top + height, width, height, x: left, y: top }) as DOMRect;
}

/** What the browser stacks under the point, topmost first, down to the root. */
export function under(...topmostFirst: Element[]): void {
  document.elementsFromPoint = () => [...topmostFirst, document.body, document.documentElement];
}

/** What a browser says of a wheel. */
export interface WheelSays {
  dx?: number;
  dy?: number;
  /** `wheelDelta`: a notch is 120. */
  wx?: number;
  wy?: number;
  mode?: number;
  ctrl?: boolean;
  shift?: boolean;
  at?: number;
  x?: number;
  y?: number;
}

export function wheelEvent({ dx = 0, dy = 0, wx = 0, wy = 0, mode = 0, ctrl = false, shift = false, at = 0, x = 50, y = 20 }: WheelSays) {
  const event = new WheelEvent('wheel', { bubbles: true, cancelable: true, deltaX: dx, deltaY: dy, deltaMode: mode });
  // happy-dom's constructor drops what a WheelEvent has of a MouseEvent, and knows no `wheelDelta`.
  const says = { wheelDeltaX: wx, wheelDeltaY: wy, clientX: x, clientY: y, ctrlKey: ctrl, shiftKey: shift, timeStamp: at };
  for (const [name, value] of Object.entries(says)) Object.defineProperty(event, name, { value });
  return event;
}

/** The Control key pressed or let go by a person. */
export function controlKey(held: boolean): void {
  document.body.dispatchEvent(new KeyboardEvent(held ? 'keydown' : 'keyup', { key: 'Control', ctrlKey: held, bubbles: true }));
}
