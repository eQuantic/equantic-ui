/**
 * The lowering of a canvas (C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerCanvas`).
 */

import type { HtmlNode } from '../../core/types';
import { CanvasPointer } from '../canvas-pointer';
import { modifiersOf, num } from '../css-values';
import { DomCanvasPainter } from '../canvas-painter';
import { declareCanvas } from '../canvas-surface';
import type { CanvasNodeValue } from '../nodes';
import { positionOf } from '../node-states';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { atomicAttrs, px } from './styles';

/** W3: the app's own drawing as one inline `<svg>`, with its pointer handlers attached. */
/**
 * The presses canvases took and have not seen end, by pointer (#2515): the element that captured each, and the cancel of
 * the canvas that took it. A press ends at its `pointerup` or its `pointercancel`. One that loses its capture before
 * either, to another capture or to its element leaving the page, will hear no up, so it ends there, as a cancel, as
 * Photon ends a press that ends without its up (#2491).
 */
const pressing = new Map<number, { element: Element; cancel: () => void }>();

/** A press that lost its capture with no up and no cancel: the canvas that took it hears its cancel, once. */
function lostCapture(pointerId: number, element: Element | null): void {
  const press = pressing.get(pointerId);
  if (!press || (element !== null && press.element !== element)) return;
  pressing.delete(pointerId);
  press.cancel();
}

let documentListens = false;

/** When the captured element leaves the page, the browser fires `lostpointercapture` at the document (Pointer Events
 * 3), so the canvas's own listener never hears it: the document's does, once for the page. A capture the element lost
 * while still on the page is its own listener's. */
function listenOnTheDocument(): void {
  if (documentListens || typeof document === 'undefined') return;
  documentListens = true;
  document.addEventListener(
    'lostpointercapture',
    (event) => {
      const pointer = event as PointerEvent;
      const press = pressing.get(pointer.pointerId);
      if (press && !press.element.isConnected) lostCapture(pointer.pointerId, null);
    },
    true,
  );
}

