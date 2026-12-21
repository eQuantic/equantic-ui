/**
 * A press the canvas took that ends without its up is cancelled (#2491, C# twin:
 * `ACanvasPressThatEndsWithoutItsUpIsCancelledTests`). The browser fires `pointercancel` when it takes a pointer away,
 * a touch it turned into a scroll among them, and no `pointerup` follows: the canvas hears the cancel once, in place
 * of the up, so a drag it draws can be dropped.
 */
import { describe, expect, it } from 'vitest';
import { lowerVisualNode } from './lowering';
// The lowering of a canvas arrives with the module of its class (#2196).
import './canvas-node';
import type { CanvasNodeValue } from './nodes';

const fill = { kind: 'fill', value: 0 } as const;

/** The lowering only reads the theme for tokens a canvas never carries. */
const context = {} as Parameters<typeof lowerVisualNode>[1];

/** A canvas that writes what it hears into `heard`. */
const canvas = (heard: string[], cancel = true): CanvasNodeValue => ({
  nodeKind: 'canvas',
  draw: () => {},
  width: fill,
  height: fill,
  onPointerDown: () => heard.push('down'),
  onPointerUp: () => heard.push('up'),
  onPointerCancel: cancel ? () => heard.push('cancel') : null,
});

/** The element the canvas lowered to, as its handlers read it: one that takes the press's capture. */
const svg = {
  setPointerCapture: () => {},
  getBoundingClientRect: () => ({ left: 0, top: 0, width: 200, height: 100 }),
} as unknown as Element;

/** The pointer event the lowered handler of `type` receives on the canvas's element, with what a handler reads. */
const event = (type: string) =>
  ({ type, pointerId: 1, buttons: 0, offsetX: 10, offsetY: 10, currentTarget: svg }) as unknown as Event;

describe('a canvas press that ends without its up (#2491)', () => {
  it('hears the browser cancel once, in place of the up', () => {
    const heard: string[] = [];
    const lowered = lowerVisualNode(canvas(heard), context);
    lowered.events['pointerdown']!(event('pointerdown'));
    lowered.events['pointercancel']!(event('pointercancel'));
    expect(heard).toEqual(['down', 'cancel']);
  });

  it('listens for the cancel alone, and takes the pointer for it', () => {
    const heard: string[] = [];
    const only: CanvasNodeValue = { nodeKind: 'canvas', draw: () => {}, width: fill, height: fill,
      onPointerCancel: () => heard.push('cancel') };
    const lowered = lowerVisualNode(only, context);
    expect(lowered.attributes['data-eq-canvas'], 'a canvas that hears a cancel is interactive').toBe('1');
    lowered.events['pointerdown']!(event('pointerdown'));
    lowered.events['pointercancel']!(event('pointercancel'));
    expect(heard).toEqual(['cancel']);
  });

  it('calls no cancel it does not hear', () => {
    const heard: string[] = [];
    const lowered = lowerVisualNode(canvas(heard, false), context);
    lowered.events['pointerdown']!(event('pointerdown'));
    lowered.events['pointercancel']!(event('pointercancel'));
    expect(heard).toEqual(['down']);
  });
});
