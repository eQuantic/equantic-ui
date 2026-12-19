/**
 * A canvas whose press loses its capture before its up hears a cancel (#2515). The canvas captures the pointer at its
 * press; when the capture goes first, to another capture or to its element leaving the page, the browser fires
 * `lostpointercapture` and no `pointerup` reaches it. The browser fires `lostpointercapture` after the up and after a
 * cancel as well, and those are no second end. Photon's twin: a press that ends without its up (#2491).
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
const canvas = (heard: string[]): CanvasNodeValue => ({
  nodeKind: 'canvas',
  draw: () => {},
  width: fill,
  height: fill,
  onPointerDown: () => heard.push('down'),
  onPointerUp: () => heard.push('up'),
  onPointerCancel: () => heard.push('cancel'),
});

/** The element the canvas lowered to, as its handlers read it: one that takes a capture, on the page or not. */
const element = () =>
  ({
    isConnected: true,
    setPointerCapture: () => {},
    getBoundingClientRect: () => ({ left: 0, top: 0, width: 200, height: 100 }),
  }) as unknown as Element & { isConnected: boolean };

/** The pointer event the lowered handler of `type` receives, on `target`, for pointer `pointerId`. */
const event = (type: string, target: Element, pointerId: number) =>
  ({ type, pointerId, buttons: 0, offsetX: 10, offsetY: 10, currentTarget: target }) as unknown as Event;

describe('a canvas whose press loses its capture (#2515)', () => {
  it('hears a cancel when the capture goes before the up', () => {
    const heard: string[] = [];
    const svg = element();
    const lowered = lowerVisualNode(canvas(heard), context);
    lowered.events['pointerdown']!(event('pointerdown', svg, 21));
    lowered.events['lostpointercapture']?.(event('lostpointercapture', svg, 21));
    lowered.events['pointerup']!(event('pointerup', svg, 21));
    expect(heard).toEqual(['down', 'cancel']);
  });

  it('hears only its up when the capture goes after it', () => {
    const heard: string[] = [];
    const svg = element();
    const lowered = lowerVisualNode(canvas(heard), context);
    lowered.events['pointerdown']!(event('pointerdown', svg, 22));
    lowered.events['pointerup']!(event('pointerup', svg, 22));
    lowered.events['lostpointercapture']?.(event('lostpointercapture', svg, 22));
    expect(heard).toEqual(['down', 'up']);
  });

  it('hears one cancel when the capture goes after the browser cancelled', () => {
    const heard: string[] = [];
    const svg = element();
    const lowered = lowerVisualNode(canvas(heard), context);
    lowered.events['pointerdown']!(event('pointerdown', svg, 23));
    lowered.events['pointercancel']!(event('pointercancel', svg, 23));
    lowered.events['lostpointercapture']?.(event('lostpointercapture', svg, 23));
    expect(heard).toEqual(['down', 'cancel']);
  });

  it('hears a cancel when its element leaves the page, whose capture the document loses', () => {
    const heard: string[] = [];
    const svg = element();
    const lowered = lowerVisualNode(canvas(heard), context);
    lowered.events['pointerdown']!(event('pointerdown', svg, 24));
    svg.isConnected = false;
    document.dispatchEvent(Object.assign(new Event('lostpointercapture', { bubbles: true }), { pointerId: 24 }));
    expect(heard).toEqual(['down', 'cancel']);
  });

  it('gives another canvas no up for a press this one took', () => {
    const heard: string[] = [];
    const other: string[] = [];
    const [svg, beside] = [element(), element()];
    const lowered = lowerVisualNode(canvas(heard), context);
    const neighbour = lowerVisualNode(canvas(other), context);
    lowered.events['pointerdown']!(event('pointerdown', svg, 26));
    lowered.events['lostpointercapture']?.(event('lostpointercapture', svg, 26));
    neighbour.events['pointerup']!(event('pointerup', beside, 26));
    expect(heard).toEqual(['down', 'cancel']);
    expect(other, 'the press was never the neighbour\'s').toEqual([]);
  });

  it('hears no second cancel when the browser cancels a press whose capture it lost', () => {
    const heard: string[] = [];
    const svg = element();
    const lowered = lowerVisualNode(canvas(heard), context);
    lowered.events['pointerdown']!(event('pointerdown', svg, 27));
    // Another element took the capture, and released it, so the browser's cancel reaches the canvas under the pointer.
    lowered.events['lostpointercapture']?.(event('lostpointercapture', svg, 27));
    lowered.events['pointercancel']!(event('pointercancel', svg, 27));
    expect(heard).toEqual(['down', 'cancel']);
  });

  it('hears no cancel for a press another canvas took', () => {
    const heard: string[] = [];
    const other: string[] = [];
    const [svg, beside] = [element(), element()];
    const lowered = lowerVisualNode(canvas(heard), context);
    const neighbour = lowerVisualNode(canvas(other), context);
    lowered.events['pointerdown']!(event('pointerdown', svg, 28));
    neighbour.events['pointercancel']!(event('pointercancel', beside, 28));
    expect(other, "the press was never the neighbour's").toEqual([]);
    lowered.events['pointerup']!(event('pointerup', svg, 28));
    expect(heard).toEqual(['down', 'up']);
  });

  it('cancels a press still followed when the same pointer goes down again, as Photon does', () => {
    const heard: string[] = [];
    const other: string[] = [];
    const [svg, beside] = [element(), element()];
    const lowered = lowerVisualNode(canvas(heard), context);
    const neighbour = lowerVisualNode(canvas(other), context);
    lowered.events['pointerdown']!(event('pointerdown', svg, 29));
    // Its up never came: the next press of the pointer ends it.
    neighbour.events['pointerdown']!(event('pointerdown', beside, 29));
    neighbour.events['pointerup']!(event('pointerup', beside, 29));
    expect(heard).toEqual(['down', 'cancel']);
    expect(other).toEqual(['down', 'up']);
  });

  it('leaves a press whose element is still on the page to the element', () => {
    const heard: string[] = [];
    const svg = element();
    const lowered = lowerVisualNode(canvas(heard), context);
    lowered.events['pointerdown']!(event('pointerdown', svg, 25));
    document.dispatchEvent(Object.assign(new Event('lostpointercapture', { bubbles: true }), { pointerId: 25 }));
    lowered.events['pointerup']!(event('pointerup', svg, 25));
    expect(heard).toEqual(['down', 'up']);
  });
});