export function lowerCanvas(node: CanvasNodeValue, context: LoweringContext): HtmlNode {
  // Its position's id keys its element, as its path did, so a canvas that takes another's place is
  // given an element of its own; and, when it fills, the drawing the after-pass makes once it is
  // measured.
  const position = positionOf(context.frame, node);
  const id = String(position.id);
  const width = node.width?.kind === 'fixed' ? node.width.value : 0;
  const height = node.height?.kind === 'fixed' ? node.height.value : 0;
  const measured = width > 0 && height > 0;

  // A FIXED canvas knows its box here, so it draws once and SSR carries the final picture. A
  // FILLING one does not — CSS decides its box after this markup exists — so it is DECLARED and
  // drawn again the moment the element has been measured (see canvas-surface). Drawing it now at
  // zero would put every `p.size.width / 2` in the top-left corner and leave it there.
  const painter = new DomCanvasPainter(width, height);
  if (measured) node.draw(painter);
  else declareCanvas(position, { draw: node.draw });

  // Whether anything listens decides the pointer declaration below, so it is settled BEFORE the
  // style is built rather than appended to a finished string.
  const listens = Boolean(
    node.onPointerDown || node.onPointerMove || node.onPointerUp || node.onPointerLeave || node.onPointerCancel,
  );
  // Handlers that follow a drag, a press and a move, claim the finger (C# twin, #1786).
  const drags = Boolean(node.onPointerDown && node.onPointerMove);

  const attributes: Record<string, string | undefined> = {
    // DECLARATIONS, not a hand-built string: `atomicAttrs` hashes each (property, value) into the
    // same atomic class the C# atomizer produces for the same pair, so one canvas is one set of
    // shared classes whichever side rendered it. Written as a string, the client emitted an inline
    // style where SSR had emitted classes — the same element styled two ways depending on who drew
    // it, which is exactly what the atomizer exists to prevent.
    ...atomicAttrs({
      display: 'block',
      width: width > 0 ? px(width) : '100%',
      height: height > 0 ? px(height) : '100%',
      // A canvas that listens TAKES the pointer, and one that does not stays out of the way.
      // `pointer-events` inherits, and a layout node that paints nothing disclaims it (see
      // LowerFlex), so an interactive canvas inside almost any layout inherited the disclaimer and
      // went mute: the handlers were never called and the arithmetic behind them stayed right,
      // which is how a green suite kept saying nothing was wrong. Photon needs neither line — it
      // registers a region per canvas and skips one with no handlers — so this is the same rule
      // said in the DOM's language. The C# realizer writes the identical pair.
      'pointer-events': listens ? 'auto' : 'none',
      // A finger's drag is the canvas's, not the page's, when its handlers follow one (#1786): with
      // the default `touch-action` a phone scrolled the sheet and cancelled the pointer stream they
      // were following. A canvas that only hovers or only takes a press leaves the finger to the
      // page. The C# realizer writes the same declaration.
      'touch-action': drags ? 'none' : undefined,
    }),
  };
  // A viewBox only when the box is known: a filling canvas draws in the same coordinates the
  // browser lays out, so nothing should scale.
  if (measured) attributes['viewBox'] = `0 0 ${num(width)} ${num(height)}`;
  // The marker the surface controller finds after the DOM is written.
  if (!measured) attributes['data-eq-canvas-fill'] = id;
  if (node.label) {
    attributes['role'] = 'img';
    attributes['aria-label'] = node.label;
  } else {
    attributes['aria-hidden'] = 'true';
  }
  if (listens) attributes['data-eq-canvas'] = '1';

  // The pointer, in the CANVAS's coordinates. `getBoundingClientRect` is what turns the page's
  // point into the canvas's — the browser's equivalent of the host subtracting the box's origin.
  const local = (event: PointerEvent, pressed: boolean): CanvasPointer => {
    const target = event.currentTarget as SVGElement | null;
    const box = target?.getBoundingClientRect();
    // The same expression the key path uses — an app that gestures differently under ⌘ must read
    // the same number wherever it asks, and this reported a constant 0 before.
    const modifiers = modifiersOf(event);
    return new CanvasPointer(
      event.clientX - (box?.left ?? 0),
      event.clientY - (box?.top ?? 0),
      pressed,
      modifiers,
    );
  };

  const events: HtmlNode['events'] = {};
  if (listens) {
    // The press is captured whenever the canvas listens for ANYTHING, not only when it listens for
    // the press itself: on Photon `PressDown` sets the pressed canvas unconditionally, so a canvas
    // with only OnPointerMove/OnPointerUp still owns the drag that leaves its box. Installing this
    // handler only for onPointerDown made the web disagree with a case the native tests pin.
    events['pointerdown'] = (event) => {
      const pointer = event as PointerEvent;
      const element = pointer.currentTarget as Element | null;
      element?.setPointerCapture?.(pointer.pointerId);
      // A press of the same pointer still followed never saw its end: it is over now, as on Photon when another
      // press goes down while one is followed, and its canvas hears its cancel before this press begins (#2515).
      const earlier = pressing.get(pointer.pointerId);
      if (earlier) {
        pressing.delete(pointer.pointerId);
        earlier.cancel();
      }
      // The press is the canvas's until its up or its cancel, which lets a capture it loses first end it (#2515).
      if (element) {
        pressing.set(pointer.pointerId, { element, cancel: () => node.onPointerCancel?.() });
        listenOnTheDocument();
      }
      node.onPointerDown?.(local(pointer, true));
    };
    // The browser fires lostpointercapture after the up and after a cancel as well; the press is over by then, and only
    // a capture lost before either is the press's end (#2515).
    events['lostpointercapture'] = (event) => {
      const pointer = event as PointerEvent;
      lostCapture(pointer.pointerId, pointer.currentTarget as Element | null);
    };
  }
  if (node.onPointerMove) {
    events['pointermove'] = (event) => {
      const pointer = event as PointerEvent;
      node.onPointerMove?.(local(pointer, pointer.buttons !== 0));
    };
  }
  if (listens) {
    // The up of a press the canvas took and has not seen end: never one after its cancel, a capture it lost included,
    // as Photon gives the up to the canvas that took the press and to no other (#2515).
    events['pointerup'] = (event) => {
      const pointer = event as PointerEvent;
      if (pressing.get(pointer.pointerId)?.element !== pointer.currentTarget) return;
      pressing.delete(pointer.pointerId);
      node.onPointerUp?.(local(pointer, false));
    };
  }
  if (node.onPointerLeave) {
    events['pointerleave'] = () => node.onPointerLeave?.();
  }
  // The browser ending a press without its up, a touch it turned into a scroll among them: the press the canvas took is
  // over, and no up follows (C# twin: Photon's host calls it where a press ends without its up, #2491).
  // Only for the press this canvas took and has not seen end, as its up: a press another element took, or one whose
  // capture it lost and heard cancelled already, is not its to cancel (#2515).
  if (listens) {
    events['pointercancel'] = (event) => {
      const pointer = event as PointerEvent;
      if (pressing.get(pointer.pointerId)?.element !== pointer.currentTarget) return;
      pressing.delete(pointer.pointerId);
      node.onPointerCancel?.();
    };
  }
  return { tag: 'svg', attributes, events, children: painter.shapes, key: id };
}

/**
 * C# twin (W3): the app's own shapes as inline SVG, in call order.
 * C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerCanvas`.
 */
const canvasStrategy: LoweringStrategy<'canvas'> = { lower: (node, context) => lowerCanvas(node, context) };

registerLowering('canvas', canvasStrategy);
